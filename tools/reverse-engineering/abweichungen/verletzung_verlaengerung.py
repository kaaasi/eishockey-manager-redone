"""Injury check in extra time: who still has DGROUP 0xA729 + m set after 0x32AA3 (end of minute 60 of a knock-out date)?

Replay straight from the bytes of em.exe (`docs/prozess/zusammenarbeit.md` §5 point 7), two steps:

1. 0x32AA3(mask, places, 0, first place) with all six flags DGROUP 0xA729 + m set, one level pairing (4:4, clubs 54 and 58) and
   one decided pairing (3:1). Club 54 has field 0x16 = m + 1. Rows of DGROUP 0x5CFB/0x5C4B: 0 DEB cup, 2 play-off, 3 World Cup.
2. 0x38B8F for clubs 54 and 58, record m with the flag from step 1: does it reach the roll random(0, …) (Datei 0x38CAD)?

Usage: python3 verletzung_verlaengerung.py [em.exe]
"""
import sys

import emu16

PATH = sys.argv[1] if len(sys.argv) > 1 else None
CLUBS = 0x2000
CASES = (("DEB-Pokal", 1, 0, 0), ("Play-off", 4, 2, 0), ("WM-Endrunde", 8, 3, 5))  # name, mask, row, record m


def clubs(c, field16, watched):
    c.sdw(0x9657, CLUBS)
    c.sdw(0x9659, emu16.FAR_HEAP_SEG)
    c.wb(emu16.FAR_HEAP_SEG, CLUBS + 0x3D * 54 + 0x16, field16)
    c.wb(emu16.FAR_HEAP_SEG, CLUBS + 0x3D * 54 + 0x34, 0x80 if watched else 0)


def flags_after_60(mask, row, record, watched):
    c = emu16.load(PATH)
    c.allowed = [(0x32AA3, 0x32E23)]
    clubs(c, record + 1, watched)
    for m in range(6):
        c.sdb(0xA729 + m, 1)
    for i in range(4):
        c.sdb(0xCFF8 + i, 0)
    for i in range(32):
        c.sdb(0x5CFB + 32 * row + i, (54, 58, 55, 60)[i] if i < 4 else 0xFF)
        c.sdb(0x5C4B + 32 * row + i, (4, 4, 3, 1)[i] if i < 4 else 0)
    level = c.call(0x32AA3, mask, 4, 0, 0) & 0xFF
    return [c.db(0xA729 + m) for m in range(6)], level


def rolls(flags, record):
    c = emu16.load(PATH)
    c.allowed = [(0x38B8F, 0x38D96)]
    clubs(c, record + 1, True)
    for m, f in enumerate(flags):
        c.sdb(0xA729 + m, f)
        c.sdb(0x966F + 0x1AF * m, 54 if m == record else 0xFD)
    c.sdb(0x386, 1)
    seen = []
    c.hooks[0x38A36] = lambda cc: 0
    c.hooks[0x4BE17] = lambda cc: 20  # fit players of the line-up
    c.hooks[0x0C037] = lambda cc: seen.append(1) or 1  # random: no injury
    c.call(0x38B8F, 0, 0, 54, 58, 1, 1)
    return len(seen)


def main():
    for name, mask, row, record in CASES:
        print(f"{name}: Minute 1–60, Satz {record} gesetzt: Verletzungswürfe je Minute = {rolls([1] * 6, record)}")
        for watched in (True, False):
            flags, level = flags_after_60(mask, row, record, watched)
            print(f"   nach 0x32AA3, Verein {'markiert' if watched else 'nicht markiert'}: Gleichstand {level}, 0xA729 ff. = {flags}, "
                  f"Würfe je Minute der Verlängerung = {rolls(flags, record)}")


if __name__ == "__main__":
    main()
