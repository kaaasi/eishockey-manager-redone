"""Runde 36, Spur funde-reste: what the original does, replayed from the bytes of em.exe.

1. Line routine 0x11935 (behind 0x13243): points of random lines against the rule "error starts at 0, step once it reaches the longer way".
2. Tactics screen 0x47F2B in a halt, SEMI → AUTOM., then the follow-up 0x939A for every score and the preparation 0x8365 of the next match: club fields
   and own values of the block. Number arrows in AUTOM.: both lines are copied into the own values (Datei 0x48A9E–0x48B06).
3. Goal scene 0x53C57 with one to three dressed players: names and draws of the reporter 0x52520 for a missed chance and a goal, also with the
   last places [0xE2A7]/[0xE2A6] empty.
4. World Cup group page 0x2FC2F with a minute: days drawn after clicks on the two arrow areas, and the area itself.
5. Buttons 0x4BEBD: which mouse positions hit a button at (100 | 50).

Graphics, sound, pauses and the mouse are stubbed. Usage: python3 r36_funde_reste.py [em.exe]
"""
import random

import emu16
import r35_verletzung as base
import r36_aufstellung_reste as reste
import r36_funde_live as live
import r36_funde_mannschaft as squad

HEAP = emu16.FAR_HEAP_SEG
CLUB, AWAY = live.CLUB, live.AWAY


def rule(x0, y0, x1, y1):
    dx, dy = abs(x1 - x0), abs(y1 - y0)
    sx, sy = 1 if x1 >= x0 else -1, 1 if y1 >= y0 else -1
    flat, (x, y), error = dy < dx, (x0, y0), 0
    length, step = (dx, dy) if flat else (dy, dx)
    points = [(x, y)]
    for _ in range(length):
        error += step
        turn = error >= length
        if turn:
            error -= length
        if flat or turn:
            x += sx
        if not flat or turn:
            y += sy
        points.append((x, y))
    return points


def lines():
    c = emu16.load(base.PATH)
    c.allowed = [(0x11935, 0x11A48)]
    points = []
    c.hooks[0x1160E] = lambda cc: points.append((emu16.CPU._s16(cc.arg(0)), emu16.CPU._s16(cc.arg(1)))) or 0
    rnd, equal, total = random.Random(36), 0, 400
    for i in range(total):
        line = [rnd.randrange(0, 60) for _ in range(4)]
        points.clear()
        c.call(0x11935, *line[:2], *line[2:], 7, 0, 0, 0, 0, 0, 0)
        equal += points == rule(*line)
    print(f"1. Linie 0x11935: {equal} von {total} Zufallslinien Punkt für Punkt wie die Regel; (0 | 0)–(7 | 3): {rule(0, 0, 7, 3)}")


def tactics():
    print("2. Taktik im Halt: SEMI (eigene Werte 70/1/2/3/9/20, Angriff 1/1/1/1/1/1) → beide „AUTOM.“ → 0x939A je Spielstand")
    own_line = squad.OWN[0]

    def followed(c):
        out = []
        for own, opp in ((3, 0), (1, 0), (0, 0), (0, 1), (0, 3)):
            for off in (0x1E, 0x22):
                reste.set_field(c, off, 90)
            c.call(0x0939A, CLUB, own, opp)
            out.append((reste.field(c, 0x26), reste.field(c, 0x2C) >> 4 & 7))
        return out

    for name, clicks in (("SEMI", []), ("→ AUTOM.", [squad.upper(squad.EFFORT_MODE), squad.upper(squad.ATTACK_MODE)])):
        c = squad.screen(1, 1, *own_line, squad.OWN)
        c.allowed += [(0x0939A, 0x0952C), (0x08365, 0x084D7), (0x0236B, 0x023A0)]
        reste.drive(c, 0x47F2B, 1, [*clicks, reste.RIGHT_OUT])
        print(f"   {name:<9} Modi {c.db(0xA6FB)}/{c.db(0xA707)}, (Einsatz, Angriff) bei +3, +1, 0, −1, −3: {followed(c)}; eigene {squad.own(c)}")
        c.hooks[0x368B1] = lambda cc: 50
        c.call(0x08365, CLUB, AWAY)
        print(f"      nach der Vorbereitung 0x8365 des nächsten Spiels: 0x2D = {reste.field(c, 0x2D)}, Felder {squad.lines(c)}; eigene {squad.own(c)}")
    print("   Zahlenpfeile bei Einsatz „AUTOM.“ und Angriff „SEMI“: eigene Werte nach einem Pfeil im Angriff bzw. bei den Minuten")
    for name, click, line_mode in (("nichts", [], 0), ("Angriff „Grundwert“ oben", [(299, 104, 1), squad.RELEASE], 0), ("Minuten Reihe 1 oben", [(41, 147, 1), squad.RELEASE], 4)):
        c = squad.screen(0, 1, squad.AUTO_EFFORT, own_line[1], squad.OWN)
        c.sdb(0xA701, line_mode)
        reste.drive(c, 0x47F2B, 0, click)
        print(f"   {name:<26} {squad.own(c)}")


def chance(kind, dressed, slot, assist, speed=30, mode=0):
    c = live.prepare(*live.LIVE, live.RNG, live.o120())
    for k in range(25):
        c.sdb(base.place(k) + 0x0A, 1 if k < dressed else 0)
    for address, value in ((0x5A56, 1), (0x226, mode), (0xE2A7, slot), (0xE2A6, assist), (0xA88D, CLUB), (0xA88E, AWAY)):
        c.sdb(address, value)
    c.sdw(0x262, speed)
    c.sdb(base.place(24) + 0x0F, 0xFF)
    c.sdw(0xE017, 12345)
    draws, lines = [], []
    c.pre[0x0BFD5] = lambda cc: draws.append(1)
    c.pre[0x52430] = lambda cc: lines.append(cc.cstr(cc.arg(3), cc.arg(2)))
    c.hooks[0x567C8] = lambda cc: 1
    c.call(0x53C57, kind, 0, 0, CLUB, AWAY, 0, 10, 0, 0, 0)
    return len(draws), lines


def reporter():
    print("3. Torszene 0x53C57 (Darstellung 0, Tempo 30): Züge aus lrandom und gesprochene Zeilen (Schützenplatz 12, Vorlage 14)")
    for kind, label in ((0, "vergeben"), (1, "Tor")):
        for dressed, slot, assist in ((22, 12, 14), (3, 12, 14), (1, 12, 14), (3, 24, 14), (3, 12, 24), (0, 12, 14)):
            draws, lines = chance(kind, dressed, slot, assist)
            print(f"   {label:<8} {dressed:>2} Eingesetzte, Plätze {slot}/{assist}: {draws} Züge, {lines}")


def group_page():
    print("4. WM-Gruppe 0x2FC2F mit Minute 20, dritter Spieltag: gezeichneter Spieltag nach jedem Klick")

    def days(clicks):
        c = live.prepare((0x2FC2F, 0x30365), (0x2FB31, 0x2FC2F))
        c.sdb(0x7AE, 2)
        c.sdw(0xC147, 0x0010)
        c.sdw(0xC149, HEAP)
        queue, drawn = [q for x, y in clicks for q in ((1, x, y), (2, x, y))] + [(3, 310, 5)], []
        # the page is redrawn from Datei 0x2FE98 on, si = day
        c.hooks[0x0B620] = lambda cc: (drawn.append(cc.r["si"] + 1) if cc.arg(3) == 0x0C else None) or 0

        def poll(cc):
            button, x, y = queue.pop(0) if queue else (3, 310, 5)
            cc.sdw(0x5A16, button)
            cc.ww(HEAP, 0x0010, y)
            cc.ww(HEAP, 0x0012, x)
            return 0
        c.hooks[0x0C068] = poll
        c.hooks[0x4D385] = lambda cc: 0
        arrows = []
        c.hooks[0x2FAF5] = lambda cc: arrows.append(tuple(cc.arg(i) for i in range(4))) or 0
        c.call(0x2FC2F, 0, 20, 2)
        return drawn, arrows

    for label, clicks in (("nichts", []), ("links", [(60, 200)]), ("rechts", [(260, 200)]), ("rechts, rechts, rechts", [(260, 200)] * 3)):
        drawn, arrows = days(clicks)
        print(f"   {label:<24} Spieltage {drawn}, Pfeile {arrows}")


def buttons():
    def hit(x, y):
        c = live.prepare((0x4BEBD, 0x4BFF2))
        c.hooks[0x4BFF2] = lambda cc: 0
        for i in range(10):
            c.sdb((0xE250 + i) & 0xFFFF, 1 if i == 3 else 0)
        c.sdw(0x5A3C + 6, 100)
        c.sdw(0x5A28 + 6, 50)
        c.sdw(0xC147, 0x0010)
        c.sdw(0xC149, HEAP)
        c.ww(HEAP, 0x0010, y)
        c.ww(HEAP, 0x0012, x)
        c.sdw(0x5A16, 1)
        c.hooks[0x0C068] = lambda cc: cc.sdw(0x5A16, 2) or 0
        return c.call(0x4BEBD) & 0xFFFF == 4

    xs = [x for x in range(95, 165) if hit(x, 55)]
    ys = [y for y in range(45, 70) if hit(120, y)]
    print(f"5. Knopf 57 × 12 bei (100 | 50): trifft x {xs[0]}–{xs[-1]}, y {ys[0]}–{ys[-1]}")


def main():
    lines()
    tactics()
    reporter()
    group_page()
    buttons()


if __name__ == "__main__":
    main()
