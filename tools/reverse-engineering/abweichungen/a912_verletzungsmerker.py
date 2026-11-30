"""A912 (Runde 28, Spur re-d-reste): the turn manager DGROUP 0xA70E in the injury check of the minute (0x38B8F).

Four replays straight from the bytes of em.exe (`docs/prozess/zusammenarbeit.md` §5 point 7), each with a frame of its own:

1. Penalty 0x35818, Datei 0x35AA8–0x35AC6: [0xA70E] = club field 0x16 of the penalised club, minus 1 when not 0. Club
   records far DGROUP 0x9657; field 0x16 = 0 (no manager), 1 (manager 0), 6 (country of the national coach, A084).
2. Day function 0x54C9F, Datei 0x54D68–0x54DBA: for which records m the manager value 0x952C(m, 0) is computed before the
   games (DGROUP 0x386 = 1 manager; country of the national coach DGROUP 0x9EDA = 0x3C, then 0x40 = none).
3. Injury check 0x38B8F, Datei 0x38C1C–0x38C2E: abort (back to 0x38BA4) when the manager value DGROUP 0x974B + 0x1AF ·
   [0xA70E] is 100. Values: record 0 = 100 / record 5 = 0 and the other way round.
4. Injury 0x53C57 path Datei 0x5416D–0x5419D: with live display DGROUP 0x5A56 ≠ 0 and DGROUP 0x1DB = 0 the value is saved by
   0x5434C, otherwise [0xA70E] = injured manager ([bp+0x14] = 2). DGROUP 0x1DB = run without halt (`docs/transfer.md`).

Usage: python3 a912_verletzungsmerker.py [em.exe]
"""
import sys

import emu16

PATH = sys.argv[1] if len(sys.argv) > 1 else None
CLUBS = 0x2000


def frame(c, start, args=()):
    """Enter a function body at a file address with [bp+6 …] = args."""
    for a in reversed(args):
        c.push(a)
    c.push(0xFFFF)
    c.push(0xFFFF)
    c.push(0)
    c.r["bp"] = c.r["sp"]
    c.r["sp"] = (c.r["sp"] - 0x40) & 0xFFFF
    c.s["cs"], c.ip = c.at(start)


def run(c, stops):
    c.stop_at = set(stops)
    try:
        c.run()
    except emu16.Stop as e:
        return int(str(e).split()[-1], 16)
    return None


def penalty(field16):
    c = emu16.load(PATH)
    c.allowed = [(0x35818, 0x35C40)]
    c.sdw(0x9657, CLUBS)
    c.sdw(0x9659, emu16.FAR_HEAP_SEG)
    c.wb(emu16.FAR_HEAP_SEG, CLUBS + 0x3D * 60 + 0x16, field16)
    c.sdb(0xA70E, 0x77)
    frame(c, 0x35AA8, (60, 0, 61))
    end = run(c, (0x35ACA, 0x35C1C))
    return c.db(0xA70E), end


def day_values(country):
    c = emu16.load(PATH)
    c.allowed = [(0x54C9F, 0x5667A)]
    c.sdb(0x386, 1)
    c.sdb(0x9EDA, country)
    seen = []

    def value(cc):
        seen.append(cc.arg(0) & 0xFF)
        return 0
    c.hooks[0x0952C] = value
    frame(c, 0x54D68)
    run(c, (0x54DBC,))
    return seen


def injury_check(turn, rec0, rec5):
    c = emu16.load(PATH)
    c.allowed = [(0x38B8F, 0x38E00)]
    c.sdb(0xA70E, turn)
    c.sdb(0x974B, rec0)
    c.sdb(0x974B + 5 * 0x1AF, rec5)
    frame(c, 0x38C1C)
    end = run(c, (0x38BA4, 0x38C31))
    return {0x38BA4: "Abbruch (zurück nach 0x38BA4)", 0x38C31: "weiter (0x38C31)"}[end]


def injury_flag(live, nonstop):
    c = emu16.load(PATH)
    c.allowed = [(0x53C57, 0x5434C)]
    c.sdb(0x5A56, live)
    c.sdb(0x1DB, nonstop)
    c.sdb(0xA70E, 0x77)
    log = []
    c.hooks[0x5434C] = lambda cc: log.append("0x5434C") or 0
    c.hooks[0x426BC] = lambda cc: log.append("0x426BC") or 0
    frame(c, 0x5416D, (0, 0, 0, 0, 0, 0, 0, 2))
    run(c, (0x541A2,))
    return c.db(0xA70E), log


def main():
    print("1. Strafe Datei 0x35AA8–0x35AC6 (Verein 60):")
    for f in (0, 1, 6):
        v, end = penalty(f)
        print(f"   Feld 0x16 = {f}: [0xA70E] = {v:#x} (Halt {end:#07x})")
    print("2. Tageslauf Datei 0x54D68–0x54DBA, ein Manager: Managerwert 0x952C(m, 0) für m =")
    for country in (0x3C, 0x40):
        print(f"   0x9EDA = {country:#x}: {day_values(country)}")
    print("3. Verletzungsprüfung Datei 0x38C1C–0x38C2E:")
    for turn, r0, r5 in ((5, 100, 0), (5, 0, 100), (0, 100, 0)):
        print(f"   [0xA70E] = {turn}, Wert Satz 0 = {r0}, Satz 5 = {r5}: {injury_check(turn, r0, r5)}")
    print("4. Verletzung Datei 0x5416D–0x5419D, verletzter Manager 2:")
    for live, nonstop in ((0, 0), (1, 0), (1, 1)):
        v, log = injury_flag(live, nonstop)
        print(f"   0x5A56 = {live}, 0x1DB = {nonstop}: [0xA70E] = {v:#x}, Aufrufe {log}")


if __name__ == "__main__":
    main()
