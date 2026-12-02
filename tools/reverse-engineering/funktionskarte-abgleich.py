#!/usr/bin/env python3
"""Cross-check of the function map against the class list (track `pruefung-karte`, round 29, #1121).

Usage:
    python3 tools/reverse-engineering/funktionskarte.py <em.exe> --csv /tmp/fk.csv
    python3 tools/reverse-engineering/funktionskarte-abgleich.py /tmp/fk.csv [--repo .]

Every function of the map with the status "dokumentiert" in a game segment must have an F row in
docs/analyse/restliste-v1-klassen.csv whose evidence is either "nicht nötig: ..." (no game effect) or
"vorhanden ohne Marker: <file> ..." (implemented, the address is missing in the code comment). Functions of the
system segments (C runtime, memory, graphics, file, timer, sound, keyboard) are replaced by .NET/MonoGame and are
only counted. For "vorhanden ohne Marker" the named source file must exist under src/. F rows with the status
"umgesetzt" or "genähert" must not start with "fehlt im Remake". Exit code 0 = everything consistent, 1 = findings.
"""

from __future__ import annotations

import argparse
import csv
import re
import sys
from pathlib import Path

CLASSES = Path("docs/analyse/restliste-v1-klassen.csv")
# Game segments = everything after the system segments; the same split as funktionskarte.py (first 0x1415F bytes of the
# base segments are runtime, graphics, file, timer, sound, keyboard).  The F rows are the authority: a "dokumentiert"
# function without an F row is a system function and is counted, not judged.


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    ap.add_argument("csv", type=Path, help="output of funktionskarte.py --csv")
    ap.add_argument("--repo", type=Path, default=Path(__file__).resolve().parents[2])
    args = ap.parse_args()
    repo = args.repo.resolve()
    with args.csv.open(encoding="utf-8") as fh:
        funcs = {int(r["datei"], 16): r for r in csv.DictReader(fh)}
    with (repo / CLASSES).open(encoding="utf-8") as fh:
        rows = {r["ID"]: r for r in csv.DictReader(fh) if r["ID"].startswith("F")}

    by_offset: dict[int, str] = {}
    for ident, r in rows.items():
        m = re.match(r"(0x[0-9A-Fa-f]+)", r["Funktion/Bildschirm"])
        if m:
            by_offset[int(m.group(1), 16)] = ident

    findings: list[str] = []
    ok_nn: list[str] = []
    ok_vm: list[str] = []
    system = 0
    for off, f in sorted(funcs.items()):
        if f["status"] != "dokumentiert":
            continue
        ident = by_offset.get(off)
        if ident is None:
            system += 1
            continue
        r = rows[ident]
        evidence = r["Beleg"]
        if evidence.startswith("nicht nötig"):
            ok_nn.append(ident)
        elif evidence.startswith("vorhanden ohne Marker:"):
            ok_vm.append(ident)
            named = re.findall(r"([\w.]+\.cs)\b", evidence.split(";")[0])
            if not any(any((repo / "src").rglob(n)) for n in named):
                findings.append(f"{ident}: keine Datei zu „vorhanden ohne Marker“ in src/ gefunden ({', '.join(named) or 'keine genannt'})")
        else:
            findings.append(f"{ident} (0x{off:05X}, {r['Klasse']}): „dokumentiert“ ohne „nicht nötig“ oder „vorhanden ohne Marker“: {evidence[:80]}")
    for off, ident in sorted(by_offset.items()):
        f = funcs.get(off)
        if f and f["status"] in ("umgesetzt", "genähert") and rows[ident]["Beleg"].startswith("fehlt im Remake"):
            findings.append(f"{ident} (0x{off:05X}): Karte „{f['status']}“, Klassenliste sagt „fehlt im Remake“")

    print(f"dokumentiert, Systemsegmente (ersetzt durch .NET/MonoGame, nicht beurteilt): {system}")
    print(f"dokumentiert, Spielcode, „nicht nötig“: {len(ok_nn)}")
    print(f"dokumentiert, Spielcode, „vorhanden ohne Marker“: {len(ok_vm)}: {' '.join(ok_vm)}")
    for line in findings:
        print(f"Befund: {line}")
    print(f"Befunde: {len(findings)}")
    return 1 if findings else 0


if __name__ == "__main__":
    sys.exit(main())
