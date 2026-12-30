"""Third defender of a line in the line-up 0x40364 (Ov 0x108): what a click on his list row does (Datei 0x40F1E–0x41210).

Harness and squad of k07_sechster.py, but places 3–5 are defenders with +0x15 = 3 (line 3, dressed) as in FILE73: the grid
[bp-0x46] has a cell for the third one (block 2 cell 5), the screen draws only cells 3 and 4 of lines 2 to 4.
Runs (fresh image each): left (1) and right (3) click on the list rows of places 3 and 5, no line selected, outside a match
(argument 0) and in a match (argument 1).
Printed: grid of line 3, selected line [bp-9] (255 = none), +0x0A and +0x15 of places 3–5, messages (0x0C0B8).
Usage: python3 r35_dritter_verteidiger.py [em.exe]
"""
import k07_sechster as k07

LINE = 2
ROW_X = 0x70            # right of the name: a right click on x 0x23–0x5F opens the player window instead (Datei 0x4084E–0x40872)


def run(target, button, match):
    c = k07.prepare()
    for k in (3, 4, 5):
        c.sdb(k07.place(k) + 0x15, LINE + 1)
    seen = []

    def watch(cpu):                                        # 0x0C068/0x0C097 are called with the bp of 0x40364
        bp, ss = cpu.r["bp"], cpu.s["ss"]
        seen.append(([cpu.rb(ss, (bp - 0x46 + 6 * LINE + i) & 0xFFFF) for i in range(6)], cpu.rb(ss, (bp - 9) & 0xFFFF),
                     [cpu.db(k07.place(k) + 0x0A) for k in (3, 4, 5)], [cpu.db(k07.place(k) + 0x15) for k in (3, 4, 5)]))

    call = c.call

    def call_screen(address, _):
        for hook in (0x0C068, 0x0C097):
            event = c.hooks[hook]
            c.hooks[hook] = lambda cpu, event=event: (watch(cpu), event(cpu))[1]
        return call(address, match)

    c.call = call_screen
    _, msgs, _ = k07.screen(c, [k07.IDLE, (ROW_X, 0x1D + 6 * target + 3, button), k07.IDLE])
    return seen, msgs


def show(label, state):
    grid, line, dressed, slot = state
    print(f"  {label:<14} Reihe 3 Zellen 0–5: {grid} | gewählt {line} | +0x0A {dressed} | +0x15 {slot}")


def main():
    for match in (0, 1):
        for target in (3, 5):
            for button in (1, 3):
                seen, msgs = run(target, button, match)
                print(f"{'im Spiel' if match else 'außerhalb'}, Platz {target}, {'links' if button == 1 else 'rechts'}:")
                show("vorher", seen[1])
                show("nachher", seen[-1])
                print(f"  Meldungen: {' → '.join(msgs) or '-'}")


if __name__ == "__main__":
    main()
