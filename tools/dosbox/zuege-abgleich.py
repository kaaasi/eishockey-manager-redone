#!/usr/bin/env python3
"""Gleicht die Zufallszüge des Originals (Mitschnitt im Debugger) mit dem Zugprotokoll des Remakes ab.

Eingaben:
  original  Ausgabe von mitschnitt-auswerten.py --zuege (ein Zug je Zeile, mit Schritt der Tagesfunktion und
            Remake-Bereich), auf den Abschnitt eines Tages beschnitten (--von-rand/--von-lrandom/--bis-rand)
  remake    zuege.txt bzw. zuege.txt.gz des Remakes (Nr, Strom, von, bis, Ergebnis, Bereich)

Je Bereich des Remakes (erste Stufe des Pfads, z. B. „Spieltag“ für „Spieltag/Minutenschleife“) werden die Züge beider Seiten
in ihrer Reihenfolge verglichen; ausgegeben werden die Zugzahlen, die erste Stelle mit anderem Strom oder anderen Grenzen
(mit Aufrufstelle des Originals) und bis wohin auch die Ergebnisse gleich sind. Die Ergebnisse hängen am Zustand: Weicht er
schon vor dem Abschnitt ab (nach dem Laden, #1290), sind sie ab Zug 1 verschieden, die Folge der Grenzen bleibt vergleichbar. Dazu die erste Abweichung der Gesamtfolge je Strom. Züge des Originals ohne Bereich (Schritt
ohne Gegenstück im Remake oder nicht zuordenbar) stehen unter „(ohne Bereich)“.

Aufruf:
  zuege-abgleich.py <original.tsv> <zuege.txt[.gz]> [--bericht ausgabe.md]
Ohne Zusatzpakete (Python ≥ 3.9).
"""
from __future__ import annotations

import argparse
import gzip
import sys
from collections import defaultdict
from pathlib import Path

NONE = "(ohne Bereich)"


def read_lines(path: Path) -> list[str]:
    raw = gzip.decompress(path.read_bytes()) if path.suffix == ".gz" else path.read_bytes()
    return raw.decode("utf-8-sig").splitlines()


def read_original(path: Path) -> list[dict]:
    out = []
    for line in read_lines(path):
        if line.startswith("#") or not line.strip():
            continue
        t = line.split("\t")
        if t[1] not in ("rand", "lrandom"):
            continue
        out.append({"nr": t[0], "strom": t[1], "von": int(t[2]), "bis": int(t[3]), "erg": int(t[4]), "stelle": t[5],
                    "schritt": t[10] if len(t) > 10 else "", "bereich": (t[11] if len(t) > 11 else "") or NONE})
    return out


def read_remake(path: Path) -> list[dict]:
    out = []
    for line in read_lines(path):
        if line.startswith("#") or not line.strip():
            continue
        t = line.split("\t")
        out.append({"nr": t[0], "strom": t[1], "von": int(t[2]), "bis": int(t[3]), "erg": int(t[4]),
                    "pfad": t[5] if len(t) > 5 else "", "bereich": (t[5].split("/")[0] if len(t) > 5 and t[5] else NONE)})
    return out


def key(z: dict, erg: bool) -> tuple:
    return (z["strom"], z["von"], z["bis"]) + ((z["erg"],) if erg else ())


def fmt_o(z: dict | None) -> str:
    if z is None:
        return "–"
    return f"Nr {z['nr']} {z['strom']}({z['von']}, {z['bis']}) = {z['erg']} an {z['stelle']} ({z['schritt'] or '?'})"


def fmt_r(z: dict | None) -> str:
    if z is None:
        return "–"
    return f"Nr {z['nr']} {z['strom']}({z['von']}, {z['bis']}) = {z['erg']} in {z['pfad']}"


def first_diff(a: list[dict], b: list[dict], erg: bool = False) -> int | None:
    for i in range(max(len(a), len(b))):
        if i >= len(a) or i >= len(b) or key(a[i], erg) != key(b[i], erg):
            return i
    return None


def describe(o: list[dict], r: list[dict]) -> tuple[str, str]:
    i = first_diff(o, r)
    folge = "keine" if i is None else \
        f"Zug {i + 1}: Original {fmt_o(o[i] if i < len(o) else None)}; Remake {fmt_r(r[i] if i < len(r) else None)}"
    k = first_diff(o, r, erg=True)
    erg = "alle gleich" if k is None else ("ab Zug 1" if k == 0 else f"gleich bis Zug {k}")
    return folge, erg


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("original", type=Path)
    ap.add_argument("remake", type=Path)
    ap.add_argument("--bericht", type=Path, help="Ergebnis zusätzlich als Markdown-Tabelle")
    a = ap.parse_args()
    orig, rem = read_original(a.original), read_remake(a.remake)

    lines = []
    for strom in ("rand", "lrandom"):
        o = [z for z in orig if z["strom"] == strom]
        r = [z for z in rem if z["strom"] == strom]
        folge, erg = describe(o, r)
        lines.append(f"Gesamtfolge {strom}: Original {len(o)}, Remake {len(r)}; erste Abweichung der Folge: {folge}; "
                     f"Ergebnisse {erg}")

    by_o, by_r = defaultdict(list), defaultdict(list)
    for z in orig:
        by_o[z["bereich"]].append(z)
    for z in rem:
        by_r[z["bereich"]].append(z)
    order = []
    for z in orig + rem:
        if z["bereich"] not in order:
            order.append(z["bereich"])
    table = ["| Bereich | rand Original | rand Remake | lrandom Original | lrandom Remake | erste Abweichung (Strom, Grenzen) | Ergebnisse |",
             "|---|---:|---:|---:|---:|---|---|"]
    for name in order:
        o, r = by_o.get(name, []), by_r.get(name, [])
        diff, erg = describe(o, r)
        n = lambda zs, st: sum(1 for z in zs if z["strom"] == st)
        table.append(f"| {name} | {n(o, 'rand')} | {n(r, 'rand')} | {n(o, 'lrandom')} | {n(r, 'lrandom')} | {diff} | {erg} |")

    print("\n".join(lines))
    print("\n".join(table))
    if a.bericht:
        a.bericht.write_text("\n".join(f"- {x}" for x in lines) + "\n\n" + "\n".join(table) + "\n", encoding="utf-8")
    return 0


if __name__ == "__main__":
    sys.exit(main())
