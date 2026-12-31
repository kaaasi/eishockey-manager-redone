"""Runde 36, Spur aufstellung-reste: line-up, injury and tactics around a halt of a live match (parts 1–6).

Replays straight from the bytes of em.exe (`docs/prozess/zusammenarbeit.md` §5 point 7), each with a fresh image:

1. Tactics screen 0x47F2B with argument 1 (in a match), left at once: club fields 0x26 (effort), 0x2C (attack bits 4–6), 0x2D and
   0x29 for the effort modes AUTOM./SEMI/MANUELL (DGROUP 0xA6FB + manager); then with one click on the upper arrow of the row
   "Unentschieden" (effort and attack) in SEMI.
2. Line-up 0x40364 with argument 1, left at once: club fields 0x18–0x1D with one player in the penalty box (+0x0A = 0, +0x09 = 1).
3. Line-up of manager 5 with argument 5: the forward of line 2 is injured (+0x09 = 2, +0x0A = 0, +0x15 = 0x82); a reserve is put on
   his place. +0x15 of both.
4. One list row 0x41DCD (mask 0xF0C7): colours of the texts for a fit, an injured and a penalised player.
5. Line-up without a match: places 3–5 are defenders of line 3 (+0x15 = 3); a click on the first drawn one empties his cell. Grid of
   line 3 and numbers drawn before the click, after it and after opening the screen again.
6. 0x0952C(m, 0) outside a match: club fields 0x32, 0x2E and bit 3 of 0x2C, DGROUP 0xCC37/0xCC38, for a full line, without a
   goalkeeper, with six skaters without a goalkeeper and with a player in the penalty box.

Usage: python3 r36_aufstellung_reste.py [em.exe]
"""
import emu16
import k07_sechster as k07
import r35_verletzung as r35

HEAP, CLUBS, CLUB = r35.HEAP, r35.CLUBS, r35.CLUB
IDLE = (0, 0, 0)
RIGHT_OUT = (0x100, 0xE8, 3)                            # right click outside the rows leaves both screens
MOUSE = 0x0010


def field(c, off, club=CLUB):
    return c.rb(HEAP, CLUBS + 0x3D * club + off)


def set_field(c, off, value, club=CLUB):
    c.wb(HEAP, CLUBS + 0x3D * club + off, value)


def overlay(c, stub):
    r = next(r for r in c.regions if r.stub == stub)
    return r.start, r.end


def prepare(*more):
    """Squad of r35 (lines 1–3 as after the automatic line-up) plus the code of 0x0952C and the recount 0x38A36."""
    probe = emu16.load(r35.PATH)
    c = r35.prepare((0x0952C, 0x09D1B), (0x388F6, 0x38B8F), (0x35540, 0x35691), (0x04180, 0x041AC), overlay(probe, 0x120), *more)
    c.max_steps = 20_000_000
    c.int_hook = lambda cpu, n: (cpu.r.__setitem__("ax", 0), True)[1]
    for i in range(50):
        c.sdw(0x5A57 + 10 * i, 0xFFFF)
    for off, v in ((0x2E, 0), (0x30, 0), (0x33, 0)):
        set_field(c, off, v)
    return c


def drive(c, address, arg, clicks, on_event=None):
    """Run a screen; clicks = (x, y, button) per event, after the last one the script ends the run."""
    queue = list(clicks)
    c.sdw(0xC147, MOUSE)
    c.sdw(0xC149, HEAP)

    def event(cpu):
        if on_event:
            on_event(cpu)
        if not queue:
            raise k07.Done("Ende der Klicks")
        x, y, b = queue.pop(0)
        cpu.ww(HEAP, MOUSE, y)
        cpu.ww(HEAP, MOUSE + 2, x)
        cpu.sdw(0x5A16, b)
        return b

    c.hooks[0x0C068] = event
    c.hooks[0x0C097] = lambda cpu: 0
    c.hooks[0x0C0B8] = lambda cpu: 0
    try:
        c.call(address, arg)
        return True                                     # the screen was left
    except k07.Done:
        return False


# ---------------------------------------------------------------- part 1
def tactics(mode, clicks, attack_mode=None):
    probe = emu16.load(r35.PATH)
    c = prepare(overlay(probe, 0x118))
    c.hooks[0x426BC] = lambda cpu: 0
    for off, v in zip(range(0x26, 0x2C), (55, 0, 25, 20, 30, 0)):
        set_field(c, off, v)                             # 0x26 = effort of the running match, 0x27–0x2B additions
    set_field(c, 0x2D, 60)
    set_field(c, 0x2C, 0x52)                             # attack 5, line change mode 2
    for i, v in enumerate((1, 4, 5, 2, 7, 4)):
        set_field(c, 0x35 + i, v)
    c.sdb(0xA6FB, mode)
    c.sdb(0xA707, mode if attack_mode is None else attack_mode)
    left = drive(c, 0x47F2B, 1, clicks)
    return left, field(c, 0x26), field(c, 0x2C), field(c, 0x2D), field(c, 0x29), field(c, 0x38)


def part1():
    print("1. Taktik im Spiel (0x47F2B, Kennwert 1): vorher 0x26 = 55, 0x2C = 0x52, 0x2D = 60, 0x29 = 20, 0x38 = 2")
    for mode, name in enumerate(("AUTOM.", "SEMI", "MANUELL")):
        left, e, a, base, tied, _ = tactics(mode, [RIGHT_OUT])
        print(f"  {name:<8} sofort verlassen ({'ja' if left else 'nein'}): 0x26 = {e}, 0x2C = {a:#04x}, 0x2D = {base}, 0x29 = {tied}")
    # arrows of the row "Unentschieden": x 177–186 (effort) and 296–305 (attack), y 102 + 16 * 3
    for x, name in ((180, "Einsatz"), (299, "Angriff")):
        left, e, a, base, tied, att = tactics(1, [(x, 102 + 16 * 3 + 2, 1), IDLE, IDLE, RIGHT_OUT])
        print(f"  SEMI, {name} „Unentschieden“, Pfeil oben, verlassen {'ja' if left else 'nein'}: 0x26 = {e}, 0x2C = {a:#04x}, 0x2D = {base}, 0x29 = {tied}, 0x38 = {att}")


# ---------------------------------------------------------------- part 2
def lineup_cpu():
    probe = emu16.load(r35.PATH)
    c = prepare(overlay(probe, 0x108), (0xB0E6, 0xB447))
    c.sdb(0x375, 0)
    return c


def values(c, club=CLUB):
    return [field(c, off, club) for off in range(0x18, 0x1E)]


def part2():
    print("2. Aufstellung im Spiel (0x40364, Kennwert 5) sofort verlassen: Vereinsfelder 0x18–0x1D")
    for name, boxed in (("alle eingesetzt", None), ("Verteidiger Platz 2 auf der Strafbank", 2), ("Torhüter auf der Strafbank", 0)):
        c = lineup_cpu()
        for off in range(0x18, 0x1E):
            set_field(c, off, 99)
        if boxed is not None:
            c.sdb(r35.place(boxed) + 0x0A, 0)
            c.sdb(r35.place(boxed) + 0x09, 1)
            c.sdb(r35.place(boxed) + 0x0D, 2)
            set_field(c, 0x33, 2)
        left = drive(c, 0x40364, 5, [IDLE, RIGHT_OUT])
        print(f"  {name:<40} verlassen {'ja' if left else 'nein'}: 99 … → {values(c)}, 0x32 = {field(c, 0x32)}")


# ---------------------------------------------------------------- part 3
def place(m, k):
    return 0x5DC3 + 0x618 * m + 0x34 * k


def part3():
    print("3. Nationalaufstellung im Spiel (Manager 5, Kennwert 5): Verletzter Platz 13 (+0x15 = 0x82), Ersatz Platz 19")
    c = lineup_cpu()
    for k in range(25):
        for off in range(0x34):
            c.sdb(place(5, k) + off, c.db(place(0, k) + off))
    c.sdb(0xA70E, 5)
    c.sdb(0x375 + 10, 0)
    c.sdb(0x966F + 5 * 0x1AF, 54)
    c.wb(HEAP, CLUBS + 0x3D * 54 + 0x16, 6)
    hurt, reserve = place(5, 13), place(5, 19)
    c.sdb(hurt + 0x09, 2)
    c.sdb(hurt + 0x0A, 0)
    c.sdb(hurt + 0x0D, 7)
    show = lambda: f"Verletzter +0x15 = {c.db(hurt + 0x15):#04x}, +0x0A = {c.db(hurt + 0x0A)}; Ersatz +0x15 = {c.db(reserve + 0x15):#04x}"
    print(f"  vorher:  {show()}")
    # left click beside the cells of line 2 selects it, then the list row of place 19
    drive(c, 0x40364, 5, [IDLE, (0xFB, 0x20 + 0x2A, 1), IDLE, (0x90, 0x1D + 6 * 19 + 3, 1), IDLE, RIGHT_OUT])
    print(f"  nachher: {show()}")


# ---------------------------------------------------------------- part 4
def part4():
    print("4. Listenzeile 0x41DCD (Maske 0xF0C7): Texte mit Farbe")
    for name, status, dressed in (("fit", 0, 1), ("verletzt", 2, 0), ("Strafbank", 1, 0)):
        probe = emu16.load(r35.PATH)
        c = prepare(overlay(probe, 0x108), (0xB954, 0xBAC8))
        texts = []
        c.hooks[0x0B651] = lambda cpu: texts.append((cpu.arg(4), cpu.cstr(cpu.arg(3), cpu.arg(2)).strip(), cpu.arg(6))) or 0
        p = r35.place(12)
        c.sdb(p + 0x09, status)
        c.sdb(p + 0x0A, dressed)
        c.sdb(p + 0x0D, 2 if status else 0)
        c.sdb(p + 0x13, 30)
        c.call(0x41DCD, 7, 0x12, 12, 12, 0xEC, 0xD1, 0xF0C7, 0, 1)
        print(f"  {name:<10}" + ", ".join(f"x {x} „{t}“ {colour:#04x}" for x, t, colour in texts))


# ---------------------------------------------------------------- part 5
def part5():
    print("5. Dritter Verteidiger der Reihe 3 (Plätze 3–5, +0x15 = 3), Klick auf die Zelle von Platz 3")
    c = k07.prepare()
    for k in (3, 4, 5):
        c.sdb(k07.place(k) + 0x15, 3)
    cell = (0x112, 0x2A + 2 * 0x2A - 2)

    def run(clicks):
        states, drawn = [], []

        def event(cpu):
            bp, ss = cpu.r["bp"], cpu.s["ss"]
            states.append([cpu.rb(ss, (bp - 0x46 + 6 * 2 + i) & 0xFFFF) for i in range(6)])

        c.hooks[0x0B651] = lambda cpu: drawn.append((cpu.arg(4), cpu.arg(5))) if 0x71 <= cpu.arg(5) < 0x84 and cpu.arg(4) >= 0x100 else None
        drive(c, 0x40364, 0, clicks, event)
        return states, drawn

    lines = lambda: [c.db(k07.place(k) + 0x15) for k in (3, 4, 5)]
    states, drawn = run([IDLE, (*cell, 1), IDLE])
    print(f"  Aufbau:      Zellen 0–5 {states[0]}, gezeichnet {k07.cells(drawn[:2])}")
    print(f"  nach Klick:  Zellen 0–5 {states[-1]}, +0x15 der Plätze 3–5 {lines()}")
    states, drawn = run([IDLE])
    print(f"  neu geöffnet: Zellen 0–5 {states[0]}, gezeichnet {k07.cells(drawn)}, +0x15 {lines()}")


# ---------------------------------------------------------------- part 6
def part6():
    print("6. 0x952C(m, 0) außerhalb des Spiels: Neuzählung 0x38A36")

    def run(name, change):
        c = prepare()
        set_field(c, 0x32, 0)
        set_field(c, 0x2C, 0x5A)
        set_field(c, 0x2E, 2)
        change(c)
        c.call(0x0952C, 0, 0)
        print(f"  {name:<46} 0x32 0 → {field(c, 0x32)}, 0x2E 2 → {field(c, 0x2E)}, 0x2C 0x5a → {field(c, 0x2C):#04x}, "
              f"0xCC37/38 = {c.db(0xCC37)}/{c.db(0xCC38)}, 0x18–0x1D {values(c)}")

    def no_goalie(c):
        c.sdb(r35.place(0) + 0x0A, 0)

    def six(c):
        no_goalie(c)
        c.sdb(r35.place(8) + 0x15, 1)

    def four(c):
        six(c)
        c.sdb(r35.place(9) + 0x15, 1)
        c.sdb(r35.place(9) + 0x0A, 1)

    def boxed(c):
        c.sdb(r35.place(6) + 0x0A, 0)
        set_field(c, 0x33, 2)

    run("volle Reihen, Abwehrreihe 3 auf dem Eis", lambda c: None)
    run("ohne Torhüter", no_goalie)
    run("ohne Torhüter, drei Verteidiger in Reihe 1", six)
    run("ohne Torhüter, vier Verteidiger in Reihe 1", four)
    run("Verteidiger der Reihe 3 auf der Strafbank", boxed)


if __name__ == "__main__":
    for part in (part1, part2, part3, part4, part5, part6):
        part()
