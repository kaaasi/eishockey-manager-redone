#!/usr/bin/env python3
"""Gegenproben zu nachweis.py: jede eingebaute Änderung muss im erwarteten Teil rot werden, Unverändertes grün.

Aufruf: tools/umbau-nachweis/gegenproben.py [<stand>] [--probe name …] [--gamedata ordner] [--spielstaende ordner]
Der Stand (Vorgabe HEAD) wird einmal gebaut und gelaufen; je Probe wird seine Kopie im Temp-Ordner geändert, gebaut und verglichen.
Rückgabe 0, wenn jede Probe wie erwartet ausgeht.
"""
import argparse
import pathlib
import shutil
import sys
import tempfile
import time

import nachweis
from nachweis import Abbruch, Daten, Stand, TEILE, WURZEL

KERN = "src/EishockeyManager.Core/"
GRUNDLAGEN = "src/EishockeyManager.Basics/"
SITZUNG = "src/EishockeyManager.Session/"
UI = "src/EishockeyManager.UI/Screens/"


def ersetzen(datei, alt, neu):
    """Genau eine Fundstelle ersetzen; passt der Anker nicht mehr, ist die Probe anzupassen statt still wirkungslos."""
    def tun(quelle):
        p = quelle / datei
        if not p.is_file():
            raise Abbruch(f"{datei}: Datei der Probe fehlt, Pfad nachziehen")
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
    # Zwei Dateien des Rahmens aus Originalstand; keine darf zu einer Modulklasse gehören, sonst wechseln Mitglieder die Klasse.
    namen, kopf = ("OriginalImport.ManagerAreas.cs", "GameState.LoadQuirk.cs"), "partial class GameState\n"
    a, b = (next(kern.rglob(f"*.{n}"), None) for n in namen)
    for name, p in zip(namen, (a, b)):
        if p is None:
            raise Abbruch(f"{name}: Datei der Probe „umzug“ fehlt, andere Datei des Rahmens wählen")
        if (n := p.read_text(encoding="utf-8").count(kopf)) != 1:
            raise Abbruch(f"{name}: „{kopf.strip()}“ {n}-mal gefunden, erwartet 1-mal; andere Datei des Rahmens wählen")
    kopf_b, rumpf_b = b.read_text(encoding="utf-8").split(kopf, 1)
    text = a.read_text(encoding="utf-8")
    ende = text.rstrip().rfind("}")
    mitglieder = rumpf_b[rumpf_b.index("{") + 1:rumpf_b.rstrip().rfind("}")]
    usings = "".join(z + "\n" for z in kopf_b.splitlines() if z.startswith("using ") and z not in text)
    a.write_text(usings + text[:ende] + mitglieder + "}\n", encoding="utf-8")
    b.unlink()


# Statisches Feld für die Probe „statische-folge“.
ZUSTAND = ("    private static readonly Assembly[] StateAssemblies = "
           "[typeof(GameState).Assembly, typeof(OriginalRandom).Assembly, typeof(Formats.PlayerRole).Assembly];\n")

# Name: (Änderung, Teile die rot werden müssen, Teile die grün bleiben müssen, Teile die auch schemaunabhängig rot sein müssen)
PROBEN = {
    "unveraendert": (nichts, set(), set(TEILE), set()),
    "konstante": (ersetzen(KERN + "Wettbewerbe/CupsDeb.cs", "DrawSwaps = 20;", "DrawSwaps = 21;"), {"struktur", "bilder"}, {"schema"}, {"bilder"}),
    "zufallszug": (ersetzen(KERN + "Ablauf/GameState.HotSeat.cs", "        List<SeasonStep> steps;\n",
                            "        OriginalRandom.Next(2);\n        List<SeasonStep> steps;\n"),
                   {"struktur", "verlauf", "bilder"}, {"schema"}, {"verlauf", "bilder"}),
    "statischer-wert": (ersetzen(KERN + "Kader/Player.Value.cs", "BaseSalary = [2400, 1800, 990]", "BaseSalary = [1800, 2400, 990]"),
                        {"struktur", "bilder"}, {"schema"}, {"bilder"}),
    # Zwei statische Felder in vertauschter Folge, das zweite benutzt das erste: zur Laufzeit hier ohne Wirkung (Lazy), im Strukturvergleich rot.
    "statische-folge": (lambda q: (
        ersetzen(SITZUNG + "Spielstand/SaveGame.cs", ZUSTAND, "")(q),
        ersetzen(SITZUNG + "Spielstand/SaveGame.cs", "    /// <summary>Alle von <see cref=\"GameState\"/> aus erreichbaren Typen",
                 ZUSTAND + "\n    /// <summary>Alle von <see cref=\"GameState\"/> aus erreichbaren Typen")(q)),
        {"struktur"}, {"schema", "verlauf", "bilder"}, set()),
    "bildpunkt": (ersetzen(UI + "Team/ContractsScreen.cs", 's.Text(mini, 7, HeaderY, "ART", h);', 's.Text(mini, 8, HeaderY, "ART", h);'),
                  {"struktur", "bilder"}, {"schema", "verlauf"}, {"bilder"}),
    # Zwei Pixel in einem Bild mit Ausnahme (Temp-Pfad), direkt unter der ausgenommenen Zeile.
    "bildpunkt-neben-ausnahme": (ersetzen(UI + "SaveLoad/SaveLoadScreen.cs", "s.HLine(77, 83, 178, Colors.White);", "s.HLine(78, 83, 178, Colors.White);"),
                                 {"struktur", "bilder"}, {"schema", "verlauf"}, {"bilder"}),
    "sichtbarkeit": (ersetzen(KERN + "Wettbewerbe/MatchDayTables.cs", "internal bool TableBackupCurrent =>", "public bool TableBackupCurrent =>"),
                     {"struktur"}, {"schema", "verlauf", "bilder"}, set()),
    # Zustandsfeld umbenannt: voll rot (Schema, tag.ems), schemaunabhängig grün.
    "feldname": (feld_umbenennen, {"schema", "struktur", "verlauf"}, {"bilder"}, set()),
    # Reiner Umzug: nur Reihenfolgen von Anfangswerten, mit Begründungsdatei grün.
    "umzug": (verschieben, {"struktur"}, {"schema", "verlauf", "bilder"}, set()),
}


# ---- Einzelproben: eigene Aufbauten statt eines ganzen Laufs. Jede gibt (Fehler, Berichtszeilen) zurück. -------------------------

def nachweis_aufruf(stand, *argumente):
    return nachweis.ausfuehren([sys.executable, nachweis.HIER / "nachweis.py", stand, stand, *argumente], WURZEL, erlaubt=(0, 1, 2, 3))


def probe_originaldaten(stand, daten, ablage):
    """Fehlende oder veränderte Originaldaten und Spielstände: Rückgabe 2, auch wenn das Spiel einen Ersatz hätte."""
    def fehlt(p):
        p.unlink()

    def anders(p):
        inhalt = bytearray(p.read_bytes())
        inhalt[len(inhalt) // 2] ^= 1
        p.write_bytes(inhalt)

    fehler, bericht = [], []
    for datei, tun in (("gamedata/kb/21.vga", fehlt), ("gamedata/kb/21.vga", anders), ("spielstaende/FILE46.HOK", fehlt), ("spielstaende/FILE46.HOK", anders)):
        original = ablage / "original"
        shutil.copytree(daten.gamedata, original / "gamedata")
        shutil.copy(daten.gamedata.parent / "SHA256SUMS", original)
        shutil.copytree(daten.spielstaende / "verlauf", original / "spielstaende/verlauf")
        for p in daten.spielstaende.glob("*.HOK"):
            shutil.copy(p, original / "spielstaende")
        tun(original / datei)
        r = nachweis_aufruf(stand, "--nur", "schema", "--gamedata", original / "gamedata", "--spielstaende", original / "spielstaende")
        name = f"{datei} {tun.__name__}"
        bericht.append(f"{name}: Rückgabe {r.returncode}; {r.stdout.splitlines()[0]}")
        if r.returncode != 2 or pathlib.Path(datei).name not in r.stdout:
            fehler.append(f"{name}: Rückgabe {r.returncode}, erwartet 2 mit Dateiname")
        shutil.rmtree(original)
    return fehler, bericht


def kleine_assembly(ablage, name, quelltext, ressource="a"):
    ordner = ablage / "klein" / name
    ordner.mkdir(parents=True)
    (ordner / "Klein.csproj").write_text(
        '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>'
        '<ItemGroup><EmbeddedResource Include="r.txt" LogicalName="R" /></ItemGroup></Project>', encoding="utf-8")
    (ordner / "r.txt").write_text(ressource, encoding="utf-8")
    (ordner / "Klein.cs").write_text(quelltext, encoding="utf-8")
    nachweis.ausfuehren(["dotnet", "build", ordner, "-c", "Release", "-nologo", "-v", "q"], ordner, nachweis.umgebung())
    return ordner / "bin/Release/net10.0/Klein.dll"


def struktur(base, head, *begruendet):
    return nachweis.ausfuehren(["dotnet", nachweis.STRUKTUR, "vergleich", base, head, *begruendet], env=nachweis.umgebung(), erlaubt=(0, 1))


def probe_begruendung(stand, daten, ablage):
    """Eine Begründung gilt nur für die Folge in Base und Head, für die sie geschrieben ist."""
    felder = {"S0": "S0 = 1", "S1": "S1 = S0 + 1", "S2": "S2 = System.Environment.ProcessorCount"}
    dll = {folge: kleine_assembly(ablage, folge.replace(" ", ""), "public static class K { " + " ".join(
        f"public static readonly int {felder[f]};" for f in folge.split()) + " }") for folge in ("S0 S1 S2", "S2 S0 S1", "S2 S1 S0", "S0 S2 S1")}
    r = struktur(dll["S0 S1 S2"], dll["S2 S0 S1"])
    schluessel = [z.split("\t")[0].split(None, 1)[1] for z in r.stdout.splitlines() if z.startswith("REIHENFOLGE")]
    datei = ablage / "klein" / "begruendet.txt"
    datei.write_text("".join(f"{s}\tS2 ist unabhängig\n" for s in schluessel), encoding="utf-8")
    fehler, bericht = [], []
    if r.returncode != 1 or len(schluessel) != 1:
        fehler.append("umgestellte Folge ohne Begründung nicht rot")
    for base, head, soll in (("S0 S1 S2", "S2 S0 S1", 0), ("S0 S1 S2", "S2 S1 S0", 1), ("S0 S2 S1", "S2 S0 S1", 1)):
        r = struktur(dll[base], dll[head], datei)
        bericht.append(f"Begründung für S0 S1 S2 → S2 S0 S1, verglichen {base} → {head}: Rückgabe {r.returncode}")
        if r.returncode != soll:
            fehler.append(f"{base} → {head}: Rückgabe {r.returncode}, erwartet {soll}")
    return fehler, bericht


INFO_ZEILE = 'InfoText(s, 167 - mini.Measure("SPIELSTAND:" + _infoPath) / 2, 77, "SPIELSTAND:" + _infoPath, Colors.White);'


def probe_temp_zeile(stand, daten, ablage):
    """Die Zeile mit dem Temp-Pfad: nur der zufällige Name darf abweichen, nicht Farbe, Text, Lage oder das Vorhandensein."""
    datei, bild = UI + "SaveLoad/SaveLoadScreen.cs", "speichern-original/03_infofeld.png"
    s = Stand("temp-zeile", ablage, daten).aus_git(stand)
    quelltext = (s.quelle / datei).read_text(encoding="utf-8")

    def bilder(name, neu):
        (s.quelle / datei).write_text(quelltext, encoding="utf-8")
        if neu is not None:
            ersetzen(datei, INFO_ZEILE, neu)(s.quelle)
        s.bauen()
        s.emtool("screens", daten.gamedata_kopie, s.ordner / name, "speichern-original")
        return s.ordner / name / bild

    base = bilder("base", None)
    fehler, bericht = [], []
    for name, neu, rot in (("unverändert", None, False),
                           ("Farbe", INFO_ZEILE.replace("Colors.White", "1"), True),
                           ("Text", INFO_ZEILE.replace('77, "SPIELSTAND:"', '77, "SPIELSTNAD:"'), True),
                           ("1 Pixel rechts", INFO_ZEILE.replace("167 -", "168 -"), True),
                           ("1 Pixel tiefer", INFO_ZEILE.replace("/ 2, 77,", "/ 2, 78,"), True),
                           ("fehlt", "", True)):
        befund = nachweis.bild_vergleichen(base, bilder(name, neu), **nachweis.temp_ausnahme(daten, bild))
        bericht.append(f"{name}: {befund or 'kein Unterschied'}")
        if bool(befund) != rot:
            fehler.append(f"Mutation „{name}“ {'nicht rot' if rot else 'unerwartet rot'}")
    shutil.rmtree(s.ordner)
    return fehler, bericht


def probe_metadaten(stand, daten, ablage):
    """Inhalt eingebetteter Ressourcen, MarshalAs und Abhängigkeiten über den statischen Konstruktor eines anderen Typs."""
    import_ = ('public static class K {{ [System.Runtime.InteropServices.DllImport("x")] public static extern void F('
               '[System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.{})] string s); }}')
    typen = "public static class X1 {{ {} }} public static class X2 {{ public static readonly int W = X1.Z; }}"
    v, z = "public static readonly int V = X2.W;", "public static readonly int Z = System.Environment.ProcessorCount;"
    faelle = (
        ("gleich", kleine_assembly(ablage, "m0", import_.format("LPWStr")), kleine_assembly(ablage, "m1", import_.format("LPWStr")), 0, ""),
        ("Ressource", ablage / "klein/m0/bin/Release/net10.0/Klein.dll", kleine_assembly(ablage, "m2", import_.format("LPWStr"), "b"), 1, "Ressource R"),
        ("MarshalAs", ablage / "klein/m0/bin/Release/net10.0/Klein.dll", kleine_assembly(ablage, "m3", import_.format("LPStr")), 1, "MarshalAs"),
        ("statischer Konstruktor", kleine_assembly(ablage, "c0", typen.format(v + z)), kleine_assembly(ablage, "c1", typen.format(z + v)), 1, "VERBUNDEN: V benutzt Z"),
    )
    fehler, bericht = [], []
    for name, a, b, soll, text in faelle:
        r = struktur(a, b)
        bericht.append(f"{name}: Rückgabe {r.returncode}")
        if r.returncode != soll or text not in r.stdout:
            fehler.append(f"{name}: Rückgabe {r.returncode}, erwartet {soll}{f' mit „{text}“' if text else ''}")
    return fehler, bericht


def probe_umfang(stand, daten, ablage):
    """Audio und jedes Projekt des Kerns werden verglichen; eine Änderung in Desktop bleibt grün, das Ergebnis nennt sie aber."""
    base = Stand("umfang-base", ablage, daten).aus_git(stand)
    base.bauen()
    fehler, bericht = [], []
    for name, datei, alt, neu, rot in (
            ("Desktop", "src/EishockeyManager.Desktop/DesktopGame.cs", "DefaultScale = 3;", "DefaultScale = 4;", None),
            ("Audio", "src/EishockeyManager.Audio/AudioMixer.cs", "MaxVolume = 10;", "MaxVolume = 11;", "EishockeyManager.Audio"),
            ("Grundlagen", GRUNDLAGEN + "Zufall/DayCounter.cs", "=> day + 1;", "=> day + 2;", "EishockeyManager.Core"),
            ("Sitzung", SITZUNG + "Spielstand/SaveGame.cs", 'FileExtension = ".ems";', 'FileExtension = ".emt";', "EishockeyManager.Core")):
        head = Stand("umfang-head", ablage, daten).aus_git(stand)
        ersetzen(datei, alt, neu)(head.quelle)
        head.bauen()
        e = nachweis.vergleichen(base, head, ["struktur"])
        hinweis = next((z for z in e.zeilen if z.startswith("Hinweis")), "kein Hinweis")
        rote = [text.split(":")[0] for _, text in e.unterschiede]
        bericht.append(f"{name}: rot in [{', '.join(rote) or '–'}]; {hinweis}")
        if (rot not in rote) if rot else rote:
            fehler.append(f"{name}: rot in {rote}, erwartet {rot or 'nichts'}")
        if ("EishockeyManager.Desktop" in hinweis) != (name == "Desktop"):
            fehler.append(f"{name}: {hinweis}")
        shutil.rmtree(head.ordner)
    shutil.rmtree(base.ordner)
    return fehler, bericht


EINZELPROBEN = {
    "originaldaten": probe_originaldaten,
    "begruendung": probe_begruendung,
    "temp-zeile": probe_temp_zeile,
    "metadaten": probe_metadaten,
    "umfang": probe_umfang,
}


def laufen(stand):
    stand.bauen()
    nachweis.alle(stand, teile=TEILE)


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
    ap.add_argument("--probe", action="append", choices=[*EINZELPROBEN, *PROBEN])
    ap.add_argument("--gamedata", default=WURZEL / "gamedata")
    ap.add_argument("--spielstaende")
    a = ap.parse_args()
    ablage = pathlib.Path(tempfile.mkdtemp(prefix="umbau-gegenproben-"))
    start, schlecht = time.monotonic(), 0
    try:
        daten = Daten(a.gamedata, a.spielstaende)
        nachweis.struktur_bauen()
        namen = a.probe or [*EINZELPROBEN, *PROBEN]
        base = Stand("base", ablage, daten).aus_git(a.stand)
        print(f"Stand {base.name}", flush=True)
        for name in [n for n in namen if n in EINZELPROBEN]:
            beginn = time.monotonic()
            fehler, bericht = EINZELPROBEN[name](base.name, daten, ablage)
            schlecht += bool(fehler)
            print(f"\n{'FEHLER' if fehler else 'ok':6} {name}; {time.monotonic() - beginn:.0f} s")
            for z in fehler + [f"  {b}" for b in bericht]:
                print(f"       {z[:220]}")
            sys.stdout.flush()
        voll = [n for n in namen if n in PROBEN]
        if voll:
            beginn = time.monotonic()
            laufen(base)
            print(f"\nStand gebaut und gelaufen ({time.monotonic() - beginn:.0f} s)", flush=True)
        for name in voll:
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
    print(f"\nGegenproben: {len(namen) - schlecht} von {len(namen)} wie erwartet, {time.monotonic() - start:.0f} s")
    return 1 if schlecht else 0


if __name__ == "__main__":
    sys.exit(main())
