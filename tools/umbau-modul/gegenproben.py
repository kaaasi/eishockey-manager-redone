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
# Letzter Stand, in dem der Originalstand (Import, Export, Restfelder) ganz in GameState steht, die acht Module aber schon Klassen sind.
STAND_UMZUG = "be1541b92ec7703363e3f5fa82f7482b81644bb3"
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


def lauf(kopie, modul, *schalter, schreiben=False):
    programm = WERKZEUG / "bin/Release/net10.0/umbau-modul"
    p = subprocess.run([str(programm), modul, str(kopie), *schalter, *(["--schreiben"] if schreiben else [])], capture_output=True, text=True)
    return p.returncode, p.stdout + p.stderr


def quelle(rumpf):
    return ("using EishockeyManager.Core;\n\nnamespace EishockeyManager.Core.Tests;\n\n"
            f"internal static class UmbauGegenprobe\n{{\n{rumpf}\n}}\n")


def kern(klasse, rumpf):
    return f"namespace EishockeyManager.Core;\n\npublic sealed partial class {klasse}\n{{\n{rumpf}\n}}\n"


def zuruecksetzen(kopie):
    git(kopie, "checkout", "-q", "--", ".")
    git(kopie, "clean", "-fdq", "--", "src", "tests", "tools")


def proben_herausloesen(kopie, pruefe):
    """Modul aus dem Rahmen herauslösen."""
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


def proben_umzug(kopie, pruefe):
    """Umzug in eine bestehende Klasse, geprüft an NationalTeamResidue.cs (alle Mitglieder Nationalmannschaft)."""
    modul, datei = "Nationalmannschaft", kopie / KERN / "Originalstand/NationalTeamResidue.cs"
    nachtraege = kopie / "tools/umbau-modul/zuordnung.csv"
    probe_modul = kopie / KERN / modul / "UmbauGegenprobeModul.cs"
    probe_teil = kopie / KERN / "Originalstand/UmbauGegenprobeTeil.cs"
    probe_rahmen = kopie / KERN / "Ablauf/UmbauGegenprobeRahmen.cs"
    inventur = [z.split(";") for z in (kopie / "docs/analyse/p5-module.csv").read_text(encoding="utf-8").splitlines()[1:]]
    alle = sorted({z[3] for z in inventur if z[0] == "Originalstand" and z[2] == "GameState" and not z[3].startswith("(")})
    neu = ["KeepUnplayedDraw", "WriteMessageText", "ClearPoolNameResidue", "ClearSeasonChangeResidue", "MoveRecordFill", "RecordFillClubs",
           "ApplyPoolIdentity", "WriteBeforeFirstSlot"]  # nach der Inventur entstanden
    text = datei.read_text(encoding="utf-8")

    def zuordnen(eintraege):
        nachtraege.write_text("Mitglied;Ziel;Grund\n" + "".join(f"{m};{ziel};Probe\n" for m, ziel in eintraege), encoding="utf-8")

    def abbruch(titel, grund):
        vorher = git(kopie, "diff") + git(kopie, "status", "--porcelain", "-uall")
        code, ausgabe = lauf(kopie, modul, "--umzug", schreiben=True)
        nachher = git(kopie, "diff") + git(kopie, "status", "--porcelain", "-uall")
        pruefe(titel, code == 2 and grund in ausgabe and vorher == nachher, ausgabe)

    abbruch("Umzug, Mitglied ohne Zuordnung: Abbruch, nichts geschrieben", "ohne Zuordnung")
    zuordnen([(m, "Rahmen") for m in neu])
    abbruch("Umzug, Teil mit zwei Zielen: Abbruch, nichts geschrieben", "mit mehreren Zielen")

    zuordnen([(m, "Rahmen") for m in neu + [m for m in alle if m not in text]]
             + [(m, modul) for m in ("ProbeEigen", "ProbeVerdeckt", "ProbeSelbst", "ProbeFremd", "ProbeRahmen")])
    probe_modul.write_text(kern("NationalModule", "    internal int FriendlyResidue => 0;"), encoding="utf-8")
    abbruch("Umzug auf vergebenen Namen: Abbruch, nichts geschrieben", "NationalModule.FriendlyResidue gibt es schon")

    probe_modul.write_text(kern("NationalModule", "\n".join([
        "    internal FriendlyMatch? ProbeDirekt(int i) => _game.FriendlyResidue(i);",
        "    internal FriendlyMatch? ProbeHinterVariable(int i)", "    {", "        System.Func<int, FriendlyMatch?> FriendlyResidue = _ => null;",
        "        return FriendlyResidue(i) ?? _game.FriendlyResidue(i);", "    }"])), encoding="utf-8")
    probe_teil.write_text(kern("GameState", "\n".join([
        "    private bool ProbeEigen() => National.WorldOnly;",
        "    internal bool ProbeVerdeckt(bool WorldOnly) => WorldOnly || National.WorldOnly;",
        "    internal NationalModule ProbeSelbst() => National;",
        "    internal bool ProbeFremd(GameState other) => other.National.WorldOnly;",
        "    internal int ProbeRahmen() => Season;"])), encoding="utf-8")
    probe_rahmen.write_text(kern("GameState", "    internal bool ProbeAufruf() => ProbeEigen();"), encoding="utf-8")
    code, ausgabe = lauf(kopie, modul, "--umzug", schreiben=True)
    ergebnis = "\n".join(p.read_text(encoding="utf-8") for p in (probe_modul, probe_teil, probe_rahmen, datei))
    for titel, zeile in [("Modul ruft Umgezogenes ohne Rahmen", "ProbeDirekt(int i) => FriendlyResidue(i);"),
                         ("verdeckter Name im Modul mit this", "return FriendlyResidue(i) ?? this.FriendlyResidue(i);"),
                         ("Umgezogenes ruft das eigene Modul direkt, Sichtbarkeit geöffnet", "internal bool ProbeEigen() => WorldOnly;"),
                         ("verdeckter Name im Umgezogenen mit this", "=> WorldOnly || this.WorldOnly;"),
                         ("Modul selbst wird this", "ProbeSelbst() => this;"),
                         ("Modul eines anderen Spielstands bleibt", "=> other.National.WorldOnly;"),
                         ("Rahmen über _game", "ProbeRahmen() => _game.Season;"),
                         ("Rahmen ruft über das Modul", "ProbeAufruf() => National.ProbeEigen();"),
                         ("Klassenkopf der Datei", "partial class NationalModule")]:
        pruefe(f"Umzug, {titel}", zeile in ergebnis, ausgabe)
    p = subprocess.run([str(WERKZEUG / "bin/Release/net10.0/umbau-modul"), "--schliessbar", str(kopie)], capture_output=True, text=True)
    pruefe("Schließbar: nur in der eigenen Klasse benutzt ja, vom Rahmen benutzt nein",
           "NationalModule.ProbeSelbst:" in p.stdout and "NationalModule.ProbeEigen:" not in p.stdout, p.stdout + p.stderr)
    rest = (kopie / KERN / "Ablauf/GameModule.cs")
    pruefe("Umzug: Ergebnis übersetzt, GameModule.cs unverändert", code == 0 and not git(kopie, "diff", "--", str(rest)), ausgabe)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--stand", default=STAND)
    parser.add_argument("--nur-umzug", action="store_true", help="nur die Proben zum Umzug in eine bestehende Klasse")
    argumente = parser.parse_args()
    stand = argumente.stand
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
        if not argumente.nur_umzug:
            proben_herausloesen(kopie, pruefe)
            zuruecksetzen(kopie)
        git(kopie, "checkout", "-q", "--detach", STAND_UMZUG)
        proben_umzug(kopie, pruefe)
    finally:
        subprocess.run(["git", "-C", str(WURZEL), "worktree", "remove", "--force", str(kopie)], capture_output=True)
        shutil.rmtree(ablage, ignore_errors=True)
    print(f"{len(fehler)} Gegenproben fehlgeschlagen." if fehler else "Alle Gegenproben wie erwartet.")
    return 1 if fehler else 0


if __name__ == "__main__":
    sys.exit(main())
