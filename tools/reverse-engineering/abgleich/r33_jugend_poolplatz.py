"""#1278 P3-2 / #1176: does a youth player taking a free pool place keep that place's season statistics?

Original:  The youth at the season end (window "Saisonende" 0x26F20, Datei 0x272D8-0x272F6) and the talent search call
           0x06D7F(m, s, percent). It draws pool places random(1, 179) until owner +0x1A = 6 (free, Datei 0x06DAE-0x06DCA)
           and writes only +0x19, +0x14, +0x17, +0x16, +0x15, +0x1D and +0x1A of that place (Datei 0x06DDC-0x06ED7);
           goals/goals against +0x1B, games +0x1C and goalie minutes +0x1F stay. The squad place 0x42CB1 (Ov 0x108, called
           at Datei 0x06EB9) copies pool +0x1B to squad +0x03 (league goals) and +0x1C to squad +0x06 (league games),
           Datei 0x42E93-0x42EB5, and writes no statistics of the pool place.
Check:     runs both functions from the bytes of em.exe (tools/reverse-engineering/zufall/cpu.py) on a synthetic pool
           with one free goalie place carrying statistics, and prints which bytes of that place changed.
Remake:    FinanceModule.JoinScoutedTalent takes the pool player object; Games, Goals, GoalsAgainst and GoalieMinutes stay.

Usage: python3 -I r33_jugend_poolplatz.py [--gamedata DIR]
Exit code 0 when the statistics bytes stay and 0x42CB1 copies them, 1 otherwise.
"""
import argparse
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / "zufall"))
import cpu  # noqa: E402
import zufall as z  # noqa: E402

POOL_PTR = 0x8253        # DGROUP far pointer to the pool, 0x21 bytes per place
POOL_SEG = 0x8400
POOL_SIZE = 0x21
CURRENT_SET = 0xA70E     # DGROUP byte: squad set of 0x42CB1
MANAGER_CLUB = 0x966F    # DGROUP byte + 0x1AF m
SQUAD = 0x5DC3           # DGROUP squad places + 0x618 * set, 0x34 bytes per place
TALENT = 0x06D7F
OWNED = (0x14A8, 0x75)   # 0x3CCEB: players owned by the manager
SQUAD_PLACE = (0x14B7, 0x5C)  # 0x42CB1 from base code
VALUE = (0x14C7, 0x70)   # 0x49D36: value (salary/price), no statistics
OWNED_OVL, VALUE_OVL = (0xF8, 0x75), (0x118, 0x70)  # the same callees as reached from overlay code
KIND = (0x18, 0x0)       # 0x04180(place): kind of player, pool +0x18 / 25, at most 2
TREND = (0x118, 0x4D)    # 0x4907A: trend and control byte of the squad place, no pool statistics
OVL_108 = (0x3FFE0, 0x2FE5)
SQUAD_PLACE_FUNC = 0x42CB1
STATS = {0x1B: "Tore/Gegentore +0x1B", 0x1C: "Spiele +0x1C", 0x1F: "Minuten +0x1F", 0x20: "Minuten +0x20"}


def pool_place(o, i):
    lin = POOL_SEG * 16 + i * POOL_SIZE
    return bytes(o.mem[lin:lin + POOL_SIZE])


def setup(exe, free):
    o = z.Original(exe)
    o.set_dg(POOL_PTR, 0)
    o.set_dg(POOL_PTR + 2, POOL_SEG)
    o.set_dg(CURRENT_SET, 1, 1)
    o.set_dg(MANAGER_CLUB, 5, 1)
    base = POOL_SEG * 16
    for i in range(1, 200):
        o.mem[base + i * POOL_SIZE + 0x1A] = 0 if i != free else 6
    place = base + free * POOL_SIZE
    o.mem[place:place + 0x12] = b"POOLSPIELER 13".ljust(0x12, b"\0")
    o.mem[place + 0x18] = 0          # goalie
    o.mem[place + 0x1B] = 71         # goals against
    o.mem[place + 0x1C] = 41         # games
    o.mem[place + 0x1D] = 17         # club of the place
    o.mem[place + 0x1F:place + 0x21] = (2452).to_bytes(2, "little")
    return o


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--gamedata", default=str(Path.home() / "referenz/original/gamedata"))
    args = ap.parse_args()
    exe = (Path(args.gamedata) / "em.exe").read_bytes()
    free = 13
    ok = True

    # 1) 0x06D7F(m = 0, s = 40, 60 %) with stand-ins for the owned count, the squad place and the value.
    o = setup(exe, free)
    before = pool_place(o, free)
    squad_calls = []

    def owned(c):
        c.r["ax"] = 20

    def squad_place(c):
        squad_calls.append(c.rw(c.r["ss"], c.r["sp"] + 4) & 0xFF)
        c.r["ax"] = 0

    def value(c):
        c.r["ax"] = c.r["dx"] = 0

    o.far_redirect[OWNED] = owned
    o.far_redirect[SQUAD_PLACE] = squad_place
    o.far_redirect[VALUE] = value
    o.srand(0x1234)
    o.far(TALENT, 0, 40, 60, 0)
    after = pool_place(o, free)
    changed = sorted(k for k in range(POOL_SIZE) if before[k] != after[k])
    print(f"0x06D7F: Poolplatz {free} geändert an {', '.join(f'+{k:#04x}' for k in changed)}; 0x42CB1 für Platz {squad_calls}")
    for k, name in STATS.items():
        same = before[k] == after[k]
        ok &= same
        print(f"  {name}: {before[k]} -> {after[k]} ({'bleibt' if same else 'GEÄNDERT'})")
    ok &= after[0x1A] == 0 and squad_calls == [free]

    # 2) 0x42CB1(place, 0, 0, 0, 0, 0x1D) as called at Datei 0x06EA8-0x06EB9, overlay 0x108 copied.
    o = setup(exe, free)
    o.far_redirect[OWNED_OVL] = owned
    o.far_redirect[VALUE_OVL] = value

    def kind(c):
        i = c.rw(c.r["ss"], c.r["sp"] + 4) & 0xFF
        c.r["ax"] = min(2, o.mem[POOL_SEG * 16 + i * POOL_SIZE + 0x18] // 25)

    o.far_redirect[KIND] = kind
    o.far_redirect[TREND] = lambda c: None
    o.srand(0x1234)
    before = pool_place(o, free)
    slot, _ = o.overlay_function(OVL_108[0], OVL_108[1], SQUAD_PLACE_FUNC, free, 0, 0, 0, 0, 0x1D)
    slot &= 0xFF
    after = pool_place(o, free)
    changed = sorted(k for k in range(POOL_SIZE) if before[k] != after[k])
    sq = SQUAD + 0x618 * 1 + slot * 0x34
    goals, games = o.dg(sq + 0x03, 1), o.dg(sq + 0x06, 1)
    print(f"0x42CB1: Kaderplatz {slot}, Kader +0x03 = {goals}, +0x06 = {games}; Poolplatz geändert an "
          f"{', '.join(f'+{k:#04x}' for k in changed) or 'nichts'}")
    ok &= goals == before[0x1B] and games == before[0x1C] and all(k not in changed for k in STATS)
    print("Ergebnis: Jugend übernimmt die Saisonstatistik des Poolplatzes" if ok else "Ergebnis: ABWEICHUNG")
    return 0 if ok else 1


if __name__ == "__main__":
    raise SystemExit(main())
