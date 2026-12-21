#!/usr/bin/env python3
"""Wertet einen Mitschnitt von mitschnitt.ps1 aus (Rohdatei mitschnitt_lauf<n>.tsv, eine Zeile je Halt im Debugger).

Je Zug: Generator, Grenzen, Ergebnis (aus dem Zustand vor dem Zug nachgerechnet), Aufrufstelle als Datei-Adresse von em.exe,
Funktion und Bereich aus docs/analyse/zufall-zugkarte.csv. Prüft, dass zwischen zwei Halten genau ein Zug des jeweiligen
Stroms liegt (rand nur über random, lrandom ohne verpassten Halt).

Aufrufstelle: Die Rücksprungadresse vom Stapel (CS:IP) wird auf die Datei abgebildet. Code der Wurzel (Ladesegment bis
Bildende) rechnerisch; Overlay-Code liegt an wechselnden Stellen im Overlay-Puffer, dort sucht das Skript die 32 Bytes um den
Rücksprung (48 davor, 16 ab) in em.exe. Erlaubte Abweichungen sind nur Segmentwörter, die beim Laden um das Ladesegment
verschoben wurden (Wort im Speicher = Wort in der Datei + Ladesegment). Aufrufstelle = Rücksprung − 5 (call far).

Aufruf:
  mitschnitt-auswerten.py <em.exe> <mitschnitt.tsv> [--zugkarte docs/analyse/zufall-zugkarte.csv] [--zuege ausgabe.tsv]
      [--von-rand 0x… --von-lrandom n] [--bis-rand 0x…] [--funktion 0x36B5D …]
--von-rand/--von-lrandom: Zustände im Hauptmenü vor dem Abschnitt (z. B. nach dem Laden, zustand.txt); --bis-rand: Zustand
danach. Gezählt werden die Züge, deren Zustand vorher auf dem Weg von „von“ bis „bis“ liegt.
Mit Aufrufkette (BP-Kette im Mitschnitt): Schritt der Tagesfunktion 0x54C9F je Zug und Züge je Funktion samt Unteraufrufen.
Ohne Zusatzpakete (Python ≥ 3.9).
"""
from __future__ import annotations

import argparse
import csv
import re
import struct
import sys
from collections import Counter
from pathlib import Path

RAND_MUL, RAND_ADD = 0x015A4E35, 1


def rand_step(s: int) -> int:
    return (s * RAND_MUL + RAND_ADD) & 0xFFFFFFFF


def lrandom_step(s: int) -> int:
    return (s * 16 + 0xA7) % 4_000_000


def s16(v: int) -> int:
    return v - 0x10000 if v & 0x8000 else v


def s32(v: int) -> int:
    v &= 0xFFFFFFFF
    return v - 0x1_0000_0000 if v & 0x8000_0000 else v


def cdiv(a: int, b: int) -> int:
    q = abs(a) // abs(b)
    return q if (a >= 0) == (b >= 0) else -q


def cmod(a: int, b: int) -> int:
    return a - cdiv(a, b) * b


def random_result(state_before: int, lo: int, hi: int) -> int:
    """random(lo, hi) Datei 0xC037: tauscht bei hi < lo, dann rand() % (hi − lo + 1) + lo (idiv, 16 Bit)."""
    if hi < lo:
        lo, hi = hi, lo
    r = (rand_step(state_before) >> 16) & 0x7FFF
    return cmod(r, s16((hi - lo + 1) & 0xFFFF)) + lo


def lrandom_result(state_before: int, lo: int, hi: int) -> int:
    """lrandom(lo, hi) Datei 0xBFD5: (Zustand · (hi − lo + 1)) / 4.000.000 + lo, Produkt 32 Bit vorzeichenbehaftet."""
    s = lrandom_step(state_before)
    return cdiv(s32(s * (hi - lo + 1)), 4_000_000) + lo


class Mapper:
    def __init__(self, exe: bytes, load: int):
        self.exe = exe
        self.load = load
        self.hdr = struct.unpack_from("<H", exe, 8)[0] * 16
        last, pages = struct.unpack_from("<HH", exe, 2)
        self.image_end = (pages - 1) * 512 + (last or 512)   # Dateiende des geladenen Bilds (danach Overlays)
        self.cache: dict[bytes, list[int]] = {}

    def _fits(self, pos: int, ctx: bytes, root: bool = False, limit: int = 4) -> bool:
        """Gleich bis auf verschobene Segmentwörter: in der Wurzel um das Ladesegment, im Overlay beliebig (der
        Overlay-Verwalter verschiebt nach eigener Tabelle), dort höchstens `limit` Wörter."""
        f = self.exe[pos:pos + len(ctx)]
        if pos < 0 or len(f) != len(ctx):
            return False
        i, words = 0, 0
        while i < len(ctx):
            if f[i] == ctx[i]:
                i += 1
                continue
            ok = False
            for j in (i, i - 1):   # verschobenes Segmentwort beginnt hier oder ein Byte davor
                if 0 <= j and j + 1 < len(ctx):
                    fw = f[j] | f[j + 1] << 8
                    mw = ctx[j] | ctx[j + 1] << 8
                    if not root or (fw + self.load) & 0xFFFF == mw:
                        ok = True
                        i = j + 2
                        words += 1
                        break
            if not ok or (not root and words > limit):
                return False
        return True

    def search(self, ctx: bytes, ret: int) -> list[int]:
        if ctx in self.cache:
            return self.cache[ctx]
        cands: set[int] = set()
        for a in range(0, ret - 4, 4):
            anchor = ctx[a:a + 4]
            k = self.exe.find(anchor)
            while k >= 0:
                pos = k - a
                if pos >= 0 and pos not in cands and self._fits(pos, ctx):
                    cands.add(pos)
                k = self.exe.find(anchor, k + 1)
        res = sorted(p + ret for p in cands)
        self.cache[ctx] = res
        return res

    def file_of(self, cs: int, ip: int, ctx: bytes, ret: int) -> tuple[int | None, str, list[int]]:
        lin = cs * 16 + ip - self.load * 16
        f = lin + self.hdr
        if 0 <= lin and f < self.image_end and self._fits(f - ret, ctx, root=True):
            return f, "Wurzel", [f]
        hits = self.search(ctx, ret)
        if len(hits) == 1:
            return hits[0], "Overlay", hits
        return None, f"{len(hits)} Treffer", hits


def read_trace(path: Path):
    load = None
    rows = []
    writes = []
    ctx_now: dict[str, bytes] = {}   # Codebytes je Rücksprung CS:IP der Kette, zuletzt gesehen („#c“-Zeilen)
    for line in path.read_text(encoding="utf-8-sig").splitlines():
        if line.startswith("#c\t"):
            _, key, vor, ab = line.split("\t")
            ctx_now[key] = bytes.fromhex(vor + ab)
            continue
        if line.startswith("#"):
            m = re.search(r"Ladesegment ([0-9A-F]{4})", line)
            if m:
                load = int(m.group(1), 16)
            continue
        if line.startswith("nr\t") or not line.strip():
            continue
        t = line.split("\t")
        cs, ip = (int(x, 16) for x in t[3].split(":"))
        kette = [(int(k[:4], 16), int(k[5:], 16), ctx_now.get(k)) for k in (t[10].split() if len(t) > 10 else [])]
        if t[2].startswith("schreibt"):   # Speicher-Haltepunkt: CS:IP = Befehl nach dem schreibenden
            writes.append({"nr": int(t[0]), "halt": t[2] == "schreibt", "cs": cs, "ip": ip, "was": t[4].split(),
                           "rand": int(t[5], 16), "ctx": bytes.fromhex(t[7] + t[8]), "kette": kette,
                           "bps": [int(x, 16) for x in t[11].split()] if len(t) > 11 else []})
            continue
        rows.append({
            "nr": int(t[0]), "ms": int(t[1]), "fn": t[2], "cs": cs, "ip": ip,
            "args": [int(x, 16) for x in t[4].split()], "rand": int(t[5], 16), "lrandom": int(t[6]),
            "stack": [ip, cs] + [int(x, 16) for x in t[4].split()],   # Stapelwörter ab SS:SP wie gelesen
            "ctx": bytes.fromhex(t[7] + t[8]), "ret": len(t[7]) // 2,
            "kette": kette,
            "bps": [int(x, 16) for x in t[11].split()] if len(t) > 11 else [],
        })
    if load is None:
        raise SystemExit("Ladesegment fehlt im Mitschnitt")
    return load, rows, writes


def function_of(exe: bytes, site: int) -> int | None:
    """Anfang der Funktion um eine Datei-Adresse: nächster Prolog davor (push bp; mov bp, sp oder enter n, 0), dem ein ret,
    nop oder Füllbyte vorausgeht (sonst Fehltreffer mitten im Code). Für Zugstellen gilt die Zugkarte."""
    for p in range(site, max(site - 0x8000, 4), -1):
        if (exe[p:p + 3] == b"\x55\x8b\xec" or (exe[p] == 0xC8 and exe[p + 3] == 0)) and \
                (exe[p - 1] in (0xCB, 0xC3, 0x90, 0x00) or exe[p - 3] in (0xCA, 0xC2)):
            return p
    return None


# Schritte der Tagesfunktion 0x54C9F (analyse/zufall-zugkarte.md, „Reihenfolge der Züge eines Tages“): Anfang der Stelle,
# Schritt, Bereich des Remake-Zugprotokolls (DrawScopes; Talentsuche 0x5528A rechnet das Remake im Takt).
DAY_FN = 0x54C9F
DAY_STEPS = [
    (0x54C9F, "0 Spielstart", ""), (0x54CEE, "1 WM-Sprung", ""), (0x54D68, "2 Neuaufstellung", "Neuaufstellung"),
    (0x54E71, "3 Listenwechsel", "Listenwechsel"), (0x54EB2, "4 Hauptmenü", "Hauptmenü"), (0x54FBF, "5 0x952C", ""),
    (0x5501C, "6 Jugend", "Jugend"), (0x55039, "7 Spieltag", "Spieltag"), (0x550A0, "8", ""), (0x55204, "9 Tageszähler", ""),
    (0x5522B, "10 Tagesabschluss", "Tagesabschluss"), (0x5528A, "11 Talentsuche", "Takt"), (0x55292, "11 Wanderung", "Wanderung"),
    (0x552A6, "12 Takt", "Takt"), (0x552E3, "13 Saisonende-Tag", ""), (0x553FF, "14 WM-Schleife", ""),
    (0x55752, "15 Saisonwechsel", "Saisonwechsel"), (0x56665, "16", ""),
]


# Direkte Aufrufe der Tagesfunktion (Tabelle der Zugkarte): Funktion → Aufrufstelle; Rückfall, wenn die Kette vorher endet.
# 0x3F833 ruft sie auch in Schritt 0 (nur Spielstart), 0x44E22 auch in Schritt 13/14 (nur Saisonende, WM).
DAY_CALLS = {0x44E22: 0x54EB2, 0x494EF: 0x54E71, 0x39DEC: 0x5501C, 0x35EA4: 0x55039, 0x35E4C: 0x55039, 0x3139F: 0x5504D,
             0x31934: 0x5505D, 0x3ED01: 0x5522B, 0x3F833: 0x55230, 0x06FA5: 0x5528A, 0x09D1B: 0x55292, 0x07169: 0x552A6,
             0x3D316: 0x552C3}


def day_step(site: int) -> tuple[str, str]:
    name, scope = "", ""
    for start, n, sc in DAY_STEPS:
        if site >= start:
            name, scope = n, sc
    return name, scope


# Ziel der Zufallsfunktionen im call far (9A off seg): in der Wurzel Datei-Segment:Offset (Datei 0xBFD5 bzw. 0xC037), in
# den Overlays steht als Segment das des Overlay-Verwalters, dort zählt nur der Offset.
FN_CALL = {"lrandom": (0x07E5, 0x099F), "random": (0x0847, 0x099F)}


def call_ok(exe: bytes, image_end: int, f: int | None, fn: str) -> bool:
    """Rücksprung f (Datei) folgt auf call far zur Zufallsfunktion fn."""
    if f is None or not 5 <= f <= len(exe) or fn not in FN_CALL or exe[f - 5] != 0x9A:
        return False
    off, seg = struct.unpack_from("<HH", exe, f - 4)
    return (off, seg) == FN_CALL[fn] if f < image_end else off == FN_CALL[fn][0]


def realign(rows: list, mapped: list, mapper: "Mapper", exe: bytes, failed: list[str] | None = None) -> list[str]:
    """Halte, deren Stapel nicht ab dem Rücksprung gelesen wurde (der Debugger meldet den Halt, Register und Stapel stammen
    aber aus einem anderen Augenblick: nach push bp, nach weiteren push oder vor dem Rücksprung). Erkennung: die abgebildete
    Stelle ist kein call far zur Zufallsfunktion. Korrektur in dieser Reihenfolge:
    1. Rücksprung um 1–3 Wörter weiter auf dem Stapel (Wort 0 = alter BP usw.), wenn CS:IP dort auf einen solchen Aufruf führt.
    2. Rücksprung nicht auf dem Stapel: Stelle aus dem Nachfolger – alle übrigen Halte vor einem Halt mit derselben Stelle und
       demselben ersten Rahmen kommen von genau einer Stelle; die Grenzen sind die einzigen dort beobachteten, die im gelesenen
       Stapel stehen (sonst die einzigen dort beobachteten).
    Was so nicht eindeutig wird, bleibt ohne Abbildung: die zuerst abgebildete Stelle ist kein call far zur Zufallsfunktion und
    wird verworfen (sonst stünde eine Scheinstelle in der Ausgabe). Gibt je korrigiertem Halt eine Zeile zurück, je verworfenem
    eine Zeile in `failed`."""
    hdr = mapper.hdr
    good = [rows[k]["fn"] in FN_CALL and call_ok(exe, mapper.image_end, mapped[k][0], rows[k]["fn"]) for k in range(len(rows))]
    by_key: dict[tuple, list[int]] = {}
    for k, r in enumerate(rows):
        if good[k]:
            by_key.setdefault((r["cs"], r["ip"]), []).append(k)
    nwords = {"lrandom": 4, "random": 2}
    fixes = []

    def take(k: int, cs: int, ip: int, args: list[int], f: int, how: str, src: int | None):
        r = rows[k]
        r["cs"], r["ip"], r["args"] = cs, ip, args
        if src is not None:
            r["ctx"], r["ret"] = rows[src]["ctx"], rows[src]["ret"]
        mapped[k] = (f, how, [f])

    def drop(k: int, why: str):
        r, f = rows[k], mapped[k][0]
        mapped[k] = (None, "verworfen", [])
        if failed is not None:
            failed.append(f"Nr {r['nr']}: {r['cs']:04X}:{r['ip']:04X}"
                          + (f" → 0x{f - 5:05X}" if f is not None else "") + f" ist kein call far zu {r['fn']} ({why})")

    for k, r in enumerate(rows):
        fn = r["fn"]
        if fn not in FN_CALL or good[k]:
            continue
        st, done = r["stack"], False
        for s in (1, 2, 3):
            if s + 2 + nwords[fn] > len(st):
                break
            ip, cs = st[s], st[s + 1]
            near = min(by_key.get((cs, ip), []), key=lambda j: abs(j - k), default=None)
            if near is not None:
                f = mapped[near][0]
            else:   # Wurzel: rechnerisch
                f = cs * 16 + ip - mapper.load * 16 + hdr
            if call_ok(exe, mapper.image_end, f, fn):
                take(k, cs, ip, st[s + 2:s + 2 + nwords[fn]], f, f"Stapel +{s}", near)
                fixes.append(f"Nr {r['nr']}: Rücksprung {s} {'Wort' if s == 1 else 'Wörter'} weiter, {cs:04X}:{ip:04X} → 0x{f - 5:05X}")
                done = True
                break
        if done:
            continue
        if k + 1 >= len(rows):
            drop(k, "letzter Halt, kein Nachfolger")
            continue
        n = rows[k + 1]
        key = (n["cs"], n["ip"], n["kette"][0][:2] if n["kette"] else None)
        preds = [j - 1 for j in range(1, len(rows)) if j != k + 1 and j - 1 != k and good[j - 1] and rows[j - 1]["fn"] == fn
                 and (rows[j]["cs"], rows[j]["ip"], rows[j]["kette"][0][:2] if rows[j]["kette"] else None) == key]
        sites = {(rows[j]["cs"], rows[j]["ip"]) for j in preds}
        if len(sites) != 1:
            drop(k, f"{len(sites)} Stellen vor dem Nachfolger")
            continue
        cand = {tuple(rows[j]["args"][:nwords[fn]]) for j in preds}
        inside = [c for c in cand if any(tuple(st[i:i + len(c)]) == c for i in range(len(st)))]
        args = inside[0] if len(inside) == 1 else (next(iter(cand)) if len(cand) == 1 else None)
        if args is None:
            drop(k, "Grenzen nicht eindeutig")
            continue
        src = min(preds, key=lambda j: abs(j - k))
        cs, ip = rows[src]["cs"], rows[src]["ip"]
        take(k, cs, ip, list(args), mapped[src][0], "Nachfolger", src)
        fixes.append(f"Nr {r['nr']}: Rücksprung nicht auf dem Stapel, aus dem Nachfolger {cs:04X}:{ip:04X} → "
                     f"0x{mapped[src][0] - 5:05X} ({len(preds)} gleiche Vorgänger"
                     + (", Grenzen im Stapel" if len(inside) == 1 else "") + ")")
    return fixes


def load_map(path: Path) -> dict[int, dict]:
    with path.open(encoding="utf-8") as fh:
        return {int(r["adresse"], 16): r for r in csv.DictReader(fh)}


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("exe", type=Path)
    ap.add_argument("trace", type=Path)
    ap.add_argument("--zugkarte", type=Path, default=Path(__file__).resolve().parents[2] / "docs/analyse/zufall-zugkarte.csv")
    ap.add_argument("--zuege", type=Path, help="Ausgabe: ein Zug je Zeile (Tabulator)")
    ap.add_argument("--von-rand", type=lambda v: int(v, 0))
    ap.add_argument("--von-lrandom", type=int)
    ap.add_argument("--bis-rand", type=lambda v: int(v, 0))
    ap.add_argument("--funktion", type=lambda v: int(v, 0), action="append",
                    help="Züge samt Unteraufrufen zählen (mehrfach); Vorgabe 0x36B5D, 0x3F833, 0x39DEC, 0x3ED01")
    a = ap.parse_args()
    a.funktion = a.funktion or [0x36B5D, 0x3F833, 0x39DEC, 0x3ED01]

    exe = a.exe.read_bytes()
    load, rows, writes = read_trace(a.trace)
    # Doppelter Halt: selten meldet der Debugger denselben Aufruf zweimal (gleiche Funktion, gleicher Rücksprung, Zustand
    # unverändert, direkt hintereinander). Ein echter zweiter Zug hätte den Zustand weitergeschaltet.
    dup = [r["nr"] for p, r in zip(rows, rows[1:]) if p["fn"] == r["fn"] and p["cs"] == r["cs"] and p["ip"] == r["ip"]
           and p["rand"] == r["rand"] and p["lrandom"] == r["lrandom"] and r["fn"] in ("random", "lrandom")]
    rows = [r for r in rows if r["nr"] not in set(dup)]
    mapper = Mapper(exe, load)
    zk = load_map(a.zugkarte) if a.zugkarte.exists() else {}

    out = []
    errors = []
    prev = {"rand": None, "lrandom": None}
    # Abbildung in zwei Durchgängen: eindeutige Treffer legen je Codesegment des Overlay-Puffers den Abstand Datei − Speicher
    # fest (ein geladenes Overlay bleibt eine Weile liegen); mehrdeutige oder ohne Treffer nehmen den Abstand eines
    # Nachbarn desselben Segments, wenn die Bytes dort passen (bis zu 8 verschobene Wörter).
    mapped = [mapper.file_of(r["cs"], r["ip"], r["ctx"], r["ret"]) for r in rows]
    for k, r in enumerate(rows):
        if mapped[k][0] is not None:
            continue
        lin = r["cs"] * 16 + r["ip"]
        for d in sorted(range(len(rows)), key=lambda j: abs(j - k))[:400]:
            if mapped[d][0] is None or mapped[d][1] != "Overlay" or rows[d]["cs"] != r["cs"]:
                continue
            f = mapped[d][0] - (rows[d]["cs"] * 16 + rows[d]["ip"]) + lin
            if (not mapped[k][2] or f in mapped[k][2]) and mapper._fits(f - r["ret"], r["ctx"], limit=8):
                mapped[k] = (f, "Overlay (Nachbar)", [f])
                break
    dropped: list[str] = []
    fixes = realign(rows, mapped, mapper, exe, dropped)
    # Kette: Rücksprünge der Aufrufer (BP-Kette) auf die Datei abbilden, dazu die umschließende Funktion.
    chain_cache: dict[tuple, int | None] = {}
    fn_cache: dict[int, int | None] = {}

    def fn_of(site: int) -> int | None:
        if site not in fn_cache:
            z = zk.get(site)
            fn_cache[site] = int(z["funktion"], 16) if z and z.get("funktion", "").startswith("0x") else function_of(exe, site)
        return fn_cache[site]

    for k, r in enumerate(rows):
        sites = []
        f0 = mapped[k][0]
        sites.append(f0 - 5 if f0 is not None else None)
        for cs, ip, cx in r["kette"]:
            key = (cs, ip, cx)
            if key not in chain_cache:
                chain_cache[key] = mapper.file_of(cs, ip, cx, 48)[0] if cx else None
            ff = chain_cache[key]
            sites.append(ff - 5 if ff is not None else None)
        r["sites"] = sites
        r["fns"] = [fn_of(x) if x is not None else None for x in sites]

    for k, r in enumerate(rows):
        fn = r["fn"]
        f, how, _ = mapped[k]
        site = f - 5 if f is not None else None
        z = zk.get(site, {}) if site is not None else {}
        ar = r["args"]
        if fn == "random":
            lo, hi = s16(ar[0]), s16(ar[1])
            res = random_result(r["rand"], lo, hi)
            stream, before = "rand", r["rand"]
        elif fn == "lrandom":
            lo, hi = s32(ar[0] | ar[1] << 16), s32(ar[2] | ar[3] << 16)
            res = lrandom_result(r["lrandom"], lo, hi)
            stream, before = "lrandom", r["lrandom"]
        elif fn == "srand":
            lo = hi = None
            res = ar[0]
            stream, before = None, r["rand"]
        else:   # rand selbst (nur mit -MitRand): gehört zum vorigen random
            lo = hi = None
            res = (rand_step(r["rand"]) >> 16) & 0x7FFF
            stream, before = None, r["rand"]
        # Kette prüfen: Zustand vor diesem Zug = ein Schritt nach dem Zustand vor dem vorigen Zug desselben Stroms.
        if stream:
            p = prev[stream]
            step = rand_step if stream == "rand" else lrandom_step
            if p is not None and step(p) != before:
                errors.append(f"Nr {r['nr']}: {stream}-Zustand {before:#x} folgt nicht auf {p:#x} (Zug ausserhalb der Haltepunkte?)")
            prev[stream] = before
        if fn == "srand":
            prev["rand"] = None   # neuer Startwert; der nächste Zug beginnt bei ihm (Prüfung unten)
        out.append({
            "nr": r["nr"], "gen": fn, "lo": lo, "hi": hi, "erg": res,
            "stelle": f"0x{site:05X}" if site is not None else "?", "ruecksprung": f"{r['cs']:04X}:{r['ip']:04X}",
            "abbildung": how, "funktion": z.get("funktion", ""), "bereich": z.get("bereich", ""),
            "vorher": before, "karte": "ja" if z else ("" if site is None else "nein"),
            "sites": r["sites"], "fns": r["fns"], "bps": r["bps"],
        })
        step = next((r["sites"][i] for i in range(len(r["sites"])) if r["fns"][i] == DAY_FN and r["sites"][i] is not None), None)
        out[-1]["schritt"], out[-1]["remake"] = day_step(step) if step is not None else ("", "")

    # srand setzt den Zustand: der erste random danach muss bei seed beginnen.
    for i, o in enumerate(out):
        if o["gen"] == "srand":
            nxt = next((p for p in out[i + 1:] if p["gen"] in ("random", "srand")), None)
            if nxt and nxt["gen"] == "srand":
                continue
            if nxt and nxt["vorher"] != o["erg"]:
                errors.append(f"Nr {nxt['nr']}: rand-Zustand {nxt['vorher']:#x} nach srand({o['erg']:#x})")

    # Abschnitt zwischen zwei Hauptmenüs: Zustände vorher entlang der Kette bis zum Zielzustand.
    sel = out
    if a.von_rand is not None:
        i0 = next((i for i, o in enumerate(out) if o["gen"] == "random" and o["vorher"] == a.von_rand), None)
        if i0 is None:
            errors.append(f"rand-Zustand {a.von_rand:#x} nicht im Mitschnitt")
            sel = []
        else:
            if a.von_lrandom is not None:   # lrandom-Züge vor dem ersten rand-Zug des Abschnitts mitnehmen
                while i0 > 0 and out[i0 - 1]["gen"] == "lrandom" and out[i0 - 1]["vorher"] != a.von_lrandom:
                    i0 -= 1
                if i0 > 0 and out[i0 - 1]["gen"] == "lrandom":
                    i0 -= 1
            i1 = len(out)
            if a.bis_rand is not None:
                i1 = next((i for i, o in enumerate(out) if i >= i0 and o["gen"] == "random" and rand_step(o["vorher"]) == a.bis_rand), None)
                if i1 is None:
                    errors.append(f"rand-Zustand {a.bis_rand:#x} (nach dem Abschnitt) nicht erreicht")
                    i1 = len(out) - 1
                i1 += 1
                while i1 < len(out) and out[i1]["gen"] == "lrandom":   # lrandom bis zum nächsten rand-Zug gehört noch dazu
                    i1 += 1
            sel = out[i0:i1]

    # Schritt ohne Tagesfunktion in der Kette: Der Overlay-Verwalter ersetzt den Rücksprung einer ausgelagerten Funktion
    # durch seine Falle (IP < 48), dort endet die Kette. Dann gilt der Schritt des nächsten Zugs davor (sonst danach),
    # dessen Kette die äußerste erkannte Funktion dieses Zugs enthält.
    for o in out:   # Rückfall 1: direkt von der Tagesfunktion gerufene Funktion in der Kette
        if not o["schritt"] and o["gen"] in ("random", "lrandom"):
            site = next((DAY_CALLS[f] for f in reversed(o["fns"]) if f in DAY_CALLS), None)
            if site is not None:
                o["schritt"], o["remake"] = day_step(site)
                o["geerbt"] = True
    for i, o in enumerate(out):   # Rückfall 2: Nachbar mit derselben äußeren Funktion
        if o["schritt"] or o["gen"] not in ("random", "lrandom"):
            continue
        outer = next((f for f in reversed(o["fns"]) if f is not None), None)
        if outer is None:
            continue
        for j in list(range(i - 1, max(i - 3000, -1), -1)) + list(range(i + 1, min(i + 3000, len(out)))):
            q = out[j]
            if q["schritt"] and not q.get("geerbt") and outer in q["fns"]:
                o["schritt"], o["remake"], o["geerbt"] = q["schritt"], q["remake"], True
                break

    direct = [i for i, o in enumerate(out) if o["schritt"] and not o.get("geerbt")]
    for i, o in enumerate(out):   # Rückfall 3: zwischen zwei Zügen desselben Schritts
        if o["schritt"] or o["gen"] not in ("random", "lrandom"):
            continue
        p = max((j for j in direct if j < i), default=None)
        n = min((j for j in direct if j > i), default=None)
        if p is not None and n is not None and out[p]["schritt"] == out[n]["schritt"]:
            o["schritt"], o["remake"], o["geerbt"] = out[p]["schritt"], out[p]["remake"], True
        elif p is not None or n is not None:
            o["schritt"] = "zwischen " + " und ".join(out[j]["schritt"] for j in (p, n) if j is not None)

    cnt = Counter(o["gen"] for o in sel)
    print(f"Mitschnitt {a.trace.name}: {len(rows) + len(dup)} Halte, Ladesegment {load:04X}"
          + (f", doppelt gemeldet und verworfen: Nr {', '.join(map(str, dup))}" if dup else ""))
    print("Abschnitt: " + ", ".join(f"{k} {v}" for k, v in sorted(cnt.items())))
    unmapped = [o for o in sel if o["stelle"] == "?"]
    notmap = [o for o in sel if o["karte"] == "nein"]
    print(f"Aufrufstellen ohne Abbildung: {len(unmapped)}, nicht in der Zugkarte: {len(notmap)}")
    print(f"Halte mit verschobenem Stapel korrigiert: {len(fixes)}")
    for x in fixes:
        print("  " + x)
    print(f"Halte mit verschobenem Stapel ohne Korrektur (Stelle verworfen, zählt als ohne Abbildung): {len(dropped)}")
    for x in dropped:
        print("  " + x)
    by_fn = Counter((o["gen"], o["funktion"] or o["stelle"]) for o in sel if o["gen"] in ("random", "lrandom"))
    print("Züge je Funktion (Generator, Funktion der Zugkarte, Anzahl):")
    for (g, fn), n in sorted(by_fn.items(), key=lambda kv: (-kv[1], kv[0])):
        print(f"  {g:8} {fn:10} {n}")
    if any(o["sites"][1:] for o in sel):
        print("Züge je Schritt der Tagesfunktion 0x54C9F (Generator, Schritt, Anzahl):")
        steps = Counter((o["gen"], o["schritt"] or "außerhalb") for o in sel if o["gen"] in ("random", "lrandom"))
        for (g, st), n in sorted(steps.items(), key=lambda kv: (kv[0][1], kv[0][0])):
            print(f"  {g:8} {st:22} {n}")
        print("Züge in Funktionen samt Unteraufrufen (Generator, Funktion, Züge, Aufrufe, Züge je Aufruf):")
        for want in a.funktion:
            for g in ("random", "lrandom"):
                calls: Counter = Counter()
                for o in sel:
                    if o["gen"] != g or want not in o["fns"]:
                        continue
                    i = o["fns"].index(want)
                    # Kennung des Aufrufs: BP seines Rahmens (bps[i]); ohne BP-Kette die Aufrufstelle darüber.
                    ident = o["bps"][i] if i < len(o["bps"]) else (o["sites"][i + 1] if i + 1 < len(o["sites"]) else None)
                    calls[(o["schritt"], ident, o["sites"][i + 1] if i + 1 < len(o["sites"]) else None)] += 1
                if calls:
                    per = sorted(Counter(calls.values()).items())
                    print(f"  {g:8} 0x{want:05X} {sum(calls.values()):6} {len(calls):4}   "
                          + ", ".join(f"{n}×{c}" for n, c in per))
    if writes:
        # Schreiber je Feld: Befehl nach dem Schreiben (Datei), Funktion, Schritt der Tagesfunktion über die Kette; Abschnitt
        # über die Nummer (vor dem ersten bzw. nach dem letzten Zug des gewählten Abschnitts).
        n0 = sel[0]["nr"] if sel else None
        n1 = sel[-1]["nr"] if sel else None
        per: dict[str, list] = {}
        for w in writes:
            f, how, _ = mapper.file_of(w["cs"], w["ip"], w["ctx"], 48)
            fns = []
            sites = [None if f is None else f]
            for cs, ip, cx in w["kette"]:
                ff = mapper.file_of(cs, ip, cx, 48)[0] if cx else None
                sites.append(ff - 5 if ff is not None else None)
            fns = [fn_of(x) if x is not None else None for x in sites]
            st = next((sites[i] for i in range(len(sites)) if fns[i] == DAY_FN and sites[i] is not None), None)
            step = day_step(st)[0] if st is not None else ""
            phase = "" if n0 is None else ("vor" if w["nr"] < n0 else ("nach" if w["nr"] > n1 else "im Abschnitt"))
            where = f"0x{f:05X}" if f is not None else (f"{w['cs']:04X}:{w['ip']:04X} (außerhalb em.exe)" if w["cs"] >= 0xA000
                                                         else f"{w['cs']:04X}:{w['ip']:04X} ({how})")
            for item in w["was"]:
                name, ch = item.split("=")
                per.setdefault(name, []).append((w["nr"], ch, where, f"0x{fns[0]:05X}" if fns[0] else "?", step, phase,
                                                 "" if w["halt"] else " ohne Halt",
                                                 " ".join("?" if x is None else f"0x{x:05X}" for x in sites[1:])))
        print("Schreiber je Feld (Nr, alt>neu, Befehl danach, Funktion, Schritt, Abschnitt, Kette):")
        for name in sorted(per):
            print(f"  {name}: {len(per[name])} Schreibvorgänge")
            seen = Counter((x[2], x[3], x[4], x[5]) for x in per[name])
            for (where, fn, step, phase), n in seen.most_common():
                ex = next(x for x in per[name] if (x[2], x[3], x[4], x[5]) == (where, fn, step, phase))
                print(f"    {n:5}× nach {where} in {fn} {step or '-'} [{phase}] z. B. Nr {ex[0]} {ex[1]}{ex[6]}; Kette {ex[7]}")
    for e in errors[:20]:
        print("FEHLER " + e)
    if len(errors) > 20:
        print(f"FEHLER … {len(errors) - 20} weitere")

    if a.zuege:
        with a.zuege.open("w", encoding="utf-8", newline="") as fh:
            fh.write("# Nr\tStrom\tvon\tbis\tErgebnis\tAufrufstelle\tFunktion\tBereich\tZustand vorher\tRücksprung\t"
                     "Schritt\tRemake-Bereich\tKette\n")
            for o in sel:
                strom = {"random": "rand", "lrandom": "lrandom"}.get(o["gen"], o["gen"])
                vor = f"0x{o['vorher']:08X}" if o["gen"] != "lrandom" else str(o["vorher"])
                fh.write(f"{o['nr']}\t{strom}\t{'' if o['lo'] is None else o['lo']}\t{'' if o['hi'] is None else o['hi']}\t"
                         f"{o['erg']}\t{o['stelle']}\t{o['funktion']}\t{o['bereich']}\t{vor}\t{o['ruecksprung']}\t"
                         f"{o['schritt']}\t{o['remake']}\t"
                         + " ".join("?" if x is None else f"0x{x:05X}" for x in o["sites"][1:]) + "\n")
    return 1 if errors else 0


if __name__ == "__main__":
    sys.exit(main())
