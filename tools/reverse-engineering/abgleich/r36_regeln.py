"""Rules checked against em.exe: goalie counter, play-off shoot-out score, button "Liga" of the promotion page during a match day.

Replays the original code with the emulator `abweichungen/emu16.py`; only numbers and addresses are printed (no original data).
1. 0x0A3F7: goal against the goalie on the ice – squad place +0x03 is a byte that stops at 255.
2. 0x31A0A–0x31B96 (play-off day) and 0x315E9: the result bytes DGROUP 0x5C8B after a shoot-out (0x39770–0x397B3: draw + goals,
   two marks) go to DGROUP 0xCCB2 unchanged and without marks to the meeting table 0x50283.
3. 0x3A88A(2, group, minute): the button "Liga" of 0x31CD5 returns 7, the selector then calls the league pairings 0x4E8A3 with
   the same minute; digit width DGROUP 0x374 after drawing the promotion page.
4. 0x5ACA0(0) (names of the national players at the start of a game, called by Datei 0x2A0B5): the record DGROUP 0x6AC (Germany) is
   drawn again while its club field +0x16 is 0 (no national coach); saves in the given folder: free pool players of Germany.
5. 0x31038–0x3114F (World Cup final round after the match day): the winner is decided on the sum without marks, the winner moves to
   the even place and keeps the marks on its byte.
6. 0x28A6D–0x28B95 (game setup, right click on head or crest): in mode "globe only" (button bits [bp-0x57] = 2) every row clears
   row 0 – head [bp-0x34], club [bp-0x38] and name DGROUP 0x965B – and nothing else.
Usage: python3 tools/reverse-engineering/abgleich/r36_regeln.py [em.exe [folder with *.HOK]]
"""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE.parent / "live"), str(HERE.parent / "abweichungen")]
import emu16  # noqa: E402

PATH = sys.argv[1] if len(sys.argv) > 1 else None
POOL = 0x1000
WORLD_CUP_END = 0x31152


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


def national_names(coach):
    """One free pool place (199); random answers 60 (= DGROUP 0x6AC), 60, 53 as club record."""
    c = emu16.load(PATH)
    c.allowed = [(0x5ACA0, 0x5AF50), (0x038DB, 0x03900), (0x0B830, 0x0B860)]
    clubs = 0x4000
    c.sdw(0x8253, POOL)
    c.sdw(0x8255, emu16.FAR_HEAP_SEG)
    c.sdw(0x9657, clubs)
    c.sdw(0x9659, emu16.FAR_HEAP_SEG)
    c.sdb(0x6AC, 60)
    c.sdb(0x6AD, 52)
    for i in range(200):
        c.wb(emu16.FAR_HEAP_SEG, POOL + 0x21 * i + 0x1A, 6 if i == 199 else 0)
        c.wb(emu16.FAR_HEAP_SEG, POOL + 0x21 * i + 0x1D, 0xFF)
    c.wb(emu16.FAR_HEAP_SEG, clubs + 0x3D * 60 + 0x16, coach)
    answers, drawn = iter([60, 60, 53]), []

    def rnd(cc):
        lo, hi = cc.arg(0), cc.arg(1)
        if (lo, hi) == (52, 63):
            drawn.append(next(answers))
            return drawn[-1]
        return hi
    c.hooks[0x0C037] = rnd
    c.hooks[0x5AC03] = lambda cc: (0x100, emu16.FAR_HEAP_SEG)
    name = 0x9000
    c.wb(emu16.FAR_HEAP_SEG, name, ord("N"))
    c.hooks[0x5AA34] = lambda cc: (name, emu16.FAR_HEAP_SEG)

    def copy(cc):
        for i in range(cc.arg(4)):
            cc.wb(cc.arg(3), cc.arg(2) + i, cc.rb(cc.arg(1), cc.arg(0) + i))
        return 0
    c.hooks[0x0B830] = copy
    c.hooks[0x038DB] = lambda cc: 1                      # strings differ
    c.call(0x5ACA0, 0)
    return drawn, c.rb(emu16.FAR_HEAP_SEG, POOL + 0x21 * 199 + 0x1D)


def world_cup_round(home, away):
    """Scoring loop of the final round for one pairing (records 52 and 53) with the result bytes home/away."""
    c = emu16.load(PATH)
    c.allowed = [(0x30E7B, 0x3139F)]
    for i in range(0x20):
        c.sdb(0x5D5B + i, 0xFF)
    c.sdb(0xCFFB, 0)
    c.sdb(0x5D5B, 52)
    c.sdb(0x5D5C, 53)
    c.sdb(0x5CAB, home)
    c.sdb(0x5CAC, away)
    met = []
    c.hooks[0x50283] = lambda cc: (met.append(tuple(cc.arg(i) & 0xFF for i in range(4))), 0)[1]
    c.r["bp"], c.r["sp"] = 0xF000, 0xEE00
    c.s["cs"], c.ip = c.at(0x31038)
    c.stop_at = {WORLD_CUP_END}
    try:
        c.run()
    except emu16.Stop:
        pass
    return met, (c.db(0x5D5B), c.db(0x5D5C)), (c.db(0x5CAB), c.db(0x5CAC))


def setup_right_click(bits, x, y):
    """Rows whose head/club/name the right click at (x, y) clears; all four rows are filled before."""
    c = emu16.load(PATH)
    c.allowed = [(0x28165, 0x2A0C3)]
    bp, ss = 0xF000, c.s["ss"]
    c.r["bp"], c.r["sp"], c.r["si"] = bp, 0xEE00, y
    for row in range(4):
        c.wb(ss, bp - 0x34 + row, 7)
        c.wb(ss, bp - 0x38 + row, 9)
        c.sdb(0x965B + 0x1AF * row, ord("N"))
    c.ww(ss, bp - 0x48, x)
    c.wb(ss, bp - 0x57, bits)
    c.sdw(0x5A16, 3)
    c.s["cs"], c.ip = c.at(0x28A6D)
    c.stop_at = {0x28F7D, 0x28D5F}
    try:
        c.run()
    except emu16.Stop:
        pass
    return {row + 1: tuple(name for name, cleared in (("Kopf", c.rb(ss, bp - 0x34 + row) == 0xFF),
                                                      ("Verein", c.rb(ss, bp - 0x38 + row) == 0xFF),
                                                      ("Name", c.db(0x965B + 0x1AF * row) == 0)) if cleared) for row in range(4)}


def german_pool_players(folder):
    sys.path.insert(0, str(HERE.parent / "hok"))
    import hokread
    saves = free = germans = 0
    for path in sorted(Path(folder).glob("*.HOK")):
        if path.name.startswith("EXPORT"):
            continue                                     # written by the remake
        p = hokread.Save(path).plain
        germany = p[0x746]                               # DGROUP 0x6AC
        records = [p[0x505F + 33 * i + 0x1D] for i in range(180, 200) if p[0x505F + 33 * i + 0x1A] == 6]
        if not 52 <= germany <= 63 or not records:
            continue
        saves += 1
        free += len(records)
        germans += records.count(germany)
    return saves, free, germans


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
    print("4. Nationalspieler beim Spielstart 0x5ACA0(0), Land DGROUP 0x6AC = 60, Würfe random(52, 63) und Verein +0x1D:")
    for coach in (0, 6):
        print(f"   Vereinsfeld +0x16 = {coach}: {national_names(coach)}")
    if len(sys.argv) > 2:
        print("   Stände, freie Nationalspieler (Plätze 180–199), davon Deutschland: " + str(german_pool_players(sys.argv[2])))
    print("5. WM-Endrunde, Ergebnisbytes der Paarung 52 – 53:")
    for home, away, text in ((33, 5, "2:4, Zusatzwurf 1:1"), (33, 4, "3:2, Zusatzwurf 0:2 kippt"), (34, 3, "3:2, Zusatzwurf 1:1")):
        met, places, result = world_cup_round(home, away)
        print(f"   {text}: 0x50283 {met}, Sieger/Verlierer {places}, Bytes {result}")
    print("6. Rechtsklick in der Spielvorbereitung, geleerte Felder je Zeile (alle vier Zeilen vorher gefüllt):")
    for bits, mode in ((2, "nur Weltkugel"), (3, "Fahne und Weltkugel")):
        for x, field in ((20, "Kopf"), (150, "Wappen"), (100, "Name")):
            print(f"   {mode}, {field} in Zeile 3: {setup_right_click(bits, x, 0x26 + 2 * 0x33 + 10)}")


if __name__ == "__main__":
    main()
