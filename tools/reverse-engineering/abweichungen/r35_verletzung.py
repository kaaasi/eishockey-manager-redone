"""Runde 35, Spur verlauf-reste: what the original does around an injury of a manager's player.

Replays straight from the bytes of em.exe (`docs/prozess/zusammenarbeit.md` §5 point 7), each with a fresh image:

1. Reporter 0x52520, called like Datei 0x54141–0x54167 (event 4, text of the injury kind, "second" 0xFF). Datei 0x52A12 skips the
   second line for "second" >= 0xC8, so the text never shows. Counted: lines spoken by 0x52430 and draws lrandom(0, 1) (0x0BFD5).
   Counter-check with "second" = 0: the text would show. Then the draws of all seven events with display mode 0 and 1 (DGROUP 0x226;
   mode 1 skips header and club name, Datei 0x5255D–0x52564, and the blinking event text, Datei 0x527E5–0x527EC).
2. Injury outside a match, Datei 0x0749A–0x07545, and the insurance call of the match, Datei 0x38D43–0x38D6A: texts handed to the
   message store 0x4B2BA.
3. "Eingesetzt: n" 0x4BE17(0, 3): 22 dressed players, then one injured by 0x05B1A, then one penalised (Datei 0x35BFD–0x35C0C).
4. Leaving the line-up, Datei 0x41513–0x4151F (0x0952C with argument 0), for a club outside the row list 0x233: club fields
   0x18–0x1D and "goalkeeper" DGROUP 0xDE16 before and after the goalkeeper lost +0x0A.

Usage: python3 r35_verletzung.py [em.exe]
"""
import sys

import emu16

PATH = sys.argv[1] if len(sys.argv) > 1 else None
HEAP = emu16.FAR_HEAP_SEG
POOL, CLUBS, TEXT = 0x1000, 0x4000, 0x0100
CLUB = 5
BASE = (emu16.HEADER, emu16.HEADER + 0x46E * 16)       # runtime library (strcpy, strcat, long arithmetic)


def place(k):
    return 0x5DC3 + 0x34 * k


def text(c, off, s):
    for i, b in enumerate(s.encode("ascii") + b"\0"):
        c.wb(HEAP, off + i, b)


def prepare(*allowed):
    c = emu16.load(PATH)
    c.allowed = [BASE, *allowed]
    c.sdw(0x8253, POOL)
    c.sdw(0x8255, HEAP)
    c.sdw(0x9657, CLUBS)
    c.sdw(0x9659, HEAP)
    c.sdb(0xA70E, 0)
    c.sdb(0x966F, CLUB)
    c.wb(HEAP, CLUBS + 0x3D * CLUB + 0x16, 1)
    # 25 places: 2 goalkeepers, 8 defenders, 15 forwards; the first 22 dressed, three lines as after the automatic line-up
    lines = [1, 0] + [1, 1, 2, 2, 3, 3, 0, 0] + [0x81] * 3 + [0x82] * 3 + [0x83] * 3 + [0] * 6
    for k, line in enumerate(lines):
        role = 0 if k < 2 else 25 if k < 10 else 75
        c.wb(HEAP, POOL + 0x21 * (k + 1) + 0x18, role)
        text(c, POOL + 0x21 * (k + 1), f"SPIELER{k}")
        c.sdb(place(k) + 0x0F, k + 1)
        c.sdb(place(k) + 0x15, line)
        c.sdb(place(k) + 0x0A, 1 if k < 22 else 0)
        for f, v in ((0x10, 60), (0x11, 50), (0x12, 40), (0x1B, 90), (0x19, 0x77)):
            c.sdb(place(k) + f, v)
    return c


def frame(c, start, size, args=()):
    """Enter a function body at a file address with [bp+6 …] = args and size bytes of locals."""
    for a in reversed(args):
        c.push(a)
    for _ in range(2):
        c.push(0xFFFF)
    c.push(0)
    c.r["bp"] = c.r["sp"]
    c.r["sp"] = (c.r["sp"] - size) & 0xFFFF
    c.s["cs"], c.ip = c.at(start)


def run(c, stop):
    c.stop_at = {stop}
    try:
        c.run()
    except emu16.Stop as e:
        if int(str(e).split()[-1], 16) != stop:
            raise


def reporter(mode, second, event=4):
    c = prepare((0x52430, 0x52B75))
    c.sdb(0x5A56, 1)
    c.sdw(0x262, 50)
    c.sdb(0x226, mode)
    text(c, TEXT, " (Rippenbruch)")
    text(c, CLUBS + 0x3D * CLUB, "VEREIN")
    draws, spoken = [], []
    c.hooks[0x0BFD5] = lambda cc: draws.append(1) or (1, 0)          # 1 = no wink
    c.pre[0x52430] = lambda cc: spoken.append(cc.cstr(cc.arg(3), cc.arg(2)))
    c.call(0x52520, CLUB, event, 3, second, TEXT, HEAP)
    return spoken, len(draws)


def messages(c, start, stop, size, local):
    seen = []

    def store(cc):
        seen.append(" | ".join(cc.cstr(cc.arg(i + 1), cc.arg(i)) for i in (0, 2)))
        return 0
    c.hooks[0x4B2BA] = store
    text(c, TEXT, "4.000")
    c.hooks[0x0BAC8] = lambda cc: (TEXT, HEAP)
    c.hooks[0x0C037] = lambda cc: cc.arg(0)                          # lower limit: kind 0 = Schaedelbruch
    frame(c, start, size)
    for off, value in local.items():
        c.ww(c.s["ss"], (c.r["bp"] - off) & 0xFFFF, value)
    run(c, stop)
    return seen


def outside():
    c = prepare((0x05B1A, 0x05CA0), (0x07089, 0x07C00))
    c.sdw(place(3) + 0x30, 750)
    return messages(c, 0x0749A, 0x07548, 0xE0, {0x12: place(3), 0x10: emu16.DGROUP})


def in_match():
    c = prepare((0x07089, 0x07169), (0x38B8F, 0x38D96))
    c.sdw(place(3) + 0x30, 750)
    c.r["dx"] = place(3)
    return messages(c, 0x38D43, 0x38D72, 0x20, {0x0A: place(3), 0x08: emu16.DGROUP})


def dressed():
    o120 = next(r for r in emu16.load(PATH).regions if r.stub == 0x120)
    c = prepare((o120.start, o120.end), (0x05B1A, 0x05CA0), (0x35818, 0x35C1C))
    c.hooks[0x0C037] = lambda cc: cc.arg(0)
    count = [c.call(0x4BE17, 0, 3) & 0xFF]
    c.call(0x05B1A, place(3), emu16.DGROUP, TEXT, HEAP, 1)
    count.append(c.call(0x4BE17, 0, 3) & 0xFF)
    frame(c, 0x35BFA, 0x20)
    c.ww(c.s["ss"], (c.r["bp"] - 0x12) & 0xFFFF, place(12))
    c.ww(c.s["ss"], (c.r["bp"] - 0x10) & 0xFFFF, emu16.DGROUP)
    c.wb(c.s["ss"], (c.r["bp"] - 0x02) & 0xFFFF, 2)
    c.s["es"] = emu16.DGROUP
    run(c, 0x35C10)
    count.append(c.call(0x4BE17, 0, 3) & 0xFF)
    return count, [c.db(place(k) + 0x15) for k in (3, 12)]


def left():
    o120 = next(r for r in emu16.load(PATH).regions if r.stub == 0x120)
    c = prepare((0x0952C, 0x09D20), (o120.start, o120.end), (0x04180, 0x041AC), (0x40364, 0x41533))
    c.hooks[0x38A36] = lambda cc: 0
    result = []
    for step in range(2):
        if step:
            c.sdb(place(0) + 0x0A, 0)                                # injured goalkeeper, line-up left without a change
            c.sdb(place(0) + 0x09, 2)
        c.sdb(0xDE16, 0x77)
        frame(c, 0x41513, 0x40)
        run(c, 0x41521)
        result.append(([c.rb(HEAP, CLUBS + 0x3D * CLUB + i) for i in range(0x18, 0x1E)], c.db(0xDE16)))
    return result


def main():
    print("1. Reporter 0x52520, Ereignis 4 (Verletzt), Text „ (Rippenbruch)“:")
    for second in (0xFF, 0):
        for mode in (0, 1):
            spoken, draws = reporter(mode, second)
            print(f"   Zweiter {second:#04x}, Darstellung {mode}: gesprochen {spoken}, Züge lrandom(0, 1): {draws}")
    print("   Züge lrandom(0, 1) je Ereignis 0 … 6 (Chancen mit Vorlage):")
    for mode in (0, 1):
        counts = [reporter(mode, 4 if event < 2 else 0xFF, event)[1] for event in range(7)]
        print(f"   Darstellung {mode}: {counts}")
    print("2. Meldungen an 0x4B2BA (Titel | Text):")
    print(f"   außerhalb des Spiels, versichert: {outside()}")
    print(f"   im Spiel, versichert: {in_match()}")
    count, line = dressed()
    print(f"3. „Eingesetzt“ 0x4BE17(0, 3): vorher {count[0]}, ein Verletzter {count[1]}, dazu ein Bestrafter {count[2]}; "
          f"ihre Reihen +0x15 bleiben {line}")
    print("4. Aufstellung verlassen (0x0952C), Vereinsfelder 0x18–0x1D und 0xDE16:")
    for label, (fields, goalie) in zip(("Torhüter eingesetzt", "Torhüter verletzt"), left()):
        print(f"   {label}: {fields}, Torhüter {goalie}")


if __name__ == "__main__":
    main()
