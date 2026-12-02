"""A1050 (Runde 29, R29-E4 = B): order of the squad run in the season end 0x26F20 from the contract countdown to the pool loop.

Replays both pool loops of the season end straight from the bytes of em.exe, once per manager turn (DGROUP 0xA70E = 0, 1;
DGROUP 0x386 = 2), from Datei 0x2742E (start of the first loop) to Datei 0x279ED (end of the second loop, before the manager
loop continues at 0x26FB0 or ends at 0x279FD). Prepared:

  pool table far DGROUP 0x8253, 200 places, age +0x14 = 20, owner +0x1A = 6 (free)
  squad places in DGROUP 0x5DC3 + set * 0x618 + place * 0x34 (set 0/1 = managers, set 4 = transfer list), +0x0F = pool index

  pool 10  set 0  owner 0  contract +0x0B = 2                       (stays)
  pool 11  set 0  owner 0  contract 1, +0x18 = 0x80 (retiring)       (contract ends, retires)
  pool 12  set 0  owner 0  contract 3, +0x0D = 0xFF, +0x30 = 100     (career-ending injury with insurance)
  pool 13  set 1  owner 1  contract 1                                (contract ends, negotiation later)
  pool 14  set 4  owner 0  contract 2                                (own player on the transfer list)
  pool 15  set 1  owner 0  contract 1                                (loaned from manager 0 to manager 1)
  pool 16  set 4  owner 4  contract 1                                (market place)
  pool 17  -      owner 6  age 45                                    (free, old: renewed)

Hooks (nothing else runs outside 0x26F20): 0x4C6B6 finds the squad place of a pool place in sets 0/1/4, 0x425B6 frees a place
of set DGROUP 0xA70E (the following places move up), 0x42CB1 appends a place to set DGROUP 0xA70E, 0x105C4 copies far memory,
0x021CA multiplies longs (compiler helper); random 0x0C037 returns the upper bound for random(37, 42) and the lower bound
otherwise; messages and news (0x06CDF, 0x4B270, 0x4B2F6) are only logged. Printed: every event in order with its call site,
then per manager turn the pool places that drew random(37, 42).

Usage: python3 -I a1050_kaderlauf.py [em.exe]
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent / "abweichungen"))
import emu16  # noqa: E402

PATH = sys.argv[1] if len(sys.argv) > 1 else None
POOL = 0x0000
SLOT = 0x21
SQUAD = 0x5DC3
SET = 0x618
PLACE = 0x34
MONEY = 0x97EA            # DGROUP 0x97EA + manager * 0x1AF: account (two words, Datei 0x27822–0x2785A)

# pool index: (set, contract +0x0B, +0x18, +0x0D, insurance +0x30, owner +0x1A, age)
SETUP = {
    10: (0, 2, 0x00, 0x00, 0, 0, 30),
    11: (0, 1, 0x80, 0x00, 0, 0, 34),
    12: (0, 3, 0x00, 0xFF, 100, 0, 28),
    13: (1, 1, 0x00, 0x00, 0, 1, 31),
    14: (4, 2, 0x00, 0x00, 0, 0, 26),
    15: (1, 1, 0x00, 0x00, 0, 0, 27),
    16: (4, 1, 0x00, 0x00, 0, 4, 24),
}
OLD_FREE = 17


class World:
    def __init__(self):
        self.sets = {0: [], 1: [], 4: []}   # set -> list of pool indices in place order
        self.events = []
        self.c = None

    def addr(self, s, place):
        return SQUAD + s * SET + place * PLACE

    def prepare(self, c, manager):
        self.c = c
        c.sdw(0x8253, POOL)
        c.sdw(0x8255, emu16.FAR_HEAP_SEG)
        c.sdb(0x386, 2)
        c.sdb(0xA70E, manager)
        c.sdb(0xA70D, manager)
        c.sdb(0x1DB, 0)
        c.sdb(0xD0B9, 0)

    def first(self, c):
        for i in range(200):
            base = POOL + SLOT * i
            c.wb(emu16.FAR_HEAP_SEG, base + 0x14, 45 if i == OLD_FREE else 20)
            c.wb(emu16.FAR_HEAP_SEG, base + 0x1A, 6)
        for pool, (s, years, b18, b0d, ins, owner, age) in SETUP.items():
            place = len(self.sets[s])
            self.sets[s].append(pool)
            a = self.addr(s, place)
            for k in range(PLACE):
                c.sdb(a + k, 0)
            c.sdb(a + 0x0B, years)
            c.sdb(a + 0x0D, b0d)
            c.sdb(a + 0x0F, pool)
            c.sdb(a + 0x18, b18)
            c.sdw(a + 0x30, ins)
            c.wb(emu16.FAR_HEAP_SEG, POOL + SLOT * pool + 0x1A, owner)
            c.wb(emu16.FAR_HEAP_SEG, POOL + SLOT * pool + 0x14, age)

    def log(self, c, text):
        self.events.append((c.calls[-1][0], c.db(0xA70E), text))

    # 0x4C6B6(place, far &set, far &slot) -> far pointer to the squad place or null
    def find(self, c):
        pool = c.arg(0) & 0xFF
        for s, places in self.sets.items():
            if pool in places:
                place = places.index(pool)
                c.wb(c.arg(2), c.arg(1), s)
                c.wb(c.arg(4), c.arg(3), place)
                return (self.addr(s, place), emu16.DGROUP)
        return (0, 0)

    # 0x425B6(place, 1, last) frees place of set [0xA70E]; the places behind move up
    def free(self, c):
        s, place = c.db(0xA70E), c.arg(0) & 0xFF
        places = self.sets[s]
        pool = places.pop(place)
        for k in range(place, len(places)):
            src, dst = self.addr(s, k + 1), self.addr(s, k)
            for b in range(PLACE):
                c.sdb(dst + b, c.db(src + b))
        self.log(c, f"0x425B6 Kaderplatz frei: Satz {s} Platz {place} (Pool {pool})")
        return 0

    # 0x42CB1(pool, 1, 0, 0L, 0x1D) appends a place to set [0xA70E]
    def insert(self, c):
        s, pool = c.db(0xA70E), c.arg(0) & 0xFF
        self.sets[s].append(pool)
        self.log(c, f"0x42CB1 neuer Kaderplatz: Satz {s} Platz {len(self.sets[s]) - 1} (Pool {pool})")
        return len(self.sets[s]) - 1

    # 0x105C4(src far, dst far, n): copy
    def copy(self, c):
        src, dst, n = c.arg(0), c.arg(2), c.arg(4)
        for b in range(n):
            c.sdb(dst + b, c.db(src + b))
        self.log(c, f"0x105C4 Kopie {n:#x} Byte (Rückkehr zum Besitzer)")
        return 0

    @staticmethod
    def lmul(c):
        a = (c.r["dx"] << 16) | c.r["ax"]
        b = (c.r["cx"] << 16) | c.r["bx"]
        v = (a * b) & 0xFFFFFFFF
        return (v & 0xFFFF, v >> 16)

    def random(self, c):
        lo, hi = c.arg(0), c.arg(1)
        if (lo, hi) == (37, 42):
            # pool place of this draw: [bp-2] of 0x26F20 (loop counter)
            pool = c.rw(c.s['ss'], c.r['bp'] - 2)
            where = next((f" (Kaderplatz Satz {s})" for s, places in self.sets.items() if pool in places), "")
            self.log(c, f"random(37, 42) Pool {pool}{where}")
            return hi
        self.log(c, f"random({lo}, {hi})")
        return lo

    def news(self, c):
        self.log(c, f"0x4B2F6 Nachricht Art {c.arg(1)} Pool {c.arg(9)}")
        return 1


def run_turn(world, c, manager):
    world.prepare(c, manager)
    c.hooks[0x4C6B6] = world.find
    c.hooks[0x425B6] = world.free
    c.hooks[0x42CB1] = world.insert
    c.hooks[0x105C4] = world.copy
    c.hooks[0x021CA] = World.lmul
    c.hooks[0x0C037] = world.random
    c.hooks[0x4B2F6] = world.news
    c.hooks[0x06CDF] = lambda cc: world.log(cc, "0x06CDF Meldung") or 0
    c.hooks[0x4B270] = lambda cc: world.log(cc, "0x4B270") or 0
    cs, ip = c.at(0x2742E)
    c.push(0)
    c.r["bp"] = c.r["sp"]
    c.r["sp"] = (c.r["sp"] - 0x100) & 0xFFFF
    c.s["cs"], c.ip = cs, ip
    c.stop_at = {0x279ED}
    try:
        c.run()
    except emu16.Stop:
        pass


def main():
    c = emu16.load(PATH)
    c.allowed = [(0x26F20, 0x27F8B)]
    world = World()
    world.first(c)
    money = []
    for manager in (0, 1):
        before = len(world.events)
        run_turn(world, c, manager)
        world.events.insert(before, (0x2742E, manager, f"--- Zug Manager {manager} (DGROUP 0xA70E = {manager}) ---"))
        money.append((c.dw(MONEY + 0x1AF * manager), c.dw(MONEY + 2 + 0x1AF * manager)))
    loop_b = 0x2769E
    for site, manager, text in world.events:
        part = "" if text.startswith("---") else ("Schleife 1" if site < loop_b else "Schleife 2")
        if text.startswith("random(37, 42)") and "Kaderplatz" not in text and int(text.split()[-1]) not in SETUP | {OLD_FREE: 0}:
            continue  # free places with age 20: one draw each, not printed
        print(f"{site:#07x}  {part:10}  {text}")
    print()
    for s, places in world.sets.items():
        rows = []
        for k, pool in enumerate(places):
            a = world.addr(s, k)
            rows.append(f"Pool {pool} Laufzeit {c.db(a + 0x0B)} +0x18 {c.db(a + 0x18):#04x}")
        print(f"Satz {s} danach: " + ("; ".join(rows) or "-"))
    for i in sorted(set(SETUP) | {OLD_FREE}):
        base = POOL + SLOT * i
        print(f"Pool {i}: Alter {c.rb(emu16.FAR_HEAP_SEG, base + 0x14)}, Besitzer {c.rb(emu16.FAR_HEAP_SEG, base + 0x1A)}")
    for m, (w0, w1) in enumerate(money):
        print(f"Konto Manager {m} (DGROUP {MONEY + 0x1AF * m:#06x}/{MONEY + 2 + 0x1AF * m:#06x}): {w0:#06x} {w1:#06x}")
    draws = {}
    for site, manager, text in world.events:
        if text.startswith("random(37, 42)"):
            draws.setdefault(manager, []).append(text)
    for m, texts in draws.items():
        own = [t.split()[3] for t in texts if "Kaderplatz" in t]
        print(f"Zug {m}: {len(texts)} Würfe random(37, 42), davon für Pool mit Kaderplatz des Managers am Zug: {', '.join(own)}")


if __name__ == "__main__":
    main()
