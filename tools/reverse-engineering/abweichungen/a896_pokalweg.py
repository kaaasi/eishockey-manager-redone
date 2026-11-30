"""A896 (Runde 28, Spur re-d-reste): what decides the fast cup path 0x3731F (Datei 0x36FEA–0x37085)?

Two replays straight from the bytes of em.exe (`docs/prozess/zusammenarbeit.md` §5 point 7):

1. Pairing preparation 0x544C0(home, away, arg, row, column, 0) as called from the group loop of the match day 0x36B5D
   (Datei 0x36F9C): every other call is stubbed (return 0). Printed: the day flags DGROUP 0xA729 + m (m = 0 … 5) after one
   pairing. Cases: pairing with the club of manager 0 (manager record DGROUP 0x966F), pairing without manager club but
   with both clubs on the list of watched clubs DGROUP 0x233 (Reihenliste, A837/A840) and the club field 0x16 set, pairing
   of the national coach's country (manager record 5).
2. Dispatch Datei 0x36FEA–0x37085 with a frame of its own, run to the minute loop 0x37088 or the fast path 0x3731F:
   competition code DGROUP 0xD0C2 = 6 (DEB cup) with display switch 0x227 = 0, once without any day flag and once with
   DGROUP 0xA729 + m = 1 for m = 0 and m = 5.

The writers of DGROUP 0xA729 … 0xA72E are only 0x544C0 (Datei 0x545A6/0x547C7, set) and 0x32AA3/0x54C9F (Datei 0x32ABD/
0x54FF3, clear): `python3 tools/reverse-engineering/disasm.py <em.exe> 0xA729 0xA72E --xref`.

Usage: python3 a896_pokalweg.py [em.exe]
"""
import sys

import emu16

PATH = sys.argv[1] if len(sys.argv) > 1 else None
CLUBS = 0x2000            # club records (0x3D bytes) in FAR_HEAP_SEG


def flags(c):
    return [c.db(0xA729 + m) for m in range(6)]


def prepare(c, managers=1):
    c.sdb(0x386, managers)
    c.sdw(0x9657, CLUBS)
    c.sdw(0x9659, emu16.FAR_HEAP_SEG)
    for m in range(6):
        c.sdb(0x966F + 0x1AF * m, 0xFF)
        c.sdb(0xA729 + m, 0)
    c.sdb(0x966F, 7)                     # manager 0: club 7
    c.sdb(0x966F + 0x1AF * 5, 60)        # national coach: country 60


def pairing(home, away, watched=()):
    c = emu16.load(PATH)
    c.allowed = [(0x544C0, 0x54C9F)]
    c.max_steps = 200_000
    prepare(c)
    for i, club in enumerate(watched):
        c.sdb(0x233 + i, club)
        c.wb(emu16.FAR_HEAP_SEG, CLUBS + 0x3D * club + 0x16, 1)
    try:
        c.call(0x544C0, home, away, 1, 0, 0, 0)
    except emu16.Stop as e:
        return flags(c), str(e)
    return flags(c), "Rückkehr"


def dispatch(flag_manager):
    c = emu16.load(PATH)
    c.allowed = [(0x36B5D, 0x378C5)]
    prepare(c)
    c.sdb(0xD0C2, 6)
    c.sdb(0x227, 0)
    c.hooks[0x5AC9B] = lambda cc: 0
    cs, ip = c.at(0x36FEA)
    c.push(0)
    c.r["bp"] = c.r["sp"]
    c.r["sp"] = (c.r["sp"] - 0x40) & 0xFFFF
    if flag_manager is not None:
        c.sdb(0xA729 + flag_manager, 1)
    c.s["cs"], c.ip = cs, ip
    c.stop_at = {0x37088, 0x3731F}
    try:
        c.run()
    except emu16.Stop as e:
        return {"stop at 0x37088": "Minutenschleife 0x37088", "stop at 0x3731f": "schneller Weg 0x3731F"}.get(str(e), str(e))
    return "-"


def main():
    print("1. 0x544C0(Heim, Gast, 1, 0, 0, 0), ein Manager (DGROUP 0x386 = 1) mit Verein 7, Bundestrainer (Satz 5) Land 60:")
    for text, home, away, watched in [("Verein 7 gegen 9 (Managerverein)", 7, 9, ()),
                                      ("Verein 3 gegen 9, beide in der Reihenliste 0x233 und Feld 0x16 = 1", 3, 9, (3, 9)),
                                      ("Land 60 gegen 61 (Bundestrainer)", 60, 61, ())]:
        f, end = pairing(home, away, watched)
        print(f"   {text}: 0xA729 + m = {f} ({end})")
    print("2. Weg ab Datei 0x36FEA, DEB-Pokal (0xD0C2 = 6), Anzeigeschalter 0x227 = 0:")
    for m in (None, 0, 5):
        label = "kein Merker" if m is None else f"0xA729 + {m} = 1"
        print(f"   {label}: {dispatch(m)}")


if __name__ == "__main__":
    main()
