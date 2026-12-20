#!/usr/bin/env python3
"""Prüft, dass Kommentare in src/ und tests/ keine Prozesshistorie enthalten (AGENTS.md §2 Nr. 8).

Verboten in Kommentarteilen (// und ///): Spur-Namen, Teil-Nummern, Prüf-IDs (R14NT4-01), Issue-/PR-/Review-Nummern,
Entscheidungs-IDs, Leitstelle, Nachprüfung, Rebase-Verweise, Projektdaten und Projektrunden ("seit Runde 27"). Spielrunden eines Wettbewerbs ("Runde 1" im Pokal) und Adressen ("Runde 0x5CF3") bleiben erlaubt.
Marken (AGENTS.md §2 Nr. 7): in Kommentaren sind nur [ORIGINAL], [APPROX], [REMAKE] und [ABWEICHUNG] bekannt; jede andere
Marke ([REMAKE2], [Remake], [TODO] …) ist ein Treffer.
Aufruf: kommentarpruefung.py [Wurzel]   Rückgabe 0 = sauber, 1 = Treffer (werden ausgegeben).
"""
import pathlib, re, sys

SPUREN = (
    "ui|kader|abgleich|wettbewerbe|transfer|spielstaerke|pixel|pruefung|hok|nationalteam|dosbox|boerse|speichern|menue"
    "|feldspieler|aufraeumen|jugend|spielordner|handbuch|kommentare|geld|zusehen|finanzen|vertraege|torszene|review"
)

VERBOTEN = re.compile(
    r"Spur [a-z„<`]"
    r"|#[0-9]{3,4}\b"
    r"|\b(?:PR|Review|Issue|Fixlauf|Nachprüfung) #?[0-9]"
    r"|\bR[0-9]*[A-Z]+[0-9]*-[A-Z]*[0-9]"  # Prüf-IDs wie R14NT4-01
    r"|\bR[0-9]+-[A-Z][0-9]"  # Entscheidungs-IDs wie R15-E4
    r"|\bReview [0-9]{4}-|\b(?:seit|bis|vor|ab|Seit|Bis|Vor|Ab|Stand|Neu in) Runde [0-9]+(?![0-9x])"
    r"|(?<![\w/.-])(?:" + SPUREN + r")(?:-[a-z0-9äöü]+)+(?![a-z0-9äöü-]|\.md)"  # Spurnamen wie kader-rest
    r"|\bTeil [0-9]+[a-z]?\b|\bkaderplatz-werte\b"  # Teil 4 einer Spur
    r"|Entscheidung (?:Leitstelle|Nutzer)|\bLeitstelle\b|Nachprüfung|\bRebase auf\b|\bFixlauf\b|\bMerge mit main\b"
    r"|\bRunde [0-9]+ \((?:[a-z]+-)"  # Projektrunde mit Spurname
    r"|\b[A-Z][0-9]{1,2} ?= ?[A-D]\b"  # Entscheidungs-ID wie E4 = B
    r"|\b(?:Nutzer|Integration|Review) R?[0-9]{1,2}\b|\bNutzer [0-9]{1,2}\.[0-9]{1,2}\."
    r"|\b[0-9]{1,2}\.[0-9]{1,2}\.2026\b"  # Datum eines Projektbeschlusses
    r"|\bReview\b"
    r"|(?<![\w`])`?(?=[0-9a-f]*[a-f])(?=[0-9a-f]*[0-9])[0-9a-f]{7,10}`?(?![\w])"  # Commit-Kennung wie 5f8e02a
)

MARKEN = ("ORIGINAL", "APPROX", "REMAKE", "ABWEICHUNG")
# Eckige Klammer mit Großbuchstabenwort (ab 3 Zeichen) oder mit abgewandeltem Namen einer bekannten Marke;
# Leerzeichen in der Klammer ([REMAKE ], [ Remake ]) zählen als abgewandelt.
MARKE = re.compile(r"\[ *([A-ZÄÖÜ][A-ZÄÖÜ0-9_]{2,}|(?i:" + "|".join(MARKEN) + r")[A-Za-zÄÖÜäöü0-9_]*) *\]")


def unbekannte_marke(k: str) -> str | None:
    for m in MARKE.finditer(k):
        if m.group(1) not in MARKEN or m.group(0) != f"[{m.group(1)}]":  # auch Leerzeichen in der Klammer
            return m.group(0)
    return None


def kommentar(zeile: str) -> str:
    """Kommentarteil einer Zeile; // innerhalb einfacher Zeichenketten zählt nicht."""
    in_str = False
    i = 0
    while i < len(zeile):
        c = zeile[i]
        if in_str:
            if c == "\\":
                i += 1
            elif c == '"':
                in_str = False
        elif c == '"':
            in_str = True
        elif zeile.startswith("//", i):
            return zeile[i:]
        i += 1
    return ""


def main() -> int:
    wurzel = pathlib.Path(sys.argv[1] if len(sys.argv) > 1 else ".")
    treffer = 0
    for ordner in ("src", "tests"):
        for datei in sorted((wurzel / ordner).rglob("*.cs")):
            for nr, zeile in enumerate(datei.read_text(encoding="utf-8-sig").splitlines(), 1):
                k = re.sub(r"<c>[^<]*</c>", "", kommentar(zeile))  # Code-Bezeichner (Ablaufnamen) sind erlaubt
                if k and VERBOTEN.search(k):
                    print(f"{datei.relative_to(wurzel)}:{nr}: {k.strip()[:140]}")
                    treffer += 1
                elif k and (marke := unbekannte_marke(k)):
                    print(f"{datei.relative_to(wurzel)}:{nr}: unbekannte Marke {marke}: {k.strip()[:120]}")
                    treffer += 1
    if treffer:
        print(f"Kommentare mit Prozesshistorie oder unbekannter Marke: {treffer} (Regeln AGENTS.md §2 Nr. 7 und 8)")
    return 1 if treffer else 0


sys.exit(main())
