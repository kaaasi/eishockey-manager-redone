"""Runde 36, Spur funde-vertrag-markt: contracts, transfer list, player data window and hint line.

Replays straight from the bytes of em.exe (`docs/prozess/zusammenarbeit.md` §5 point 7), each with a fresh image; drawing functions,
fonts and the mouse are replaced by recorders. Only numbers, colours and invented names are printed.

1. Number input 0x0BAFB with the arguments of the salary field (0x4A9FA) and nine typed digits.
2. Player data window 0x041AC for a goalkeeper and a forward: texts of the rows "GTore"/"Tore" and "Spiele", pointer of the four bars.
3. Rows of the list 0x41DCD with the masks of "Verträge" (0x3D146) and the transfer list (0x90C6): colours of all texts and lines
   for +0x18 (announced retirement 0x80, lock 1-99, offer 100 + n), injury, unsolicited offer (+0x09 bit 6) and loan (+0x0C); column
   STATUS for a dressed player with and without a line (+0x0A, +0x15) and for one who is not dressed.
4. Marking lines of the hint line 0x41683 for the three lists.
5. Screen "Verträge" 0x3FFE0: which click opens the player data 0x041AC, the negotiation 0x4A1DB or leaves the screen.
6. Transfer list, market page 0x46000: colours of letter, name and values.

Usage: python3 r36_vertrag_markt.py [em.exe]
"""
import emu16
import k07_sechster as k07
import r35_verletzung as r35
import r36_aufstellung_reste as r36

HEAP, POOL, CLUBS, CLUB = r35.HEAP, r35.POOL, r35.CLUBS, r35.CLUB
CONTRACTS, TRANSFER = (7, 0x12, 0, 0, 0xFF, 0xD1, 0xD146, 3, 0), (7, 0x12, 0, 0, 0x9B, 0xD1, 0x90C6, 0, 0)
NUMBERS = (0x0B954, 0x0BAFB)


def cpu(*allowed):
    probe = emu16.load(r35.PATH)
    c = r36.prepare(r36.overlay(probe, 0x108), NUMBERS, *allowed)
    c.sdb(0x375, 0)
    return c


def record(c):
    texts, lines = [], []
    c.hooks[0x0B651] = lambda q: texts.append((q.arg(4), q.arg(5), q.cstr(q.arg(3), q.arg(2)).strip(), q.arg(6) & 0xFF)) or 0
    c.hooks[0x0B6A5] = lambda q: texts.append(((q.arg(4) + q.arg(5)) // 2, q.arg(6) & 0xFF, q.cstr(q.arg(3), q.arg(2)).strip(), q.arg(7) & 0xFF)) or 0
    c.hooks[0x0B7B5] = lambda q: lines.append((q.arg(2), q.arg(3) & 0xFF, q.arg(4), q.arg(5) & 0xFF, q.arg(6) & 0xFF)) or 0
    return texts, lines


def part1():
    c = emu16.load(r35.PATH)
    c.allowed = [(0x0BAFB, 0x0BECD)]
    c.sdw(0xC147, 0x10)
    c.sdw(0xC149, HEAP)
    c.sdw(0x10, 0)
    keys = iter(b"987654321\r")
    c.hooks[0x10807] = lambda q: next(keys)
    c.hooks[0x13208] = lambda q: 5
    # as pushed at 0x4A9FA: mouse, buffer, x 0x51, y, at most 6 characters, width -1, colours, 0 = digits
    c.call(0x0BAFB, 0x10, HEAP, 0x200, HEAP, 0x51, 0x45, 6, 0xFFFF, 1, 4, 0)
    print(f"1. Gehalt, Eingabe 987654321: Puffer „{c.cstr(HEAP, 0x200)}“")


def wait(_):
    raise k07.Done("Eingabe")


def part2():
    print("2. Spielerdaten 0x041AC")
    for name, k, trends in (("Torhüter", 0, (60,)), ("Stürmer", 12, (30, 31, 40, 49, 60, 68))):
        for trend in trends:
            c = cpu((0x041AC, 0x04C75), (0x04180, 0x041AC))
            texts, _ = record(c)
            bars = []
            c.hooks[0x0C068] = wait
            c.hooks[0x04C75] = lambda q: bars.append(q._s16(q.arg(4))) or 0
            p = r35.place(k)
            for off, value in ((0x03, 11), (0x04, 0), (0x05, 0), (0x06, 21), (0x07, 22), (0x08, 23), (0x0E, trend), (0x13, 50)):
                c.sdb(p + off, value)
            for i in range(3):
                c.sdw(p + 0x1C + 2 * i, 31 + i)
                c.sdw(p + 0x22 + 2 * i, 0)
            try:
                c.call(0x041AC, k)
            except k07.Done:
                pass                                      # the window waits for the button "Aha !"
            if trend == trends[0]:
                rows = {}
                for x, y, t, _ in texts:
                    if "(" in t or t.endswith("ore:") or t == "Spiele:":
                        rows.setdefault(y, []).append(t if ":" in t else "( )")
                for y in sorted(rows):
                    print(f"  {name:<9} y {y}: " + " | ".join(rows[y]))
            print(f"  {name:<9} +0x0E = {trend}: Balken {bars}")


def part3():
    print("3. Listenzeile 12 von 0x41DCD, ein Stürmer: Farbe je Text, Linien (x1, y1, x2, y2, Farbe)")
    cases = (("nichts", {}), ("hört auf", {0x18: 0x80}), ("Sperre 1", {0x18: 1}), ("Sperre 99", {0x18: 99}), ("Angebot 100", {0x18: 100}),
             ("Angebot 102", {0x18: 102}), ("verletzt", {0x09: 2}), ("verletzt, Sperre", {0x09: 2, 0x18: 5}), ("fremdes Gebot", {0x09: 0x40}),
             ("fremdes Gebot, hört auf", {0x09: 0x40, 0x18: 0x80}), ("fremdes Gebot, verletzt", {0x09: 0x42}),
             ("geliehen", {0x0C: 0x81}), ("geliehen, Sperre", {0x0C: 0x81, 0x18: 5}), ("Belastung 140", {0x13: 140}),
             ("ohne Reihe", {0x0A: 1, 0x15: 0}), ("nicht eingesetzt", {0x0A: 0, 0x15: 0}), ("nicht eingesetzt, verletzt", {0x0A: 0, 0x15: 0, 0x09: 2}))
    for title, args in (("Verträge", CONTRACTS), ("Transfer", TRANSFER)):
        for name, fields in cases:
            c = cpu()
            texts, lines = record(c)
            p = r35.place(12)
            c.sdb(p + 0x13, 30)
            c.sdb(p + 0x0B, 2)
            for off, value in fields.items():
                c.sdb(p + off, value)
            row = list(args)
            row[2] = row[3] = 12
            c.call(0x41DCD, *row)
            shown = sorted({l for l in lines if l[4] != 7})
            print(f"  {title} {name:<26}" + " ".join(f"{t or '-'}:{colour:#04x}" for _, _, t, colour in texts) + (f"  Linie {shown}" if shown else ""))


def part4():
    print("4. Hinweiszeile 0x41683, Zeile 3: Linien (x1, y1, x2, y2, Farbe)")
    for name, args in (("Aufstellung", (7, 29, 0x1800, 0xE9, 0xD8, 0xF0C7, 0)), ("Verträge", (7, 29, 0x1800, 0xFF, 0xD8, 0xD146, 3)),
                       ("Transfer", (7, 29, 0x1800, 0x9B, 0xD8, 0x90C6, 0))):
        c = cpu()
        _, lines = record(c)
        c.sdw(0xC147, r36.MOUSE)
        c.sdw(0xC149, HEAP)
        c.sdw(0x5A16, 0)
        c.sdw(0x5096, 0x7F)
        c.ww(HEAP, r36.MOUSE, 29 + 6 * 3 + 2)
        c.ww(HEAP, r36.MOUSE + 2, 40)
        x, y, _, edge, base, low, high = args
        c.call(0x41683, x, y, 0, 24, edge, base, low, high)
        first = list(lines)
        lines.clear()
        c.ww(HEAP, r36.MOUSE, 200)
        c.call(0x41683, x, y, 0, 24, edge, base, low, high)
        print(f"  {name:<12} {first}, danach weg: {lines}")


def part5():
    print("5. Verträge 0x3FFE0, Kader 25 Zeilen: Klick (x | y), Taste 1 links, 3 rechts")
    for x, y, b in ((34, 34, 1), (34, 35, 1), (200, 24, 1), (200, 23, 1), (255, 60, 1), (256, 60, 1), (300, 60, 1), (100, 230, 1), (100, 14, 1), (100, 13, 1), (300, 13, 1),
                    (35, 40, 3), (95, 40, 3), (34, 40, 3), (96, 40, 3), (60, 34, 3), (60, 183, 3), (60, 185, 3), (300, 100, 3)):
        c = cpu()
        record(c)
        for k in range(25):
            c.sdb(r35.place(k) + 0x0B, 2)
        opened = []
        c.hooks[0x4BE17] = lambda q: 25
        c.hooks[0x041AC] = lambda q: opened.append(f"Spielerdaten Zeile {q.arg(0) & 0xFF}") or 0
        c.hooks[0x4A1DB] = lambda q: opened.append(f"Verhandlung Zeile {q.arg(2) & 0xFF}") or 0
        left = r36.drive(c, 0x3FFE0, 0, [(x, y, b), r36.IDLE])
        print(f"  ({x} | {y}) Taste {b}: {', '.join(opened) or '-'}{', verlässt' if left else ''}")


def part6():
    print("6. Transfermarkt 0x46000: Farbe je Text des Eintrags 0 (Stürmer)")
    for name, club, owner, flags in (("Verein, frei", 3, 4, 0), ("Nationalspieler", 53, 4, 0), ("eigener ohne Gebot", 5, 0, 0),
                                     ("eigener mit Gebot", 5, 0, 0x80), ("anderer Manager mit Gebot", 6, 1, 0x80)):
        probe = emu16.load(r35.PATH)
        c = cpu(r36.overlay(probe, 0x118), (0x4D2F0, 0x4D330))
        texts, _ = record(c)
        c.hooks[0x4BE17] = lambda q: 1
        c.sdw(0x7623, 0)
        slot = 0x7623
        c.sdb(slot + 0x0F, 13)
        c.sdb(slot + 0x09, flags)
        c.wb(HEAP, POOL + 0x21 * 13 + 0x1A, owner)
        c.wb(HEAP, POOL + 0x21 * 13 + 0x1D, club)
        c.call(0x46000)
        print(f"  {name:<26}" + " ".join(f"x{x}:{colour:#04x}" for x, _, _, colour in texts))


if __name__ == "__main__":
    for part in (part1, part2, part3, part4, part5, part6):
        part()
