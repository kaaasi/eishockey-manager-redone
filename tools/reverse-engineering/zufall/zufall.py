#!/usr/bin/env python3
"""Random number generators of the original and the draws of its start path (track `re-zufall`).

Usage:
    python3 tools/reverse-engineering/zufall/zufall.py <em.exe> pruefen [--anzahl N]
        Runs rand/srand, random(lo, hi), lrandom(lo, hi) and time(0) from the bytes of em.exe in the 8086 interpreter
        (cpu.py) and compares them with the Python reimplementation below (N seeds/dates, default 300).
    python3 tools/reverse-engineering/zufall/zufall.py <em.exe> start [--datum 09/10/1993] [--zeit 08:00:00]
            [--versatz 0..k] [--zuege 20]
        Start path from srand (file 0x25B31) up to the manual question (file 0x4CD46): time(0), seed, draws,
        question (page, line, word, answer) for the DOS clock set in DOSBox (`time hh:mm:ss`, read back one second
        earlier) plus the given offsets in seconds; --ohne-dosbox takes the time as read by time(0).
    python3 tools/reverse-engineering/zufall/zufall.py <em.exe> folge --seed S [--zuege N] [--lrandom]
        First N values of rand() after srand(S) (with --lrandom: lrandom(0, 1) states after warm-up, see below).

Nothing from em.exe is printed except numbers computed from it and the answer words of the manual question
(already documented in docs/reverse-engineering.md); the tables are read from em.exe at run time.
"""
from __future__ import annotations

import argparse
import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import cpu  # noqa: E402

DG = 0x16DD0  # file offset of DGROUP

# Addresses as file offsets in em.exe (segment 0 = C library, segment 0x99F = helpers of the game)
SRAND = 0x024CE      # srand(seed): state DGROUP 0x5984 (low word) = seed, 0x5986 (high word) = 0
RAND = 0x024DF       # rand(): state = state * 0x015A4E35 + 1, result (state >> 16) & 0x7FFF
TIME = 0x02658       # time(t): getdate (0x221A), gettime (0x222D), dostounix (0x39BC)
RANDOM = 0x0C037     # random(lo, hi): swaps if hi < lo, rand() % (hi - lo + 1) + lo (signed idiv)
LRANDOM = 0x0BFD5    # lrandom(lo, hi): own state DGROUP 0xE017 (long), state = (state * 16 + 0xA7) % 4000000
WARMUP = 0x25AF9     # random(100, 300) calls of lrandom(0, 1)
SEED_TIME = 0x25B31  # srand(time(0))
MANUAL = 0x4CD46     # manual question
START = 0x437D5      # start function of the game (overlay 0x110)


def seg_off(file_off: int) -> tuple[int, int]:
    """Segment 0 or 0x99F (unrelocated) and offset of a base code address."""
    lin = file_off - cpu.HEADER
    seg = 0x99F if lin >= 0x99F0 else 0
    return seg, lin - seg * 16


# ------------------------------------------------------------------ reimplementation

class BorlandRand:
    """rand()/srand() of the Borland C library in em.exe (file 0x24CE/0x24DF, state DGROUP 0x5984)."""

    def __init__(self, seed: int = 1):
        self.state = seed & 0xFFFF   # initial value of DGROUP 0x5984 in em.exe is 1 (srand(1))

    def srand(self, seed: int) -> None:
        self.state = seed & 0xFFFF

    def rand(self) -> int:
        self.state = (self.state * 0x015A4E35 + 1) & 0xFFFFFFFF
        return (self.state >> 16) & 0x7FFF

    def random(self, lo: int, hi: int) -> int:
        """Helper of the game (file 0xC037): both bounds inclusive."""
        lo, hi = s16(lo), s16(hi)           # int parameters
        if hi < lo:
            lo, hi = hi, lo
        r = self.rand()                     # 0..32767, cwd gives dx = 0
        n16 = s16(hi + 1 - lo)              # bx = di + 1 - si (16 bit)
        q = r // abs(n16)                   # idiv truncates toward zero, remainder has the sign of r (>= 0)
        return s16(r - q * abs(n16) + lo)


class LRandom:
    """lrandom(lo, hi) of the game (file 0xBFD5), own long state DGROUP 0xE017 (0 at program start)."""

    MOD = 4_000_000

    def __init__(self, state: int = 0):
        self.state = state

    def next(self, lo: int, hi: int) -> int:
        self.state = ldiv((self.state << 4) + 0xA7 & 0xFFFFFFFF, self.MOD)[1]
        prod = s32((self.state * ((hi - lo + 1) & 0xFFFFFFFF)) & 0xFFFFFFFF)
        return s32(ldiv(prod & 0xFFFFFFFF, self.MOD)[0] + lo)


def s32(v: int) -> int:
    v &= 0xFFFFFFFF
    return v - (1 << 32) if v & 0x80000000 else v


def ldiv(a: int, b: int) -> tuple[int, int]:
    """Signed long division of the Borland library (LDIV 0x227C / LMOD 0x228B): truncates toward zero."""
    a, b = s32(a), s32(b)
    q = abs(a) // abs(b)
    if (a < 0) != (b < 0):
        q = -q
    return q, a - q * b


class Clock:
    """time(0) of the Borland library from DOS date and time (dostounix 0x39BC, __isDST 0x3ED8).

    Without the environment variable TZ, tzset (0x3CEA) sets timezone = 18000 s (EST) and daylight = 1, so the result
    is local time + 5 h, minus 1 h inside the US summer time rule of the library.
    """

    def __init__(self, exe: bytes):
        self.mdays = list(exe[DG + 0x59A2:DG + 0x59A2 + 12])
        self.cum = list(struct.unpack_from("<13H", exe, DG + 0x59AE))
        self.timezone = 18000
        self.daylight = 1

    def is_dst(self, hour: int, yday: int, month: int, yr: int) -> bool:
        cum = self.cum
        if month == 0:
            si = yday
            if yday >= 59 and (yr + 70) % 4 == 0:
                si -= 1
            month = 0
            while cum[month] <= si:
                month += 1
        else:
            yday += cum[month - 1]
            if month > 3 and (yr + 70) % 4 == 0:
                yday += 1
        if month < 4 or month > 10:
            return False
        if month != 4 and month != 10:
            return True
        cx = cum[month - 1] + 7 if (yr > 16 and month == 4) else cum[month]
        if (yr + 1970) % 4:
            cx -= 1
        bx = ((yr + 1) >> 2) + cx
        ax = (365 * yr + bx + 4) & 0xFFFF
        cx -= ax % 7
        if month == 4:
            return yday > cx or (yday == cx and hour >= 2)
        return yday < cx or (yday == cx and hour <= 1)

    def time(self, year: int, month: int, day: int, hour: int, minute: int, sec: int) -> int:
        x = self.timezone + 315532800
        y = year - 1980
        x += (y >> 2) * 126230400 + (y & 3) * 31536000
        if y & 3:
            x += 86400
        days = sum(self.mdays[:month - 1]) + day - 1
        if month > 2 and year % 4 == 0:
            days += 1
        hours = days * 24 + hour
        if self.daylight and self.is_dst(hour, days, 0, year - 1970):
            hours -= 1
        x += hours * 3600 + minute * 60 + sec
        return x & 0xFFFFFFFF


# ------------------------------------------------------------------ original bytes in the interpreter

class Original:
    """Runs the functions of em.exe in cpu.Cpu."""

    def __init__(self, exe: bytes):
        self.mem = cpu.load_image(exe)
        self.dos_date = (1993, 9, 10)
        self.dos_time = (8, 0, 0, 0)
        self.c = cpu.Cpu(self.mem, int_hook=self._int, call_hook=self._call)

    def _int(self, c: cpu.Cpu, n: int) -> bool:
        ah = c.r["ax"] >> 8
        if n == 0x21 and ah == 0x2A:
            y, m, d = self.dos_date
            c.r["cx"], c.r["dx"] = y, (m << 8) | d
            return True
        if n == 0x21 and ah == 0x2C:
            h, mi, s, hu = self.dos_time
            c.r["cx"], c.r["dx"] = (h << 8) | mi, (s << 8) | hu
            return True
        return False

    def _call(self, c: cpu.Cpu, seg, off) -> bool:
        if seg is None and c.r["cs"] == 0 and off == 0x160D:   # getenv("TZ") -> NULL (no TZ in DOSBox)
            c.r["ax"] = c.r["dx"] = 0
            return True
        return False

    def dg(self, off: int, size: int = 2) -> int:
        lin = cpu.DGROUP * 16 + off
        return int.from_bytes(self.mem[lin:lin + size], "little")

    def set_dg(self, off: int, value: int, size: int = 2) -> None:
        lin = cpu.DGROUP * 16 + off
        self.mem[lin:lin + size] = (value & ((1 << (8 * size)) - 1)).to_bytes(size, "little")

    def far(self, file_off: int, *args: int) -> tuple[int, int]:
        seg, off = seg_off(file_off)
        return self.c.call_far(seg, off, [a & 0xFFFF for a in args])

    def srand(self, seed: int) -> None:
        self.far(SRAND, seed)

    def rand(self) -> int:
        return self.far(RAND)[0]

    def random(self, lo: int, hi: int) -> int:
        return self.far(RANDOM, lo, hi)[0]

    def lrandom(self, lo: int, hi: int) -> int:
        ax, dx = self.far(LRANDOM, lo & 0xFFFF, (lo >> 16) & 0xFFFF, hi & 0xFFFF, (hi >> 16) & 0xFFFF)
        return s32((dx << 16) | ax)

    def time(self, year, month, day, hour, minute, sec, hund=0) -> int:
        self.dos_date = (year, month, day)
        self.dos_time = (hour, minute, sec, hund)
        ax, dx = self.far(TIME, 0, 0)
        return (dx << 16) | ax


# ------------------------------------------------------------------ commands

def cmd_pruefen(exe: bytes, n: int) -> int:
    import random as pyrandom
    rng = pyrandom.Random(31)
    orig = Original(exe)
    clock = Clock(exe)
    fails = 0
    checks = 0
    # initial states in the image
    init_rand = orig.dg(0x5984, 4)
    init_lr = orig.dg(0xE017, 4)
    print(f"Startwerte im Bild: rand-Zustand DGROUP 0x5984 = {init_rand:#x}, lrandom-Zustand DGROUP 0xE017 = {init_lr:#x}")
    # rand / random
    for _ in range(n):
        seed = rng.randrange(0x10000)
        py = BorlandRand()
        py.srand(seed)
        orig.srand(seed)
        for _ in range(20):
            lo = rng.randrange(-5, 300)
            hi = rng.randrange(-5, 300) if rng.random() < 0.3 else min(lo + rng.randrange(0, 0x9000), 0x7FFF)
            if rng.random() < 0.5:
                a, b = orig.rand(), py.rand()
            else:
                a, b = s16(orig.random(lo, hi)), py.random(lo, hi)
            checks += 1
            if a != b:
                fails += 1
                if fails < 10:
                    print(f"Abweichung rand/random seed={seed}: original {a}, nachgebildet {b}")
    # lrandom
    orig.set_dg(0xE017, 0, 4)
    lr = LRandom(0)
    for _ in range(n * 10):
        lo = rng.randrange(-1000, 1000)
        hi = lo + rng.choice([1, 2, 7, 100, 536, 537, 1000, 100000, 3_000_000])
        a, b = orig.lrandom(lo, hi), lr.next(lo, hi)
        checks += 1
        if a != b or orig.dg(0xE017, 4) != lr.state:
            fails += 1
            if fails < 10:
                print(f"Abweichung lrandom({lo}, {hi}): original {a}, nachgebildet {b}")
    # time(0)
    days = [(1993, 9, 10), (1993, 4, 4), (1993, 4, 3), (1993, 10, 31), (1993, 10, 30), (1994, 2, 28),
            (1996, 2, 29), (1996, 4, 7), (1996, 10, 27), (1980, 1, 1), (2000, 12, 31), (1987, 4, 5), (1986, 4, 27)]
    for _ in range(n):
        days.append((rng.randrange(1980, 2030), rng.randrange(1, 13), rng.randrange(1, 29)))
    for (y, m, d) in days:
        for (h, mi, s) in [(0, 0, 0), (1, 59, 59), (2, 0, 0), (8, 0, 0), (8, 0, 10), (23, 59, 59),
                           (rng.randrange(24), rng.randrange(60), rng.randrange(60))]:
            a = orig.time(y, m, d, h, mi, s, rng.randrange(100))
            b = clock.time(y, m, d, h, mi, s)
            checks += 1
            if a != b:
                fails += 1
                if fails < 10:
                    print(f"Abweichung time {d:02}.{m:02}.{y} {h:02}:{mi:02}:{s:02}: original {a}, nachgebildet {b}")
    print(f"{checks} Vergleiche, {fails} Abweichungen, {orig.c.steps} Befehle im Interpreter")
    return 1 if fails else 0


def s16(v: int) -> int:
    v &= 0xFFFF
    return v - 0x10000 if v & 0x8000 else v


def manual_question(r: BorlandRand, exe: bytes, garbage: bytes | None = None) -> dict:
    """Draws of the manual question (file 0x4CD46 to 0x4D022).

    pos = random(0, 7), entry = random(0, 27); then for every other button i (0..7, i != pos) random(0, 27) until
    the value differs from all eight slots of the local array (bp-0xA). Slots above i are still uninitialised
    (stack contents of earlier calls); `garbage` gives them, default: no collision (values outside 0..27).
    """
    pos = r.random(0, 7)
    entry = r.random(0, 0x1B)
    slots = list(garbage) if garbage is not None else [0xFF] * 8
    slots[pos] = entry
    draws = [("Position", pos), ("Eintrag", entry)]
    for i in range(8):
        if i == pos:
            continue
        while True:
            v = r.random(0, 0x1B)
            draws.append((f"Knopf {i}", v))
            slots[i] = v
            if all(slots[k] != v for k in range(8) if k != i):
                break
    page = exe[DG + 0x7D4 + entry]
    line = exe[DG + 0x7F0 + entry]
    word = exe[DG + 0x80C + entry]
    return dict(pos=pos, entry=entry, page=page, line=line, word=word, words=slots, draws=draws)


def word_text(exe: bytes, entry: int) -> str:
    raw = exe[DG + 0x14F5 + 13 * entry:DG + 0x14F5 + 13 * entry + 13]
    out = []
    for b in raw:
        if b == 0:
            break
        out.append(b ^ 0xD9)
    table = {"}": "ü", "{": "ä", "|": "ö", "]": "Ü", "[": "Ä", "\\": "Ö", "~": "ß"}
    return "".join(table.get(ch, ch) for ch in bytes(out).decode("ascii", "replace"))


def parse_date(s: str) -> tuple[int, int, int]:
    m, d, y = (int(x) for x in s.split("/"))
    return y, m, d


def cmd_start(exe: bytes, datum: str, zeit: str, versatz: list[int], dosbox: bool) -> int:
    clock = Clock(exe)
    y, mo, d = parse_date(datum)
    h, mi, s = (int(x) for x in zeit.split(":"))
    if dosbox:
        # `time hh:mm:ss` in DOSBox sets the BIOS tick counter, the DOS clock then reads hh:mm:(ss-1).91
        # (docs/analyse/dosbox-probe.md); the game starts within the same second, so time(0) sees ss - 1.
        s -= 1
    for off in versatz:
        t = h * 3600 + mi * 60 + s + off
        tt = clock.time(y, mo, d, t // 3600, t // 60 % 60, t % 60)
        r = BorlandRand()
        r.srand(tt & 0xFFFF)
        ask = r.random(0, 2)
        line = (f"{datum} {t // 3600:02}:{t // 60 % 60:02}:{t % 60:02} time={tt} seed={tt & 0xFFFF:#06x} "
                f"random(0,2)={ask}")
        if ask == 0:
            q = manual_question(r, exe)
            line += (f" -> Handbuchfrage Seite {q['page']} Zeile {q['line']} Wort {q['word']} "
                     f"(Eintrag {q['entry']} \"{word_text(exe, q['entry'])}\", Knopf {q['pos']}); "
                     f"Knöpfe {' '.join(word_text(exe, e) for e in q['words'])}")
        else:
            line += " -> keine Frage"
        print(line)
    return 0


def cmd_folge(seed: int, n: int, lr: bool) -> int:
    r = BorlandRand()
    r.srand(seed)
    if not lr:
        print(" ".join(str(r.rand()) for _ in range(n)))
        return 0
    k = r.random(100, 300)
    lrand = LRandom(0)
    vals = [lrand.next(0, 1) for _ in range(k)]
    print(f"Aufwärmen: random(100, 300) = {k}, lrandom-Zustand danach {lrand.state}")
    print(" ".join(str(lrand.next(0, 1)) for _ in range(n)))
    return 0


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("exe")
    sub = ap.add_subparsers(dest="cmd", required=True)
    p = sub.add_parser("pruefen")
    p.add_argument("--anzahl", type=int, default=300)
    p = sub.add_parser("start")
    p.add_argument("--datum", default="09/10/1993")
    p.add_argument("--zeit", default="08:00:00")
    p.add_argument("--versatz", default="0", help="Sekunden nach der DOS-Uhr, z. B. 0..3 oder 0,1")
    p.add_argument("--ohne-dosbox", action="store_true",
                   help="Uhrzeit ist die von time(0) gelesene Zeit (ohne die Rundung von DOSBox, -1 s)")
    p = sub.add_parser("folge")
    p.add_argument("--seed", type=lambda v: int(v, 0), required=True)
    p.add_argument("--zuege", type=int, default=20)
    p.add_argument("--lrandom", action="store_true")
    a = ap.parse_args()
    exe = Path(a.exe).read_bytes()
    if a.cmd == "pruefen":
        return cmd_pruefen(exe, a.anzahl)
    if a.cmd == "start":
        if ".." in a.versatz:
            lo, hi = (int(v) for v in a.versatz.split(".."))
            offs = list(range(lo, hi + 1))
        else:
            offs = [int(v) for v in a.versatz.split(",")]
        return cmd_start(exe, a.datum, a.zeit, offs, not a.ohne_dosbox)
    return cmd_folge(a.seed, a.zuege, a.lrandom)


if __name__ == "__main__":
    sys.exit(main())
