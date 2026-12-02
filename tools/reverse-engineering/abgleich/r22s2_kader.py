"""Squads of both managers and the transfer list across the season change of `runde-22` session 2 (track abgleich-dosbox-22c,
A629, A706, import of place 30).

Prints for FILE76A, FILE77 and FILE78 (or the given saves) per record 0 (manager 0), 1 (manager 1) and 4 (transfer list): the
number of occupied places (+0x0F pool index != 0) and per place "place:pool index/owner(+0x1A)/role/contract(+0x0B)/loan(+0x0C)
/salary DM" for the pool places of the loan (100, LOTH) and the listed player (35, BURKHARD) and the places with contract 1
in the second save (FILE77: expiring at the season change; shown from that save on); then every place that is not empty but has
pool index 0, including place 29 (the 30th place of the 0x618-byte record, outside the 29 places of em.exe: limit 0x1D of
0x42CB1). Only numbers are printed (no names).
Usage: python3 -I r22s2_kader.py [FILE76A FILE77 FILE78] [saves dir]
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from hokraw import Hok  # noqa: E402

POOL = 0x0505F
WATCH = (100, 35)  # pool places of LOTH (loan manager 0 -> manager 1) and BURKHARD (listed by manager 1)


def role(pool_entry):
    return "TW" if pool_entry[0x18] == 0 else "AB" if pool_entry[0x18] < 50 else "ST"


def main():
    args = sys.argv[1:]
    names = [a for a in args if a.upper().startswith("FILE")] or ["FILE76A", "FILE77", "FILE78"]
    dirs = [a for a in args if not a.upper().startswith("FILE")]
    folder = Path(dirs[0]) if dirs else Path.home() / "referenz/original/spielstaende"
    expiring = set()
    for name in names:
        h = Hok(folder / f"{name}.HOK")
        if name == names[1 if len(names) > 1 else 0]:
            expiring |= {h.squad_slot(r, p)[0x0F] for r in (0, 1) for p in range(29) if h.squad_slot(r, p)[0x0B] == 1}
        print(f"== {name}: Tageszähler {int.from_bytes(h.at(0x08EE7, 4), 'little')}")
        for record in (0, 1, 4):
            shown, count, stray = [], 0, []
            for place in range(30):
                slot = h.squad_slot(record, place)
                if slot[0x0F] == 0:
                    if any(slot):
                        stray.append(f"Platz {place}: " + " ".join(f"+{i:02X}={slot[i]}" for i in range(0x34) if slot[i]))
                    continue
                count += place < 29
                pool = h.data[POOL + 33 * slot[0x0F]:POOL + 33 * slot[0x0F] + 33]
                salary = int.from_bytes(slot[0x28:0x2C], "little") // 3
                if slot[0x0F] in WATCH or slot[0x0F] in expiring:
                    shown.append(f"{place}:{slot[0x0F]}/{pool[0x1A]}/{role(pool)}/V{slot[0x0B]}/L{slot[0x0C]:02X}/{salary}")
            last = max((p for p in range(29) if h.squad_slot(record, p)[0x0F]), default=-1)
            print(f"  Satz {record}: {count} belegt (letzter Platz {last}); " + " | ".join(shown))
            for line in stray:
                print(f"    leer mit Inhalt, {line}")


if __name__ == "__main__":
    main()
