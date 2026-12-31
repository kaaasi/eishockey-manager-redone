#!/usr/bin/env python3
"""Branch map of em.exe: every conditional jump and jump table of the game code (track `zweigabdeckung`, #1276).

Usage (path of em.exe first):
    zweige.py <em.exe> zaehlen                     number of branches per region
    zweige.py <em.exe> liste [--write]             all branches as CSV; --write updates docs/analyse/zweigabdeckung.csv
                                                   (generated columns are renewed, manual columns are kept by address)
    zweige.py <em.exe> pruefen                     target/actual numbers per topic; return code 1 on any mistake in the CSV or if a
                                                   branch of class "fehlt" is not listed in docs/analyse/zweigabdeckung.md or
                                                   zweigabdeckung-36-*.md
    zweige.py <em.exe> zuordnen <file.tsv> ...     merges assignments (address, class, place, reason) into the CSV; changes only the
                                                   manual columns of the named rows and checks only these rows
    zweige.py <em.exe> lesen 0xA484 [0x54C9F ...]  condensed listing of whole functions for reading; stdout only,
                                                   never commit the output (it is an excerpt of the original)

A branch is a conditional jump (Jcc, JCXZ, LOOP) or a `jmp [cs:bx+table]` that can be reached from a function start by following
the code. Bytes that are only reached by the linear sweep (jump tables, padding) are not counted.

Builds on ../funktionskarte.py (layout, function starts, evidence in src/ and docs/). Only addresses and own words are written.
"""

from __future__ import annotations

import argparse
import csv
import re
import struct
import sys
from collections import Counter, defaultdict
from dataclasses import dataclass
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import funktionskarte as fk  # noqa: E402

COND = re.compile(r"^(j(?!mp)[a-z]+|loop[a-z]*) (?:short |near )?0x([0-9a-f]+)$")
JUMP = re.compile(r"^jmp (?:short |near )?0x([0-9a-f]+)$")
TABLE = re.compile(r"^jmp (?:word )?\[cs:bx\+0x([0-9a-f]+)\]$")
BOUND = re.compile(r"^cmp bx,(?:byte \+|word )?0x([0-9a-f]+)$")
STOP = re.compile(r"^(ret|retf|iret)\b|^jmp ")

CLASSES = ("umgesetzt", "ohne Wirkung", "bewusst anders", "fehlt")
GENERATED = ["adresse", "funktion", "bereich", "thema", "art", "fundstelle", "abstand"]
MANUAL = ["zuordnung", "stelle", "grund"]

# Topics of the assignment (order = order of work). A function belongs to exactly one topic; the rest is "übrige".
TOPICS: dict[str, list[int]] = {}
TOPIC_ORDER = ["Spiel", "Tagesablauf", "Saisonwechsel", "Wettbewerbe", "Bildschirme mit Regeln"]
REST = "übrige"


def load_topics() -> None:
    path = Path(__file__).with_name("themen.tsv")
    if not path.exists():
        return
    for line in path.read_text(encoding="utf-8").splitlines():
        if line.strip() and not line.startswith("#"):
            topic, addr = line.split("\t")[:2]
            TOPICS.setdefault(topic, []).append(int(addr, 16))


@dataclass
class Branch:
    addr: int
    func: fk.Function
    kind: str
    cases: int = 0
    where: str = ""
    distance: int | None = None


class Refs(fk.RefCollector):
    """Collects every address with its place instead of one status per function."""

    def __init__(self, an: fk.Analyzer):
        super().__init__(an)
        self.points: dict[int, list[tuple[int, int, str]]] = defaultdict(list)

    def mark(self, first, last, status, where, is_call=False):
        super().mark(first, last, status, where, is_call)
        f = self.an.func_at(first)
        if f is not None and where.startswith("src"):
            self.points[f.start].append((first, last, re.sub(r":\d+$", "", where.replace("\\", "/")).split("/")[-1]))


class Map:
    def __init__(self, exe: Path, repo: Path, refs: bool = True):
        self.an = fk.Analyzer(exe.read_bytes())
        self.an.run()
        self.insn: dict[str, dict[int, tuple[bytes, str]]] = {}
        self.reached: dict[str, set[int]] = {}
        self.tables: dict[int, list[int]] = {}   # file address of the jump -> targets (region offsets)
        for r in self.an.regions:
            if not fk.is_system(r):
                self._follow(r)
        self.branches = self._collect()
        if refs:
            rc = Refs(self.an)
            rc.scan_code(repo)
            self._nearest(rc.points)

    def _follow(self, r: fk.Region) -> None:
        starts = {f.start - r.start for f in self.an.functions if f.region is r}
        sync = set(starts)
        while True:
            code = {off: (raw, text) for off, raw, text in fk.disassemble(self.an.exe, r, sorted(sync))}
            seen: set[int] = set()
            todo = list(starts)
            lost: set[int] = set()
            while todo:
                pc = todo.pop()
                bound = None
                while pc not in seen and 0 <= pc < r.size:
                    if pc not in code:
                        lost.add(pc)
                        break
                    seen.add(pc)
                    raw, text = code[pc]
                    m = BOUND.match(text)
                    if m:
                        bound = int(m.group(1), 16)
                    m = COND.match(text)
                    if m:
                        # the bound check may jump over a `jmp default` to the table: keep the bound for the target
                        self._bound[(r.key, int(m.group(2), 16))] = bound if bound is not None else \
                            self._bound.get((r.key, int(m.group(2), 16)))
                        todo.append(int(m.group(2), 16))
                    m = JUMP.match(text)
                    if m:
                        todo.append(int(m.group(1), 16))
                        break
                    m = TABLE.match(text)
                    if m:
                        n = bound
                        if n is None:  # shl bx,1 is the target of the bound check
                            n = self._bound.get((r.key, pc - 2))
                        if n is None:
                            raise SystemExit(f"Sprungtabelle ohne Grenze bei {r.start + pc:#x}")
                        base = r.start + int(m.group(1), 16)
                        targets = list(struct.unpack_from(f"<{n + 1}H", self.an.exe, base))
                        self.tables[r.start + pc] = targets
                        todo.extend(targets)
                        break
                    if STOP.match(text):
                        break
                    pc += len(raw)
            if not lost - sync:
                break
            sync |= lost
        if lost:
            raise SystemExit(f"{r.name}: nicht decodierbar: {sorted(hex(r.start + x) for x in lost)}")
        self.insn[r.key], self.reached[r.key] = code, seen

    _bound: dict[tuple[str, int], int | None] = {}

    def _collect(self) -> list[Branch]:
        out = []
        for r in self.an.regions:
            if fk.is_system(r):
                continue
            code = self.insn[r.key]
            for off in sorted(self.reached[r.key]):
                raw, text = code[off]
                addr = r.start + off
                f = self.an.func_at(addr)
                m = COND.match(text)
                if m:
                    out.append(Branch(addr, f, self._kind(r, off, int(m.group(2), 16))))
                elif addr in self.tables:
                    n = len(self.tables[addr])
                    out.append(Branch(addr, f, f"Tabelle {n} Fälle", n))
        return sorted(out, key=lambda b: b.addr)

    def _kind(self, r: fk.Region, off: int, target: int) -> str:
        """Loop condition = jumps backwards, directly or by skipping a backward `jmp`; everything else decides something."""
        raw, _ = self.insn[r.key][off]
        nxt = off + len(raw)
        if target <= off:
            return "Schleife"
        text = self.insn[r.key].get(nxt, (b"", ""))
        m = JUMP.match(text[1])
        if m and int(m.group(1), 16) <= off and target == nxt + len(text[0]):
            return "Schleife"
        for t in (off + len(raw), target):
            if TABLE.match(self.insn[r.key].get(t + 2, (b"", ""))[1]):
                return "Tabellengrenze"
        return "Bedingung"

    def _nearest(self, points: dict[int, list[tuple[int, int, str]]]) -> None:
        for b in self.branches:
            best = None
            for first, last, where in points.get(b.func.start, []):
                d = 0 if first <= b.addr <= last else min(abs(b.addr - first), abs(b.addr - last))
                key = (d, where)
                if best is None or key < best:
                    best = key
            if best:
                b.distance, b.where = best

    # ------------------------------------------------------------ reading
    def read(self, start: int) -> str:
        f = self.an.func_at(start)
        r = f.region
        code = self.insn[r.key]
        offs = sorted(o for o in self.reached[r.key] if f.start <= r.start + o < f.end)
        labels = set()
        for o in offs:
            for rx, g in ((COND, 2), (JUMP, 1)):
                m = rx.match(code[o][1])
                if m:
                    labels.add(int(m.group(g), 16))
            labels.update(self.tables.get(r.start + o, []))
        lines = [f"==== {f.start:05X}–{f.end - 1:05X} {fk.region_label(r)} gerufen von "
                 + " ".join(f"{c:05X}" for c in sorted(f.callers))]
        cur = ""
        for o in offs:
            addr, text = r.start + o, code[o][1]
            if o in labels:
                if cur:
                    lines.append(cur)
                    cur = ""
                cur = f"{addr:05X}:"
            branch = False
            m = COND.match(text)
            if m:
                text, branch = f"{m.group(1)} →{r.start + int(m.group(2), 16):05X}", True
            elif addr in self.tables:
                text = "Tabelle " + " ".join(f"{k}→{r.start + t:05X}" for k, t in enumerate(self.tables[addr]))
                branch = True
            elif JUMP.match(text):
                text = f"jmp →{r.start + int(JUMP.match(text).group(1), 16):05X}"
            elif fk.FAR_CALL.match(text):
                m = fk.FAR_CALL.match(text)
                seg, tgt = int(m.group(2), 16), self.an.resolve_far(r, int(m.group(2), 16), int(m.group(3), 16))
                known = {0x3CA: "LXMUL", 0x47C: "LDIV"}
                text = "call " + (known.get(int(m.group(3), 16), f"rt:{m.group(3)}") if seg == 0 else
                                  f"F{tgt:05X}" if tgt else text)
            elif fk.NEAR_CALL.match(text):
                text = f"call F{r.start + int(fk.NEAR_CALL.match(text).group(1), 16):05X}"
            elif text in ("push cs", "nop", "pop cx") or text.startswith("add sp"):
                continue
            else:
                m = fk.IMM.match(text)
                s = self.an.dgroup_string(int(m.group(2), 16)) if m and text.startswith(("push", "mov ax")) else None
                if s:
                    text += f" „{s[:30]}“"
            text = re.sub(r"\b(byte|word|short) \+?|0x(?=[0-9a-f])", "", text)
            if branch:
                lines.append(f"{cur} | #{addr:05X} {text}")
                cur = ""
            else:
                cur += (" " if cur.endswith(":") else "; " if cur else "  ") + text
                if len(cur) > 150:
                    lines.append(cur)
                    cur = ""
        if cur:
            lines.append(cur)
        return "\n".join(lines)


# ---------------------------------------------------------------- CSV

def topic_of() -> dict[int, str]:
    out: dict[int, str] = {}
    for topic, funcs in TOPICS.items():
        for a in funcs:
            if a in out:
                raise SystemExit(f"themen.tsv: {a:#x} doppelt")
            out[a] = topic
    return out


def rows(mp: Map, old: dict[str, dict[str, str]]) -> list[dict[str, str]]:
    topics = topic_of()
    starts = {f.start for f in mp.an.functions}
    for a in topics:
        if a not in starts:
            raise SystemExit(f"themen.tsv: {a:#x} ist kein Funktionsanfang")
    out = []
    for b in mp.branches:
        key = f"0x{b.addr:05X}"
        row = {"adresse": key, "funktion": f"0x{b.func.start:05X}", "bereich": fk.region_label(b.func.region),
               "thema": topics.get(b.func.start, REST), "art": b.kind, "fundstelle": b.where,
               "abstand": "" if b.distance is None else str(b.distance)}
        row.update({c: old.get(key, {}).get(c, "") for c in MANUAL})
        out.append(row)
    return out


def read_csv(path: Path) -> dict[str, dict[str, str]]:
    if not path.exists():
        return {}
    with path.open(encoding="utf-8", newline="") as fh:
        return {row["adresse"]: row for row in csv.DictReader(fh)}


def write_csv(data: list[dict[str, str]], fh) -> None:
    wr = csv.DictWriter(fh, GENERATED + MANUAL, lineterminator="\n")
    wr.writeheader()
    wr.writerows(data)


def merge(old: dict[str, dict[str, str]], known: set[str], files: list[Path]) -> set[str]:
    """Writes the manual columns of the named rows into `old`, returns their addresses."""
    named: set[str] = set()
    for path in files:
        for no, line in enumerate(path.read_text(encoding="utf-8").splitlines(), 1):
            if not line.strip() or line.startswith("#"):
                continue
            parts = [p.strip() for p in line.split("\t")] + ["", "", ""]
            try:
                key = f"0x{int(parts[0], 16):05X}"
            except ValueError:
                raise SystemExit(f"{path}:{no}: keine Adresse: {parts[0]}")
            if key not in known:
                raise SystemExit(f"{path}:{no}: {key} ist kein Zweig")
            if key not in old:
                raise SystemExit(f"{path}:{no}: {key} fehlt in der CSV, zuerst „liste --write“")
            if parts[1] not in CLASSES:
                raise SystemExit(f"{path}:{no}: unbekannte Zuordnung „{parts[1]}“")
            old[key].update(zip(MANUAL, parts[1:4]))
            named.add(key)
    return named


def reports(target: Path) -> list[Path]:
    """Reports that may explain a missing branch: the main report and those of the tracks of round 36."""
    return [p for p in [target.with_suffix(".md"), *sorted(target.parent.glob("zweigabdeckung-36-*.md"))] if p.exists()]


def check(data: list[dict[str, str]], repo: Path) -> list[str]:
    """Every assignment names what its class needs; a place is `File.cs:Member` and must exist."""
    sources: dict[str, str] = {}
    for p in (repo / "src").rglob("*.cs"):
        sources[p.name] = sources.get(p.name, "") + p.read_text(encoding="utf-8", errors="replace")
    errors = []
    for row in data:
        cls, place, reason = (row[c] for c in MANUAL)
        if not cls:
            if place or reason:
                errors.append(f"{row['adresse']}: Stelle oder Grund ohne Zuordnung")
            continue
        if cls not in CLASSES:
            errors.append(f"{row['adresse']}: unbekannte Zuordnung „{cls}“")
        if cls in ("umgesetzt", "bewusst anders") and not place:
            errors.append(f"{row['adresse']}: {cls} ohne Stelle")
        if cls != "umgesetzt" and not reason:
            errors.append(f"{row['adresse']}: {cls} ohne Grund")
        for one in filter(None, (x.strip() for x in place.split(";"))):
            name, _, member = one.partition(":")
            if name not in sources:
                errors.append(f"{row['adresse']}: Datei fehlt: {name}")
            elif not member or not re.search(rf"\b{re.escape(member)}\b", sources[name]):
                errors.append(f"{row['adresse']}: {name} enthält „{member}“ nicht")
    return errors


def summary(data: list[dict[str, str]], column: str, order: list[str]) -> str:
    out = ["| " + ("Thema" if column == "thema" else "Bereich") + " | Funktionen | Zweige (Soll) | zugeordnet (Ist) | "
           + " | ".join(CLASSES) + " | offen |", "|---|" + "---:|" * (4 + len(CLASSES))]
    for name in order + ["**Summe**"]:
        part = data if name == "**Summe**" else [r for r in data if r[column] == name]
        n = Counter(r["zuordnung"] for r in part)
        done = len(part) - n[""]
        out.append(f"| {name} | {len({r['funktion'] for r in part})} | {len(part)} | {done} | "
                   + " | ".join(str(n[c]) for c in CLASSES) + f" | {n['']} |")
    return "\n".join(out)


def report_errors(errors: list[str]) -> int:
    for e in errors:
        print(e, file=sys.stderr)
    if errors:
        print(f"{len(errors)} Fehler", file=sys.stderr)
    return 1 if errors else 0


def main() -> int:
    repo = Path(__file__).resolve().parents[3]
    ap = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    ap.add_argument("exe", type=Path)
    ap.add_argument("befehl", choices=["zaehlen", "liste", "pruefen", "zuordnen", "lesen"])
    ap.add_argument("werte", nargs="*")
    ap.add_argument("--repo", type=Path, default=repo)
    ap.add_argument("--write", action="store_true")
    args = ap.parse_args()
    target = args.repo / "docs" / "analyse" / "zweigabdeckung.csv"
    load_topics()
    mp = Map(args.exe, args.repo, refs=args.befehl != "lesen")
    if args.befehl == "lesen":
        for a in args.werte:
            print(mp.read(int(a, 16)))
        return 0
    old = read_csv(target)
    known = {f"0x{b.addr:05X}" for b in mp.branches}
    if args.befehl == "zuordnen":
        # only the named rows: generated columns of all other rows stay as they are, so parallel tracks do not collide
        named = merge(old, known, [Path(p) for p in args.werte])
        with target.open("w", encoding="utf-8", newline="") as fh:
            write_csv(list(old.values()), fh)
        return report_errors(check([row for key, row in old.items() if key in named], args.repo))
    data = rows(mp, old)
    if args.befehl == "zaehlen":
        order = list(dict.fromkeys(r["bereich"] for r in data))
        print(summary(data, "bereich", order))
        kinds = Counter(re.sub(r" \d+ Fälle", "", r["art"]) for r in data)
        print("\n" + ", ".join(f"{k}: {v}" for k, v in kinds.most_common())
              + f"; Fälle in Tabellen: {sum(b.cases for b in mp.branches)}")
        return 0
    if args.befehl == "liste" and not args.write:
        write_csv(data, sys.stdout)
        return 0
    if args.befehl == "liste":
        with target.open("w", encoding="utf-8", newline="") as fh:
            write_csv(data, fh)
    lost = [k for k in old if k not in known]
    errors = check(data, args.repo) + [f"{k}: steht in der CSV, ist aber kein Zweig" for k in lost]
    if args.befehl == "pruefen":
        # every missing branch must be explained in the report
        text = "\n".join(p.read_text(encoding="utf-8") for p in reports(target))
        errors += [f"{r['adresse']}: fehlt, steht aber in keinem Bericht (zweigabdeckung.md, zweigabdeckung-36-*.md)" for r in data
                   if r["zuordnung"] == "fehlt" and r["adresse"] not in text]
        if [r["adresse"] for r in data] != list(old):
            errors.append("CSV ist nicht auf dem Stand des Werkzeugs (Zahl oder Folge der Zweige)")
        print(summary(data, "thema", TOPIC_ORDER + [REST]))
    return report_errors(errors)


if __name__ == "__main__":
    sys.exit(main())
