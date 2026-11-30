"""A678/A899 (#1086), Spur live-rechtsklick Teil 1: the right click in the match and what the match calculation makes of it.

Three replays from the bytes of em.exe (emu16, everything outside the named ranges stubbed):

1. Lineup click 0x40364 (Ov 0x108) from Datei 0x40DAC up to the in-match count of the placing routine 0x41533
   (stop at Datei 0x415B7, after +0x15 and +0x0A are written, Datei 0x41569–0x415B2): in-match value [bp+0x6] = 1, mouse
   event DGROUP 0x5A16 = 3 (right button). Prepared as in `a899_tor.py` (manager 0, squad place 3, pool place 1 with
   role value +0x18, selected line [bp-0x9], grid [bp-0x46] with 5 lines × 6 cells, sixth-place flag [bp-0xE]). Printed:
   message box 0x0C0B8 (text), the grid cell written by 0x41533 and the squad place +0x15 / +0x0A afterwards.
2. Recount of the skaters 0x38A36 (Datei 0x38A36–0x38B8B with the counter 0x388F6, role group 0x04180): team 0
   (+0x16 = manager 0 + 1, lines on ice +0x2E/+0x30 = 0), penalty box 0x35540 stubbed to 0. Printed: goalies g, defenders d,
   forwards f as passed in, DGROUP 0xCC37/0xCC38 (skaters per part), team field +0x32 and +0x2C bit 3 (goalie pulled).
3. Line values 0x977F → player path 0x98F8 (in match, [bp+0xc] = 1; 0x14E1:0x4D stubbed to 1 = managed pairing):
   goalie flag DGROUP 0xDE16 + manager and the packed result (condition, technique, form; clamp 0x4BD35) for defence
   line 0/1 and attack line 0, with the skaters per part from replay 2. Squad place i: condition 60 + 2i, technique 60 + 4i,
   form 40 + 3i, energy 80, +0x19 = 0, +0x02 = line 1; level DGROUP 0xED8 = 2 (no −10, but −15 on a foreign part), minute DGROUP
   0xE19E = 20 and 60, effort team +0x26 = 100, no skater advantage.

Squads of replay 2/3 (squad place: role, +0x15; all dressed +0x0A = 1):
  normal      goalie 1; defenders 1, 1; forwards 0x81 × 3 (goalie in goal)
  feld-im-tor no goalie; defenders 1, 1, 1 (third = defender right-clicked into the goal cell, FILE90 MAYR); forwards 0x81 × 3
  tw-abwehr-1 goalie 1 (right-clicked into defence line 1: same +0x15 as the goal cell); defenders 1, 1; forwards 0x81 × 3
  tw-abwehr-2 no goalie in line 1: goalie 2 (right-clicked into defence line 2); defenders 1, 1, 2; forwards 0x81 × 3
  tw-sturm    goalie 0x81 (right-clicked into line 1 with full defence half: forward cell); defenders 1, 1; forwards 0x81 × 2
  vier-abwehr defenders 1, 1, 1, 1 (sixth place open, then a defender right-clicked into the free goal cell); forwards 0x81 × 3
Usage: python3 a899_spiel.py [em.exe]
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent / "abweichungen"))
import emu16  # noqa: E402

PATH = sys.argv[1] if len(sys.argv) > 1 else None
FAR = emu16.FAR_HEAP_SEG
POOL = 0x1000
TEAMS = 0x4000
SQUAD = 0x5DC3            # squad places of manager 0 (DGROUP 0x5DC3 + 0x618 · manager + 0x34 · place)
ROLE = {"TW": 0, "AB": 35, "ST": 80}
NAMES = {"TW": "Torhüter", "AB": "Verteidiger", "ST": "Stürmer"}


# ---------------------------------------------------------------------------------------------------- 1. click
def click(role, line, grid_cells, sixth_open=0):
    c = emu16.load(PATH)
    c.allowed = [(0x40DAC, 0x415B7), (0x04180, 0x041AC)]
    place = SQUAD + 0x34 * 3
    bp = 0xF000
    c.r["bp"], c.r["sp"] = bp, bp - 0x200
    ss = c.s["ss"]
    c.sdb(0xA70E, 0)
    c.sdb(0x375, 0)
    c.sdw(0x5A16, 3)
    c.sdw(0x8253, POOL)
    c.sdw(0x8255, FAR)
    c.wb(FAR, POOL + 0x21 * 1 + 0x18, ROLE[role])
    for k in range(0x34):
        c.sdb(place + k, 0)
    c.sdb(place + 0x0A, 1)
    c.sdb(place + 0x0F, 1)
    c.ww(ss, bp - 0x20, place)
    c.ww(ss, bp - 0x1E, emu16.DGROUP)
    c.wb(ss, bp + 0x6, 1)
    c.wb(ss, bp - 0x9, line)
    c.wb(ss, bp - 0xE, sixth_open)
    for k in range(5 * 6):
        c.wb(ss, bp - 0x46 + k, 0)
    for (ln, cell) in grid_cells:
        c.wb(ss, bp - 0x46 + ln * 6 + cell, 0x20)
    out = []

    def message(cc):
        out.append(f"Meldung „{cc.cstr(cc.arg(1), cc.arg(0))} {cc.cstr(cc.arg(3), cc.arg(2))}“")
        return 1

    c.hooks[0x0C0B8] = message
    c.stop_at = {0x415B7, 0x40806}
    c.s["cs"], c.ip = c.at(0x40DAC)
    try:
        c.run()
    except emu16.Stop:
        pass
    for ln in range(5):
        for cell in range(6):
            if (ln, cell) not in grid_cells and c.rb(ss, bp - 0x46 + ln * 6 + cell):
                out.append(f"Gitter Reihe {ln} Zelle {cell}")
    out.append(f"+0x15 = {c.db(place + 0x15):#04x}, +0x0A = {c.db(place + 0x0A)}")
    return "; ".join(out)


# ---------------------------------------------------------------------------------------------------- 2./3. match
SQUADS = {
    "normal": [("TW", 1), ("AB", 1), ("AB", 1), ("ST", 0x81), ("ST", 0x81), ("ST", 0x81)],
    "feld-im-tor": [("AB", 1), ("AB", 1), ("AB", 1), ("ST", 0x81), ("ST", 0x81), ("ST", 0x81)],
    "tw-abwehr-1": [("TW", 1), ("AB", 1), ("AB", 1), ("ST", 0x81), ("ST", 0x81), ("ST", 0x81)],
    "tw-abwehr-2": [("TW", 2), ("AB", 1), ("AB", 1), ("AB", 2), ("ST", 0x81), ("ST", 0x81), ("ST", 0x81)],
    "tw-sturm": [("TW", 0x81), ("AB", 1), ("AB", 1), ("ST", 0x81), ("ST", 0x81)],
    "vier-abwehr": [("AB", 1), ("AB", 1), ("AB", 1), ("AB", 1), ("ST", 0x81), ("ST", 0x81), ("ST", 0x81)],
}


def match_cpu(squad):
    c = emu16.load(PATH)
    c.allowed = [(emu16.HEADER, emu16.HEADER + 0x46E * 16), (0x388F6, 0x38B8F), (0x04180, 0x041AC),
                 (0x977F, 0x9D1B), (0x4BD35, 0x4BD7E)]
    c.sdw(0x9657, TEAMS)
    c.sdw(0x9659, FAR)
    c.sdw(0x8253, POOL)
    c.sdw(0x8255, FAR)
    for k in range(0x3D):
        c.wb(FAR, TEAMS + k, 0)
    c.wb(FAR, TEAMS + 0x16, 1)
    c.wb(FAR, TEAMS + 0x26, 100)
    c.sdb(0xA70E, 0)
    c.sdb(0xED8, 2)
    c.sdb(0xE19E, 20)
    for i in range(0x1D):
        for k in range(0x34):
            c.sdb(SQUAD + 0x34 * i + k, 0)
    for i, (role, pos) in enumerate(squad):
        p = SQUAD + 0x34 * i
        c.sdb(p + 0x02, 1)
        c.sdb(p + 0x0A, 1)
        c.sdb(p + 0x0F, i + 1)
        c.sdb(p + 0x10, 60 + 2 * i)
        c.sdb(p + 0x11, 60 + 4 * i)
        c.sdb(p + 0x12, 40 + 3 * i)
        c.sdb(p + 0x15, pos)
        c.sdb(p + 0x1B, 80)
        c.wb(FAR, POOL + 0x21 * (i + 1) + 0x18, ROLE[role])
    count = len(squad)
    c.hooks[0x35540] = lambda cc: 0          # penalty box: no occupied place
    c.hooks[0x52B91] = lambda cc: 1          # managed pairing (0x977F → player path 0x98F8)
    c.hooks[0x4BE17] = lambda cc: count      # squad places of the manager (0x14CF:0x66)
    return c


def run_match(name, squad):
    c = match_cpu(squad)
    c.trace_calls = False
    g = c.call(0x388F6, 0, 0, 0, 0) & 0xFF
    c.call(0x38A36, 0)
    d, f = c.db(0xCC37), c.db(0xCC38)
    field32, pulled = c.rb(FAR, TEAMS + 0x32), (c.rb(FAR, TEAMS + 0x2C) >> 3) & 1
    rows = [f"{name:12} Neuzählung: g {g}, d {d}, f {f}; Feld +0x32 = {field32}, +0x2C Bit 3 = {pulled}"]
    for minute, line, part in ((20, 0, 0), (20, 1, 0), (20, 0, 1), (60, 0, 0), (60, 1, 0), (60, 0, 1)):
        c.sdb(0xE19E, minute)
        c.call(0x977F, 0, line, part, 1, 0)
        packed = (c.r["dx"] << 16) | c.r["ax"]
        k, t, fo = (packed >> 16) & 0xFF, (packed >> 8) & 0xFF, packed & 0xFF
        goalie = c.db(0xDE16)
        rows.append(f"{'':12} 0x977F Minute {minute} Reihe {line} {'Sturm ' if part else 'Abwehr'}: K {k:3} T {t:3} F {fo:3}"
                    + (f"; Torhüter auf dem Eis (DGROUP 0xDE16) = {goalie}" if part == 0 and line == 0 and minute == 20 else ""))
    return rows


def main():
    print("1. Rechtsklick im Spiel (0x40DAC … 0x415B7), Kaderplatz 3:")
    cases = [
        ("TW", 0, [], 0, "Reihe 1, Gitter leer"),
        ("TW", 1, [], 0, "Reihe 2, Gitter leer"),
        ("TW", 3, [], 0, "Reihe 4, Gitter leer"),
        ("TW", 0, [(0, 3), (0, 4)], 0, "Reihe 1, Abwehr voll"),
        ("TW", 0, [(0, k) for k in range(5)], 0, "Reihe 1, Reihe voll, Tor leer"),
        ("TW", 4, [], 0, "Torreihe, Tor leer"),
        ("AB", 4, [], 0, "Torreihe, Tor leer"),
        ("AB", 4, [(4, 4)], 0, "Torreihe, Tor belegt"),
        ("AB", 4, [(0, k) for k in range(6)], 1, "Torreihe, Tor leer, sechster Platz offen"),
        ("ST", 4, [], 0, "Torreihe, Tor leer"),
        ("AB", 1, [], 0, "Reihe 2, Gitter leer"),
        ("ST", 1, [], 0, "Reihe 2, Gitter leer"),
    ]
    for role, line, cells, sixth, label in cases:
        print(f"   {NAMES[role]:11} {label:42}: {click(role, line, cells, sixth)}")
    print("2./3. Neuzählung 0x38A36 und Reihenwerte 0x977F (Abwehr 0/Sturm 0 auf dem Eis, im Spiel):")
    for name, squad in SQUADS.items():
        for row in run_match(name, squad):
            print("   " + row)


if __name__ == "__main__":
    main()
