"""Which pairings of a match day are played minute by minute, and when do the result pages come? (0x36B5D, Datei 0x36FEA–0x377E4)

Replays straight from the bytes of em.exe with `abweichungen/emu16.py` (`docs/prozess/zusammenarbeit.md` §5 point 7):

1. Dispatch Datei 0x36FEA–0x37085 for every competition code DGROUP 0xD0C2: no day flag with the display switch off and on, and one day
   flag DGROUP 0xA729 + m with the switch off.
2. European cup 0x3139F(1): how often it calls 0x36B5D and which pairings are in the cup row 3 (DGROUP 0x5D5B) at that moment.
3. World Cup: 0x36B5D called for a group date and three knock-out dates in a row; the national coach (record 5) has his flag from the group
   date and his country plays in none of the knock-out dates. 0x54FF3, which clears the flags each day, is not on the way of the World Cup
   loop (Datei 0x55570–0x55740).
4. 0x544C0 for a manager with value 100 (less than nine players): flag and return value; also both managers in one pairing.
5. Result pages: calls of the page selector 0x3A88A at the end of 0x37A62 per competition code, minute loop and fast path, and the result
   bytes of all pairings at that moment.

Only numbers and addresses are printed (no original data).
Usage: python3 tools/reverse-engineering/live/spieltag_gemeinsam.py [em.exe]
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent / "abweichungen"))
import emu16  # noqa: E402

PATH = sys.argv[1] if len(sys.argv) > 1 else None
CLUBS = 0x2000
CODES = (("Liga", 7, None), ("DEB-Pokal", 6, 0x227), ("Play-offs/Aufstieg", 1, 0x21E), ("Europapokal Gruppen", 3, 0x228),
         ("Europapokal Endrunde", 5, 0x228), ("WM-Gruppe", 8, 0x229), ("WM-Endrunde", 10, 0x229), ("Freundschaftsspiel", 13, None))


def load(*allowed):
    c = emu16.load(PATH)
    c.allowed = [*allowed, (emu16.HEADER, emu16.HEADER + 0x46E * 16)]
    c.int_hook = lambda cpu_, n: (cpu_.r.__setitem__("ax", 0), True)[1]
    c.max_steps = 5_000_000
    c.sdw(0x9657, CLUBS)
    c.sdw(0x9659, emu16.FAR_HEAP_SEG)
    for switch in (*range(0x21D, 0x227), 0x227, 0x228, 0x229):
        c.sdb(switch, 0)
    c.sdb(0x226, 0)
    for m in range(6):
        c.sdb(0xA729 + m, 0)
        c.sdb(0x966F + 0x1AF * m, 0xFF)
    return c


def dispatch(code, switch=None, flag=None):
    c = load((0x36B5D, 0x378C5))
    c.sdb(0xD0C2, code)
    if switch is not None:
        c.sdb(switch, 1)
    if flag is not None:
        c.sdb(0xA729 + flag, 1)
    c.hooks[0x5AC9B] = lambda cc: 0
    cs, ip = c.at(0x36FEA)
    c.push(0)
    c.r["bp"] = c.r["sp"]
    c.r["sp"] = (c.r["sp"] - 0x40) & 0xFFFF
    c.s["cs"], c.ip = cs, ip
    c.stop_at = {0x37088, 0x3731F}
    try:
        c.run()
    except emu16.Stop as e:
        return {"stop at 0x37088": "Minuten", "stop at 0x3731f": "schnell"}.get(str(e), str(e))
    return "-"


def european_cup(date):
    c = load((0x3139F, 0x31505))
    c.sdb(0x7AF, date)
    for place in range(0x90):          # group table DGROUP 0xCF68: competition · 0x48 + group · 0x24 + date · 6 + place
        c.sdb(0xCF68 + place, place)
    for i in range(32):
        c.sdb(0x5D5B + i, 0xFF)
    calls = []
    c.hooks[0x36B5D] = lambda cc: calls.append((tuple(cc.arg(i) & 0xFF for i in range(5)), cc.db(0xD0C2), [cc.db(0x5D5B + i) for i in range(9)])) or 0
    c.hooks[0x35D5D] = c.hooks[0x30427] = c.hooks[0x350B6] = lambda cc: 0
    c.call(0x3139F, 1)
    return calls


def cup_row(c, row, pairs, results=(3, 1)):
    c.sdb(0xCFF8 + row, 0)
    for i in range(32):
        c.sdb(0x5CFB + 32 * row + i, 0xFF)
        c.sdb(0x5C4B + 32 * row + i, 0)
    for i, club in enumerate(sum(pairs, ())):
        c.sdb(0x5CFB + 32 * row + i, club)
        c.sdb(0x5C4B + 32 * row + i, results[i % 2])


def match_day(c, code, knock_out):
    """0x36B5D(league 0, mask 8, knock-out, 0, first place 3); the minute loop, the fast path draws and the windows are stubs."""
    seen = []
    c.sdb(0xD0C2, code)
    c.hooks[0x37A62] = lambda cc: seen.append((cc.arg(3) & 0xFF, cc.arg(4) & 0xFF)) or 0
    c.hooks[0x09F5C] = lambda cc: 0x0103                 # fast path: 3:1 before the rolls
    c.hooks[0x0BFD5] = c.hooks[0x0C037] = lambda cc: 1
    c.hooks[0x368B1] = lambda cc: 50
    c.hooks[0x4BDE6] = lambda cc: 1
    c.hooks[0x0C17D] = c.hooks[0x0BECD] = lambda cc: 0
    c.call(0x36B5D, 0, 8, knock_out, 0, 3)
    return "Minuten" if seen and seen[0][0] == 1 else "schnell"


def world_cup():
    c = load((0x36B5D, 0x37A62), (0x32AA3, 0x32E23))
    cup_row(c, 3, [(54, 58), (55, 60), (56, 61), (57, 62)])
    c.hooks[0x544C0] = lambda cc: 0                      # no pairing of the coach's country
    c.sdb(0xA729 + 5, 1)                                 # set by 0x544C0 on a group date
    lines = []
    for text, code, knock_out in (("Gruppentermin", 8, 0), ("1. K.-o.-Termin", 10, 1), ("2. K.-o.-Termin", 10, 1), ("3. K.-o.-Termin", 10, 1)):
        before = c.db(0xA729 + 5)
        way = match_day(c, code, knock_out)
        lines.append(f"{text}: Merker vorher {before}, Weg {way}, nachher {c.db(0xA729 + 5)}")
    return lines


def forfeit(values, home, away):
    c = load((0x544C0, 0x54C9F))
    c.sdb(0x386, len(values))
    c.sdb(0x9EDA, 0xFD)
    for m, (club, value) in enumerate(values):
        c.sdb(0x966F + 0x1AF * m, club)
        c.sdb(0x974B + 0x1AF * m, value)
    c.hooks[0x54420] = lambda cc: 0
    result = c.call(0x544C0, home, away, 1, 0, 0, 0) & 0xFF
    return [c.db(0xA729 + m) for m in range(len(values))], result


def pages(code, row, mask, first, last):
    c = load((0x37A62, 0x386D1), (0x369C7, 0x36B5D))
    cup_row(c, row, [(70, 71), (72, 73), (74, 75), (76, 77)])
    c.sdb(0xD0C2, code)
    c.sdb(0xA968, 0)
    c.sdb(0xCCA3, 1)
    calls = []
    c.hooks[0x3A88A] = lambda cc: calls.append((tuple(cc.arg(i) & 0xFF for i in range(3)), [cc.db(0x5C4B + 32 * row + i) for i in range(8)])) or 0
    c.hooks[0x52B91] = lambda cc: 0
    c.hooks[0x09F5C] = lambda cc: 0
    c.sdw(0x262, 80)
    c.call(0x37A62, 0, mask, 0, first, last, 0, row)
    return calls


def main():
    print("1. Weg ab Datei 0x36FEA (Spalten: kein Merker und Schalter aus | kein Merker, Schalter an | Merker Satz 0 | Merker Satz 5):")
    for name, code, switch in CODES:
        on = "–" if switch is None else dispatch(code, switch)
        print(f"   {name} (0xD0C2 = {code}): {dispatch(code)} | {on} | {dispatch(code, flag=0)} | {dispatch(code, flag=5)}")
    print("2. Europapokal 0x3139F(1): Aufrufe von 0x36B5D (Argumente, 0xD0C2, Plätze ab DGROUP 0x5D5B):")
    for date in (0, 6):
        for args, code, places in european_cup(date):
            print(f"   Termin {date + 1}: {args}, Code {code}, {places}")
    print("3. WM, Merker 0xA729 + 5 aus dem letzten Gruppenspiel, Land des Bundestrainers nicht in der Endrunde:")
    for line in world_cup():
        print("  ", line)
    print("4. 0x544C0: Merker je Manager und Rückgabe (Managerwert 100 = weniger als neun Spieler):")
    for text, values, home, away in (("Heimverein Wert 30", [(7, 30)], 7, 9), ("Heimverein Wert 100", [(7, 100)], 7, 9),
                                     ("Gastverein Wert 100", [(7, 100)], 9, 7), ("beide Manager, erster Wert 100", [(7, 100), (9, 30)], 9, 7),
                                     ("beide Manager, zweiter Wert 100", [(7, 30), (9, 100)], 9, 7)):
        print(f"   {text}: {forfeit(values, home, away)}")
    print("5. Seitenwähler 0x3A88A(Seite, Liga, Minute) am Ende von 0x37A62 und Ergebnisbytes aller vier Paarungen:")
    for text, code, row, mask, first, last in (("DEB-Pokal, Minute 41–60", 6, 0, 1, 41, 60), ("Europapokal, Minute 41–60", 3, 3, 8, 41, 60),
                                               ("WM-Endrunde, Minute 41–60", 10, 3, 8, 41, 60), ("WM-Endrunde, schneller Weg (Datei 0x377DE, Ende 0x64)", 10, 3, 8, 0, 0x64)):
        print(f"   {text}: {pages(code, row, mask, first, last)}")


if __name__ == "__main__":
    main()
