"""#1146 (track saisonende): sponsor offer with amount 0 - does em.exe create one, and how is it read?

Two replays straight from the bytes of em.exe (emu16, no original data written):

1. Offers 0x3FB47 (argument 0 = with dice) for manager 0 with the stored sponsor rating DGROUP 0x97CE = 0 (W = 0). The
   random function 0x0C037 returns its lower bound, so every partner is served and none is deleted: the amount becomes
   random(0, 0) = 0. The offer table DGROUP 0xC313 is filled with 0xEE before the run to show which bytes the routine
   writes. Result: amount (+0..+3) = 0, but banners +4, months +5, option +6, logo +7 and rating +8 are written - the
   original creates a table entry with amount 0.
2. Advertising screen, cursor start Datei 0x2B94A-0x2B988 (inside 0x2B0C0): from the last partner down, the first entry
   whose 32-bit amount (+0/+2) is not 0 is taken; an entry with amount 0 counts as no offer (same test as a deleted
   entry, Datei 0x3FDB5: only +0..+3 cleared, the other bytes stay). Replayed with partner 9 at amount 0 (other bytes set)
   and partner 4 with an amount: the cursor lands on 4.

Usage: python3 -I a1146_angebot_betrag0.py [em.exe]
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent / "abweichungen"))
import emu16  # noqa: E402

PATH = sys.argv[1] if len(sys.argv) > 1 else None
CRT = (emu16.HEADER, emu16.HEADER + 0x46E * 16)
OFFERS = 0xC313
KINDS = ("Bande", "Trikot", "Fernsehen", "Eis 1", "Eis 2")


def offers_with_rating_zero():
    c = emu16.load(PATH)
    c.allowed = [(0x3FB47, 0x3FDDE), CRT]
    c.sdb(0xA70E, 0)
    c.sdw(0x97CE, 0)
    c.sdb(0x4F04, 0)
    for i in range(0x1F4):
        c.sdb(OFFERS + i, 0xEE)
    c.hooks[0x0C037] = lambda cc: cc.arg(0)
    c.call(0x3FB47, 0)
    print("1. Angebote 0x3FB47(0), Manager 0, Bewertung 0x97CE = 0, random() = untere Grenze:")
    for k, name in enumerate(KINDS):
        for p in (0, 4, 9):
            at = OFFERS + 0x64 * k + 10 * p
            raw = [c.db(at + i) for i in range(10)]
            amount = raw[0] | raw[1] << 8 | raw[2] << 16 | raw[3] << 24
            print(f"   {name:9} Partner {p}: Betrag {amount}, +4 {raw[4]:#04x} +5 {raw[5]:#04x} +6 {raw[6]:#04x}"
                  f" +7 {raw[7]:#04x} +8 {raw[8]:#04x} +9 {raw[9]:#04x}")


def screen_cursor():
    c = emu16.load(PATH)
    c.allowed = [(0x2B0C0, 0x2C400), CRT]
    c.sdb(0xA70E, 0)
    kind = 1  # Trikot: ten partners
    for p in range(10):
        at = OFFERS + 0x64 * kind + 10 * p
        for i in range(10):
            c.sdb(at + i, 0)
        c.sdb(at + 7, p)
    c.sdb(OFFERS + 0x64 * kind + 10 * 9 + 4, 1)  # partner 9: amount 0, banners/months/option set
    c.sdb(OFFERS + 0x64 * kind + 10 * 9 + 5, 12)
    c.sdb(OFFERS + 0x64 * kind + 10 * 9 + 6, 12)
    c.sdw(OFFERS + 0x64 * kind + 10 * 4, 3000)  # partner 4: amount 3000 thirds
    cs, ip = c.at(0x2B94A)
    c.push(0xFFFF)
    c.r["bp"] = c.r["sp"]
    c.r["sp"] = (c.r["sp"] - 0x40) & 0xFFFF
    c.ww(c.s["ss"], (c.r["bp"] - 0x28) & 0xFFFF, 9)
    c.wb(c.s["ss"], (c.r["bp"] - 0x33) & 0xFFFF, kind)
    c.s["cs"], c.ip = cs, ip
    c.stop_at = {0x2B988}
    try:
        c.run()
    except emu16.Stop:
        pass
    start = c.rw(c.s["ss"], (c.r["bp"] - 0x28) & 0xFFFF)
    print("2. Werbebildschirm Datei 0x2B94A–0x2B988, Trikot: Partner 9 Betrag 0 (+4/+5/+6 gesetzt), Partner 4 Betrag 3000:")
    print(f"   Cursor startet auf Partner {start} (Betrag 0 zählt als kein Angebot)")


def main():
    offers_with_rating_zero()
    screen_cursor()


if __name__ == "__main__":
    main()
