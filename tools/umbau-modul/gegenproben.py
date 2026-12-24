#!/usr/bin/env python3
"""Gegenproben zum Umbauwerkzeug: Abbruch ohne geschriebene Datei, Meldung jeder Namensnennung. Beschreibung: README.md"""
import argparse
import pathlib
import shutil
import subprocess
import sys
import tempfile

HIER = pathlib.Path(__file__).resolve().parent
WURZEL = HIER.parent.parent
WERKZEUG = HIER / "werkzeug"
MODUL = "Finanzen"
# Letzter Stand, in dem die Module der Proben (Finanzen, Nationalmannschaft, Saison) noch in GameState stehen.
STAND = "2d20e2e2dc3fca820d4ecf389d97bfc418b448de"
TESTDATEI = "tests/EishockeyManager.Core.Tests/UmbauGegenprobe.cs"
KERN = "src/EishockeyManager.Core"

# Testdateien mit Reflexion über Parameter, Variable oder nameof, die das Werkzeug der Probe nicht meldete; je Datei ein Modul,
# von dem sie ein Mitglied nennt.
UEBERSEHEN = {
    "Nationalmannschaft": ["tests/EishockeyManager.Core.Tests/Day/DayZeroAndTurnTests.cs"],
    "Finanzen": ["tests/EishockeyManager.Core.Tests/Finance/BoardContractConstructionTests.cs",
                 "tests/EishockeyManager.Core.Tests/TagesabschlussStadionTests.cs",
                 "tests/EishockeyManager.Core.Tests/TagesabschlussTests.cs"],
    "Saison": ["tests/EishockeyManager.Core.Tests/Match/MatchRulesTests.cs"],
}


def git(ort, *args):
    return subprocess.run(["git", "-C", str(ort), *args], check=True, capture_output=True, text=True).stdout


def lauf(kopie, modul, schreiben=False):
    programm = WERKZEUG / "bin/Release/net10.0/umbau-modul"
    p = subprocess.run([str(programm), modul, str(kopie), *(["--schreiben"] if schreiben else [])], capture_output=True, text=True)
    return p.returncode, p.stdout + p.stderr


def quelle(rumpf):
    return ("using EishockeyManager.Core;\n\nnamespace EishockeyManager.Core.Tests;\n\n"
            f"internal static class UmbauGegenprobe\n{{\n{rumpf}\n}}\n")


def kern(klasse, rumpf):
    return f"namespace EishockeyManager.Core;\n\npublic sealed partial class {klasse}\n{{\n{rumpf}\n}}\n"


def zuruecksetzen(kopie):
    git(kopie, "checkout", "-q", "--", ".")
    git(kopie, "clean", "-fdq", "--", "src", "tests", "tools")


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--stand", default=STAND)
    stand = parser.parse_args().stand
    subprocess.run(["dotnet", "build", str(WERKZEUG), "-c", "Release", "-nologo", "-v", "q"], check=True)
    ablage = pathlib.Path(tempfile.mkdtemp(prefix="umbau-modul-"))
    kopie = ablage / "stand"
    fehler = []

    def pruefe(name, gut, ausgabe):
        print(f"{'ok ' if gut else 'ROT'} {name}", flush=True)
        if not gut:
            fehler.append(name)
            print("\n".join("    " + z for z in ausgabe.strip().splitlines()[-12:]))

    try:
        git(WURZEL, "worktree", "add", "--detach", str(kopie), stand)
        datei = kopie / TESTDATEI
        name = "ManagerLoanNet"

        def abbruch(titel, rumpf, grund):
            datei.write_text(quelle(rumpf), encoding="utf-8")
            vorher = git(kopie, "status", "--porcelain", "-uall")
            code, ausgabe = lauf(kopie, MODUL, schreiben=True)
            nachher = git(kopie, "status", "--porcelain", "-uall")
            pruefe(titel, code == 2 and grund in ausgabe and vorher == nachher, ausgabe)
            datei.unlink()

        abbruch("Übersetzungsfehler: Abbruch, nichts geschrieben", "    private static readonly int Wert = \"Text\";", "baut nicht")
        abbruch("nicht auflösbarer Name: Abbruch, nichts geschrieben",
                f"    /// <summary>Siehe <see cref=\"Club.{name}\"/>.</summary>\n    internal const int Wert = 1;", "nicht aufgelöste Namen")

        rumpf = "\n".join([
            f"    private const string Variable = \"{name}\";",
            f"    internal static object? Parameter(GameState game) => Aufruf(game, \"{name}\");",
            f"    internal static object? Nameof(GameState game) => Aufruf(game, nameof(GameState.{name}));",
            f"    // Kommentartext: GameState.{name} bleibt stehen",
            "    internal static object? Ueber(GameState game) => Aufruf(game, Variable);",
            "    private static object? Aufruf(GameState game, string name) => typeof(GameState).GetMethod(name)?.Name + game.Season;",
        ])
        datei.write_text(quelle(rumpf), encoding="utf-8")
        anfang = 7  # erste Zeile des Rumpfs
        _, ausgabe = lauf(kopie, MODUL)
        zeilen = ausgabe.splitlines()
        for titel, art, zeile in [("Zeichenkette in einer Variablen", "Zeichenkette", anfang), ("Zeichenkette als Parameter", "Zeichenkette", anfang + 1),
                                  ("nameof als Parameter", "nameof", anfang + 2), ("Kommentartext", "Kommentar", anfang + 3)]:
            pruefe(f"{titel}: gemeldet", any(z.startswith(f"HAND {art}: {TESTDATEI}:{zeile}:") for z in zeilen), ausgabe)
        datei.unlink()

        # Verweis auf ein Mitglied eines verschachtelten Typs, der mit umzieht: von außen und aus einem Teil, der im Rahmen bleibt.
        typ = kopie / KERN / MODUL / "UmbauGegenprobeTyp.cs"
        rahmen = kopie / KERN / "Ablauf/UmbauGegenprobeRahmen.cs"
        typ.write_text(kern("GameState", "    internal enum ProbeTyp { Wert }"), encoding="utf-8")
        rahmen.write_text(kern("GameState", "    /// <summary><see cref=\"ProbeTyp.Wert\"/></summary>\n    internal const int ProbeWert = 1;"),
                          encoding="utf-8")
        datei.write_text(quelle("    /// <summary><see cref=\"GameState.ProbeTyp.Wert\"/>, <see cref=\"GameState.ProbeTyp\"/></summary>\n"
                                "    internal const int Wert = 1;"), encoding="utf-8")
        _, ausgabe = lauf(kopie, MODUL, schreiben=True)
        pruefe("Verweis auf verschachtelten Typ: umgestellt",
               'cref="FinanceModule.ProbeTyp.Wert"' in datei.read_text(encoding="utf-8")
               and 'cref="FinanceModule.ProbeTyp"' in datei.read_text(encoding="utf-8")
               and 'cref="FinanceModule.ProbeTyp.Wert"' in rahmen.read_text(encoding="utf-8")
               and "ins Leere" not in ausgabe, ausgabe)
        zuruecksetzen(kopie)

        for modul, dateien in UEBERSEHEN.items():
            # Tote Kommentarverweise im Stand brechen den Lauf ab; die Meldungen stehen trotzdem in der Ausgabe.
            _, ausgabe = lauf(kopie, modul)
            for d in dateien:
                gemeldet = [z for z in ausgabe.splitlines() if z.startswith(("HAND Zeichenkette", "HAND nameof")) and f" {d}:" in z]
                pruefe(f"{pathlib.Path(d).name} ({modul}): gemeldet", len(gemeldet) > 0, ausgabe)
    finally:
        subprocess.run(["git", "-C", str(WURZEL), "worktree", "remove", "--force", str(kopie)], capture_output=True)
        shutil.rmtree(ablage, ignore_errors=True)
    print(f"{len(fehler)} Gegenproben fehlgeschlagen." if fehler else "Alle Gegenproben wie erwartet.")
    return 1 if fehler else 0


if __name__ == "__main__":
    sys.exit(main())
