"""Squad place, pool record and open message as a replay of em.exe: what happens to a player around contracts and transfers?

Runs four pieces straight from the bytes of em.exe and prints the fields afterwards:

* 0x425B6 "free a place" (offer on the market, sale, failed purchase): is the open message (pool +0x1E, 0x4B270) dropped?
* 0x42CB1 "create a place" (purchase, loan): club in the pool record (+0x1D), limit of 29 with and without the own club.
* 0x3F048-0x3F09A (last day of the month): insurance lock (+0x2C bit 31) of every occupied place.
* 0x0767A-0x076E5 and 0x0784E (daily run): an extension offer (+0x18 > 99) with and without an open message.

Player value 0x49D36, random 0x0C037 (returns lo), the count of owned players 0x3CCEB and the number of occupied places are replaced.
No original data is printed.
Usage: python3 kaderplatz_vertrag.py [em.exe]
"""
import sys

import emu16

POOL, INDEX, MANAGER, OWN_CLUB = 0x1000, 7, 0, 20
SQUAD = 0x5DC3


def setup(path, owned=20):
    c = emu16.load(path)
    log = {"dropped": 0, "messages": []}
    c.sdb(0xA70E, MANAGER)
    c.sdb(0xA70D, MANAGER)
    c.sdw(0x8253, POOL)
    c.sdw(0x8255, emu16.FAR_HEAP_SEG)
    c.sdb(0x966F + 0x1AF * MANAGER, OWN_CLUB)

    def drop(cc):
        log["dropped"] += 1
        return 0

    c.hooks[0x4B270] = drop
    c.hooks[0x0C037] = lambda cc: cc.arg(0)
    c.hooks[0x49D36] = lambda cc: (9000, 0)
    c.hooks[0x3CCEB] = lambda cc: owned
    c.hooks[0x04180] = lambda cc: 1           # kind of player: always "defender"
    c.hooks[0x0C0B8] = lambda cc: log["messages"].append("short message") or 0
    return c, log


def pool(c, field, value=None):
    at = POOL + 0x21 * INDEX + field
    if value is None:
        return c.rb(emu16.FAR_HEAP_SEG, at)
    c.wb(emu16.FAR_HEAP_SEG, at, value)
    return value


def place(k):
    return SQUAD + 0x618 * MANAGER + 0x34 * k


def call(c, start, args, end, allowed):
    for a in reversed(args):
        c.push(a)
    c.push(0)
    c.push(0)
    c.s["cs"], c.ip = c.at(start)
    c.stop_at = {end}
    c.allowed = [allowed]
    try:
        c.run()
    except emu16.Stop:
        pass


def free_place(path, message):
    c, log = setup(path)
    pool(c, 0x1A, MANAGER)
    pool(c, 0x1E, message)
    c.sdb(place(3) + 0x0F, INDEX)
    call(c, 0x425B6, [3, 1, 0x1D], 0x426BB, (0x425B6, 0x426BC))
    print(f"free a place, pool +0x1E = {message}: 0x4B270 called {log['dropped']} time(s)")


def create_place(path, club, owned):
    c, log = setup(path, owned)
    pool(c, 0x1A, 4)
    pool(c, 0x1D, club)
    call(c, 0x42CB1, [INDEX, 1, 0, 0, 0, 0x1D], 0x42FC4, (0x42CB1, 0x42FC5))
    result = c.r["ax"] & 0xFF
    print(f"create a place, player of club {club} (own club {OWN_CLUB}), {owned} players owned: "
          f"{'refused' if result == 0x7F else 'place ' + str(result)}, pool +0x1D = {pool(c, 0x1D)}, {log['messages'] or 'no message'}")


def month_end(path):
    c, _ = setup(path)
    for k in range(4):
        c.sdb(place(k) + 0x0F, INDEX)
        c.sdw(place(k) + 0x2E, 0x8001)
    c.hooks[0x4BE17] = lambda cc: 3           # three occupied places
    c.r["bp"] = 0xE000
    c.r["sp"] = 0xDF00
    c.s["cs"], c.ip = c.at(0x3F048)
    c.stop_at = {0x3F09A}
    c.allowed = [(0x3F048, 0x3F09A)]
    try:
        c.run()
    except emu16.Stop:
        pass
    print("last day of the month, 3 occupied places, +0x2E afterwards:", [hex(c.dw(place(k) + 0x2E)) for k in range(4)])


def daily(path, notice, message, start, ends):
    c, log = setup(path)
    pool(c, 0x1E, message)
    at = place(2)
    c.sdb(at + 0x0F, INDEX)
    c.sdb(at + 0x18, notice)
    c.sdb(at + 0x0B, 1)
    c.r["bp"] = 0xE000
    c.r["sp"] = 0xDF00
    c.r["si"] = INDEX
    c.ww(c.s["ss"], 0xE000 - 0x12, at)
    c.ww(c.s["ss"], 0xE000 - 0x10, emu16.DGROUP)
    c.s["cs"], c.ip = c.at(start)
    c.stop_at = set(ends)
    c.allowed = [(start, max(ends))]
    try:
        c.run()
    except emu16.Stop:
        pass
    return c.db(at + 0x18), log["dropped"], c.here()


def main():
    path = sys.argv[1] if len(sys.argv) > 1 else None
    free_place(path, 0)
    free_place(path, 3)
    create_place(path, 5, 20)
    create_place(path, 5, 29)
    create_place(path, OWN_CLUB, 29)
    month_end(path)
    for message in (0, 3):
        value, dropped, _ = daily(path, 102, message, 0x0767A, [0x076FA])
        print(f"offer +0x18 = 102, roll 0, pool +0x1E = {message}: +0x18 = {value}, message dropped {dropped}")
        _, _, end = daily(path, 0, message, 0x07841, [0x0786F, 0x07955])
        print(f"new extension offer, pool +0x1E = {message}: {'offered' if end == 0x0786F else 'no offer'}")


if __name__ == "__main__":
    main()
