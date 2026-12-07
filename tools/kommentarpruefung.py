#!/usr/bin/env python3
"""Prüft, dass Kommentare in src/ und tests/ keine Prozesshistorie enthalten (AGENTS.md §2 Nr. 8).

Verboten in Kommentarteilen (// und ///): Spur-Namen, Issue-/PR-/Review-Nummern, Entscheidungs-IDs und Projektrunden
("seit Runde 27"). Spielrunden eines Wettbewerbs ("Runde 1" im Pokal) und Adressen ("Runde 0x5CF3") bleiben erlaubt.
Aufruf: kommentarpruefung.py [Wurzel]   Rückgabe 0 = sauber, 1 = Treffer (werden ausgegeben).
"""
import pathlib, re, sys

VERBOTEN = re.compile(
    r"Spur [a-z„<`]"
    r"|#[0-9]{3,4}\b"
    r"|\b(?:PR|Review|Issue|Fixlauf|Nachprüfung) #?[0-9]"
    r"|\bR[0-9]{1,2}[A-Z]*-[A-Z]*[0-9]"
    r"|\bReview [0-9]{4}-|\b(?:seit|bis|vor|ab|Seit|Bis|Vor|Ab|Stand|Neu in) Runde [0-9]+(?![0-9x])"
)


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
                k = kommentar(zeile)
                if k and VERBOTEN.search(k):
                    print(f"{datei.relative_to(wurzel)}:{nr}: {k.strip()[:140]}")
                    treffer += 1
    if treffer:
        print(f"Kommentare mit Prozesshistorie: {treffer} (Regel AGENTS.md §2 Nr. 8)")
    return 1 if treffer else 0


sys.exit(main())
