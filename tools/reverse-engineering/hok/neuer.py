"""A667 (Spur hok-patch-tabellen, Analyse „Neuer“): place of a manager added via the tile "Neuer" on a save game, replayed
from the bytes of em.exe.

Runs the place choice of the game preparation 0x28165 from Datei 0x29C3B to Datei 0x29CFA (the same code as at game start,
`abweichungen/k13_platzwahl.py`) with the state of a save game: start league L = [bp-0x5E] (DGROUP 0x11A, Datei 0x29BCE),
manager to place [0xA70E] = DGROUP 0x386 (first new manager), clubs of the managers DGROUP 0x966F + 0x1AF * m, cup rounds
DGROUP 0x5CF3 (+1 = 0x5CF4, read by 0x45CD0) and cup places DGROUP 0x5CFB (line 1 = 0x5D1B). Real code: the whole range,
league of a record 0x34FD5 and the cup line test 0x45CD0(r, 1). Hooked: random 0x0C037 (scripted first draw; a second draw
means the first was rejected) and the swap 0x36169 (recorded; it runs from the bytes in mode --swap).

For every possible first draw r the script prints whether the code keeps it, i.e. the set of records the new club can get,
and the table place of that record in the league place list DGROUP 0x5CCB (the swap with flag 0x80 leaves the table record
at DGROUP 0x8257 + 0x50 * r in place, Datei 0x364AE; mode --swap checks this from the bytes).

  python3 -I neuer.py [em.exe] --hok F [--liga L] [--verein v ...]   candidate records and places for chosen clubs v
                                                                     (default L = DGROUP 0x11A of F is not stored in the
                                                                     save: 0 = Bundesliga unless --liga is given)
  python3 -I neuer.py [em.exe] --hok F --swap v r                    swap 0x36169(v, r, 0x80) from the bytes: where the
                                                                     club tags and table record markers end up
  python3 -I neuer.py [em.exe] --hok F --swap v r --vergleich G       full comparison: 0x36169(v, r, 0x80) from the bytes on
                                                                     the real blocks of F (clubs, pool, managers, tables)
                                                                     against G = `emtool hok patch F G tausch=v:r`; every
                                                                     plain byte of the file except the save ID 0xB4-0xB7
  python3 -I neuer.py [em.exe] --hok F --zufall [n]                  share of each record over all 65536 seeds of the
                                                                     Borland generator (DGROUP 0x5984/0x5986, Datei
                                                                     0x024DF) after n unknown earlier draws (default
                                                                     several n): no record of the candidate set is
                                                                     structurally excluded
Output: record numbers, places and counts only; no names or other original data.
"""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / "abweichungen"))
sys.path.insert(0, str(HERE))
import emu16  # noqa: E402
import hokread  # noqa: E402

hokread.BLOCKS.setdefault("5CFB", (0x08F0C, 0x5CFB, 128))
hokread.BLOCKS.setdefault("5CF3", (0x08F8C, 0x5CF3, 8))
hokread.BLOCKS.setdefault("0386", (0x00E80, 0x0386, 1))

START, STOP = 0x29C3B, 0x29CFA
MGR = 0x1AF
CLUBS_OFF, PLAYERS_OFF, TABLE_MARK, PLAYER = 0x0100, 0x4000, 0xA5, 0x21


class Rejected(Exception):
    pass


def state(path):
    s = hokread.Save(path)
    n = s.b(0x386)
    return dict(s=s, managers=n, clubs=[s.manager(m, 0x966F)[0] for m in range(n)], rounds=list(s.block("5CF3")),
                lines=list(s.block("5CFB")), places=list(s.block("5CCB")))


def prepare(exe, st):
    c = emu16.load(exe)
    c.sdb(0xA70E, st["managers"])
    for m, v in enumerate(st["clubs"]):
        c.sdb(0x966F + MGR * m, v)
    for i, v in enumerate(st["rounds"]):
        c.sdb(0x5CF3 + i, v)
    for i, v in enumerate(st["lines"]):
        c.sdb(0x5CFB + i, v)
    for i, v in enumerate(st["places"]):
        c.sdb(0x5CCB + i, v)
    return c


def first_draw(exe, st, league, club, r):
    """Run Datei 0x29C3B-0x29CFA; the first random() returns r. Returns (draws, swap) or raises Rejected."""
    c = prepare(exe, st)
    c.allowed = [(START, STOP), (0x34FD5, 0x34FF9), (0x45CD0, 0x45D46)]
    c.sdb(0x966F + MGR * st["managers"], club)
    draws, swaps = [], []

    def rnd(cc):
        draws.append((cc.arg(0), cc.arg(1)))
        if len(draws) > 1:
            raise Rejected
        return r
    c.hooks[0x0C037] = rnd
    c.hooks[0x36169] = lambda cc: swaps.append((cc.arg(0) & 0xFF, cc.arg(1) & 0xFF, cc.arg(2))) or 0
    cs, ip = c.at(START)
    c.push(0xFFFF)
    c.push(0xFFFF)
    c.push(0)
    c.r["bp"] = c.r["sp"]
    c.r["sp"] = (c.r["sp"] - 0x70) & 0xFFFF
    c.ww(c.s["ss"], c.r["bp"] - 0x5E, league)
    c.s["cs"], c.ip = cs, ip
    c.stop_at = {STOP}
    try:
        c.run()
    except emu16.Stop:
        pass
    return draws, swaps, c


def candidates(exe, st, league, club):
    """Records the new club can end on (each with the swap the code makes); range of the draw; whether it is kept."""
    res, rng = [], None
    for r in range(0, 36):
        try:
            draws, swaps, _ = first_draw(exe, st, league, club, r)
        except Rejected:
            continue
        if not draws:
            return None, [], swaps          # kept on its own record, no draw
        rng = draws[0]
        if rng[0] <= r <= rng[1]:
            res.append((r, swaps))
    return rng, res, None


def place_of(st, r):
    lg, idx = divmod(st["places"].index(r), 12) if r in st["places"] else (None, None)
    return f"{['BL', '2L', 'OL'][lg]} Platz {idx + 1}" if lg is not None else "ohne Liga"


def report(exe, st, league, clubs):
    c = prepare(exe, st)
    n = c.db(0x3B1 + c.db(0x5CF4))
    line1 = [c.db(0x5D1B + i) for i in range(min(2 * n, 32))]
    print(f"   Manager vorher {st['managers']}, Vereine {st['clubs']}; DGROUP 0x5CF4 = {c.db(0x5CF4)}, "
          f"[0x3B1 + 0x5CF4] = {n} -> 0x45CD0 prüft {2 * n} Einträge der Zeile 1: {sorted(set(line1))}")
    print(f"   Bundesliga-Platzliste 5CCB: {st['places'][:12]}; 2. Liga: {st['places'][12:24]}")
    for v in clubs:
        rng, res, kept = candidates(exe, st, league, v)
        if rng is None and not res:
            print(f"   L = {league}, Verein {v}: behalten (kein Wurf), Tausch {kept or 'keiner'} -> {place_of(st, v)}")
            continue
        rej = [r for r in range(rng[0], rng[1] + 1) if r not in {x for x, _ in res}]
        print(f"   L = {league}, Verein {v}: random{rng}, angenommen {len(res)}: "
              + ", ".join(f"{r} ({place_of(st, r)})" for r, _ in res) + f"; neu gezogen bei {rej}")
        print("      Tausch je Annahme: " + ", ".join(f"0x36169({a}, {b}, {f:#x})" for _, sw in res for a, b, f in sw))
    return res


def swap(exe, st, v, r):
    """Run 0x36169(v, r, 0x80) from the bytes on tagged club records and marked table records."""
    c = prepare(exe, st)
    c.max_steps = 5_000_000
    c.sdw(0x9657, CLUBS_OFF)
    c.sdw(0x9659, emu16.FAR_HEAP_SEG)
    c.sdw(0x8253, PLAYERS_OFF)
    c.sdw(0x8255, emu16.FAR_HEAP_SEG)
    for slot in range(64):
        for i in range(0x3D):                                    # every byte: offset in the low bits, slot parity on top
            c.wb(emu16.FAR_HEAP_SEG, CLUBS_OFF + 0x3D * slot + i, (i | (0x80 if slot == r else 0)) & 0xFF)
        for i, ch in enumerate(f"S{slot:02d}".encode()):
            c.wb(emu16.FAR_HEAP_SEG, CLUBS_OFF + 0x3D * slot + i, ch)
    players = {p: (v if p % 3 == 0 else r if p % 3 == 1 else 99) for p in range(1, 200)}
    for p, club in players.items():
        c.wb(emu16.FAR_HEAP_SEG, PLAYERS_OFF + PLAYER * p + 0x1D, club)
    for slot in range(36):
        c.sdb(0x825A + 0x50 * slot, TABLE_MARK ^ slot)           # first byte of the table record = marker of the slot
    m = st["managers"]
    c.sdb(0x386, m + 1)
    c.sdb(0x966F + MGR * m, v)
    c.hooks[0x0C729] = lambda cc: (0xF000, emu16.FAR_HEAP_SEG)
    c.hooks[0x0C789] = lambda cc: 0
    before = bytes(c.mem)
    c.call(0x36169, v, r, 0x80)
    dg, heap, stack = emu16.DGROUP << 4, emu16.FAR_HEAP_SEG << 4, emu16.STACK_SEG << 4
    changed = [a for a in range(len(before)) if before[a] != c.mem[a] and not stack <= a < stack + 0x10000]
    areas = {}
    for a in changed:
        if dg <= a < dg + 0x10000:
            key = f"DGROUP {a - dg:#06x}"
        elif heap + CLUBS_OFF <= a < heap + CLUBS_OFF + 0x3D * 64:
            key = f"Vereinssatz +{(a - heap - CLUBS_OFF) % 0x3D:#04x}"
        elif heap + PLAYERS_OFF <= a < heap + PLAYERS_OFF + PLAYER * 200:
            key = f"Poolspieler +{(a - heap - PLAYERS_OFF) % PLAYER:#04x}"
        else:
            key = f"linear {a:#07x}"
        areas[key] = areas.get(key, 0) + 1
    print("   Alle geänderten Bytes (außer Stapel): " + ", ".join(f"{k} ×{n}" for k, n in sorted(areas.items())))
    tags = {}
    for slot in range(64):
        tags[slot] = bytes(c.rb(emu16.FAR_HEAP_SEG, CLUBS_OFF + 0x3D * slot + i) for i in range(3)).decode()
    tables = {slot: c.db(0x825A + 0x50 * slot) ^ TABLE_MARK for slot in range(36)}
    print(f"   0x36169({v}, {r}, 0x80): Satz {r} trägt Verein {tags[r]}, Satz {v} trägt Verein {tags[v]}; "
          f"Tabellensatz an Satz {r} = Marke {tables[r]}, an Satz {v} = Marke {tables.get(v, '-')}; "
          f"Managerverein {c.db(0x966F + MGR * m)}")
    moved = [s for s in range(36) if tables[s] != s]
    print(f"   Tabellensätze verschoben: {moved or 'keine'}")
    fields = [i for i in range(3, 0x3D) if c.rb(emu16.FAR_HEAP_SEG, CLUBS_OFF + 0x3D * v + i) & 0x80]
    print(f"   Vereinssatz: von Satz {r} nach Satz {v} gewandert (Offsets ab 0x03; 0x00-0x02 = Marke): "
          + ", ".join(f"{i:#04x}" for i in fields))
    wrong = [p for p, club in players.items()
             if c.rb(emu16.FAR_HEAP_SEG, PLAYERS_OFF + PLAYER * p + 0x1D) != {v: r, r: v}.get(club, club)]
    print(f"   Poolspieler 1-199, Feld +0x1D (Satzlänge {PLAYER:#x}): v <-> r getauscht, Abweichungen: {wrong or 'keine'}")


def compare(exe, st, v, r, patched):
    """Full comparison of `hok patch ... tausch=v:r` with 0x36169(v, r, 0x80) run from the bytes on the blocks of the save."""
    s = st["s"]
    c = prepare(exe, st)
    c.max_steps = 5_000_000
    c.sdw(0x9657, CLUBS_OFF)
    c.sdw(0x9659, emu16.FAR_HEAP_SEG)
    c.sdw(0x8253, PLAYERS_OFF)
    c.sdw(0x8255, emu16.FAR_HEAP_SEG)
    far = {"far:9657": CLUBS_OFF, "far:8253": PLAYERS_OFF}
    near = ["965B", "8257", "0386", "D0E6"]
    for name, off in far.items():
        for i, b in enumerate(s.block(name)):
            c.wb(emu16.FAR_HEAP_SEG, off + i, b)
    for name in near:
        base = hokread.BLOCKS[name][1]
        for i, b in enumerate(s.block(name)):
            c.sdb(base + i, b)
    c.hooks[0x0C729] = lambda cc: (0xF000, emu16.FAR_HEAP_SEG)
    c.hooks[0x0C789] = lambda cc: 0
    before = bytes(c.mem)
    c.call(0x36169, v, r, 0x80)
    dg, heap, stack = emu16.DGROUP << 4, emu16.FAR_HEAP_SEG << 4, emu16.STACK_SEG << 4
    loaded = [(heap + off, len(s.block(name))) for name, off in far.items()]
    loaded += [(dg + hokread.BLOCKS[name][1], len(s.block(name))) for name in near]
    outside = [a for a in range(len(before)) if before[a] != c.mem[a] and not stack <= a < stack + 0x10000
               and not any(lo <= a < lo + n for lo, n in loaded)]
    expected = bytearray(s.plain)
    for name, off in far.items():
        fo, _, n = hokread.BLOCKS[name]
        expected[fo:fo + n] = bytes(c.rb(emu16.FAR_HEAP_SEG, off + i) for i in range(n))
    for name in near:
        fo, base, n = hokread.BLOCKS[name]
        expected[fo:fo + n] = bytes(c.db(base + i) for i in range(n))
    g = hokread.Save(patched)
    skip = set(range(0xB4, 0xB8)) | set(hokread.CHECKSUMS)
    diff = [i for i in range(len(expected)) if i not in skip and expected[i] != g.plain[i]]
    changed = [name for name, (fo, _, n) in hokread.BLOCKS.items() if s.plain[fo:fo + n] != bytes(expected[fo:fo + n])]
    print(f"   0x36169({v}, {r}, 0x80) aus den Bytes: geänderte Blöcke {changed}; "
          f"Änderungen außerhalb der geladenen Blöcke (außer Stapel): {len(outside)}")
    print(f"   Vergleich mit {Path(patched).name} (Prüfsummen {'gültig' if g.checksums_ok else 'UNGÜLTIG'}, "
          f"Länge {len(g.plain)} = {len(expected)}): {len(expected) - len(skip)} Klartextbytes, Abweichungen {len(diff)}"
          + (f" ab Datei {diff[0]:#07x}" if diff else ""))
    return not diff and not outside and g.checksums_ok and len(g.plain) == len(expected)


def lcg(seed):
    s = seed & 0xFFFFFFFF
    while True:
        s = (s * 0x015A4E35 + 1) & 0xFFFFFFFF
        yield (s >> 16) & 0x7FFF


def sweep(exe, st, league, club, skips):
    """Share of each record over all 16-bit seeds (srand stores the seed in the low word, Datei 0x024CE), the rejection
    loop of Datei 0x29C78-0x29CD5 applied to consecutive draws random(lo, hi) = lo + rand() % (hi - lo + 1)."""
    rng, res, _ = candidates(exe, st, league, club)
    ok = {r for r, _ in res}
    lo, hi = rng
    for n in skips:
        count = {r: 0 for r in sorted(ok)}
        for seed in range(65536):
            g = lcg(seed)
            for _ in range(n):
                next(g)
            while True:
                r = lo + next(g) % (hi - lo + 1)
                if r in ok:
                    count[r] += 1
                    break
        print(f"   {n:4} frühere Würfe: " + ", ".join(f"{r}: {100 * k / 65536:.1f} %" for r, k in count.items()))


def main():
    argv = sys.argv[1:]
    exe = argv[0] if argv and not argv[0].startswith("--") else None
    path = argv[argv.index("--hok") + 1]
    st = state(path)
    league = int(argv[argv.index("--liga") + 1]) if "--liga" in argv else 0
    print(f"== {Path(path).name}, Prüfsummen {'gültig' if st['s'].checksums_ok else 'UNGÜLTIG'}")
    if "--swap" in argv:
        i = argv.index("--swap")
        v, r = int(argv[i + 1]), int(argv[i + 2])
        if "--vergleich" in argv:
            sys.exit(0 if compare(exe, st, v, r, argv[argv.index("--vergleich") + 1]) else 1)
        swap(exe, st, v, r)
        return
    if "--zufall" in argv:
        i = argv.index("--zufall")
        skips = [int(argv[i + 1])] if len(argv) > i + 1 and argv[i + 1].isdigit() else [0, 1, 7, 150, 333]
        sweep(exe, st, league, 40, skips)
        return
    clubs = []
    for i, a in enumerate(argv):
        if a == "--verein":
            clubs.append(int(argv[i + 1]))
    report(exe, st, league, clubs or [40])


if __name__ == "__main__":
    main()
