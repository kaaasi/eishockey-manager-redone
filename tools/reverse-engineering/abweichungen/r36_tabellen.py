"""Runde 36, Spur funde-tabellen: tables, statistics and club windows (findings Z2-02 … Z3-14).

Replays straight from the bytes of em.exe (`docs/prozess/zusammenarbeit.md` §5 point 7), each with a fresh image; mouse events
come from a list (DGROUP 0x5A16 = 1 pressed, 2 released, 3 right; block at the pointer DGROUP 0xC147: y, then x):

1. Rank curve 0x445E0: place numbers of both clubs for all 144 pairs of places, in the season and after the last match day.
2. History of the club 0x2C1EE: arrows (which season is shown), bars and text of seasons before a manager joined (league byte 0xFF,
   cup bytes 0 as written by 0x29913; 0xFF is not written there), left click beside the arrows.
3. Eternal table 0x2E356: scroll position per event for a held button, picture offsets per row.
4. European cup 0x31CD5: which team a click opens and with which page.
5. League table 0x4F78D and pairings 0x4E8A3: the same, for rows, x and page.
6. Club window 0x4D385: texts of the pages 0 (home), 1 (away) and 2 (total).
7. Account bar of 0x2D5AE: columns drawn for accounts around the first step.

Usage: python3 r36_tabellen.py [em.exe]
"""
import sys

import emu16

PATH = sys.argv[1] if len(sys.argv) > 1 else None
HEAP, MOUSE, CLUBS = emu16.FAR_HEAP_SEG, 0x0010, 0x0100
TABLE = 0x8257                                          # table records, 0x50 bytes per team


class Done(Exception):
    pass


def cpu(*stubs, extra=()):
    c = emu16.load(PATH)
    ranges = [(r.start, r.end) for r in c.regions if r.stub in (*stubs, 0x120)]
    c.allowed = [*ranges, (emu16.HEADER, emu16.HEADER + 0x46E * 16), (0xB0E6, 0xB447), (0xB954, 0xBAC8), *extra]
    c.int_hook = lambda cc, n: (cc.r.__setitem__("ax", 0), True)[1]
    c.max_steps = 60_000_000
    for i in range(50):
        c.sdw(0x5A57 + 10 * i, 0xFFFF)
    c.sdw(0x9657, CLUBS)
    c.sdw(0x9659, HEAP)
    for team in range(0x60):
        name = f"T{team}".encode() + b"\0"
        for i, b in enumerate(name):
            c.wb(HEAP, CLUBS + 0x3D * team + i, b)
    c.sdw(0xC147, MOUSE)
    c.sdw(0xC149, HEAP)
    c.sdb(0xA70E, 0)
    c.sdb(0x386, 1)
    c.hooks[0x0C17D] = lambda cc: (0x100, 0x1234)
    return c


def drive(c, address, args, events, before=None):
    """events: (x, y, button); after the last one the run ends. Returns True if the function returned by itself."""
    queue = list(events)

    def event(cc):
        if before:
            before(cc)
        if not queue:
            raise Done()
        x, y, b = queue.pop(0)
        cc.ww(HEAP, MOUSE, y)
        cc.ww(HEAP, MOUSE + 2, x)
        cc.sdw(0x5A16, b)
        return b
    c.hooks[0x0C068] = event
    c.hooks[0x0C097] = lambda cc: 0
    try:
        c.call(address, *args)
        return True
    except Done:
        return False


def signed(v):
    return v - 0x10000 if v & 0x8000 else v


# ---------------------------------------------------------------- part 1
def curve(own, opponent, played, days=44):
    c = cpu(0x110)
    c.sdb(0x7A9, played + 1)
    c.sdb(0x7B6, days)
    c.sdb(0x6AD, 52)
    c.hooks[0x43BED] = lambda cc: (own if cc.arg(0) & 0xFF == 0 else opponent) - 1
    texts, order = [], []
    c.hooks[0x13495] = lambda cc: order.append(cc.arg(2) & 0xFF) or 0
    c.hooks[0x0B651] = lambda cc: texts.append((cc.cstr(cc.arg(3), cc.arg(2)), cc.arg(4), signed(cc.arg(5)), cc.arg(6) & 0xFF)) or 0
    c.call(0x445E0, 3, 0xFFFE, 0, 1, 0, 0)
    return texts, order


def expected(own, opponent, played, days=44):
    ys = [47 + 2 * (own - 1), 47 + 2 * (opponent - 1)]
    down = own < 5
    while abs(ys[0] - ys[1]) < 7:
        ys[0 if (own >= opponent if down else own <= opponent) else 1] += 1 if down else -1
    d = 8500 // played // 100
    d = 2 if d == 1 else d
    out = []
    for place, y, color in ((own, ys[0], 24), (opponent, ys[1], 7)):
        late = place > 9 and played + 1 > days
        out.append((f"{place}.", 5 + played * d + (1 if late else 2), y - late, color))
    return out


def part1():
    print("1. Tabellenkurve 0x445E0(3, −2, eigener, Gegner, 0, 0): Platzzahlen (Text, x, Grundlinie, Farbe)")
    for played in (10, 43, 44):
        bad = 0
        for own in range(1, 13):
            for opponent in range(1, 13):
                got, order = curve(own, opponent, played)
                bad += got != expected(own, opponent, played)
        print(f"   {played} Spieltage: 144 Paare, Abweichungen von der Regel: {bad}; Farbfolge der Kurven {order}")
    for own, opponent, played in ((3, 4, 10), (4, 3, 10), (4, 4, 10), (5, 6, 10), (6, 5, 10), (8, 8, 10), (12, 11, 44)):
        print(f"   eigener {own}., Gegner {opponent}., {played} Spieltage: {curve(own, opponent, played)[0]}")


# ---------------------------------------------------------------- part 2
def history(seasons, events):
    c = cpu(0xE0)
    c.sdw(0x3BD, len(seasons))
    for s, codes in enumerate(seasons):
        for i, v in enumerate(codes):
            c.sdb(0x965B + 0x18 + 4 * s + i, v)
    fills, shown, texts = [], [], []
    c.hooks[0x0B620] = lambda cc: fills.append(tuple(signed(cc.arg(i)) for i in range(2, 7))) or 0
    c.hooks[0x0B6A5] = lambda cc: texts.append((cc.cstr(cc.arg(3), cc.arg(2)), signed(cc.arg(4)), signed(cc.arg(6)), cc.arg(7) & 0xFF)) or 0

    def before(cc):
        years = [t[0] for t in texts if t[1] == 40]
        shown.append(years[-1] if years else "letzte")
    left = drive(c, 0x2C1EE, (), events, before)
    return shown, fills, texts, left


def part2():
    late = (0xFF, 0, 0, 0)
    real = (6, 0, 3, 0x0A)
    up, down = (245, 211, 1), (245, 220, 1)
    held, release, idle = (245, 220, 0), (245, 220, 2), (10, 10, 0)
    print("2. Verlauf 0x2C1EE, vier Saisons (1993 und 1994 vor dem Einstieg)")
    seasons = [late, late, real, real]
    for name, events in (("Pfeil unten, dreimal", [idle, down, release, down, release, down, release]),
                         ("Pfeil unten gehalten", [idle, down, held, held, release, idle]),
                         ("unten, unten, oben", [idle, down, release, down, release, up, release]),
                         ("Linksklick (2 | 2), dann rechts", [idle, (2, 2, 1), (2, 2, 2), (2, 2, 3)])):
        shown, fills, texts, left = history(seasons, events)
        print(f"   {name}: gezeigte Jahre je Durchlauf {shown}; verlassen {'ja' if left else 'nein'}")
    shown, fills, texts, _ = history(seasons, [idle, down, release, down, release])
    for season in range(4):
        for graph, axis in ((0, 135), (1, 75), (2, 115)):
            bars = [f for f in fills if f[0] == axis + 2 + 3 * season and f[4] not in (4, 16)]
            print(f"   Saison {1993 + season}, Grafik {('Europa', 'DEB', 'Liga')[graph]}: {bars}")
    print("   Texte zur Saison 1994:", [t for t in texts[-2:]])


# ---------------------------------------------------------------- part 3
def part3():
    print("3. Ewige Tabelle 0x2E356: Quellzeile des Ausschnitts (0x139C9) je Durchlauf")
    idle = (100, 5, 0)
    for name, point, count in (("Pfeil unten (168 | 41)", (168, 41), 3), ("Pfeil oben (168 | 32) nach zwei Schritten", (168, 32), 2),
                               ("Liste oben (5 | 58)", (5, 58), 2), ("Liste oben (300 | 67)", (300, 67), 2), ("(100 | 57)", (100, 57), 2),
                               ("(100 | 68)", (100, 68), 2), ("(100 | 117)", (100, 117), 2), ("(100 | 118) nach zwei Schritten", (100, 118), 2),
                               ("(100 | 128) nach zwei Schritten", (100, 128), 2), ("(100 | 129)", (100, 129), 2)):
        c = cpu(0xE0)
        rows = []
        c.hooks[0x139C9] = lambda cc: rows.append((cc.arg(3))) or 0 if (cc.arg(6), cc.arg(7)) == (57, 58) else 0
        events = [idle]
        if "nach zwei" in name:
            events += [(168, 41, 1), (168, 41, 0), (168, 41, 2)]
        events += [(*point, 1)] + [(*point, 0)] * (count - 1) + [(*point, 2), idle]
        drive(c, 0x2E356, (), events)
        print(f"   {name}, {count} Durchläufe gedrückt: {rows}")
    c = cpu(0xE0)
    print("   Linksklick (2 | 2):", "verlassen" if drive(c, 0x2E356, (), [idle, (2, 2, 1), (2, 2, 2)]) else "bleibt",
          "| rechts:", "verlassen" if drive(cpu(0xE0), 0x2E356, (), [idle, (2, 2, 3)]) else "bleibt")


# ---------------------------------------------------------------- parts 4 and 5
def clicks(stub, address, args, points, prepare):
    for point in points:
        c = cpu(stub)
        prepare(c)
        opened = []
        c.hooks[0x4D385] = lambda cc: opened.append(tuple(cc.arg(i) & 0xFF for i in range(4))) or 0
        left = drive(c, address, args, [(5, 5, 0), (*point, 1), (*point, 2)])
        print(f"   ({point[0]:3} | {point[1]:3}): {'Fenster (Team, Seite, a, b) ' + str(opened) if opened else '–'}{', verlassen' if left else ''}")


def part4():
    print("4. Europapokal 0x31CD5(2, 0, 0, 3, 0, 0x20, 0)")
    clicks(0xE8, 0x31CD5, (2, 0, 0, 3, 0, 0x20, 0),
           [(60, y) for y in range(40, 200, 7)] + [(120, 54), (121, 54), (319, 54), (2, 140), (319, 140), (2, 2)], lambda c: None)


def part5():
    def table(c):
        c.sdb(0x7A9, 11)
        for i in range(3):
            c.sdb(0x7B1 + i, 12)
            c.sdb(0x7B6 + i, 44)
        c.hooks[0x50B45] = lambda cc: 0
        for i in range(36):
            c.sdb(0x5CCB + i, i)
            c.sdb(0x5D7B + i, i)
    print("5a. Ligatabelle 0x4F78D(0, 1), Ansicht Gesamt; Zeile 0 = Team 0")
    clicks(0x128, 0x4F78D, (0, 1), [(60, y) for y in (59, 60, 66, 67, 73, 74, 149, 150, 159, 160)] + [(1, 80), (159, 80), (160, 80), (319, 80)], table)
    print("5b. dieselbe, Aufruf nach dem Spieltag 0x4F78D(0, 0)")
    clicks(0x128, 0x4F78D, (0, 0), [(60, 80)], table)
    print("5c. Paarungen 0x4E8A3(0, 0, 0, 0); Zeile 0 = Team 0 gegen Team 1")
    clicks(0x128, 0x4E8A3, (0, 0, 0, 0), [(x, 50) for x in (20, 140, 141, 160, 161, 300)] + [(20, y) for y in (34, 35, 59, 60)], table)


# ---------------------------------------------------------------- part 6
def part6():
    print("6. Vereinsfenster 0x4D385(3, Seite, 0, 0): Texte ab „Tore / Spiel“ (x, Grundlinie, Text)")
    team = 3
    for page in range(3):
        c = cpu(0x128, extra=((0x2ECA0, 0x2EF1B),))
        c.sdb(0x6AC, 58)
        c.sdb(0x6AD, 52)
        c.sdb(0x966F, 7)
        record = TABLE + 0x50 * team
        for off, v in ((0x21, 5), (0x22, 4), (0x19, 20), (0x1A, 9), (0x1D, 11), (0x1E, 13), (0x29, 3), (0x2A, 1), (0x2D, 1), (0x2E, 2)):
            c.sdb(record + off, v)
        for kind in range(7):                           # series: 21 bytes per team, kind · 3 + column
            for column in range(3):
                c.sdb((0x10000 - 0x4A85 + 0x15 * team + 3 * kind + column) & 0xFFFF, (kind + 1) * 10 + column if kind in (0, 4) else 0)
        for kind, word in enumerate((0x0701, 0x0206, 0x0900, 0x0800, 0x0105, 0x0903, 0x0006, 0x0009)):
            c.sdw((0x10000 - 0x42F1 + 0x10 * team + 2 * kind) & 0xFFFF, word)
            c.sdb((0x10000 - 0x44F1 + 8 * team + kind) & 0xFFFF, 20 + kind)
        texts = []
        c.hooks[0x0B651] = lambda cc: texts.append((cc.arg(4), cc.arg(5), cc.cstr(cc.arg(3), cc.arg(2)))) or 0
        drive(c, 0x4D385, (team, page, 0, 0), [])
        print(f"   Seite {page}:")
        for t in texts[6:]:
            print("     ", t)


# ---------------------------------------------------------------- part 7
def part7():
    print("7. Totale 0x2D5AE: Zahl der Spalten des Kontobalkens (y 179–188) je Konto in Drittel-DM")
    for account in (-2_450_001, -2_450_000, -2_449_999, -2_449_488, -2_449_487, -2_380_000, -2_379_999, 0, 1, 2_520_000):
        c = cpu(0xE0)
        c.sdw(0x97EA, account & 0xFFFF)
        c.sdw(0x97EC, account >> 16 & 0xFFFF)
        lines = []
        c.hooks[0x0B7B5] = lambda cc: lines.append((cc.arg(2), cc.arg(3) & 0xFF)) or 0
        left = drive(c, 0x2D5AE, (), [(2, 2, 1), (2, 2, 2), (2, 2, 3)])
        print(f"   {account:>10}: {sum(1 for x, y in lines if y == 0xB3)} Spalten; Linksklick bleibt, rechts verlässt: {'ja' if left else 'nein'}")


if __name__ == "__main__":
    for part in (part1, part2, part3, part4, part5, part6, part7):
        part()
