#!/usr/bin/env python3
"""Gegenproben zu nachweis.py: jede eingebaute Änderung muss im erwarteten Teil rot werden, Unverändertes grün.

Aufruf: tools/umbau-nachweis/gegenproben.py [<stand>] [--probe name …] [--gamedata ordner] [--spielstaende ordner]
Der Stand (Vorgabe HEAD) wird einmal gebaut und gelaufen; je Probe wird seine Kopie im Temp-Ordner geändert, gebaut und verglichen.
Rückgabe 0, wenn jede Probe wie erwartet ausgeht.
"""
import argparse
import concurrent.futures
import os
import pathlib
import shutil
import sys
import tempfile
import time

import nachweis
from nachweis import Abbruch, Daten, Stand, TEILE, WURZEL

KERN = "src/EishockeyManager.Core/"
UI = "src/EishockeyManager.UI/Screens/"


def ersetzen(datei, alt, neu):
    """Genau eine Fundstelle ersetzen; passt der Anker nicht mehr, ist die Probe anzupassen statt still wirkungslos."""
    def tun(quelle):
        p = quelle / datei
        text = p.read_text(encoding="utf-8")
        if text.count(alt) != 1:
            raise Abbruch(f"{datei}: Anker {text.count(alt)}-mal gefunden, erwartet 1-mal: {alt!r}")
        p.write_text(text.replace(alt, neu), encoding="utf-8")
    return tun


def nichts(quelle):
    pass


def feld_umbenennen(quelle):
    n = 0
    for p in (quelle / KERN).rglob("*.cs"):
        text = p.read_text(encoding="utf-8")
        if "_tableBackupCurrentSeason" in text:
            n += 1
            p.write_text(text.replace("_tableBackupCurrentSeason", "_backupSeason"), encoding="utf-8")
    if n == 0:
        raise Abbruch("Feld _tableBackupCurrentSeason nicht gefunden.")


def verschieben(quelle):
    """Reiner Umzug: jede Core-Datei in einen Unterordner in umgekehrter Namensfolge, dazu die Mitglieder zweier Dateien in eine gelegt."""
    kern = quelle / KERN
    dateien = sorted(p for p in kern.glob("*.cs"))
    if len(dateien) < 50:
        dateien = sorted(p for p in kern.rglob("*.cs") if not {"obj", "bin"} & set(p.relative_to(kern).parts))
    for i, p in enumerate(reversed(dateien)):
        ziel = kern / f"Umzug{i // 40}" / f"{i:03d}.{p.name}"
        ziel.parent.mkdir(exist_ok=True)
        shutil.move(p, ziel)
    a, b = (next(kern.rglob(f"*.{n}")) for n in ("GameState.RecordOpponentFill.cs", "GameState.SeasonEndFlags.cs"))
    kopf_b, rumpf_b = b.read_text(encoding="utf-8").split("partial class GameState", 1)
    text = a.read_text(encoding="utf-8")
    ende = text.rstrip().rfind("}")
    mitglieder = rumpf_b[rumpf_b.index("{") + 1:rumpf_b.rstrip().rfind("}")]
    usings = "".join(z + "\n" for z in kopf_b.splitlines() if z.startswith("using ") and z not in text)
    a.write_text(usings + text[:ende] + mitglieder + "}\n", encoding="utf-8")
    b.unlink()


# Name: (Änderung, Teile die rot werden müssen, Teile die grün bleiben müssen, Teile die auch schemaunabhängig rot sein müssen)
PROBEN = {
    "unveraendert": (nichts, set(), set(TEILE), set()),
    "konstante": (ersetzen(KERN + "CupsDeb.cs", "DrawSwaps = 20;", "DrawSwaps = 21;"), {"struktur", "bilder"}, {"schema"}, {"bilder"}),
    "zufallszug": (ersetzen(KERN + "SeasonFlow.cs", "steps = RunDays();", "OriginalRandom.Next(2);\n            steps = RunDays();"),
                   {"struktur", "verlauf", "bilder"}, {"schema"}, {"verlauf", "bilder"}),
    "statischer-wert": (ersetzen(KERN + "Player.Value.cs", "BaseSalary = [2400, 1800, 990]", "BaseSalary = [1800, 2400, 990]"),
                        {"struktur", "bilder"}, {"schema"}, {"bilder"}),
    # Zwei statische Felder in vertauschter Folge, das zweite benutzt das erste: zur Laufzeit hier ohne Wirkung (Lazy), im Strukturvergleich rot.
    "statische-folge": (lambda q: (
        ersetzen(KERN + "SaveGame.cs", "    private static readonly Assembly CoreAssembly = typeof(GameState).Assembly;\n", "")(q),
        ersetzen(KERN + "SaveGame.cs", "    /// <summary>Alle von <see cref=\"GameState\"/> aus erreichbaren Typen",
                 "    private static readonly Assembly CoreAssembly = typeof(GameState).Assembly;\n\n"
                 "    /// <summary>Alle von <see cref=\"GameState\"/> aus erreichbaren Typen")(q)),
        {"struktur"}, {"schema", "verlauf", "bilder"}, set()),
    "bildpunkt": (ersetzen(UI + "Team/ContractsScreen.cs", 's.Text(mini, 7, HeaderY, "ART", h);', 's.Text(mini, 8, HeaderY, "ART", h);'),
                  {"struktur", "bilder"}, {"schema", "verlauf"}, {"bilder"}),
    # Zwei Pixel in einem Bild mit Ausnahme (Temp-Pfad), direkt unter der ausgenommenen Zeile.
    "bildpunkt-neben-ausnahme": (ersetzen(UI + "SaveLoad/SaveLoadScreen.cs", "s.HLine(77, 83, 178, Colors.White);", "s.HLine(78, 83, 178, Colors.White);"),
                                 {"struktur", "bilder"}, {"schema", "verlauf"}, {"bilder"}),
    "sichtbarkeit": (ersetzen(KERN + "GameState.TableBackup.cs", "internal bool TableBackupCurrent =>", "public bool TableBackupCurrent =>"),
                     {"struktur"}, {"schema", "verlauf", "bilder"}, set()),
    # Zustandsfeld umbenannt: voll rot (Schema, tag.ems), schemaunabhängig grün.
    "feldname": (feld_umbenennen, {"schema", "struktur", "verlauf"}, {"bilder"}, set()),
    # Reiner Umzug: nur Reihenfolgen von Anfangswerten, mit Begründungsdatei grün.
    "umzug": (verschieben, {"struktur"}, {"schema", "verlauf", "bilder"}, set()),
}


def laufen(stand):
    stand.bauen()
    with concurrent.futures.ThreadPoolExecutor(max_workers=os.cpu_count()) as pool:
        for x in stand.laufen(TEILE, pool):
            x.result()


def pruefen(name, base, head, ablage):
    _, rot, gruen, rot_unabhaengig = PROBEN[name]
    e = nachweis.vergleichen(base, head, TEILE)
    fehler = []
    if fehlt := rot - e.teile():
        fehler.append(f"nicht rot: {', '.join(sorted(fehlt))}")
    if zuviel := gruen & e.teile():
        fehler.append(f"unerwartet rot: {', '.join(sorted(zuviel))}")
    ohne = [t for t in TEILE if t != "struktur"]
    u = nachweis.vergleichen(base, head, ohne, schemaunabhaengig=True)
    if (fehlt := rot_unabhaengig - u.teile()) or (not rot_unabhaengig and u.unterschiede):
        fehler.append(f"schemaunabhängig rot: {sorted(u.teile())}, erwartet {sorted(rot_unabhaengig)}")
    if name == "umzug":
        zeilen = [z for z in e.zeilen if z.startswith("Struktur ") and any(
            z.startswith("Struktur " + art) for art in ("ANDERS", "ANFANGSWERT", "FEHLT", "NEU"))]
        folgen = [z.split("\t")[0].split(None, 2)[2] for z in e.zeilen if z.startswith("Struktur REIHENFOLGE")]
        if zeilen or not folgen:
            fehler.append(f"Umzug: {len(zeilen)} andere Strukturunterschiede, {len(folgen)} Reihenfolgen")
        datei = ablage / "begruendet.txt"
        datei.write_text("".join(f"{f}\tGegenprobe\n" for f in folgen), encoding="utf-8")
        if nachweis.vergleichen(base, head, ["struktur"], begruendet=datei).unterschiede:
            fehler.append("Umzug mit Begründungen nicht grün")
        datei.write_text(datei.read_text(encoding="utf-8") + "Methode Gibt.Es::Nicht()\tGegenprobe\n", encoding="utf-8")
        if not nachweis.vergleichen(base, head, ["struktur"], begruendet=datei).unterschiede:
            fehler.append("Begründung ohne Anlass nicht gemeldet")
    if name == "statische-folge" and not any("VERBUNDEN" in z for z in e.zeilen):
        fehler.append("Abhängigkeit der vertauschten Felder nicht genannt")
    return e, u, fehler


def main():
    ap = argparse.ArgumentParser(description="Gegenproben zu nachweis.py", allow_abbrev=False)
    ap.add_argument("stand", nargs="?", default="HEAD")
    ap.add_argument("--probe", action="append", choices=PROBEN)
    ap.add_argument("--gamedata", default=WURZEL / "gamedata")
    ap.add_argument("--spielstaende")
    a = ap.parse_args()
    ablage = pathlib.Path(tempfile.mkdtemp(prefix="umbau-gegenproben-"))
    start, schlecht = time.monotonic(), 0
    try:
        daten = Daten(a.gamedata, a.spielstaende)
        nachweis.struktur_bauen()
        base = Stand("base", ablage, daten).aus_git(a.stand)
        laufen(base)
        print(f"Stand {base.name}: gebaut und gelaufen ({time.monotonic() - start:.0f} s)", flush=True)
        for name in a.probe or PROBEN:
            beginn = time.monotonic()
            head = Stand(name, ablage, daten).aus_git(a.stand)
            PROBEN[name][0](head.quelle)
            laufen(head)
            e, u, fehler = pruefen(name, base, head, ablage)
            schlecht += bool(fehler)
            print(f"\n{'FEHLER' if fehler else 'ok':6} {name}: voll rot in [{', '.join(sorted(e.teile())) or '–'}] ({len(e.unterschiede)} Unterschiede), "
                  f"schemaunabhängig rot in [{', '.join(sorted(u.teile())) or '–'}] ({len(u.unterschiede)}); {time.monotonic() - beginn:.0f} s")
            for f in fehler:
                print(f"       {f}")
            gezeigt = set()
            for teil, text in e.unterschiede:  # je Teil der erste Unterschied
                if teil not in gezeigt:
                    gezeigt.add(teil)
                    print(f"       [{teil}] {text[:220]}")
            for z in [z for z in e.zeilen if z.startswith(("Struktur ANDERS", "Struktur ANFANGSWERT", "Struktur REIHENFOLGE"))][:6]:
                print(f"       {z[:220]}")
            sys.stdout.flush()
            shutil.rmtree(head.ordner)
    except Abbruch as fehler:
        print(f"Gegenproben gescheitert: {fehler}")
        return 2
    finally:
        shutil.rmtree(ablage, ignore_errors=True)
    print(f"\nGegenproben: {len(a.probe or PROBEN) - schlecht} von {len(a.probe or PROBEN)} wie erwartet, {time.monotonic() - start:.0f} s")
    return 1 if schlecht else 0


if __name__ == "__main__":
    sys.exit(main())
