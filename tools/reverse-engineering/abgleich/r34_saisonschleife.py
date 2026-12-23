"""Manager loop of the season end 0x26F20 replayed against the recording FILE84 day 1 (16.04. -> 10.09.1994, two managers).

Runs the bytes of em.exe once per manager (DGROUP 0xA70E = 0, 1) from Datei 0x2728C (youth draws) over both pool loops to
Datei 0x279ED (end of the loop body), including the real helpers: squad place of a pool place 0x4C6B6, free a place 0x425B6,
new place 0x42CB1 with trend 0x4907A, role 0x04180, owned players 0x3CCEB, count 0x4BE17, move and set memory 0x0B830/0x0B8C2. Everything else (window, texts, messages, player
value 0x49D36) is stubbed. Memory comes from the save game FILE84.HOK: pool far:8253, squads DGROUP 0x5DC3, managers 0x965B,
manager count 0x386, date. Between the save (menu of 15.04.) and the season end no owner, squad place or age in FILE84 changes, so
the loops see the same lists.

random 0x0C037 returns the recorded result of the next rand draw from Nr 5964 on; the script checks bounds and call site of every
draw against the recording and prints the runs of equal call sites, the differences and what the loops change (owner, squads).

Usage: python3 -I r34_saisonschleife.py [em.exe [FILE84.HOK [zuege-original.tsv.gz]]]
Exit code 1 if a draw differs or the number of draws is not the recorded one (Nr 5964-6309).
"""
import gzip
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / "abweichungen"))
sys.path.insert(0, str(HERE.parent / "hok"))
import emu16  # noqa: E402
from hokread import decrypt  # noqa: E402

REF = Path.home() / "referenz/original"
EXE = sys.argv[1] if len(sys.argv) > 1 else str(REF / "gamedata/em.exe")
HOK = sys.argv[2] if len(sys.argv) > 2 else str(REF / "spielstaende/FILE84.HOK")
DRAWS = sys.argv[3] if len(sys.argv) > 3 else str(REF / "spielstaende/verlauf/file84/mitschnitt/tag01/zuege-original.tsv.gz")
FIRST, LAST = 5964, 6309      # rand draws of 0x26F20 in the recording; 6310 is the first one of 0x5ACA0
SLOT, SQUAD, SET, PLACE = 0x21, 0x5DC3, 0x618, 0x34
# (offset in the decrypted save, DGROUP address, length), docs/formate/spielstand-original.md
BLOCKS = [(0x06A27, 0x5DC3, 9360), (0x00E87, 0x965B, 2586), (0x00E80, 0x0386, 1), (0x08EE3, 0x5A18, 4), (0x00314, 0xD0B9, 1)]
POOL_OFFSET, POOL_LENGTH = 0x0505F, 6600


def recorded():
    with gzip.open(DRAWS, "rt", encoding="utf-8-sig") as f:
        for line in f:
            if line.startswith("#"):
                continue
            t = line.split("\t")
            if FIRST <= int(t[0]) <= LAST and t[1] == "rand":
                yield int(t[0]), int(t[2]), int(t[3]), int(t[4]), int(t[5], 16)


def squads(c):
    out = {}
    for s in range(6):
        out[s] = [c.db(SQUAD + s * SET + k * PLACE + 0x0F) for k in range(30) if c.db(SQUAD + s * SET + k * PLACE + 0x0F)]
    return out


def owners(c):
    return [c.rb(emu16.FAR_HEAP_SEG, SLOT * i + 0x1A) for i in range(200)]


def main():
    plain, ok = decrypt(Path(HOK).read_bytes())
    assert ok, "checksum"
    c = emu16.load(EXE)
    c.max_steps = 20_000_000
    c.allowed = [(0x26F20, 0x27F8B), (0x4C6B6, 0x4C747), (0x4BE17, 0x4BEBD), (0x425B6, 0x426BC), (0x42CB1, 0x42FC5),
                 (0x4907A, 0x490DE), (0x04180, 0x041AC), (0x3CCEB, 0x3CD72), (0x0B830, 0x0B8C2), (0x0B8C2, 0x0B908)]
    for off, addr, n in BLOCKS:
        for i in range(n):
            c.sdb(addr + i, plain[off + i])
    for i in range(POOL_LENGTH):
        c.wb(emu16.FAR_HEAP_SEG, i, plain[POOL_OFFSET + i])
    c.sdw(0x8253, 0)
    c.sdw(0x8255, emu16.FAR_HEAP_SEG)
    c.sdb(0x1DB, 0)

    draws = list(recorded())
    runs, bad, used = [], [], [0]

    def random(cc):
        lo, hi, site = cc.arg(0), cc.arg(1), cc.calls[-1][0]
        if used[0] >= len(draws):
            raise SystemExit(f"more draws than recorded: random({lo}, {hi}) at {site:#x}")
        nr, rlo, rhi, value, rsite = draws[used[0]]
        used[0] += 1
        if (lo, hi, site) != (rlo, rhi, rsite):
            bad.append(f"Nr {nr}: random({lo}, {hi}) at {site:#x}, recorded random({rlo}, {rhi}) at {rsite:#x}")
        if runs and runs[-1][0] == (site, lo, hi):
            runs[-1][2] = nr
        else:
            runs.append([(site, lo, hi), nr, nr])
        return value

    def far_copy(cc):   # 0x105C4(src far, dst far, n)
        src, dst, n = cc.arg(0), cc.arg(2), cc.arg(4)
        for b in range(n):
            cc.sdb(dst + b, cc.db(src + b))
        return 0

    c.hooks.update({0x0C037: random, 0x105C4: far_copy, 0x49D36: lambda cc: (0, 0)})
    before, owner_before = squads(c), owners(c)
    for manager in range(c.db(0x386)):
        c.sdb(0xA70E, manager)
        c.sdb(0xA70D, manager)
        cs, ip = c.at(0x2728C)
        c.push(0)
        c.r["bp"] = c.r["sp"]
        c.r["sp"] = (c.r["sp"] - 0x200) & 0xFFFF
        c.r["di"] = 1       # one symbol drawn: skips the text "nothing happened"
        c.s["cs"], c.ip = cs, ip
        c.stop_at = {0x279ED}
        start = len(runs)
        try:
            c.run()
        except emu16.Stop:
            pass
        print(f"--- manager {manager} (DGROUP 0xA70E = {manager}) ---")
        for (site, lo, hi), a, b in runs[start:]:
            print(f"  Nr {a}-{b}: {b - a + 1:3} x random({lo}, {hi}) at {site:#x}")
    after, owner_after = squads(c), owners(c)
    print("squad places before -> after:", ", ".join(f"set {s}: {len(before[s])} -> {len(after[s])}" for s in (0, 1, 4)))
    for s in (0, 1, 4):
        gone, new = set(before[s]) - set(after[s]), set(after[s]) - set(before[s])
        for p in sorted(gone | new):
            print(f"  set {s}: pool {p} {'left' if p in gone else 'new at place ' + str(after[s].index(p))}")
    print("owner +0x1A changed:", ", ".join(f"pool {i}: {a} -> {b}" for i, (a, b) in enumerate(zip(owner_before, owner_after)) if a != b))
    for line in bad[:10]:
        print("DIFFERENT", line)
    print(f"{used[0]} draws, recorded {len(draws)} (Nr {FIRST}-{LAST}), different: {len(bad)}")
    return 1 if bad or used[0] != len(draws) else 0


if __name__ == "__main__":
    sys.exit(main())
