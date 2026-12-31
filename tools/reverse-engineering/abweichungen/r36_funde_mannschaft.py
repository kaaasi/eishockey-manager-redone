"""Runde 36, Spur funde-mannschaft: tactics screen 0x47F2B (parts 1–5), line-up 0x40364 and its list (part 6).

Replays straight from the bytes of em.exe (`docs/prozess/zusammenarbeit.md` §5 point 7), each run with a fresh image. The block copy
0x0B830 is executed, drawing, pauses (0x130EE) and the mouse are stubs.

1. Mode fields: shown values (club fields 0x26–0x2B, 0x35–0x3A) and own values of the block (DGROUP 0xCAE9, 0xCB01) after
   AUTOM. → SEMI (effort only), → AUTOM. again, and after the line change "2 Reihen".
2. Block tabs in AUTOM. and SEMI; which block counts when the screen is left.
3. Held number arrow: values and pauses.
4. Leaving: additions cut to 100 - base; the own values DGROUP 0xCAE9 stay.
5. Click areas: tab, compact arrow pair, mode arrow pair, button "Aufstellung", top edge.
6. List row under a click in the line-up 0x40364, against the hint line.

Usage: python3 r36_funde_mannschaft.py [em.exe]
"""
import emu16
import r35_verletzung as r35
import r36_aufstellung_reste as reste

HEAP, IDLE, RIGHT_OUT = reste.HEAP, reste.IDLE, reste.RIGHT_OUT
RELEASE = (0, 0, 2)
EFFORT_MODE, ATTACK_MODE, LINE_MODE = (202, 81), (298, 81), (116, 117)
AUTO_EFFORT, AUTO_ATTACK = (40, 20, 20, 15, 20, 0), (0, 4, 5, 6, 7, 4)
OWN_EFFORT, OWN_ATTACK = 0xCAE9, 0xCB01


def screen(mode=0, attack_mode=0, effort=AUTO_EFFORT, attack=AUTO_ATTACK, own=None):
    c = reste.prepare(reste.overlay(emu16.load(r35.PATH), 0x118), (0x0B830, 0x0B850))
    c.hooks[0x426BC] = lambda cpu: 0
    for i in range(6):
        reste.set_field(c, 0x26 + i, effort[i])
        reste.set_field(c, 0x35 + i, attack[i])
    reste.set_field(c, 0x2D, effort[0])
    c.sdb(0xA6FB, mode)
    c.sdb(0xA707, attack_mode)
    for block, (e, a) in enumerate(own or []):
        for i in range(6):
            c.sdb(OWN_EFFORT + 6 * block + i, e[i])
            c.sdb(OWN_ATTACK + 6 * block + i, a[i])
    return c


def lines(c):
    return [reste.field(c, 0x26 + i) for i in range(6)], [reste.field(c, 0x35 + i) for i in range(6)]


def own(c, block=0):
    return [c.db(OWN_EFFORT + 6 * block + i) for i in range(6)], [c.db(OWN_ATTACK + 6 * block + i) for i in range(6)]


def lower(arrows):
    return (arrows[0], arrows[1] + 12, 1)


def upper(arrows):
    return (arrows[0], arrows[1] + 2, 1)


def tab(block):
    return (190 + 25 * block, 42, 1)


OWN = [((70, 1, 2, 3, 9, 20), (1, 1, 1, 1, 1, 1)), ((50, 5, 5, 5, 5, 5), (2, 2, 2, 2, 2, 2)), ((0,) * 6,) * 2, ((0,) * 6,) * 2]


def part1():
    print("1. Modusfelder: gezeigt (Einsatz | Angriff) und eigene Werte Block 1")
    for name, clicks in (("AUTOM., nichts", []), ("Einsatz SEMI", [lower(EFFORT_MODE)]),
                         ("Einsatz SEMI, zurück AUTOM.", [lower(EFFORT_MODE), upper(EFFORT_MODE)]),
                         ("Linienwechsel 2 Reihen", [lower(LINE_MODE)])):
        c = screen(own=OWN)
        reste.drive(c, 0x47F2B, 0, clicks)
        print(f"  {name:<28} gezeigt {lines(c)}, eigene {own(c)}")


def part2():
    print("2. Blockreiter")
    for name, mode, clicks in (("AUTOM., Reiter 2", 0, [tab(1)]), ("SEMI, Reiter 2", 1, [tab(1)]), ("SEMI, Reiter 2 und 1", 1, [tab(1), tab(0)])):
        c = screen(mode, mode, *(OWN[0] if mode else (AUTO_EFFORT, AUTO_ATTACK)), OWN)
        left = reste.drive(c, 0x47F2B, 0, [*clicks, RIGHT_OUT])
        print(f"  {name:<22} verlassen {'ja' if left else 'nein'}: 0x26 = {reste.field(c, 0x26)}, 0x2D = {reste.field(c, 0x2D)}, "
              f"0x27–0x2B {lines(c)[0][1:]}, Angriff {lines(c)[1]}, 0xCAE3 = {c.db(0xCAE3)}")


def part3():
    print("3. Gehaltener Pfeil „Grundwert“ (SEMI, 10)")
    x, y = 180, 102
    for name, points in (("oben, still", [(x, y + 2)] * 12), ("oben, dann daneben", [(x, y + 2)] * 3 + [(x + 20, y + 2)] * 5),
                         ("oben, dann unten", [(x, y + 2)] * 3 + [(x, y + 9)] * 5), ("unten, letzte Zeile", [(x, y + 15)] * 5)):
        c = screen(1, 1, (10, 0, 0, 0, 0, 0))
        pauses = []
        c.hooks[0x130EE] = lambda cpu: pauses.append(cpu.arg(0)) or 0
        clicks = [(*points[0], 1)] + [(*p, 0) for p in points[1:]] + [RELEASE]
        reste.drive(c, 0x47F2B, 0, clicks)
        print(f"  {name:<20} Wert {reste.field(c, 0x26)}, Pausen {pauses}")


def part4():
    print("4. Verlassen: Kürzung der Zuschläge")
    for effort in ((60, 0, 0, 0, 0, 60), (70, 40, 30, 20, 10, 45), (60, 0, 25, 20, 30, 0)):
        c = screen(1, 1, effort, own=[(effort, AUTO_ATTACK)])
        reste.drive(c, 0x47F2B, 0, [RIGHT_OUT])
        print(f"  {effort} → 0x2D = {reste.field(c, 0x2D)}, 0x26 = {reste.field(c, 0x26)}, 0x27–0x2B {lines(c)[0][1:]}, eigene {own(c)[0]}")


def part5():
    print("5. Klickflächen")

    def span(points, hit):
        ok = [p for p in points if hit(p)]
        return f"{ok[0]}–{ok[-1]}" if ok else "keine"

    def tab_hit(x, y):
        c = screen(own=OWN)
        reste.drive(c, 0x47F2B, 0, [(x, y, 1)])
        return c.db(0xCAE3) == 1

    def value(x, y, base):
        c = screen(1, 1, (base, 0, 0, 0, 0, 0))
        reste.drive(c, 0x47F2B, 0, [(x, y, 1), RELEASE])
        return reste.field(c, 0x26) - base

    def mode(x, y, start):
        c = screen(start, 0)
        reste.drive(c, 0x47F2B, 0, [(x, y, 1)])
        return c.db(0xA6FB) - start

    def leaves(x, y, b=1):
        c = screen()
        done = reste.drive(c, 0x47F2B, 0, [(x, y, b)])
        return (c.r["ax"] & 0xFF) + 1 if done else 0

    frames = []

    def arrays(cpu):
        ss, bp = cpu.s["ss"], cpu.r["bp"]
        frames.append([(cpu.rw(ss, bp - 0x82 + 2 * i), cpu.rw(ss, bp - 0xBE + 2 * i)) for i in range(30)])

    reste.drive(screen(), 0x47F2B, 0, [IDLE], arrays)
    print(f"  Ecken der Pfeilpaare: Modus {frames[0][:4]}, Minuten {frames[0][4:12]}, Werte {frames[0][12:24]}")
    print(f"  Reiter 2: x {span(range(200, 240), lambda x: tab_hit(x, 42))}, y {span(range(28, 60), lambda y: tab_hit(210, y))}")
    print(f"  Zahlenpfeile „Grundwert“ (y 102): x {span(range(170, 195), lambda x: value(x, 104, 10))}, +1 y "
          f"{span(range(95, 125), lambda y: value(180, y, 10) == 1)}, −1 y {span(range(95, 119), lambda y: value(180, y, 10) == -1)}")
    print(f"  Moduspfeile Einsatz (y 81): x {span(range(195, 215), lambda x: mode(x, 94, 0))}, zurück y "
          f"{span(range(70, 110), lambda y: mode(202, y, 1) == -1)}, weiter y {span(range(70, 100), lambda y: mode(202, y, 1) == 1)}")
    print(f"  Knopf „Aufstellung“: x {span(range(236, 320), lambda x: leaves(x, 230) == 2)}, y {span(range(215, 240), lambda y: leaves(300, y) == 2)}")
    print(f"  Linksklick verlässt: y {span(range(0, 30), lambda y: leaves(5, y) == 1)}")


def part6():
    print("6. Zeilenklick der Aufstellung 0x40364 (niemand aufgestellt): Rechtsklick auf y wechselt „eingesetzt“ von Zeile")
    rows, columns = {}, []

    def click(x, y):
        c = reste.lineup_cpu()
        for k in range(25):
            c.sdb(r35.place(k) + 0x15, 0)
        before = [c.db(r35.place(k) + 0x0A) for k in range(25)]
        reste.drive(c, 0x40364, 0, [IDLE, (x, y, 3), IDLE])
        return [k for k in range(25) if c.db(r35.place(k) + 0x0A) != before[k]]

    for y in range(22, 60):
        for k in click(150, y):
            rows.setdefault(k, []).append(y)
    print("  " + ", ".join(f"Zeile {k}: y {v[0]}–{v[-1]}" for k, v in rows.items()))
    columns = [x for x in range(0, 320, 1) if click(x, 37) == [1]]
    print(f"  x {columns[0]}–{columns[-1]}, Lücken {[x for x in range(columns[0], columns[-1]) if x not in columns]}")


if __name__ == "__main__":
    for part in (part1, part2, part3, part4, part5, part6):
        part()
