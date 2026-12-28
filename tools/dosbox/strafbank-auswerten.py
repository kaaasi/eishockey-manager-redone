"""Wertet strafbank_lauf<n>.tsv (tools/dosbox/strafbank.ps1) aus: Strafen, gleichzeitige Strafen und stehengebliebene Einträge.

Aufruf: py -3 tools/dosbox/strafbank-auswerten.py <datei oder Ordner> …   (Ordner: alle strafbank_lauf*.tsv darunter)

Je Datei und Manager:
  Strafen          Feldspieler neu eingetragen (Kaderplatz +0x09 Bit 0 gesetzt, em.exe Datei 0x35BFD–0x35C0C)
  gleichzeitig     Zeitpunkte, ab denen beide Plätze laufen (Verein +0x33, beide Halbbytes ≠ 0) und beide Sätze einen Spieler tragen
  stehengeblieben  Satz von Platz 1 trägt einen Spieler, obwohl auf Platz 1 keine Strafe läuft
  Tagesende        Schleife 0x550DE–0x55194 leert stehengebliebene Sätze; „WIRKT“, wenn der Spieler davor nicht den Zustand hatte,
                   den sie schreibt (+0x0A = Satz +1, +0x09 Bit 0 = 0, +0x0D = 0)
Die Spielphase endet mit dem Leeren durch das Tagesende; Laden und Sichern (verschlüsselter Kader) liegen außerhalb.
"""
import pathlib
import re
import sys

SPLIT_MS = 5  # Abstand zweier Zeilen, die zum selben Durchgang der Tagesende-Schleife gehören
CHANGE = re.compile(r"m(\d)p(\d+) pool=(\d+) 09=(\w\w)>(\w\w) 0A=(\d+)>(\d+) 0D=(\d+)>(\d+)")


def box(cell):
    a, b, club = cell.split("/", 2)
    state = None if club == "--" else int(club.split()[1], 16)
    return [int(x, 16) for x in a.split()], [int(x, 16) for x in b.split()], state


def text(v):
    return "+0x09={0:02X} +0x0A={1} +0x0D={2}".format(*v)


def evaluate(path):
    lines = path.read_text(encoding="utf-8-sig").splitlines()
    rows = [l.split("\t") for l in lines if l and l[0].isdigit()]
    out, squad, prev = [], {}, [None] * 4
    last = {}  # letzte Änderung eines stehengebliebenen Spielers: (ms, Zustand davor)
    count = [dict(strafen=0, doppelt=0, stehen=0, tagesende=0, wirkt=0) for _ in range(4)]
    for r in rows:
        ms, before = int(r[0]), {}
        entered = [0] * 4
        for m, p, pool, a9, b9, aa, ba, ad, bd in CHANGE.findall(r[7] if len(r) > 7 else ""):
            key = int(m), int(p)
            before[key] = (int(a9, 16), int(aa), int(ad))
            squad[key] = (int(b9, 16), int(ba), int(bd), int(pool))
            if not int(a9, 16) & 1 and int(b9, 16) & 1 and int(bd) in (2, 5):
                entered[key[0]] += 1
        for m in range(4):
            s0, s1, state = box(r[3 + m])
            old, prev[m] = prev[m], (s0, s1, state)
            if state is None or old is None or old[2] is None:
                continue
            c = count[m]
            c["strafen"] += entered[m]
            both = lambda b: b[2] & 7 and b[2] >> 4 & 7 and b[0][2] and b[1][2]
            if both(prev[m]) and not both(old):
                c["doppelt"] += 1
                out.append(f"  {ms:7d} ms  M{m}: zwei Strafen, Kaderplätze {s0[2] - 1} und {s1[2] - 1}")
            stale = lambda b: b[1][2] and not b[2] >> 4 & 7
            if stale(prev[m]) and not (stale(old) and old[1][2] == s1[2]):
                c["stehen"] += 1
                out.append(f"  {ms:7d} ms  M{m}: Platz 1 läuft nicht mehr, Kaderplatz {s1[2] - 1} bleibt eingetragen")
            if stale(old):
                key = m, old[1][2] - 1
                if s1[2] == old[1][2] and key in before:
                    last[key] = ms, before[key]
                if s1[2] == old[1][2] and key in before and squad[key][0] & 1 == 0 and before[key][0] & 1 == 0:
                    out.append(f"  {ms:7d} ms  M{m}: eingetragener Kaderplatz {key[1]} ändert sich: {text(before[key])} → {text(squad[key])}")
                if not s1[2]:
                    was = before.get(key, squad.get(key, (0, 0, 0))[:3])
                    want = (was[0] & 0xFE, old[1][1], 0)
                    # Die Schleife schreibt den Kaderplatz vor dem Satz; der Leser kann beides getrennt sehen.
                    if key not in before and key in last and ms - last[key][0] <= SPLIT_MS and was == want:
                        was = last[key][1]
                    c["tagesende"] += 1
                    if was != want:
                        c["wirkt"] += 1
                    out.append(f"  {ms:7d} ms  M{m}: Tagesende leert Platz 1 (Kaderplatz {key[1]}), vorher {text(was)}"
                               + (f" → {text(squad.get(key, want))}  WIRKT" if was != want else ", ohne Wirkung"))
    print(path)
    for m, c in enumerate(count):
        if any(c.values()):
            print("  M{}: {strafen} Strafen, {doppelt}× gleichzeitig, {stehen}× stehengeblieben, {tagesende}× am Tagesende geleert, davon {wirkt} mit Wirkung".format(m, **c))
    print("\n".join(out))
    return count


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    files = []
    for a in map(pathlib.Path, sys.argv[1:]):
        files += sorted(a.rglob("strafbank_lauf*.tsv")) if a.is_dir() else [a]
    if not files:
        sys.exit(__doc__)
    total = dict(strafen=0, doppelt=0, stehen=0, tagesende=0, wirkt=0)
    for f in files:
        for c in evaluate(f):
            for k in total:
                total[k] += c[k]
    print("Summe über {} Dateien: {}".format(len(files), ", ".join(f"{k} {v}" for k, v in total.items())))


main()
