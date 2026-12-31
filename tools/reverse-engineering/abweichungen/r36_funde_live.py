"""Runde 36, Spur funde-live: what the original does in the live match, replayed from the bytes of em.exe.

1. Z3-24: the end of the league pairings page 0x4E8A3 (Datei 0x4F1C1–0x4F1E9) calls 0x952C with switch 1 for every manager in mode 2
   (after a period), never in mode 0. Manager value DGROUP 0x974B and club fields 0x18–0x1D for a full line-up and after places lost
   "dressed" (+0x0A); the range of the injury draw 0x38B8F and the effort draw of the penalty 0x35818 before and after.
2. Z3-06: shoot-out 0x3901B with display mode 0 and both random streams of the original, the real live screen 0x5353C, goal scene
   0x53C57, scorers 0x541D9 and reporter 0x52520. Shots, draws per shot, reporter lines and the final state of both streams.
3. Z3-11: reporter summary of an injury (event 4), first line per display mode.
4. Z3-18: goal scene 0x53C57 without a single dressed player in the line-up: no player choice, no reporter.
5. Z3-16: picture numbers the live screen 0x5353C loads for clubs below and from 64 on.
6. Z2-08: World Cup pages 0x2FC2F and 0x32E23 with a minute: what the left and the right button do.

Graphics, sound, pauses and the mouse are stubbed. Usage: python3 r36_funde_live.py [em.exe]
"""
import sys

import emu16
import r35_verletzung as base

HEAP, CLUB, AWAY = emu16.FAR_HEAP_SEG, base.CLUB, 6
RNG = (0x0BFD5, 0x0C068)                       # lrandom 0x0BFD5, random 0x0C037
LIVE = [(0x3901B, 0x397BB), (0x5353C, 0x53BF9), (0x53C57, 0x5434C), (0x52430, 0x52B75), (0x5224E, 0x522EC), (0x52B91, 0x52BD6),
        (0x386D1, 0x388F6), (0x04180, 0x041AC)]


def field(club, offset):
    return base.CLUBS + 0x3D * club + offset


def o120():
    r = next(r for r in emu16.load(base.PATH).regions if r.stub == 0x120)
    return r.start, r.end


def prepare(*allowed):
    c = base.prepare(*allowed)
    c.sdb(0x386, 1)
    for m in range(1, 6):
        c.sdb(0x966F + 0x1AF * m, 0xFF)
    base.text(c, field(CLUB, 0), "HEIM")
    base.text(c, field(AWAY, 0), "GAST")
    c.max_steps = 50_000_000
    return c


# ---------------------------------------------------------------- 1
def undress(c, places):
    for k in places:
        c.sdb(base.place(k) + 0x0A, 0)


def manager_value():
    print("1. Z3-24, Ende der Ligapaarungen (Datei 0x4F1C1–0x4F1E9):")
    cases = (("alle eingesetzt", ()), ("zwei Stürmer der Reihe 1 fehlen", (10, 11)), ("Reihe 1 ohne Sturm und Abwehr", (2, 3, 10, 11, 12)),
             ("acht Spieler", tuple(range(8, 25))))
    for mode in (0, 2):
        for label, places in cases:
            c = prepare((0x0952C, 0x09D20), o120(), (0x04180, 0x041AC), (0x388F6, 0x38B8F), (0x4F1C1, 0x4F1F1))
            c.sdb(0x974B, 0x77)
            undress(c, places)
            base.frame(c, 0x4F1C1, 0x52, (0, mode))
            base.run(c, 0x4F1E9)
            fields = [c.rb(HEAP, field(CLUB, i)) for i in range(0x18, 0x1E)]
            value = c.db(0x974B)
            print(f"   Modus {mode}, {label}: Managerwert {'unverändert' if value == 0x77 else value}, Felder 0x18–0x1D {fields}, "
                  f"Einsatz der Strafe {effort_of_penalty(value)}, Verletzung {injury_range(value)}")


def injury_range(value):
    """Upper limit of the draw at Datei 0x38CAD, None if 0x38B8F stops before."""
    c = prepare((0x38A36, 0x38D96), o120(), (0x388F6, 0x38A36), (0x04180, 0x041AC))
    c.sdb(0x974B, value)
    c.sdb(0xA729, 1)
    c.sdb(0xED8, 2)
    ranges = []
    c.hooks[0x0C037] = lambda cc: ranges.append((cc.arg(0), cc.arg(1))) or 1
    c.call(0x38B8F, 0, 0, CLUB, AWAY, 10)
    return ranges


def effort_of_penalty(value):
    """Upper limit of the second draw of 0x35818 (110 - effort); the record read is the one of the next manager."""
    c = prepare((0x35540, 0x35CC0), o120())
    c.sdb(0x974B + 0x1AF, value)
    c.wb(HEAP, field(CLUB, 0x26), 60)
    draws = []
    c.hooks[0x0BFD5] = lambda cc: draws.append(cc.arg(2)) or (1, 0)
    c.call(0x35818, CLUB, AWAY, 0, 0, 10)
    return 110 - draws[1] if len(draws) > 1 else draws


# ---------------------------------------------------------------- 2
def shootout(speed, rand, lrandom, dressed=22, managed=True):
    c = prepare(*LIVE, RNG, o120())
    if not managed:
        c.sdb(0x386, 0)
        c.sdb(0x966F, 0xFF)
    for k in range(25):
        c.sdb(base.place(k) + 0x0A, 1 if k < dressed else 0)
    c.sdw(0x262, speed)
    c.sdb(0x226, 0)
    c.sdb(0x5A56, 1)                            # set by 0x32AA3 for the watched pairing (Datei 0x32C6E)
    c.wb(HEAP, field(CLUB, 0x34), 0x80)
    c.sdb(0x5CFB, CLUB)
    c.sdb(0x5CFC, AWAY)
    c.sdb(0x5C4B, 33)
    c.sdb(0x5C4C, 3)
    c.sdw(0x5984, rand & 0xFFFF)
    c.sdw(0x5986, rand >> 16)
    c.sdw(0xE017, lrandom & 0xFFFF)
    c.sdw(0xE019, lrandom >> 16)
    shots, lines = [], []

    def scene(cc):
        shots.append([cc.arg(8) & 0xFF, cc.arg(0) & 0xFF, 0, 0])

    def count(i):
        def pre(cc):
            if shots:
                shots[-1][i] += 1
        return pre
    c.pre[0x53C57] = scene
    c.pre[0x0C037] = count(2)
    c.pre[0x0BFD5] = count(3)
    c.pre[0x52430] = lambda cc: lines.append(cc.cstr(cc.arg(3), cc.arg(2)))
    c.call(0x3901B, 0, 0, 1, 0)
    state = c.dw(0x5984) | c.dw(0x5986) << 16, c.dw(0xE017) | c.dw(0xE019) << 16
    return shots, lines, state, (c.db(0x5C4B), c.db(0x5C4C))


def shootouts():
    print("2. Z3-06, Penaltyschießen mit Darstellung 0, Ströme rand = 12345, lrandom = 67890; Heim mit Manager:")
    for label, speed, dressed, managed in (("Tempo 0", 0, 22, True), ("Tempo 60", 60, 22, True), ("Tempo 70", 70, 22, True),
                                           ("Tempo 30, drei Eingesetzte", 30, 3, True), ("Tempo 30, kein Eingesetzter", 30, 0, True),
                                           ("Tempo 30, kein Manager", 30, 22, False)):
        shots, lines, state, score = shootout(speed, 12345, 67890, dressed, managed)
        print(f"   {label}: Stand {score}, Ende rand = {state[0]}, lrandom = {state[1]}")
        print("      Schüsse (Seite, Treffer) lrandom-Züge: " + " ".join(f"({s}, {g}) {w}" for s, g, _, w in shots))
        print(f"      gesprochen: {lines[:4]} …")


# ---------------------------------------------------------------- 3
def injury_summary():
    print("3. Z3-11, Verletzung: Zeilen der Zusammenfassung (Text 0x0B6A5, Grundlinie 10):")
    for mode in (0,):
        c = base.prepare((0x52430, 0x52B75))
        c.sdb(0x5A56, 1)
        c.sdw(0x262, 50)
        c.sdb(0x226, mode)
        base.text(c, field(CLUB, 0), "VEREIN")
        c.hooks[0x0BFD5] = lambda cc: (1, 0)
        seen = []
        c.hooks[0x0B6A5] = lambda cc: seen.append((cc.arg(6), cc.cstr(cc.arg(3), cc.arg(2)))) or 0
        c.call(0x52520, CLUB, 4, 3, 0xFF, 0, HEAP)
        print(f"   Darstellung {mode}: {[t for y, t in seen if y == 10]}")


# ---------------------------------------------------------------- 4
def empty_lineup():
    print("4. Z3-18, Torszene 0x53C57 (Art 0/1) im Spiel mit Live-Anzeige:")
    for dressed in (22, 1, 0):
        for kind in (0, 1):
            for live in (1, 0):
                c = prepare((0x53C57, 0x541D9), o120())
                for k in range(25):
                    c.sdb(base.place(k) + 0x0A, 1 if k < dressed else 0)
                c.sdb(0x5A56, live)
                c.sdb(0x226, 1)
                c.sdb(0xA88D, CLUB)
                seen = []
                for a, name in ((0x567C8, "Szene"), (0x541D9, "Schützenwahl"), (0x52520, "Reporter")):
                    c.hooks[a] = lambda cc, n=name: seen.append(n) or 1
                before = [c.db(0xA839 + i) for i in range(0x30)]
                c.call(0x53C57, kind, 0, 0, CLUB, AWAY, 0, 10, 0, 0, 0)
                counted = sum(c.db(0xA839 + i) - b for i, b in enumerate(before))
                print(f"   {dressed} Eingesetzte, Art {kind}, Live-Anzeige {live}: {', '.join(seen) or 'nichts'}; Zähler der Tafel + {counted}")


# ---------------------------------------------------------------- 5
def pictures():
    print("5. Z3-16, Bilder kb\\n des Live-Bildschirms 0x5353C (Laden 0x0C17D):")
    for home, away in ((CLUB, AWAY), (CLUB, 63), (CLUB, 64), (70, CLUB)):
        c = prepare((0x5353C, 0x53BF9))
        for club in (home, away):
            c.wb(HEAP, field(club, 0x34), 0x80 | club & 0x3F)
        c.sdb(0xA762, 1)
        c.sdb(0xA75C, 1)
        c.sdb(0x5A56, 1)
        c.sdb(0x5CFB, home)
        c.sdb(0x5CFC, away)
        seen = []
        c.hooks[0x0C17D] = lambda cc: seen.append(cc.arg(0)) or (0, HEAP)
        c.call(0x5353C, 1, 1)
        print(f"   Heim {home}, Gast {away}: {[n for n in seen if n >= 0x50]}")


# ---------------------------------------------------------------- 6
def world_cup_pages():
    print("6. Z2-08, WM-Seiten mit Minute 20: Tasten nacheinander, danach Gegnerfenster 0x4D385 und Zahl der Abfragen bis zum Ende:")
    for name, func, args, inside in (("Gruppe 0x2FC2F", 0x2FC2F, (0, 20, 0), (60, 100)), ("Endrunde 0x32E23", 0x32E23, (3, 20), None)):
        size = next(e for s, e in ((0x2FC2F, 0x30365), (0x32E23, 0x33B83)) if s == func)
        for label, clicks in (("links neben alles, dann rechts", [(1, 310, 5), (3, 310, 5)]), ("links in die Paarung, dann rechts", [(1, 60, None), (3, 310, 5)])):
            c = prepare((func, size))
            c.sdb(0x7AE, 5 if func == 0x32E23 else 0)
            c.sdw(0xC147, 0x0010)
            c.sdw(0xC149, HEAP)
            shown, polls, queue = [], [], list(clicks)

            def poll(cc):
                polls.append(1)
                button, x, y = queue.pop(0) if queue else (3, 310, 5)
                if y is None:
                    y = inside[1] if inside else cc.rb(cc.s["ss"], (cc.r["bp"] - 0x94) & 0xFFFF) - 2
                cc.sdw(0x5A16, button)
                cc.ww(HEAP, 0x0010, y)
                cc.ww(HEAP, 0x0012, x)
                return 0
            c.hooks[0x0C068] = poll
            c.hooks[0x4D385] = lambda cc: shown.append(cc.arg(1) & 0xFF) or 0
            c.call(func, *args)
            print(f"   {name}, {label}: Gegnerfenster {len(shown)} (Seite {shown}), Abfragen {len(polls)}")


def main():
    manager_value()
    shootouts()
    injury_summary()
    empty_lineup()
    pictures()
    world_cup_pages()


if __name__ == "__main__":
    main()
