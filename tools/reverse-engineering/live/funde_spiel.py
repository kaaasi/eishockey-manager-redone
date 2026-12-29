"""Match calculation of a manager club without a row on the live screen, and the display switch of overtime.

Replays from the bytes of em.exe (`abweichungen/emu16.py`); everything outside the named functions is a stub. Squad places are those
of one manager record (DGROUP 0x5DC3 + 0x618 · m + 0x34 · place), teams use the club table (far pointer 0x9657, stride 0x3D).
  1. 0x0A3F7 / 0x0874D: which goalie gets the goal against (+0x03) and the minute (pool +0x1F).
  2. 0x541D9: goals and assists with four / three dressed players, and with switch 1 (penalty shootout).
  3. 0x386D1: which squad places can score with and without a row (0x52B91).
  4. 0x0A484: shot against a manager club without a goalie (DGROUP 0xDE15 + club field 0x16 = 0), club not in the row list.
  5. 0x35818: penalty with seven / eight dressed players of the lineup, the rest of the squad healthy.
  6. 0x38B8F: injury check of record 5 (national coach) without a row; insurance call 0x07089.
  7. 0x544C0 (Datei 0x549A2–0x549C0): strain limits of a squad place.
  8. 0x32AA3: DGROUP 0x5A56 after minute 60 (watched pairing level / only another pairing level).
  9. 0x30365: friendly, arguments of 0x36B5D and goal index DGROUP 0xD0BF.
Only numbers and addresses are printed (no original data).
Usage: python3 tools/reverse-engineering/live/funde_spiel.py [em.exe]
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent / "abweichungen"))
import emu16  # noqa: E402

PATH = sys.argv[1] if len(sys.argv) > 1 else None
FAR = emu16.FAR_HEAP_SEG
POOL = 0x1000
CLUBS = 0x4000
RUNTIME = (emu16.HEADER, emu16.HEADER + 0x46E * 16)
COUNT = (0x4BE17, 0x4BEBD)
GOALIE, DEFENDER, FORWARD = 0, 35, 80


def cpu(*allowed):
    c = emu16.load(PATH)
    c.allowed = [RUNTIME, COUNT, *allowed]
    c.max_steps = 5_000_000
    c.sdw(0x9657, CLUBS)
    c.sdw(0x9659, FAR)
    c.sdw(0x8253, POOL)
    c.sdw(0x8255, FAR)
    c.sdb(0x386, 1)
    return c


def place(m, i):
    return 0x5DC3 + 0x618 * m + 0x34 * i


def squad(c, m, club, players):
    """players: (role value, +0x15, dressed); pool index = 1 + 40 m + place."""
    c.sdb(0x966F + 0x1AF * m, club)
    c.wb(FAR, CLUBS + 0x3D * club + 0x16, m + 1)
    for i, (role, position, dressed) in enumerate(players):
        p, pool = place(m, i), 1 + 40 * (m % 5) + i
        c.sdb(p + 0x0F, pool)
        c.sdb(p + 0x0A, dressed)
        c.sdb(p + 0x15, position)
        c.wb(FAR, POOL + 0x21 * pool + 0x18, role)


def pool_field(c, m, i, off):
    return c.rb(FAR, POOL + 0x21 * (1 + 40 * (m % 5) + i) + off)


def goalies():
    print("1. Torhüter: Gegentor 0x0A3F7 (+0x03) und Minute 0x0874D (Pool +0x1F); Platz 0 gewechselt (+0x0A = 0), Platz 1 im Tor")
    for code, start in ((7, 10), (7, 0xFF), (6, 10)):
        c = cpu((0x0A3F7, 0x0A484), (0x0874D, 0x087F7))
        squad(c, 0, 2, [(GOALIE, 0, 0), (GOALIE, 1, 1), (GOALIE, 0, 1), (FORWARD, 0x81, 1)])
        c.sdb(0xD0C2, code)
        for i in range(4):
            c.sdb(place(0, i) + 3, start)
        c.call(0x0A3F7, 0)
        c.call(0x0874D, 2)
        print(f"   Code {code}, +0x03 = {start}: Gegentore {[c.db(place(0, i) + 3) for i in range(4)]},"
              f" Minuten {[pool_field(c, 0, i, 0x1F) for i in range(4)]}")


def scorer():
    print("2. 0x541D9(Verein, Art 1, Schalter): Zähler; Schützenwahl 0x386D1 ersetzt (Platz 1, Vorlage Platz 2), [0xE2A7] vorher 3")
    for dressed, switch in ((4, 0), (3, 0), (4, 1)):
        c = cpu((0x541D9, 0x5434C))
        squad(c, 0, 2, [(FORWARD, 0x81, int(i < dressed)) for i in range(6)])
        c.sdb(0xE2A7, 3)
        calls = []

        def pick(cc):
            calls.append(cc.arg(1) & 0xFF)
            return 1 + (cc.arg(1) & 0xFF)

        c.hooks[0x386D1] = pick
        c.call(0x541D9, 2, 1, switch)
        print(f"   {dressed} Eingesetzte, Schalter {switch}: Wahlen {len(calls)}, Tore {[c.db(place(0, i) + 3) for i in range(6)]},"
              f" Vorlagen {[pool_field(c, 0, i, 0x1F) for i in range(6)]}")


def candidates():
    print("3. 0x386D1: Plätze, die treffen können (0 Torhüter, 1–2 Reihe 1, 3–4 Reihe 3, 5 eingesetzter Reservist, 6 nicht eingesetzt)")
    for listed in (1, 0):
        hits = set()
        for i in range(7):
            c = cpu((0x386D1, 0x388F6), (0x04180, 0x041AC))
            squad(c, 0, 2, [(GOALIE, 1, 1), (FORWARD, 0x81, 1), (FORWARD, 0x81, 1), (FORWARD, 0x83, 1), (FORWARD, 0x83, 1),
                            (FORWARD, 0, 1), (FORWARD, 0x81, 0)])
            c.hooks[0x52B91] = lambda cc: listed
            draws = []

            def rnd(cc):
                draws.append(cc.arg(1))
                return i if cc.arg(1) != 3000 else 0

            c.hooks[0x0C037] = rnd
            c.call(0x386D1, 0, 0, 1)
            if draws.count(3000):
                hits.add(i)
        print(f"   {'mit' if listed else 'ohne'} Reihe: {sorted(hits)}")


def shot():
    print("4. 0x0A484, Gast schießt, alle Züge gegen ein Tor, Verein nicht in der Reihenliste:")
    for guarded in (1, 0):
        c = cpu((0x0A484, 0x0AD7A))
        squad(c, 0, 2, [(GOALIE, 1, guarded)])
        c.sdb(0xDE15 + 1, guarded)
        for row in range(5):
            c.sdw(0x233 + 2 * row, 0xFFFF)
        c.sdb(0xD0C2, 7)
        c.sdb(0x7A9, 0)
        c.hooks[0x368B1] = lambda cc: 150
        c.hooks[0x0BFD5] = lambda cc: (cc.r.__setitem__("dx", 0), 0)[1]
        c.hooks[0x35540] = lambda cc: 0
        against = []
        c.hooks[0x0A3F7] = lambda cc: against.append(cc.arg(0) & 0xFF) or 0
        c.call(0x0A484, 0, 0, 2, 3, 1, 30, 0)
        print(f"   [0xDE15 + Feld 0x16] = {guarded}: Tor des Gasts {c.db(0xA0C0)}, Gegentor beim Manager {against}")
    c = cpu((0x0A484, 0x0AD7A))
    squad(c, 0, 2, [(GOALIE, 1, 1)])
    c.sdb(0xDE15 + 1, 1)
    c.sdb(0x7A9, 0)
    for row in range(5):
        c.sdw(0x233 + 2 * row, 0xFFFF)
    c.hooks[0x368B1] = lambda cc: 150
    c.hooks[0x0BFD5] = lambda cc: (cc.r.__setitem__("dx", 0), cc.arg(2))[1]
    credited = []
    c.hooks[0x541D9] = lambda cc: credited.append(tuple(cc.arg(i) & 0xFF for i in range(3))) or 0
    c.hooks[0x35540] = lambda cc: 0
    c.call(0x0A484, 0, 0, 2, 3, 0, 30, 0)
    print(f"   Heimtor ohne Reihe: Tor {c.db(0xA0BF)}, Aufruf 0x541D9{credited}")


def penalty():
    print("5. 0x35818 mit sicherer Strafe (alle lrandom = 0), 12 weitere eingesetzte Reservisten:")
    for dressed in (7, 8):
        c = cpu((0x35818, 0x35CBE), (0x4BD35, 0x4BD7E))
        squad(c, 0, 2, [(FORWARD, 0x81, int(i < dressed)) for i in range(9)] + [(FORWARD, 0, 1)] * 12)
        c.wb(FAR, CLUBS + 0x3D * 2 + 0x32, 5)
        c.hooks[0x35540] = lambda cc: 0
        c.hooks[0x0BFD5] = lambda cc: (cc.r.__setitem__("dx", 0), 0)[1]
        c.hooks[0x378C5] = lambda cc: 100
        c.hooks[0x4BDE6] = lambda cc: (cc.r.__setitem__("dx", 0), 0)[1]
        c.call(0x35818, 2, 3, 3)
        print(f"   {dressed} Eingesetzte der Aufstellung: Feldspieler {c.rb(FAR, CLUBS + 0x3D * 2 + 0x32)},"
              f" Strafbank {c.rb(FAR, CLUBS + 0x3D * 2 + 0x33):#04x}")


def injury():
    print("6. 0x38B8F, Satz 5 (Verein 54), Paarung nicht in der Reihenliste, Wurf 0:")
    for nation, premium in ((54, 0), (0xFD, 0), (54, 1000)):
        c = cpu((0x38B8F, 0x38D96), (0x4BD35, 0x4BD7E))
        squad(c, 5, nation if nation < 0x40 else 54, [(FORWARD, 0x81, 1)] * 6)
        c.sdb(0x966F + 0x1AF * 5, nation)
        c.sdb(0x386, 0)
        c.sdb(0xA729 + 5, 1)
        c.sdw(place(5, 2) + 0x30, premium)
        asked = []
        c.hooks[0x52B91] = lambda cc: asked.append(1) or 0
        c.hooks[0x0C037] = lambda cc: 0
        c.hooks[0x378C5] = lambda cc: 2
        scenes, paid = [], []
        c.hooks[0x53C57] = lambda cc: scenes.append((cc.arg(0) & 0xFF, cc.arg(6) & 0xFF, cc.arg(7) & 0xFF)) or 0
        c.hooks[0x07089] = lambda cc: paid.append(c.db(0xA70E)) or 0
        c.call(0x38B8F, 3, 0, 54, 55, 0, 0)
        print(f"   DGROUP 0x9EDA = {nation:#x}, Prämie {premium}: Ereignis (Art, Platz, Manager) {scenes}, Versicherung für Manager {paid},"
              f" Reihenliste gefragt: {bool(asked)}")


def strain():
    print("7. 0x544C0, Datei 0x549A2–0x549C0: Belastung vorher → nachher")
    out = []
    for value in (10, 49, 50, 150, 151, 200):
        c = cpu((0x549A2, 0x549C0))
        bp = 0xF000
        c.r["bp"], c.r["sp"] = bp, bp - 0x200
        c.ww(c.s["ss"], bp - 0x1C, place(0, 0))
        c.ww(c.s["ss"], bp - 0x1A, emu16.DGROUP)
        c.sdb(place(0, 0) + 0x13, value)
        c.stop_at = {0x549C0}
        c.s["cs"], c.ip = c.at(0x549A2)
        try:
            c.run()
        except emu16.Stop:
            pass
        out.append(f"{value} → {c.db(place(0, 0) + 0x13)}")
    print("   " + ", ".join(out))


def overtime():
    print("8. 0x32AA3 nach Minute 60 (Schalter 0), DEB-Pokal und Play-off, zwei Paarungen, Verein 2 zum Zusehen markiert (Feld 0x34 Bit 7):")
    for row, mask in ((0, 1), (2, 4)):
        for scores, text in (((3, 3, 2, 1), "eigene Paarung gleich"), ((3, 1, 2, 2), "nur fremde Paarung gleich"), ((3, 1, 2, 1), "keine gleich")):
            c = cpu((0x32AA3, 0x32E23))
            c.wb(FAR, CLUBS + 0x3D * 2 + 0x34, 0x80)
            c.sdb(0xCFF8, 0)
            for i in range(32):
                c.sdb(0x5CFB + 32 * row + i, 0xFF)
            for i, club in enumerate((2, 3, 4, 5)):
                c.sdb(0x5CFB + 32 * row + i, club)
                c.sdb(0x5C4B + 32 * row + i, scores[i])
            c.sdb(0x5A56, 1)
            level = c.call(0x32AA3, mask, 4, 0, 0) & 0xFF
            print(f"   Zeile {row}, {text}: Verlängerung {level}, Anzeige 0x5A56 = {c.db(0x5A56)}")


def friendly():
    print("9. 0x30365: Argumente von 0x36B5D (Ligamaske, Pokalmaske und Wettbewerb von 0x544C0, K.-o., 0, Zeile), Code 0xD0C2, Torindex 0xD0BF vorher 2")
    c = cpu((0x30365, 0x303D9))
    c.sdb(0xD0BF, 2)
    args = []
    c.hooks[0x36B5D] = lambda cc: args.append(tuple(cc.arg(i) & 0xFF for i in range(5))) or 0
    c.call(0x30365, 54, 55)
    print(f"   {args[0]}, Code {c.db(0xD0C2):#x}, Torindex {c.db(0xD0BF)}")


if __name__ == "__main__":
    for part in (goalies, scorer, candidates, shot, penalty, injury, strain, overtime, friendly):
        part()
