"""A713 / A949 (Runde 28, Spur re-d-reste): groups of the pool redistribution at the season change (Datei 0x07C7E).

Three replays straight from the bytes of em.exe (`docs/prozess/zusammenarbeit.md` §5 point 7):

1. Group bounds DGROUP 0x7C6/0x7C7 as loaded from em.exe (no writer in the game code, see `disasm.py --xref 0x7C6 0x7CD`).
2. 0x07C7E from its start up to Datei 0x07DA9 (end of the list building): pool table far DGROUP 0x8253 with 179 free
   places (owner +0x1A = 4), place i on club record (i − 1) mod 64 (+0x1D). The quota function 0x05521 is replaced by a hook
   (s = 5, 5, 5), the club sort 0x07F6B is stubbed. Printed: which club records end up in the lists frei[0 … 3].
3. The league shuffle 0x35EDD (season change Datei 0x5644E): every swap 0x36169(a, b) is logged; printed are the record
   ranges each phase touches. lrandom (0x0BFD5) returns lo + k mod (hi − lo + 1) with k = 0, 1, 2, …
4. Model of the record positions 36 … 47 (Oberliga exchange random(36, 41), start swap 0x29C78 with 0x36169(v, r, 0x80))
   against the remake rule `PoolTransfer.PoolGroup` (group 3 = the seven clubs without league with the lowest index
   below 48): for every club v = 36 … 47 a manager may pick at the start.

Usage: python3 a713_poolgruppen.py [em.exe]
"""
import sys

import emu16

PATH = sys.argv[1] if len(sys.argv) > 1 else None
POOL = 0x0000            # offset of the pool table in FAR_HEAP_SEG
SLOT = 0x21


def bounds(c):
    return [(c.db(0x7C6 + 2 * q), c.db(0x7C7 + 2 * q)) for q in range(4)]


def lists_of_0x07c7e():
    c = emu16.load(PATH)
    c.allowed = [(0x07C7E, 0x07EF1)]
    c.sdw(0x8253, POOL)
    c.sdw(0x8255, emu16.FAR_HEAP_SEG)
    for i in range(180):
        c.wb(emu16.FAR_HEAP_SEG, POOL + SLOT * i + 0x1D, (i - 1) % 64 if i else 0xFF)
        c.wb(emu16.FAR_HEAP_SEG, POOL + SLOT * i + 0x1A, 4)

    def quotas(cc):
        off, seg = cc.arg(0), cc.arg(1)
        for q in range(3):
            cc.ww(seg, off + 2 * q, 5)
        return 0
    c.hooks[0x05521] = quotas
    result = {}

    def at_end(cc):
        bp = cc.r["bp"]
        ss = cc.s["ss"]
        for q in range(4):
            n = cc.rw(ss, bp - 0xA + 2 * q)
            slots = [cc.rb(ss, bp - 0x2EC + 4 * j + q) for j in range(n)]
            result[q] = sorted({cc.rb(emu16.FAR_HEAP_SEG, POOL + SLOT * s + 0x1D) for s in slots})
        raise emu16.Stop("0x07DA9")
    c.pre[0x07DA9] = at_end
    try:
        c.call(0x07C7E)
    except emu16.Stop:
        pass
    stubs = sorted({f"{t:#07x}" for _, t in c.calls})
    return result, stubs


def swaps_of_0x35edd():
    c = emu16.load(PATH)
    c.allowed = [(0x35EDD, 0x36146)]
    for p in range(64):
        c.sdb(0x5CCB + p, p)
    counter = [0]

    def lrandom(cc):
        lo = cc.arg(0) | (cc.arg(1) << 16)
        hi = cc.arg(2) | (cc.arg(3) << 16)
        v = lo + counter[0] % (hi - lo + 1)
        counter[0] += 7
        return v & 0xFFFF, v >> 16
    swaps = []

    def swap(cc):
        swaps.append((cc.arg(0) & 0xFF, cc.arg(1) & 0xFF))
        return 0
    c.hooks[0x0BFD5] = lrandom
    c.hooks[0x36169] = swap
    c.call(0x35EDD)
    return swaps, c.db(0x6AD)


def phases(swaps, wm_first):
    out = [("WM", swaps[:20])]
    rest = swaps[20:]
    for k in range(3):
        out.append((f"Liga {k}", rest[55 * k:55 * (k + 1)]))
    return out


def remake_group3(place_of):
    """Remake: clubs without league below index 48, the seven lowest indices."""
    no_league = sorted(place_of[p] for p in range(36, 48))
    return set(no_league[:7])


def original_group3(place_of):
    return {place_of[p] for p in range(36, 43)}


def model(start_pick, displaced, seasons):
    place_of = list(range(64))           # record position -> club identity
    if start_pick is not None:
        v, r = start_pick, displaced
        place_of[v], place_of[r] = place_of[r], place_of[v]
    for leaving_place, draw in seasons:
        place_of[leaving_place], place_of[draw] = place_of[draw], place_of[leaving_place]
    return place_of


def main():
    c = emu16.load(PATH)
    b = bounds(c)
    print("1. Gruppengrenzen DGROUP 0x7C6/0x7C7 (Satzpositionen):", ", ".join(f"q{q} = {lo}–{hi}" for q, (lo, hi) in enumerate(b)))
    lists, stubs = lists_of_0x07c7e()
    print("2. 0x07C7E bis Datei 0x07DA9, Listen frei[q] (Vereinssätze der freien Poolplätze):")
    for q in range(4):
        lst = lists[q]
        print(f"   q{q}: {len(lst)} Sätze, {lst[0]}–{lst[-1]}" if lst else f"   q{q}: leer")
    print(f"   Stubs: {' '.join(stubs)}")
    swaps, _ = swaps_of_0x35edd()
    print(f"3. 0x35EDD: {len(swaps)} Tausche 0x36169")
    for name, part in phases(swaps, True):
        flat = [x for pair in part for x in pair]
        print(f"   {name}: {len(part)} Tausche, Sätze {min(flat)}–{max(flat)}")
    print("4. Gruppe 3 nach Spielstart-Tausch v ↔ r = 30 (Start-Liga Oberliga) und zwei Saisons Oberliga-Tausch")
    print("   (35 ↔ 38, 34 ↔ 36): Original = Sätze 36–42, Remake = sieben Vereine ohne Liga mit kleinstem Index < 48")
    seasons = [(35, 38), (34, 36)]
    for v in [None] + list(range(36, 48)):
        place_of = model(v, 30, seasons)
        o, r = original_group3(place_of), remake_group3(place_of)
        tag = "gleich" if o == r else f"VERSCHIEDEN: nur Original {sorted(o - r)}, nur Remake {sorted(r - o)}"
        print(f"   v = {'-' if v is None else v:>2}: Original {sorted(o)} | {tag}")


if __name__ == "__main__":
    main()
