"""A945 (Runde 28, Spur re-d-reste): career end and renewal of a pool place without squad place (Datei 0x2787A–0x279DA).

Replays the second pool loop of the season end 0x26F20 straight from the bytes of em.exe (Datei 0x27696, loop head
0x2769E … 0x279EA, `docs/prozess/zusammenarbeit.md` §5 point 7). Prepared: pool table far DGROUP 0x8253 with 200 places,
age +0x14 = 20, owner +0x1A = 6 (free); three test places with age 45:

  place 7  owner 0 (lost place of manager 0: contract ended in his squad, R15-E3 = C, FILE46 KJELLBERG)
  place 8  owner 6 (free)
  place 9  owner 4 (on the transfer list)

0x4C6B6 (squad place of a pool place) is hooked to return a null pointer (no place is in a squad), random 0x0C037 returns
the upper bound for random(37, 42) (no early career end by luck: age 45 > 42 always ends) and the lower bound otherwise.
The loop runs once with DGROUP 0xA70E = 0 and once with 0xA70E = 1 (two managers, DGROUP 0x386 = 2). Printed: rolls of
random(37, 42), renewed places with age and owner after the loop. A second pass (fortsetzung 1, #1102) lets 0x4C6B6 report a
squad place in set 4 (the market set, searched by 0x4C6B6 next to the manager sets and set 5) for place 9, as it is the case for
a place on the transfer list (the list survives the season change, #688): the loop head Datei 0x2770C–0x27714 compares the set
with DGROUP 0xA70E and skips the place. Then the loop end Datei 0x279ED is run to show where
the manager loop continues (0x26FB0 = next manager, 0x279FD = after the last).

Usage: python3 a945_verlorener_platz.py [em.exe]
"""
import sys

import emu16

PATH = sys.argv[1] if len(sys.argv) > 1 else None
POOL = 0x0000
SLOT = 0x21
TEST = {7: 0, 8: 6, 9: 4}


def prepare(c, manager):
    c.sdw(0x8253, POOL)
    c.sdw(0x8255, emu16.FAR_HEAP_SEG)
    c.sdb(0x386, 2)
    c.sdb(0xA70E, manager)
    c.sdb(0xA70D, manager)
    for i in range(200):
        base = POOL + SLOT * i
        c.wb(emu16.FAR_HEAP_SEG, base + 0x14, 45 if i in TEST else 20)
        c.wb(emu16.FAR_HEAP_SEG, base + 0x1A, TEST.get(i, 6))


MARKET_ENTRY = 0x3000  # fake squad place (set 4) in the far heap, +0x0D = 0 (not invalid)


def run_loop(manager, market_set=False):
    c = emu16.load(PATH)
    c.allowed = [(0x26F20, 0x27F8B)]
    prepare(c, manager)
    rolls = []

    def random(cc):
        lo, hi = cc.arg(0), cc.arg(1)
        if (lo, hi) == (37, 42):
            rolls.append(hi)
            return hi
        return lo
    c.hooks[0x0C037] = random

    def squad_place(cc):
        # 0x4C6B6(place, far &set, far &slot): pointer to the squad place or null; set written to [arg 1]
        if market_set and cc.arg(0) & 0xFF == 9:
            cc.wb(cc.arg(2), cc.arg(1), 4)
            cc.wb(emu16.FAR_HEAP_SEG, MARKET_ENTRY + 0x0D, 0)
            return (MARKET_ENTRY, emu16.FAR_HEAP_SEG)
        return (0, 0)
    c.hooks[0x4C6B6] = squad_place
    cs, ip = c.at(0x27696)
    c.push(0)
    c.r["bp"] = c.r["sp"]
    c.r["sp"] = (c.r["sp"] - 0x100) & 0xFFFF
    c.s["cs"], c.ip = cs, ip
    c.stop_at = {0x279ED}
    try:
        c.run()
    except emu16.Stop:
        pass
    renewed = []
    for i in range(200):
        base = POOL + SLOT * i
        age = c.rb(emu16.FAR_HEAP_SEG, base + 0x14)
        if i in TEST:
            renewed.append((i, age, c.rb(emu16.FAR_HEAP_SEG, base + 0x1A)))
    stubs = sorted({f"{t:#07x}" for _, t in c.calls if t not in (0x0C037, 0x4C6B6)})
    return rolls, renewed, stubs


def loop_end(manager):
    c = emu16.load(PATH)
    c.allowed = [(0x26F20, 0x27F8B)]
    prepare(c, manager)
    cs, ip = c.at(0x279ED)
    c.push(0)
    c.r["bp"] = c.r["sp"]
    c.r["sp"] = (c.r["sp"] - 0x100) & 0xFFFF
    c.s["cs"], c.ip = cs, ip
    c.stop_at = {0x26FB0, 0x279FD}
    try:
        c.run()
    except emu16.Stop as e:
        return str(e)
    return "-"


def main():
    for manager, market_set in ((0, False), (1, False), (0, True)):
        rolls, renewed, stubs = run_loop(manager, market_set)
        print(f"Schleife Datei 0x27696–0x279EA mit DGROUP 0xA70E = {manager} (Manager am Zug), 0x386 = 2"
              + (", Platz 9 mit Kaderplatz in Satz 4 (Transferliste):" if market_set else ":"))
        print(f"   Würfe random(37, 42): {len(rolls)}")
        for i, age, owner in renewed:
            state = "neu angelegt" if age != 45 else "unverändert"
            print(f"   Platz {i} (Besitzer vorher {TEST[i]}): Alter {age}, Besitzer {owner} – {state}")
        print(f"   weitere Stubs: {' '.join(stubs) or '-'}")
    for manager in (0, 1):
        print(f"Schleifenende Datei 0x279ED mit 0xA70E = {manager}, 0x386 = 2: weiter bei {loop_end(manager)}")


if __name__ == "__main__":
    main()
