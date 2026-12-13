#!/usr/bin/env python3
"""Draw counts of the game-start functions after the game preparation (track `re-zufall`, part 2).

Each check runs the function from the bytes of em.exe in the 8086 interpreter (cpu.py, zufall.Original) on synthetic
tables and compares the number of draws, the generator state and the written fields with a literal transcription of
the remake code that ports the function. Called by `zufall.py pruefen`; nothing from em.exe is printed.

    drift_check   0x09D1B team value drift (lrandom), remake MatchEngine.DriftTeamValues
    pool_check    0x057E3 pool distribution at game start (rand), remake TransferMarket.DistributePoolAtStart
    cup_check     0x341AB(0, 0) first round of the DEB cup (rand), remake DebCup.DrawFirstRound
"""
from __future__ import annotations

import random as pyrandom

import zufall as z

# ------------------------------------------------------------------ team value drift 0x9D1B
# Abbruchzaehler der Modellschleifen: ein verfaelschter Zufall (z. B. rand-Faktor falsch) darf `pruefen` nicht haengen lassen.
MAX_DRAWS = 200_000


class DrawLimit(RuntimeError):
    """Eine Modellschleife zieht endlos; `pruefen` meldet das als Abweichung."""


DRIFT = 0x09D1B          # base code 0x62C:0x1C5B, argument mode (!= 1 counts as 3)
CLUBS_PTR = 0x9657       # DGROUP far pointer to the club records (0x3D bytes each)
CLUB_SIZE = 0x3D
CLUB_COUNT = 0x6AD       # DGROUP byte: number of clubs (52); records [0x6AD] ... [0x6AD] + 11 are the national teams
LEAGUE_STARTS = 0x7C0    # DGROUP bytes: first record of league 0, 1, 2 (after the shuffle 0x35EDD)
DRIFT_BOUNDS = 0x125     # DGROUP byte pairs (min, max) per league 0 ... 2
# overlay stubs called by 0x9D1B and the overlay functions behind them (funktionskarte.py resolve_far)
OVL_232 = (0x2F530, 0x5D73)   # 0x34FD5(i): league class of record i (1, 2 or 4)
OVL_288 = (0x4B0F0, 0x20C7)   # 0x4BD35: clamp a word through a far pointer to [lo, hi]
DRIFT_STUBS = {(0x1490, 0xB6): (OVL_232, 0x34FD5), (0x14CF, 0x52): (OVL_288, 0x4BD35)}
OVL_SEGS = {OVL_232: 0x7000, OVL_288: 0x7600}
HEAP = 0x8000


def setup_drift(orig: z.Original) -> None:
    for (stub, (ovl, target)) in DRIFT_STUBS.items():
        orig.load_overlay(ovl[0], ovl[1], OVL_SEGS[ovl], {stub: target})
    orig.set_dg(CLUBS_PTR, 0)
    orig.set_dg(CLUBS_PTR + 2, HEAP)


def club_fields(orig: z.Original, n: int) -> list[list[int]]:
    """Fields 0x18 ... 0x1E of every record (condition 0x18/0x19, technique 0x1A/0x1B, form 0x1C ... 0x1E)."""
    base = HEAP * 16
    return [list(orig.mem[base + i * CLUB_SIZE + 0x18:base + i * CLUB_SIZE + 0x1F]) for i in range(n)]


def set_club_fields(orig: z.Original, rows: list[list[int]]) -> None:
    base = HEAP * 16
    for i, row in enumerate(rows):
        orig.mem[base + i * CLUB_SIZE + 0x18:base + i * CLUB_SIZE + 0x1F] = bytes(row)


def drift_model(rows: list[list[int]], mode: int, clubs: int, league_of, bounds, lr: z.LRandom) -> int:
    """Remake MatchEngine.DriftTeamValues (TeamValueDrift: Day = 1, Season = 3), on absolute values.

    rows[i] = fields 0x18 ... 0x1E of record i in drift order; league_of(i) = league 0 ... 2 of record i (remake: leagueOf).
    Returns the number of lrandom draws. Kept literally to the remake so that the check covers its order of draws.
    """
    draws = [0]

    def rnd(lo, hi):
        draws[0] += 1
        if draws[0] > MAX_DRAWS:
            raise DrawLimit(f"mehr als {MAX_DRAWS} Zuege in einer Modellfunktion")
        return lr.next(lo, hi)

    season = mode != 1                  # the original treats every mode != 1 as 3
    m = 3 if season else 1
    b = 3 if season else 1
    for i, row in enumerate(rows):
        if i < clubs:
            lo, hi = bounds[league_of(i)] if season else (1, 99)
            r = rnd(0, 2 * m)
            step = rnd(0, 2 * r + 2 * b) - (m + b)

            def move(v):
                return min(max(v + rnd(step - 1, step + 1), lo), hi)

            def clamp(v):
                return min(max(v, lo), hi)

            row[0] = move(row[0])
            row[1] = move(row[1])
            row[2] = move(row[2]) if rnd(0, 2) == 0 or season else clamp(row[2])
            row[3] = move(row[3]) if rnd(0, 2) == 0 or season else clamp(row[3])
        row[4] = rnd(45, 55)
        row[5] = rnd(45, 55)
        row[6] = rnd(45, 55)            # field 0x1E (remake: drawn only)
    return draws[0]


def drift_check(exe: bytes, n: int, rng: pyrandom.Random) -> tuple[int, int, list[str]]:
    """0x9D1B against drift_model for modes 1, 3, 10 and random tables. Returns (checks, fails, messages)."""
    orig = z.Original(exe)
    setup_drift(orig)
    clubs = orig.dg(CLUB_COUNT, 1)
    starts = [orig.dg(LEAGUE_STARTS + g, 1) for g in range(3)]
    bounds = [(orig.dg(DRIFT_BOUNDS + 2 * g, 1), orig.dg(DRIFT_BOUNDS + 2 * g + 1, 1)) for g in range(3)]

    def league_of(i):    # 0x34FD5(i) / 2
        return 0 if i < starts[1] else 1 if i < starts[2] else 2

    checks = fails = 0
    msgs: list[str] = []
    counts: dict[int, set[int]] = {}
    for t in range(n):
        mode = (1, 10, 3, 0)[t % 4]
        rows = [[rng.randrange(1, 100) for _ in range(4)] + [rng.randrange(256) for _ in range(3)]
                for _ in range(clubs + 12)]
        start = rng.randrange(4_000_000)
        set_club_fields(orig, rows)
        orig.set_dg(0xE017, start, 4)
        orig.far_calls.clear()
        orig.far(DRIFT, mode)
        lr = z.LRandom(start)
        k = drift_model(rows, mode, clubs, league_of, bounds, lr)
        got = orig.count_calls(z.LRANDOM)
        counts.setdefault(1 if mode == 1 else 3, set()).add(got)
        checks += 1
        if got != k or orig.dg(0xE017, 4) != lr.state or club_fields(orig, clubs + 12) != rows:
            fails += 1
            if fails < 5:
                msgs.append(f"Abweichung Wanderung 0x9D1B Modus {mode}: {got} lrandom-Züge statt {k}")
    fixed = sorted(counts.get(3, ()))
    msgs.append(f"Wanderung 0x9D1B: {clubs} Vereine + 12 Nationalteams; Modus ≠ 1: {fixed} lrandom-Züge "
                f"(8 · {clubs} + 3 · {clubs + 12}); Modus 1: {min(counts.get(1, {0}))} … {max(counts.get(1, {0}))}")
    return checks, fails, msgs


# ------------------------------------------------------------------ pool distribution 0x57E3
POOL_START = 0x057E3     # base code 0x238:0x1E3: quotas 0x05521, then every pool place 1 ... 178 to the leagues (0x07EF1)
POOL_PTR = 0x8253        # DGROUP far pointer to the pool (0x21 bytes per place, places 1 ... 199)
POOL_SIZE = 0x21
POOL_SEG = 0x8400
MANAGERS = 0x386         # DGROUP byte: number of managers
MANAGER_LEAGUE = 0x9746  # DGROUP byte + 0x1AF m: league of manager m
YEAR = 0x5A18            # DGROUP long: 0 skips places with a club (never 0 in the game)
TURNS = 0x48FB           # DGROUP bytes: turn counter per league for 0x07EF1
TURN_TABLE = 0x48FE      # DGROUP 17 bytes: place in the league per turn
POOL_STUBS = {(0x14CF, 0x52): 0x4BD35, (0x14CF, 0x61): 0x4BDE6}   # overlay 288: clamp, |a - b| of longs
CLUB_LISTS = (0x46E, 0x1A8B)    # 0x07F6B: sorted club lists, result unused by 0x057E3, draws nothing
SQUAD_COUNT = (0x14CF, 0x66)    # 0x4BE17(m, 0): occupied squad places of manager m, draws nothing


def pool_model(pool: list[list[int]], managed: set[int], strength, squads: list[tuple[int, int]],
               starts: list[int], turn_table: list[int], turns: list[int], r: z.BorlandRand) -> int:
    """Remake TransferMarket.DistributePoolAtStart with PoolQuotas, PoolDistributionRules, NextPoolClub and PoolBidder
    (UnsolicitedOfferRules.Bidder, switch 0). pool[i] = [+0x15, +0x16, +0x17, +0x1D] of place i (index 0 unused);
    strength(club) = bidder strength (UnsolicitedOfferRules.ClubStrength); squads = (league, occupied places) per manager.
    Returns the number of random() draws. Kept literally to the remake so that the check covers its order of draws.
    """
    draws = [0]

    def rnd(lo, hi):
        draws[0] += 1
        if draws[0] > MAX_DRAWS:
            raise DrawLimit(f"mehr als {MAX_DRAWS} Zuege in einer Modellfunktion")
        return r.random(lo, hi)

    def bidder(place):
        ps = (pool[place][0] + pool[place][1] + pool[place][2]) // 3
        tolerance, attempt = 1, 0
        while True:
            club = rnd(0, 42)
            if club not in managed and (attempt > 300 or abs(strength(club) - ps) < rnd(2, tolerance * 10)):
                return club
            attempt += 1
            if attempt == 100:
                tolerance = 2
            if attempt == 200:
                tolerance = 3

    def next_pool_club(q):
        while True:
            club = starts[q] + turn_table[turns[q]]
            turns[q] = (turns[q] + 1) % len(turn_table)
            if club not in managed:
                return club

    # PoolQuotas
    slots = [0, 0, 0]
    for league, count in squads:
        if league < 3:
            slots[league] += count
    foreign = 0
    for i in range(1, len(pool)):
        pool[i][0] = min(max(pool[i][0] + rnd(1, 7) - 4, 30), 99)
        pool[i][1] = min(max(pool[i][1] + rnd(1, 7) - 4, 30), 99)
        if i <= 179 and pool[i][3] >= 64:
            foreign += 1
    for _ in range(rnd(5, 15)):
        while True:
            i = rnd(1, 179)
            club = pool[i][3]
            taken = True
            if foreign > 4 and club >= 64:
                foreign -= 1
                pool[i][3] = bidder(i)
                taken = False
            if club in managed or not taken or foreign > 4:
                continue
            pool[i][3] = bidder(i)
            break
    foreign = sum(1 for i in range(1, 180) if pool[i][3] >= 64)
    total = sum(slots) + foreign
    rest = max(0, 179 - total)
    total = total or 1
    quotas = [100 * k // total * rest // 100 for k in slots]
    # DistributePoolAtStart
    for i in range(1, 179):
        if pool[i][3] in managed:
            continue
        for q in range(3):
            if quotas[q] == 0:
                continue
            pool[i][3] = next_pool_club(q)
            quotas[q] -= 1
    return draws[0]


def pool_check(exe: bytes, n: int, rng: pyrandom.Random) -> tuple[int, int, list[str]]:
    """0x57E3 against pool_model on random pools, clubs and managers. Returns (checks, fails, messages)."""
    orig = z.Original(exe)
    orig.load_overlay(OVL_288[0], OVL_288[1], OVL_SEGS[OVL_288], POOL_STUBS)
    orig.far_redirect[CLUB_LISTS] = lambda c: None
    squads: list[tuple[int, int]] = []

    def squad_count(c):
        c.r["ax"] = squads[c.rw(c.r["ss"], c.r["sp"] + 4) & 0xFF][1]

    orig.far_redirect[SQUAD_COUNT] = squad_count
    orig.set_dg(CLUBS_PTR, 0)
    orig.set_dg(CLUBS_PTR + 2, HEAP)
    orig.set_dg(POOL_PTR, 0)
    orig.set_dg(POOL_PTR + 2, POOL_SEG)
    orig.set_dg(YEAR, 1993, 4)
    starts = [orig.dg(LEAGUE_STARTS + g, 1) for g in range(3)]
    turn_table = [orig.dg(TURN_TABLE + k, 1) for k in range(17)]
    checks = fails = 0
    msgs: list[str] = []
    counts = []
    for _ in range(n):
        managers = rng.randrange(1, 5)
        manager_clubs = rng.sample(range(36), managers)
        squads = [(0 if c < starts[1] else 1 if c < starts[2] else 2, rng.randrange(15, 30)) for c in manager_clubs]
        managed = set(manager_clubs)
        clubs = [[1 if c in managed else 0] + [rng.randrange(15, 95) for _ in range(4)] for c in range(151)]
        pool = [[0, 0, 0, 0]] + [[rng.randrange(20, 100), rng.randrange(20, 100), rng.randrange(20, 100),
                                  rng.choice((rng.randrange(0, 48), rng.randrange(0, 48), rng.randrange(64, 151)))]
                                 for _ in range(199)]
        seed = rng.randrange(0x10000)
        turns = [rng.randrange(17) for _ in range(3)]
        orig.set_dg(MANAGERS, managers, 1)
        for m, c in enumerate(manager_clubs):
            orig.set_dg(MANAGER_LEAGUE + 0x1AF * m, squads[m][0], 1)
        for g in range(3):
            orig.set_dg(TURNS + g, turns[g], 1)
        base = HEAP * 16
        for c, row in enumerate(clubs):
            orig.mem[base + c * CLUB_SIZE + 0x16] = row[0]
            orig.mem[base + c * CLUB_SIZE + 0x18:base + c * CLUB_SIZE + 0x1C] = bytes(row[1:])
        pbase = POOL_SEG * 16
        for i, row in enumerate(pool):
            orig.mem[pbase + i * POOL_SIZE + 0x15:pbase + i * POOL_SIZE + 0x18] = bytes(row[:3])
            orig.mem[pbase + i * POOL_SIZE + 0x1D] = row[3]
        orig.srand(seed)
        orig.far_calls.clear()
        orig.far(POOL_START)
        r = z.BorlandRand()
        r.srand(seed)
        k = pool_model(pool, managed, lambda c: (sum(clubs[c][1:]) + 100) // 6, squads, starts, turn_table, turns, r)
        got = orig.count_calls(z.RANDOM)
        counts.append(got)
        result = [[orig.mem[pbase + i * POOL_SIZE + o] for o in (0x15, 0x16, 0x17, 0x1D)] for i in range(len(pool))]
        checks += 1
        if (got != k or orig.dg(0x5984, 4) != r.state or result != pool
                or [orig.dg(TURNS + g, 1) for g in range(3)] != turns):
            fails += 1
            if fails < 5:
                msgs.append(f"Abweichung Poolverteilung 0x57E3 seed={seed}: {got} random-Züge statt {k}")
    msgs.append(f"Poolverteilung 0x57E3: {min(counts)} … {max(counts)} random-Züge (2 · 199 Drift + 1 + Rückholung)")
    return checks, fails, msgs


# ------------------------------------------------------------------ DEB cup draw 0x341AB(0, 0)
CUP_DRAW = 0x341AB       # overlay 232 (OVL_232); arguments competition (0 = DEB cup, 1 = European cup), flag
CUP_SLOTS = 0x5CFB       # DGROUP bytes: club per place, 32 per competition
CUP_CLUBS = 0x7CB        # DGROUP byte: last club of the leagues (35); the draw takes random(0, [0x7CB])
CUP_LIVE = 0xE068        # DGROUP word: answer "live" of the draw screen 0x33B83 (cleared at the start of 0x341AB)
MANAGER_CLUB = 0x966F    # DGROUP byte + 0x1AF m: club of manager m
# near callees that only draw the screen (0x33B83 asks "live", 0x33E5E shows a place, 0x340C7 closes) or set home
# rights (0x347EF, no draw); far calls into input polling (0xC097, 0xC068) and the window close 0xB447
CUP_SCREEN = (0x33B83, 0x33E5E, 0x340C7, 0x347EF)
CUP_INPUT = ((0x38, 0x8A7), (0x38, 0x878), (0x30, 0x627))


def cup_model(manager_clubs: list[int], last_club: int, live: bool, r: z.BorlandRand) -> tuple[list[int], int]:
    """Remake DebCup.DrawFirstRound with random(0, 31) for a place and random(0, [0x7CB]) for a club (the remake draws
    random.Next(36) over the league clubs: one draw each), then the live display of the original (A271/A274: per place
    random(0, 31) until a place not yet shown; in the remake a screen of its own). Returns (places, draws)."""
    draws = [0]

    def rnd(lo, hi):
        draws[0] += 1
        if draws[0] > MAX_DRAWS:
            raise DrawLimit(f"mehr als {MAX_DRAWS} Zuege in einer Modellfunktion")
        return r.random(lo, hi)

    slots: list[int | None] = [None] * 32
    for club in manager_clubs:
        while True:
            slot = rnd(0, 31)
            if slots[slot] is None:
                break
        slots[slot] = club
    for slot in range(32):
        if slots[slot] is not None:
            continue
        while True:
            club = rnd(0, last_club)
            if club not in slots and club not in manager_clubs:
                break
        slots[slot] = club
    if live:
        shown = [False] * 32
        for _ in range(32):
            while True:
                k = rnd(0, 31)
                if not shown[k]:
                    break
            shown[k] = True
    return [s for s in slots], draws[0]


def cup_check(exe: bytes, n: int, rng: pyrandom.Random) -> tuple[int, int, list[str]]:
    """0x341AB(0, 0) against cup_model with 1 ... 4 managers, with and without "live". Returns (checks, fails, messages)."""
    orig = z.Original(exe)
    live = [0]

    def ask_live(c):
        orig.set_dg(CUP_LIVE, live[0])

    def no_input(c):
        c.r["ax"] = 0

    for call in CUP_INPUT:
        orig.far_redirect[call] = no_input
    skip = {a: None for a in CUP_SCREEN}
    skip[0x33B83] = ask_live
    last_club = orig.dg(CUP_CLUBS, 1)
    checks = fails = 0
    msgs: list[str] = []
    counts: dict[bool, list[int]] = {False: [], True: []}
    for t in range(n):
        live[0] = t % 2
        managers = rng.randrange(1, 5)
        clubs = rng.sample(range(48), managers)
        orig.set_dg(MANAGERS, managers, 1)
        for m, c in enumerate(clubs):
            orig.set_dg(MANAGER_CLUB + 0x1AF * m, c, 1)
        seed = rng.randrange(0x10000)
        orig.srand(seed)
        orig.far_calls.clear()
        orig.overlay_function(OVL_232[0], OVL_232[1], CUP_DRAW, 0, 0, skip=skip)
        r = z.BorlandRand()
        r.srand(seed)
        slots, k = cup_model(clubs, last_club, bool(live[0]), r)
        got = orig.count_calls(z.RANDOM)
        counts[bool(live[0])].append(got)
        checks += 1
        if got != k or orig.dg(0x5984, 4) != r.state or [orig.dg(CUP_SLOTS + i, 1) for i in range(32)] != slots:
            fails += 1
            if fails < 5:
                msgs.append(f"Abweichung DEB-Pokal-Auslosung 0x341AB seed={seed}: {got} random-Züge statt {k}")
    msgs.append(f"DEB-Pokal-Auslosung 0x341AB(0, 0): ohne „live“ {min(counts[False])} … {max(counts[False])}, "
                f"mit „live“ {min(counts[True])} … {max(counts[True])} random-Züge")
    return checks, fails, msgs


CHECKS = [drift_check, pool_check, cup_check]
