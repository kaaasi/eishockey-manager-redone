"""Pool across the season change of the DOSBox recording `runde-22` session 2 (track abgleich-dosbox-22c, A128/A131/A132/A630).

Compares the player pool far:8253 (200 x 33 bytes, places 1-199) of two original saves and prints only numbers (no names):
owner (+0x1A) transitions with "renamed" (name bytes +0x00..+0x11 changed), talent (+0x12) of the renamed places, age (+0x14)
delta, strength (+0x15/+0x16) delta and range, and the new club (+0x1D) range. With --rule it checks the rule "every renamed
place has talent 0" over all season-change pairs of the reference saves and reads byte 18 and 19 of every database player
(kb\\23, 20-byte records): 0x5ACA0 copies 0x14 bytes of the database record into the pool place (em.exe file 0x5AED6-0x5AEFC),
so pool +0x12 (talent) = name byte 18 and +0x13 = byte 19 (foreigner flag).
Usage: python3 -I r22s2_pool.py [A B] [--rule] [saves dir] [gamedata dir]   (default FILE77 FILE78)
"""
import sys
from collections import Counter
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from hokraw import Hok  # noqa: E402

POOL = 0x0505F
PAIRS = [("FILE13", "FILE14"), ("FILE16A", "FILE17"), ("FILE22", "FILE23"), ("FILE44", "FILE46"), ("FILE84", "FILE85"),
         ("FILE77", "FILE78"), ("FILE92", "FILE93")]


def entry(h, i):
    return h.data[POOL + 33 * i:POOL + 33 * i + 33]


def diff(folder, a_name, b_name):
    a, b = Hok(folder / f"{a_name}.HOK"), Hok(folder / f"{b_name}.HOK")
    for name, h in ((a_name, a), (b_name, b)):
        owners = Counter(entry(h, i)[0x1A] for i in range(1, 200))
        print(f"{name}: Tageszähler {int.from_bytes(h.at(0x08EE7, 4), 'little')}, Besitzer " +
              ", ".join(f"{o}: {n}" for o, n in sorted(owners.items())))
    moves, talent, age, strength, clubs = Counter(), Counter(), Counter(), Counter(), Counter()
    low = 0
    for i in range(1, 200):
        x, y = entry(a, i), entry(b, i)
        renamed = x[:0x12] != y[:0x12]
        moves[(x[0x1A], y[0x1A], renamed)] += 1
        if y[0x1A] == 6:
            talent[(x[0x12] == 0, y[0x12])] += 1
            clubs[y[0x1D]] += 1
        age[y[0x14] - x[0x14]] += 1
        for k in (0x15, 0x16):
            d = y[k] - x[k]
            strength["auf 30 angehoben" if y[k] == 30 and d > 3 else d] += 1
            low += y[k] < 30
    print("Besitzer vorher -> nachher, umbenannt: " + ", ".join(f"{p}->{q} {'ja' if r else 'nein'}: {n}" for (p, q, r), n in sorted(moves.items())))
    print("Talent freier Plätze nachher (vorher 0?, nachher): " + ", ".join(f"{z}/{t}: {n}" for (z, t), n in sorted(talent.items())))
    print("Altersänderung: " + ", ".join(f"{d:+d}: {n}" for d, n in sorted(age.items())))
    print("Änderung +0x15/+0x16: " + ", ".join(f"{d}: {n}" for d, n in sorted(strength.items(), key=str)) + f"; Werte < 30 nachher: {low}")
    print(f"Verein +0x1D freier Plätze nachher: {min(clubs)}…{max(clubs)}")


def rule(folder, gamedata):
    for a_name, b_name in PAIRS:
        a, b = Hok(folder / f"{a_name}.HOK"), Hok(folder / f"{b_name}.HOK")
        renamed = [i for i in range(1, 200) if entry(a, i)[:0x12] != entry(b, i)[:0x12]]
        zero = sum(entry(b, i)[0x12] == 0 for i in renamed)
        before = sum(entry(a, i)[0x12] != 0 for i in renamed)
        print(f"{a_name} -> {b_name}: umbenannt {len(renamed)}, davon Talent 0 nachher {zero} (vorher ≠ 0: {before})")
    db = (gamedata / "kb" / "23.vga").read_bytes()
    b18, b19 = Counter(), Counter()
    for club in range(64):
        rec = db[0x4AE + club * 523:0x4AE + (club + 1) * 523]
        for slot in range(25):
            p = rec[23 + slot * 20:23 + (slot + 1) * 20]
            if p[0]:
                b18[p[18]] += 1
                b19[p[19]] += 1
    print("Datenbank kb\\23 Spieler: Byte 18 " + ", ".join(f"{v}: {n}" for v, n in sorted(b18.items())) +
          "; Byte 19 " + ", ".join(f"{v}: {n}" for v, n in sorted(b19.items())))


def main():
    args = [x for x in sys.argv[1:] if x != "--rule"]
    names, rest = (args[:2], args[2:]) if len(args) >= 2 and args[0].upper().startswith("FILE") else (["FILE77", "FILE78"], args)
    folder = Path(rest[0]) if rest else Path.home() / "referenz/original/spielstaende"
    gamedata = Path(rest[1]) if len(rest) > 1 else Path.home() / "referenz/original/gamedata"
    diff(folder, *names)
    if "--rule" in sys.argv:
        rule(folder, gamedata)


if __name__ == "__main__":
    main()
