"""When the live display draws the scoreboard (docs/analyse/live-spieltag.md §14): score, bars and the other fields of a row.

Runs original code and logs, in its order, every message of the reporter 0x52520, every goal scene 0x567C8 and everything the scoreboard draws.
1. End of a shot, Datei 0xAAF1-0xAD79: counts the goal, calls the goal scene 0x53C57 (with its real body and the real scoreboard 0x52BD6) and draws the
   score 0x51FEA; display modes 0 and 1, goal and missed chance, two rows on the screen.
2. End of the goal scene player 0x567C8 (from Datei 0x56E9F) in mode 0: rebuild 0x5353C with two rows.
3. Intervention menu 0x38D96: clicks on effort, attack, a line lamp and the lamp at (10 | 228); fields written and everything drawn.
4. Start of a period in 0x37A62: recovery of the energies 0x084D7 before the build-up 0x5353C.
Only addresses and numbers are printed (no original data).
Usage: python3 tools/reverse-engineering/live/tafel.py [em.exe]
"""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(HERE.parent / "abweichungen"))
import emu16  # noqa: E402
import minutenschleife as loop  # noqa: E402
import r35_verletzung as rep  # noqa: E402

HEAP = emu16.FAR_HEAP_SEG
ROWS = ((rep.CLUB, 6), (7, 8))                                       # clubs of the two rows
RESULT = 0xA0BF                                                      # result bytes of the league (league 0, match day 0)
BOARD = ((0x52BD6, 0x53234), (0x51FEA, 0x52190))


def field(club, offset):
    return rep.CLUBS + 0x3D * club + offset


def prepare(*allowed):
    c = rep.prepare(*allowed, *BOARD)
    c.max_steps = 50_000_000
    for offset, value in ((0x386, 1), (0x5A56, 1), (0x5A55, 0), (0xE19E, 17), (0xA762, len(ROWS)), (0xA838, 0), (0x1DB, 0), (0x7A9, 0)):
        c.sdb(offset, value)
    for i in range(10):
        c.sdb(0x233 + i, 0xFF)
    for p, (home, away) in enumerate(ROWS):
        c.sdb(0x233 + 2 * p, home)
        c.sdb(0x234 + 2 * p, away)
        c.sdb(0xA75C + p, 1)                                         # row in use
        c.sdb(0xA88D + p, home)
        c.sdb(0xA74D + p, 0)                                         # league of the row
        c.sdb(0xA747 + p, 2 * p)                                     # its pairing
        c.sdb(0x5D7B + 2 * p, home)
        c.sdb(0x5D7C + 2 * p, away)
        c.sdb(RESULT + 2 * p, 1)
        c.sdb(RESULT + 2 * p + 1, 2)
        for club in (home, away):
            for offset, value in ((0x26, 60), (0x2C, 4 << 4), (0x32, 5), (0x33, 0), (0x34, 0x80)):
                c.wb(HEAP, field(club, offset), value)
            for k in range(8):
                c.wb(HEAP, field(club, 0x1E + k), 90)
    return c


def log_board(c, steps):
    """Everything 0x52BD6 puts on the screen: score 0x52190, bars 0x533D0/0x53307, lamps 0x53453, texts copied by 0x13B23."""
    parts = []

    def draw(kind):
        if kind not in parts:
            parts.append(kind)
        return 0

    def score(cc):
        steps.append(f"Stand {cc.arg(1) & 0xFF}:{cc.arg(2) & 0xFF} in Reihe {((cc.arg(4) & 0xFF) - 6) // 45}")
        return 0

    c.hooks[0x52190] = score
    c.hooks[0x533D0] = lambda cc: draw("Balken")
    c.hooks[0x53307] = lambda cc: draw("Energie")
    c.hooks[0x53453] = lambda cc: draw("Lampen")
    c.hooks[0x51E90] = lambda cc: draw("Uhr")
    c.hooks[0x13B23] = lambda cc: draw("Zahlen")
    c.pre[0x52BD6] = lambda cc: steps.append(f"Tafel 0x52BD6({cc.arg(0) & 0xFF:#x})")
    return parts


def shot(mode, goal, side, dressed=20, scorer=3):
    c = prepare((0x0AAF1, 0x0AD7A), (0x53C57, 0x541D9), (0x53BF9, 0x53C57))
    c.sdb(0x226, mode)
    steps = []
    parts = log_board(c, steps)
    c.hooks[0x4BE17] = lambda cc: dressed                            # dressed players of the manager
    c.hooks[0x541D9] = lambda cc: (c.sdb(0xE2A7, scorer), c.sdb(0xE2A6, 4), 1)[-1]
    c.hooks[0x1080E] = lambda cc: 0
    c.hooks[0x52520] = lambda cc: steps.append(f"Reporter Ereignis {cc.arg(1) & 0xFF}") or 0
    c.hooks[0x567C8] = lambda cc: steps.append(f"Torszene, Kopfzeile {cc.arg(2) & 0xFF}:{cc.arg(3) & 0xFF}") or 0
    home, away = ROWS[0]
    rep.frame(c, 0x0AAF1 if goal else 0x0AB47, 0x1E, (0, 0, home, away, side, 17, 0))
    bp = c.r["bp"]
    c.ww(c.s["ss"], (bp - 4) & 0xFFFF, int(goal))
    c.wb(c.s["ss"], (bp - 9) & 0xFFFF, 0)                            # row of the pairing
    rep.run(c, 0x0AD71)
    return steps, parts


def after_scene():
    c = prepare((0x567C8, 0x56EDD), (0x5353C, 0x53BF9))
    c.sdb(0x226, 1)
    c.sdb(RESULT, 2)                                                 # the goal is counted before the scene
    steps = []
    log_board(c, steps)
    c.hooks[0x0C17D] = lambda cc: (0, HEAP)
    c.pre[0x5353C] = lambda cc: steps.append("Aufbau 0x5353C")
    rep.frame(c, 0x56E9F, 0x40, (0,) * 16)
    rep.run(c, 0x56EB9)
    return steps


def click(x, y):
    c = prepare((0x38D96, 0x3901B), (0x534BC, 0x5353C))
    steps = []
    parts = log_board(c, steps)
    c.hooks[0x53453] = lambda cc: steps.append(f"Lampe ({cc.arg(0)} | {cc.arg(1)}) = {cc.arg(2) & 0xFF}") or 0
    c.sdw(0xC147, 0x100)
    c.sdw(0xC149, HEAP + 0x1000)
    c.ww(HEAP + 0x1000, 0x100, y)
    c.ww(HEAP + 0x1000, 0x102, x)
    c.sdw(0x5A16, 1)
    before = {k: c.rb(HEAP, field(rep.CLUB, k)) for k in (0x26, 0x2C, 0x2E, 0x30)}
    c.call(0x38D96, 0, *ROWS[0], 0, 0, 17, 1, 20)
    changed = [f"Feld {k:#x}: {v} -> {c.rb(HEAP, field(rep.CLUB, k))}" for k, v in before.items() if c.rb(HEAP, field(rep.CLUB, k)) != v]
    return changed, steps + parts


def period_start():
    c, _ = loop.make(rows={0, 1}, managed={0})
    loop.league_day(c, leagues=1, pairs=1)
    c.sdb(0x5A56, 1)
    steps = []
    c.hooks[0x084D7] = lambda cc: steps.append(f"Energie 0x084D7({cc.arg(0) & 0xFF})") or 0
    c.hooks[0x5353C] = lambda cc: steps.append("Aufbau 0x5353C") or 0
    c.hooks[0x09F5C] = lambda cc: steps.append("Rechnung") or 0
    c.call(0x37A62, 1, 0, 1, 21, 21, 1, 0)
    return steps


def main():
    print("1. Ende des Abschlusses 0xA484, zwei Reihen mit Stand 1:2")
    for mode in (0, 1):
        for goal, side in ((True, 0), (True, 1), (False, 0)):
            steps, parts = shot(mode, goal, side)
            print(f"   Darstellung {mode}, {'Tor' if goal else 'vergeben'} {'Gast' if side else 'Heim'}:", "; ".join(steps))
    for name, dressed, scorer in (("2 Eingesetzte, Platz des Schützen leer", 2, 0xFF), ("niemand eingesetzt", 0, 0xFF)):
        silent, drawn = shot(0, True, 0, dressed, scorer)
        print(f"   {name}, Tor Heim:", "; ".join(silent), "| außerdem gezeichnet:", ", ".join(drawn) or "nichts")
    print("   Die Tafel der Reihe zeichnet außer dem Stand:", ", ".join(parts))
    print("2. Ende des Abspielers, Modus 0, Tor der Heimseite schon gezählt:", "; ".join(after_scene()))
    print("3. Eingriffsmenü 0x38D96 (geschriebene Felder; gezeichnet)")
    for name, x, y in (("Einsatz", 13 + 39 + 5, 24), ("Angriff", 13 + 39 + 24, 31), ("Lampe der zweiten Abwehrreihe", 13 + 10, 23), ("Schnelldurchlauf", 12, 230)):
        changed, drawn = click(x, y)
        print(f"   {name}: {'; '.join(changed) or 'kein Feld'}; {'; '.join(drawn) or 'nichts'}")
    print("4. Beginn eines Drittels:", "; ".join(period_start()))


if __name__ == "__main__":
    main()
