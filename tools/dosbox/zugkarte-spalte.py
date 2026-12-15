#!/usr/bin/env python3
"""Trägt die Spalte dosbox_tag1_8 in docs/analyse/zufall-zugkarte.csv aus den Zuglisten des DOSBox-Mitschnitts nach.

zugkarte.py (tools/reverse-engineering/zufall/) erzeugt die CSV ohne diese Spalte; nach jedem Lauf von zugkarte.py dieses
Skript ausführen. Je Aufrufstelle die Zahl der Züge an Tag 1 bis 8 (zuege-original.tsv[.gz] aus mitschnitt-auswerten.py
--zuege, Spalte Aufrufstelle), durch „/“ getrennt; leer, wenn die Stelle an keinem Tag zieht. Übrige Spalten, Reihenfolge
und Zeilenenden bleiben unverändert. Stellen mit Zügen, die die CSV nicht führt, werden gemeldet (Rückgabe 1).

Aufruf:
  zugkarte-spalte.py <mitschnitt-ordner> [--csv docs/analyse/zufall-zugkarte.csv] [--pruefen]
<mitschnitt-ordner> = original/spielstaende/verlauf/file52/mitschnitt im Referenz-Repo (Unterordner tag01 … tag08).
--pruefen: nichts schreiben, nur melden, ob die Spalte schon stimmt (Rückgabe 1, wenn nicht).
Ohne Zusatzpakete (Python ≥ 3.9).
"""
from __future__ import annotations

import argparse
import csv
import gzip
import io
import sys
from collections import Counter
from pathlib import Path

COLUMN = "dosbox_tag1_8"


def day_counts(folder: Path) -> Counter:
    for name in ("zuege-original.tsv.gz", "zuege-original.tsv"):
        p = folder / name
        if p.exists():
            raw = gzip.decompress(p.read_bytes()) if name.endswith(".gz") else p.read_bytes()
            break
    else:
        raise SystemExit(f"keine Zugliste in {folder}")
    cnt: Counter = Counter()
    for line in raw.decode("utf-8").splitlines():
        if not line or line.startswith("#"):
            continue
        site = line.split("\t")[5]
        cnt[int(site, 16) if site.startswith("0x") else site] += 1
    return cnt


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("mitschnitt", type=Path)
    ap.add_argument("--csv", type=Path, default=Path(__file__).resolve().parents[2] / "docs/analyse/zufall-zugkarte.csv")
    ap.add_argument("--pruefen", action="store_true")
    a = ap.parse_args()

    days = [day_counts(a.mitschnitt / f"tag{d:02d}") for d in range(1, 9)]
    raw = a.csv.read_bytes()
    nl = "\r\n" if b"\r\n" in raw else "\n"
    rows = list(csv.reader(io.StringIO(raw.decode("utf-8"), newline="")))
    head = rows[0]
    if COLUMN not in head:
        head.append(COLUMN)
    col = head.index(COLUMN)
    known = set()
    for r in rows[1:]:
        while len(r) <= col:
            r.append("")
        site = int(r[0], 16)
        known.add(site)
        n = [c.get(site, 0) for c in days]
        r[col] = "/".join(map(str, n)) if any(n) else ""
    out = io.StringIO()
    csv.writer(out, lineterminator=nl).writerows(rows)
    new = out.getvalue().encode("utf-8")

    rc = 0
    missing = sorted({s for c in days for s in c if s not in known}, key=str)
    for s in missing:
        per = "/".join(str(c.get(s, 0)) for c in days)
        print(f"Stelle {s if isinstance(s, str) else f'0x{s:05X}'} nicht in der Zugkarte: {per}")
        rc = 1
    if a.pruefen:
        same = new == raw
        print("Spalte stimmt" if same else "Spalte weicht ab")
        return rc or (0 if same else 1)
    if new != raw:
        a.csv.write_bytes(new)
        print(f"{a.csv}: Spalte {COLUMN} neu geschrieben")
    else:
        print(f"{a.csv}: unverändert")
    return rc


if __name__ == "__main__":
    sys.exit(main())
