"""Zweigabdeckung, findings on day loop, season end and competitions: replays straight from the bytes of em.exe.

Each case enters the original code at the given file address with prepared DGROUP/locals and replaces every call outside the code
under test by a stub that is logged (`emu16.py`). Printed are only addresses and computed numbers.

  Z-01  main path 0x5503F–0x55073: European Cup day (event 0x20) in game modes 2 and 4
  Z-10  pool distribution at the game start 0x057E3: only places without a club (+0x1D = 0xFF)
  Z-13  report switches at the season end 0x27AAD–0x27B47
  Z-14  world cup loop 0x55724 → 0x55570: whose menu comes on the second world cup day
  Z-17  stage of a manager in the European Cup (+0xE7) in the group evaluation 0x30852
  Z-19  champion DGROUP 0xD0E6 in the play-off day 0x31934 after a final decided 3:0
  Z-22  day with mark 255, main path 0x552D5–0x5532B: line-up and team values per manager
  Z-28  symbol 11 in the first pool loop of 0x26F20 (0x27443–0x2748E) for one squad place
  Z-33  message lifetime 0x54EF7–0x54F97 (no manager plays: the menu loop is left at 0x54EF7 all the same)
  Z-41  start of the day loop 0x54C9F with argument 0 (new game): rating 0x3F833 for the manager in DGROUP 0xA70E
  Z-43  place of the manager's club at the game start 0x29C3B with the European Cup already drawn (0x298B1)

Usage: python3 r35_ablauf.py [em.exe]
"""
import sys

import emu16
import k13_platzwahl

PATH = sys.argv[1] if len(sys.argv) > 1 else None
HEAP = emu16.FAR_HEAP_SEG
CLUBS, POOL = 0x0000, 0x4000


def cpu(allowed, start, stop, frame=0x80):
    c = emu16.load(PATH)
    c.allowed = allowed
    c.push(0xFFFF), c.push(0xFFFF), c.push(0)
    c.r["bp"] = c.r["sp"]
    c.r["sp"] = (c.r["sp"] - frame) & 0xFFFF
    c.s["cs"], c.ip = c.at(start)
    c.stop_at = set(stop)
    c.sdw(0x9657, CLUBS), c.sdw(0x9659, HEAP)
    c.sdw(0x8253, POOL), c.sdw(0x8255, HEAP)
    return c


def go(c):
    try:
        c.run()
    except emu16.Stop:
        pass


def local(c, off, v):
    c.wb(c.s["ss"], c.r["bp"] + off, v)


def z01():
    for mode in (2, 4):
        c = cpu([(0x5503F, 0x55073)], 0x5503F, [0x55073])
        c.sdb(0xD0B9, mode)
        local(c, -1, 0x20)
        go(c)
        print(f"  Z-01 mode {mode}, event 0x20: calls {[hex(t) for _, t in c.calls]}")


def z10():
    for year, club in ((0, 0xFF), (0, 5), (1993, 5)):
        c = emu16.load(PATH)
        c.allowed = [(0x057E3, 0x058DC)]
        c.sdw(0x9657, CLUBS), c.sdw(0x9659, HEAP)
        c.sdw(0x8253, POOL), c.sdw(0x8255, HEAP)
        c.sdw(0x5A18, year)
        for i in range(1, 200):
            c.wb(HEAP, POOL + 0x21 * i + 0x1D, club)

        def quotas(cc):
            for q in range(3):
                cc.ww(cc.arg(1), cc.arg(0) + 2 * q, 30 if q == 0 else 0)
            return 0
        c.hooks[0x05521] = quotas
        c.hooks[0x07EF1] = lambda cc: 7
        c.call(0x057E3)
        moved = sum(c.rb(HEAP, POOL + 0x21 * i + 0x1D) == 7 for i in range(1, 200))
        print(f"  Z-10 year {year}, places with club {club:#x}: {moved} of 199 distributed (quota 30)")


def z13():
    cases = [([1, 0, 0, 0, 0, 0, 0, 0, 0], [0, 1, 0]), ([1, 1, 0, 0, 0, 1, 0, 0, 0], [1, 1, 0]),
             ([0, 0, 0, 0, 0, 0, 1, 1, 1], [1, 0, 0]), ([1, 1, 1, 0, 0, 0, 0, 0, 0], [0, 0, 0])]
    for reports, managers in cases:
        c = cpu([(0x27AAD, 0x27B47)], 0x27AAD, [0x27B43])
        for i, v in enumerate(reports):
            c.sdb(0x21D + i, v)
        for i in range(4):
            local(c, -0x14 + i, 0)
            local(c, -0x10 + i, managers[i] if i < 3 else 0)
        go(c)
        print(f"  Z-13 switches {reports}, managers per league {managers}: {[c.db(0x21D + i) for i in range(9)]}")


def z14():
    c = cpu([(0x54C9F, 0x5667A)], 0x55724, [0x54EDC, 0x54E3F, 0x54EF7])
    c.sdb(0x386, 2)
    c.sdb(0xD0B9, 4)
    c.sdb(0x6AC, 56), c.sdb(0x9EDA, 56)
    c.sdb(0xA969, 100)
    for i, e in enumerate((0x10, 0, 0x10)):
        c.sdb(0x828 + 100 + i, e)
    menus = []

    def menu(cc):
        menus.append((cc.db(0xA969) - 100, cc.db(0xA70E)))
        if len(menus) > 0 and cc.db(0xA969) >= 102:
            raise emu16.Stop("second world cup day")
        return 0
    c.hooks[0x44E22] = menu
    c.hooks[0x35540] = lambda cc: 0
    c.hooks[0x4BE17] = lambda cc: 0
    c.max_steps = 200_000
    go(c)
    print(f"  Z-14 after a world cup day, two club managers, coach: menus (day, record) {menus}; stopped at {c.here():#x}")


def z17():
    for comp in (2, 3):
        c = emu16.load(PATH)
        c.allowed = [(0x30852, 0x30E7B)]
        c.sdw(0x9657, CLUBS), c.sdw(0x9659, HEAP)
        for i in range(24):
            c.sdb(0x5D5B + i, 10 + i)
        c.wb(HEAP, CLUBS + 0x3D * 10 + 0x16, 1)   # manager 0 at home
        c.wb(HEAP, CLUBS + 0x3D * 13 + 0x16, 2)   # manager 1 away
        for m in range(4):
            c.sdb(0x965B + 0x1AF * m + 0xE7, 30)
        c.call(0x30852, comp, 0, 0, 0)
        print(f"  Z-17 competition {comp}: +0xE7 of managers 0-3 = {[c.db(0x965B + 0x1AF * m + 0xE7) for m in range(4)]}")


def z19():
    c = emu16.load(PATH)
    c.allowed = [(0x31934, 0x31CD5)]
    c.sdb(0x7B0, 2), c.sdb(0xCFFA, 12), c.sdb(0xD0E5, 1), c.sdb(0xD0E6, 99)
    for i in range(32):
        c.sdb(0x5D3B + i, 0xFF)
    c.sdb(0x5D3B + 12, 4), c.sdb(0x5D3B + 13, 8)
    c.sdb(0xCCA4 + 12, 3)                          # 3:0 after the third game
    for game in (3, 4):
        c.sdb(0xCCA3, game)
        c.sdb(0xD0E5, 1)
        c.call(0x31934, 1)
        print(f"  Z-19 final 3:0, date {game + 1}: 0xD0E6 = {c.db(0xD0E6)}")


def z22():
    c = cpu([(0x552D5, 0x5532B)], 0x552D5, [0x5532B, 0x56665])
    c.sdb(0x386, 2), c.sdb(0xA969, 100), c.sdb(0x828 + 100, 0xFF)
    log = []
    c.hooks[0x426BC] = lambda cc: log.append(("0x426BC", cc.db(0xA70E))) or 0
    c.hooks[0x0952C] = lambda cc: log.append(("0x952C", cc.arg(0) & 0xFF, cc.arg(1) & 0xFF)) or 0
    go(c)
    print(f"  Z-22 mark 255, two managers: {log}")


def z28():
    for years, lock, injury in ((1, 0x80, 0), (0, 0x80, 0), (0, 0, 0), (3, 0, 0xFF)):
        c = cpu([(0x27443, 0x2748E)], 0x27443, [0x2748E], frame=0xD0)
        local(c, -0xC, 0), local(c, -0x18, 0)
        c.wb(HEAP, 0x9000 + 0x0B, years), c.wb(HEAP, 0x9000 + 0x18, lock), c.wb(HEAP, 0x9000 + 0x0D, injury)

        def place(cc):
            cc.wb(cc.arg(2), cc.arg(1), 0)              # record = manager 0
            return 0x9000, HEAP
        c.hooks[0x4C6B6] = place
        go(c)
        mark = c.rb(c.s["ss"], c.r["bp"] - 0x18)
        print(f"  Z-28 +0x0B = {years}, +0x18 = {lock:#x}, +0x0D = {injury:#x}: symbol 11 {'yes' if mark else 'no'}")


def z41():
    for argument in (0, 1):
        c = emu16.load(PATH)
        c.allowed = [(0x54C9F, 0x54CEE)]
        c.stop_at = {0x54CEE}
        c.sdb(0xA70E, 1)                               # two managers: 0x494EF leaves 0xA70E = 0xA70D = last manager
        try:
            c.call(0x54C9F, argument)
        except emu16.Stop:
            pass
        print(f"  Z-41 argument {argument}: calls {[hex(t) for _, t in c.calls]}, 0xA70E = {c.db(0xA70E)}")


def z33():
    c = cpu([(0x54EF7, 0x54F97)], 0x54EF7, [0x54F97])
    for i, v in enumerate((0x38, 0x28, 0x18, 0x31)):   # lifetime 3, 2, 1 without player; 3 about a player
        c.sdb(0xD294 + 0x71 * i, v)
    go(c)
    print(f"  Z-33 bytes +0 (38 28 18 31): {[hex(c.db(0xD294 + 0x71 * i)) for i in range(4)]}")


def z43():
    champion = 7
    line = [champion if i == 3 else 70 + i for i in range(8)]
    for rolls in ([0, 7, 5], [7, 0, 2]):
        draws, swaps, note = k13_platzwahl.run(league=0, m=0, clubs=[4], rolls=rolls, cup_round=1, line1=line)
        print(f"  Z-43 champion on place {champion}, rolls {[v for _, _, v in draws]}: swap {swaps} {note}")


if __name__ == "__main__":
    for case in (z01, z10, z13, z14, z17, z19, z22, z28, z33, z41, z43):
        case()
