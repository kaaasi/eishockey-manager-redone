#!/usr/bin/env python3
"""Call sites of the random number generators in em.exe (track `re-zufall`, part 3 of the draw map).

Usage:
    python3 tools/reverse-engineering/zufall/zugkarte.py <em.exe> [--csv <datei>] [--pfad 0x437D5] [--fenster]

Lists every direct call of rand (file 0x24DF), random(lo, hi) (0xC037), lrandom(lo, hi) (0xBFD5), the lrandom warm-up
(0x25AF9) and srand(time(0)) (0x25B31) with the enclosing function (function map of funktionskarte.py), its region
the constant arguments pushed right before the call ("?" = computed at run time) and the remake files whose comments
name the enclosing function. Without --csv the list is printed as CSV to stdout.

--pfad <function> prints the call tree below a function restricted to callees that reach a generator through direct
calls (indirect calls through pointers are not followed; the fatal error handler 0x25B4A is cut off; window 0xB155 never
draws and is left out).

--fenster lists every call of window 0xB155 with its pushed arguments; it draws only with style bits 0x02 and 0x08.

Only addresses and numbers are printed, no code bytes.
"""
from __future__ import annotations

import argparse
import csv
import re
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent))
import funktionskarte as fk  # noqa: E402

GENERATORS = {0x024DF: "rand", 0x0C037: "random", 0x0BFD5: "lrandom", 0x25AF9: "lrandom-aufwaermen",
              0x25B31: "srand-time"}
CUT = {0x25B4A}  # fatal error handler: ends the program, its draws never matter
# Window 0xB155 draws random(0, 2) only with style bits 0x02 and 0x08; all 65 direct calls push a constant style of 0..3
# and no far pointer to it exists, so the draw at 0xB398 never runs (--fenster lists the calls).
WINDOW = 0x0B155
SILENT = {WINDOW}

PUSH_IMM = re.compile(r"^push (?:word |byte )?(?:\+)?(-?0x[0-9a-f]+|\d+)$")
MOV_IMM = re.compile(r"^mov (ax|al|dx|cx|bx),(-?0x[0-9a-f]+|\d+)$")
FAR_CALL = re.compile(r"^call (?:far )?0x([0-9a-f]+):0x([0-9a-f]+)$")
NEAR_CALL = re.compile(r"^call 0x([0-9a-f]+)$")


def arguments(code, idx: int, count: int) -> list[str]:
    """Constant arguments of a C call (pushed in reverse order) from the instructions before code[idx]."""
    regs: dict[str, str] = {}
    pushed: list[str] = []
    j = idx - 1
    seq = []
    while j >= 0 and len(seq) < 3 * count + 6:
        seq.append(code[j][2])
        if code[j][2].startswith(("call", "ret", "jmp")) or code[j][2].startswith("j"):
            break
        j -= 1
    for text in reversed(seq):
        m = MOV_IMM.match(text)
        if m:
            reg = m.group(1).replace("al", "ax")
            regs[reg] = str(int(m.group(2), 0))
            continue
        if text.startswith("xor ") and text[4:6] == text[7:9]:
            regs[text[4:6]] = "0"
            continue
        if text.startswith("push "):
            arg = text[5:]
            m = PUSH_IMM.match(text)
            if m:
                pushed.append(str(int(m.group(1), 0)))
            elif arg in regs:
                pushed.append(regs[arg])
            else:
                pushed.append("?")
            continue
        if text.startswith(("pop", "add sp")):
            continue
        # any other instruction may change registers: forget values of the written register
        m = re.match(r"^\w+ (\w\w)[,\s]", text + " ")
        if m and m.group(1) in regs:
            regs.pop(m.group(1))
    return list(reversed(pushed[-count:])) if len(pushed) >= count else ["?"] * count


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("exe")
    ap.add_argument("--repo", default=str(HERE.parents[2]))
    ap.add_argument("--csv")
    ap.add_argument("--pfad", type=lambda v: int(v, 0))
    ap.add_argument("--fenster", action="store_true", help="Aufrufe des Fensters 0xB155 mit Stil (Bit 0x08 zieht)")
    a = ap.parse_args()
    exe = Path(a.exe).read_bytes()
    an = fk.Analyzer(exe)
    an.run()
    rc = fk.RefCollector(an)
    rc.scan_code(Path(a.repo))
    rc.scan_docs(Path(a.repo))
    rows = []
    edges: dict[int, list[tuple[int, int]]] = {}
    for r in an.regions:
        code = an.code[r.key]
        for i, (off, raw, text) in enumerate(code):
            addr = r.start + off
            tgt = None
            m = FAR_CALL.match(text)
            if m and raw[0] == 0x9A:
                tgt = an.resolve_far(r, int(m.group(1), 16), int(m.group(2), 16))
            else:
                m = NEAR_CALL.match(text)
                if m and raw[0] == 0xE8:
                    tgt = r.start + int(m.group(1), 16)
            if tgt is None:
                continue
            caller = an.func_at(addr)
            if caller is None:
                continue
            edges.setdefault(caller.start, []).append((addr, tgt))
            if a.fenster and tgt == WINDOW:
                args = arguments(code, i, 8)
                style = args[7]
                draws = "?" if style == "?" else ("ja" if int(style) & 0x0A == 0x0A else "nein")
                print(f"0x{addr:05X} Funktion 0x{caller.start:05X} x={args[2]} y={args[3]} b={args[4]} h={args[5]} "
                      f"Stil={style} zieht={draws}")
            if tgt in GENERATORS:
                gen = GENERATORS[tgt]
                n = {"random": 2, "lrandom": 4}.get(gen, 0)
                args = arguments(code, i, n) if n else []
                if gen == "lrandom" and "?" not in args:
                    lo = int(args[0]) & 0xFFFF | (int(args[1]) & 0xFFFF) << 16
                    hi = int(args[2]) & 0xFFFF | (int(args[3]) & 0xFFFF) << 16
                    args = [str(fk_s32(lo)), str(fk_s32(hi))]
                elif gen == "lrandom":
                    args = ["?", "?"]
                rows.append(dict(adresse=f"0x{addr:05X}", funktion=f"0x{caller.start:05X}", bereich=region_name(r),
                                 status=caller.status, generator=gen, lo=args[0] if args else "",
                                 hi=args[1] if len(args) > 1 else "", remake=remake_files(caller)))
    if a.fenster:
        return 0
    if a.pfad is not None:
        print_tree(a.pfad, edges, an)
        return 0
    out = open(a.csv, "w", newline="") if a.csv else sys.stdout
    w = csv.DictWriter(out, fieldnames=list(rows[0].keys()))
    w.writeheader()
    w.writerows(rows)
    print(f"{len(rows)} Aufrufstellen", file=sys.stderr)
    return 0


def remake_files(func) -> str:
    """Remake files whose comments name the enclosing function (coverage hits in src/)."""
    files = []
    for hits in func.refs.values():
        for h in hits:
            if h.startswith("src/"):
                name = h.split("/")[-1].split(":")[0]
                if name not in files:
                    files.append(name)
    return ";".join(files[:4]) + (";…" if len(files) > 4 else "") if files else "–"


def fk_s32(v: int) -> int:
    return v - (1 << 32) if v & 0x80000000 else v


def region_name(r) -> str:
    return f"Ov 0x{r.stub:X}" if r.stub is not None else f"Basis 0x{r.seg:X}"


def reaching(edges) -> set[int]:
    reach = set(GENERATORS)
    changed = True
    while changed:
        changed = False
        for f, cs in edges.items():
            if f in reach or f in CUT or f in SILENT:
                continue
            if any(t in reach for _, t in cs):
                reach.add(f)
                changed = True
    return reach


def print_tree(root: int, edges, an, depth: int = 0, seen=None, reach=None) -> None:
    reach = reach or reaching(edges)
    seen = seen if seen is not None else set()
    if depth == 0:
        print(f"0x{root:05X}")
    for site, tgt in edges.get(root, []):
        if tgt not in reach:
            continue
        name = GENERATORS.get(tgt, "")
        mark = " (schon gezeigt)" if tgt in seen and not name else ""
        print(f"{'  ' * (depth + 1)}{site:#07x} -> 0x{tgt:05X} {name}{mark}")
        if not name and tgt not in seen:
            seen.add(tgt)
            print_tree(tgt, edges, an, depth + 1, seen, reach)


if __name__ == "__main__":
    sys.exit(main())
