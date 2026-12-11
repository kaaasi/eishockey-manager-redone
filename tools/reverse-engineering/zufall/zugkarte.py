#!/usr/bin/env python3
"""Call sites of the random number generators in em.exe (track `re-zufall`, part 3 of the draw map).

Usage:
    python3 tools/reverse-engineering/zufall/zugkarte.py <em.exe> [--csv <datei>] [--pfad 0x437D5] [--stufen 0x54C9F]
                                                                [--fenster]

Lists every direct call of rand (file 0x24DF), random(lo, hi) (0xC037), lrandom(lo, hi) (0xBFD5), the lrandom warm-up
(0x25AF9) and srand(time(0)) (0x25B31) with the enclosing function (function map of funktionskarte.py), its region
the constant arguments pushed right before the call ("?" = computed at run time) and the remake files whose comments
name the enclosing function. Without --csv the list is printed as CSV to stdout.

--pfad <function> prints the call tree below a function restricted to callees that reach a generator through direct
calls (indirect calls through pointers are not followed; the fatal error handler 0x25B4A is cut off; window 0xB155 never
draws and is left out).

--stufen <function> lists the direct calls of a function in address order that reach a generator, with the structural
condition of the call site (see condition()) and the number of generator call sites below it (used for the day order of
0x54C9F).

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


SIGN = "~cwd"
REG16 = {"al": "ax", "ah": "ax", "bl": "bx", "bh": "bx", "cl": "cx", "ch": "cx", "dl": "dx", "dh": "dx"}
OPERAND = re.compile(r"^(?:word |byte )?(\[[^\]]+\]|[a-d][xlh]|si|di|-?0x[0-9a-f]+|\d+)$")


def _operand(text: str, regs: dict[str, str], byte: bool = False) -> str | None:
    """Readable form of an operand: number, register expression or memory cell (b[...] = byte, [...] = word)."""
    m = OPERAND.match(text.strip())
    if not m:
        return None
    op = m.group(1)
    if op.startswith("["):
        return ("b" if byte else "") + op
    if op[0].isdigit() or op.startswith("-"):
        return str(int(op, 0))
    return regs.get(REG16.get(op, op))


def _simplify(expr: str) -> str:
    """Fold trailing constants: "(x+1)-1" style chains of +/- constants into one."""
    m = re.fullmatch(r"(.*?)((?:[+-]\d+)+)", expr)
    if not m or not m.group(1):
        return expr
    if re.fullmatch(r"\(?-?\d+\)?", m.group(1)):
        return str(int(m.group(1).strip("()")) + sum(int(t) for t in re.findall(r"[+-]\d+", m.group(2))))
    total = sum(int(t) for t in re.findall(r"[+-]\d+", m.group(2)))
    base = m.group(1)
    if base.startswith("(") and base.endswith(")") and base.count("(") == 1:
        base = base[1:-1]
    return base if total == 0 else f"{base}{total:+d}"


_LABELS: dict[int, set[int]] = {}


def _labels(code) -> set[int]:
    """Region offsets that are targets of direct jumps (values in registers are unknown there)."""
    key = id(code)
    if key not in _LABELS:
        found = set()
        for _, _, text in code:
            m = re.match(r"^(?:j\w+|loop\w*)(?: short| near)? 0x([0-9a-f]+)$", text)
            if m:
                found.add(int(m.group(1), 16))
        _LABELS[key] = found
    return _LABELS[key]


def expressions(code, idx: int, count: int) -> list[str]:
    """Arguments of a C call as readable expressions over locals and DGROUP cells ("?" if not traceable).

    Follows the straight-line code before code[idx] (stops at the previous call, jump, return or jump target) and tracks register
    contents through mov, xor, cbw, inc, dec, add, sub, shl by 1 and imul by a register holding a constant. Only for the
    map: the expressions name where a bound comes from; whether the cell holds a constant at run time is not decided."""
    labels = _labels(code)
    start = idx
    while start > 0 and start > idx - 40 and code[start][0] not in labels:
        t = code[start - 1][2]
        if t.startswith(("call", "ret", "jmp", "iret")) or re.match(r"^j\w+ ", t) or t.startswith("loop"):
            break
        start -= 1
    regs: dict[str, str] = {}
    pushed: list[str] = []
    for _, _, text in code[start:idx]:
        op, _, rest = text.partition(" ")
        args = [a.strip() for a in rest.split(",")] if rest else []
        dst = REG16.get(args[0], args[0]) if args else None
        byte = bool(args) and args[0] in REG16
        try:
            if op == "push":
                pushed.append(_operand(args[0], regs) or "?")
            elif op in ("pop",) or text.startswith("add sp"):
                continue
            elif op == "mov" and len(args) == 2 and args[0] in ("ah", "bh", "ch", "dh") and args[1] in ("0x0", "0"):
                # zero-extend the low byte already loaded into the register
                continue
            elif op == "mov" and len(args) == 2 and dst in ("ax", "bx", "cx", "dx", "si", "di"):
                val = _operand(args[1], regs, byte)
                regs.pop(dst, None)
                if val is not None:
                    regs[dst] = val
            elif op == "xor" and len(args) == 2 and args[0] == args[1]:
                regs[dst] = "0"
            elif op == "cbw":
                if "ax" in regs and not regs["ax"].startswith("b"):
                    regs.pop("ax")
            elif op == "cwd":
                # high word = sign extension of ax (shown as the low word alone by bound_text)
                regs["dx"] = SIGN
                if "ax" not in regs:
                    regs.pop("dx")
            elif op in ("inc", "dec") and dst in regs:
                regs[dst] = _simplify(f"({regs[dst]}){'+1' if op == 'inc' else '-1'}")
            elif op in ("add", "sub") and len(args) == 2 and dst in regs and not args[0].startswith("["):
                val = _operand(args[1], regs, byte)
                if val is None:
                    regs.pop(dst)
                elif re.fullmatch(r"-?\d+", val):
                    n = int(val)
                    n = n - 0x10000 if n >= 0x8000 else n
                    n = -n if op == "sub" else n
                    regs[dst] = _simplify(f"({regs[dst]}){n:+d}")
                else:
                    regs[dst] = f"({regs[dst]}){'+' if op == 'add' else '-'}{val}"
            elif op == "shl" and len(args) == 2 and args[1] == "1" and dst in regs:
                regs[dst] = f"({regs[dst]})*2"
            elif op == "imul" and len(args) == 1 and "ax" in regs and REG16.get(args[0], args[0]) in regs:
                regs["ax"] = f"({regs['ax']})*{regs[REG16.get(args[0], args[0])]}"
                regs.pop("dx", None)
            elif dst is not None and not (args and args[0].startswith("[")):
                regs.pop(dst, None)
                if op in ("imul", "mul", "idiv", "div"):
                    regs.pop("ax", None)
                    regs.pop("dx", None)
            else:
                for r in ("ax", "dx") if op in ("imul", "mul", "idiv", "div", "cwd") else ():
                    regs.pop(r, None)
        except (ValueError, IndexError):
            if dst:
                regs.pop(dst, None)
    if len(pushed) < count:
        return ["?"] * count
    return [_simplify(e) for e in reversed(pushed[-count:])]


EXIT = ("ret", "retf", "iret")
JCC = re.compile(r"^(j\w+|loop\w*)(?: short)? 0x([0-9a-f]+)$")
JMP = re.compile(r"^jmp(?: short| near)? 0x([0-9a-f]+)$")


def condition(code, region, func, idx: int) -> str:
    """Structural reach of code[idx] inside its function: "immer" when every path from the entry to a return or to the
    first jump backwards passes the site (so the draw happens on every call, or on every pass of a function that loops
    forever like 0x54C9F), else "bedingt"; ", Schleife" when the site lies on a cycle. Built from the control flow graph
    of the function (direct jumps; an indirect jump counts as a return, which errs towards "bedingt"). Loops with a
    constant count also come out as "bedingt": the test sits at the loop end and is not evaluated."""
    lo = next(k for k, (o, _, _) in enumerate(code) if region.start + o >= func.start)
    hi = next((k for k, (o, _, _) in enumerate(code) if region.start + o >= func.end), len(code))
    pos = {region.start + code[k][0]: k for k in range(lo, hi)}

    def succ(k: int) -> list[int]:
        text = code[k][2]
        if text.startswith(EXIT) or (text.startswith("jmp") and not JMP.match(text)):
            return []
        m = JMP.match(text)
        if m:
            t = pos.get(region.start + int(m.group(1), 16))
            return [t] if t is not None else []
        out = [k + 1] if k + 1 < hi else []
        m = JCC.match(text)
        if m:
            t = pos.get(region.start + int(m.group(2), 16))
            if t is not None:
                out.append(t)
        return out

    def reaches_exit(avoid: int) -> bool:
        seen, todo = {lo}, [lo]
        while todo:
            k = todo.pop()
            nxt = succ(k)
            # a return or a jump backwards ends the pass (the day function 0x54C9F never returns, it loops)
            if (not nxt or any(n <= k for n in nxt)) and k != avoid:
                return True
            for n in nxt:
                if n != avoid and n not in seen:
                    seen.add(n)
                    todo.append(n)
        return False

    def on_cycle() -> bool:
        seen, todo = set(), list(succ(idx))
        while todo:
            k = todo.pop()
            if k == idx:
                return True
            if k not in seen:
                seen.add(k)
                todo.extend(succ(k))
        return False

    kind = "bedingt" if reaches_exit(idx) else "immer"
    return kind + (", Schleife" if on_cycle() else "")


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("exe")
    ap.add_argument("--repo", default=str(HERE.parents[2]))
    ap.add_argument("--csv")
    ap.add_argument("--pfad", type=lambda v: int(v, 0))
    ap.add_argument("--stufen", type=lambda v: int(v, 0),
                    help="direkte Aufrufe einer Funktion in Adressfolge, die einen Generator erreichen, mit Zugstellen")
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
    sites: list[tuple[int, int, str]] = []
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
            if a.stufen is not None and caller.start == a.stufen:
                sites.append((addr, tgt, condition(code, r, caller, i)))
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
                                 hi=args[1] if len(args) > 1 else "", ausdruck=bound_text(gen, args, code, i),
                                 bedingung=condition(code, r, caller, i), remake=remake_files(caller)))
    if a.fenster:
        return 0
    if a.pfad is not None:
        print_tree(a.pfad, edges, an)
        return 0
    if a.stufen is not None:
        print_steps(sites, edges)
        return 0
    out = open(a.csv, "w", newline="") if a.csv else sys.stdout
    w = csv.DictWriter(out, fieldnames=list(rows[0].keys()))
    w.writeheader()
    w.writerows(rows)
    print(f"{len(rows)} Aufrufstellen", file=sys.stderr)
    return 0


def bound_text(gen: str, args: list[str], code, idx: int) -> str:
    """Computed bounds as expressions ("lo; hi"), empty when both bounds are constants."""
    if "?" not in args:
        return ""
    if gen == "random":
        lo, hi = expressions(code, idx, 2)
    else:
        e = expressions(code, idx, 4)
        lo, hi = (low if high in ("0", SIGN) else ("?" if "?" in (low, high) else f"{high}:{low}")
                  for low, high in ((e[0], e[1]), (e[2], e[3])))
    return f"{lo}; {hi}"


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


def generator_sites(func: int, edges) -> dict[str, int]:
    """Number of generator call sites reachable below a function (direct calls, same cuts as --pfad)."""
    if func in GENERATORS:
        return {GENERATORS[func]: 1}
    count: dict[str, int] = {}
    seen, todo = {func}, [func]
    while todo:
        f = todo.pop()
        for _, t in edges.get(f, []):
            if t in GENERATORS:
                count[GENERATORS[t]] = count.get(GENERATORS[t], 0) + 1
            elif t not in seen and t not in CUT and t not in SILENT:
                seen.add(t)
                todo.append(t)
    return count


def print_steps(sites, edges) -> None:
    """--stufen: one line per direct call that reaches a generator, in address order, with its structural condition."""
    reach = reaching(edges)
    for addr, tgt, cond in sorted(sites):
        if tgt not in reach:
            continue
        cnt = generator_sites(tgt, edges)
        text = ", ".join(f"{k} {v}" for k, v in sorted(cnt.items()))
        print(f"0x{addr:05X} -> 0x{tgt:05X}  {cond:18}  Zugstellen: {text}")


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
