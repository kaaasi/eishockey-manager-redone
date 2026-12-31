"""Rules checked against em.exe: goalie counter, play-off shoot-out score, button "Liga" of the promotion page during a match day.

Replays the original code with the emulator `abweichungen/emu16.py`; only numbers and addresses are printed (no original data).
1. 0x0A3F7: goal against the goalie on the ice – squad place +0x03 is a byte that stops at 255.
2. 0x31A0A–0x31B96 (play-off day) and 0x315E9: the result bytes DGROUP 0x5C8B after a shoot-out (0x39770–0x397B3: draw + goals,
   two marks) go to DGROUP 0xCCB2 unchanged and without marks to the meeting table 0x50283.
3. 0x3A88A(2, group, minute): the button "Liga" of 0x31CD5 returns 7, the selector then calls the league pairings 0x4E8A3 with
   the same minute; digit width DGROUP 0x374 after drawing the promotion page.
Usage: python3 tools/reverse-engineering/abgleich/r36_regeln.py [em.exe]
"""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE.parent / "live"), str(HERE.parent / "abweichungen")]
import emu16  # noqa: E402

PATH = sys.argv[1] if len(sys.argv) > 1 else None
POOL = 0x1000


def goalie_counter(start):
    """Two goals against the goalie of place 1 (dressed, line 5, pool role 0) with +0x03 = start."""
    c = emu16.load(PATH)
    c.allowed = [(0x0A3F7, 0x0A484)]
    c.sdb(0xD0C2, 7)
    c.sdw(0x8253, POOL)
    c.sdw(0x8255, emu16.FAR_HEAP_SEG)
    c.hooks[0x4BE17] = lambda cc: 2                     # squad size
    place = 0x5DC3 + 0x34
    for k in range(0x68):
        c.sdb(0x5DC3 + k, 0)
    c.sdb(place + 0x0A, 1)
    c.sdb(place + 0x15, 5)
    c.sdb(place + 0x0F, 1)
    c.sdb(place + 0x03, start)
    values = []
    for _ in range(2):
        c.call(0x0A3F7, 0)
        values.append(c.db(place + 0x03))
    return values


def playoff_day(home, away):
    """Play-off day after the minute loop: one pairing with result bytes home/away; the rest of the row is empty."""
    c = emu16.load(PATH)
    c.allowed = [(0x31934, 0x31BB0), (0x315E9, 0x3183C)]
    for i in range(0x20):
        c.sdb(0x5D3B + i, 0xFF)
    for i in range(14 * 5):
        c.sdb(0xCCB2 + i, 0)
    c.sdb(0xCCA3, 1)                                     # second game: no promotion round
    c.sdb(0xD0E5, 1)                                     # day not played yet
    c.sdb(0x7B0, 0)
    c.sdb(0xCFFA, 0)
    c.sdb(0x5D3B, 20)
    c.sdb(0x5D3C, 21)
    c.sdb(0xCCA4, 0)
    c.sdb(0xCCA5, 0)
    met = []

    def match_day(cc):
        c.sdb(0x5C8B, home)
        c.sdb(0x5C8C, away)
        return 0
    c.hooks[0x36B5D] = match_day
    c.hooks[0x50283] = lambda cc: (met.append(tuple(cc.arg(i) & 0xFF for i in range(4))), 0)[1]
    c.call(0x31934, 1)
    stored = (c.db(0xCCB2 + 14), c.db(0xCCB3 + 14))      # after the side swap 0x31505: guest first, marks on the first place
    return stored, met, (c.db(0xCCA4), c.db(0xCCA5))


def liga_button(group, minute):
    import drittelseiten as ds
    c, _ = ds.make(options=range(13), code=1)
    calls = []

    def promotion(cc):
        calls.append(("Aufstieg 0x31CD5", cc.arg(1) & 0xFF))
        return 7                                         # button (DGROUP 0x4DF4/0x4DF6)

    def league(cc):
        calls.append(("Ligapaarungen 0x4E8A3", tuple(cc.arg(i) & 0xFF for i in range(4))))
        return 0
    c.hooks[0x31CD5] = promotion
    c.hooks[0x4E8A3] = league
    c.call(0x3A88A, 2, group, minute)
    return calls


def digit_width():
    import aufstieg_europapokal as ae
    box = []
    base = ae.base_cpu
    ae.base_cpu = lambda: (box.append(base()), box[-1])[1]
    ae.group_screen(1, 1, 1, 1, 0x40)
    return box[-1].db(0x374)


def main():
    print("1. Gegentor 0x0A3F7, Kaderplatz +0x03 nach zwei Gegentoren:")
    for start in (10, 254, 255):
        print(f"   {start} → {goalie_counter(start)}")
    print("2. Play-off-Tag, Ergebnisbytes der Paarung (Heim mit + 30 je Marke, Gast):")
    for home, away, text in ((66, 5, "3:3, Penaltyschießen 3:2"), (65, 8, "3:3, Penaltyschießen 2:5"), (63, 3, "2:2, Zusatzwurf 1:1")):
        stored, met, wins = playoff_day(home, away)
        print(f"   {text}: DGROUP 0xCCB2 nach dem Seitentausch (Gast + Marken, Heim) {stored}, 0x50283(Heim, Gast, Tore, Gegentore) {met}, Siege Heim/Gast {wins}")
    print("3. Seitenwähler 0x3A88A(2, Gruppe + 1, Minute), Knopf „Liga“:")
    for group, minute in ((1, 20), (2, 60), (1, 0)):
        print(f"   Gruppe {group - 1}, Minute {minute}: {liga_button(group, minute)}")
    print(f"   Mindestbreite DGROUP 0x374 nach der Aufstiegsseite: {digit_width()}")


if __name__ == "__main__":
    main()
