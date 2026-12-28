"""Contract window 0x4A1DB as a replay: which inputs are accepted without asking, which go to 0x49A3B, what stays in the slot?

Runs the whole function straight from the bytes of em.exe. Replaced are screen, mouse and text output (stubs), the mouse loop (the script
feeds the clicks "years", "salary", "ok", "cancel"), the number input 0x0BAFB (value and "text not empty"), the player value 0x49D36 (fixed)
and the random function 0x0C037 (returns lo). 0x49A3B is recorded with its arguments and answers "yes" or "no" as told.

Printed per case: refusals of a click, the message at the end, the arguments of 0x49A3B, the slot afterwards (+0x0B years, +0x18 notice,
+0x28 salary in thirds of a mark, bit 31 of +0x2C) and whether the open message of the player (pool +0x1E, 0x4B270) is dropped.
No original data is printed.
Usage: python3 vertragsfenster.py [em.exe] [--grid]   (--grid: all combinations as CSV for a comparison with the port)
"""
import itertools
import sys

import emu16

START = 0x4A1DB
POOL, SLOT, POOL_INDEX, MANAGER = 0x1000, 0x5DC3 + 5 * 0x34, 7, 0
VALUE = 9000


def s32(v):
    v &= 0xFFFFFFFF
    return v - (1 << 32) if v & 0x80000000 else v


def setup(path, *, years, salary, notice, day, level, answer):
    c = emu16.load(path)
    log = {"refused": [], "asked": None, "message": None, "dropped": False, "answer": answer}
    heap = emu16.FAR_HEAP_SEG
    c.sdb(0xA70E, MANAGER)
    c.sdb(0xA70D, MANAGER)
    c.sdw(0x8253, POOL)
    c.sdw(0x8255, heap)
    c.sdw(0xC147, 0x40)                       # mouse state: never exactly (0, 0) after a refusal
    c.sdw(0xC149, heap)
    c.ww(heap, 0x40, 80)
    c.ww(heap, 0x42, 80)
    c.sdw(0x3B7, day)
    c.sdw(0x3B9, 0)
    c.sdb(0xED8, 5 - level)
    c.sdb(0xE1A4, 100)                        # factor of the demand
    c.sdw(0x79D, 3)                           # marks -> thirds
    c.sdw(0x79F, 0)
    c.sdw(0x7A1, 1)
    c.sdw(0x7A3, 0)
    c.sdb(0x9746 + 0x1AF * MANAGER, 0)        # league of the manager
    c.sdb(0x7A9, 1)                           # next match day
    c.wb(heap, POOL + 0x21 * POOL_INDEX + 0x14, 25)
    for place in (3, 5):                      # place 3: age for the factor after the season
        c.sdb(0x5DC3 + place * 0x34 + 0x0F, POOL_INDEX)
    c.sdb(SLOT + 0x0B, years)
    c.sdb(SLOT + 0x18, notice)
    c.sdw(SLOT + 0x28, salary & 0xFFFF)
    c.sdw(SLOT + 0x2A, salary >> 16)

    def lmul(cc):
        p = ((cc.r["ax"] | cc.r["dx"] << 16) * (cc.r["bx"] | cc.r["cx"] << 16)) & 0xFFFFFFFF
        return p & 0xFFFF, p >> 16

    def ldiv(cc):
        a, b = s32(cc.arg(0) | cc.arg(1) << 16), s32(cc.arg(2) | cc.arg(3) << 16)
        q = int(a / b) & 0xFFFFFFFF
        ss, sp = cc.s["ss"], cc.r["sp"]       # the helper cleans its 8 argument bytes itself
        rip, rcs = cc.rw(ss, sp), cc.rw(ss, sp + 2)
        cc.ww(ss, sp + 8, rip)
        cc.ww(ss, sp + 10, rcs)
        cc.r["sp"] = (sp + 8) & 0xFFFF
        return q & 0xFFFF, q >> 16

    def lshl(cc):
        v = ((cc.r["ax"] | cc.r["dx"] << 16) << (cc.r["cx"] & 0xFF)) & 0xFFFFFFFF
        return v & 0xFFFF, v >> 16

    def ask(cc):
        log["asked"] = (cc.arg(2), cc.arg(4) | cc.arg(5) << 16)
        return 1 if log["answer"] else 0

    def drop(cc):
        log["dropped"] = True
        return 0

    c.hooks[0x021CA] = lmul
    c.hooks[0x0227C] = ldiv
    c.hooks[0x0232A] = lshl
    c.hooks[0x49D36] = lambda cc: (VALUE, 0)
    c.hooks[0x49A3B] = ask
    c.hooks[0x0C037] = lambda cc: cc.arg(0)
    c.hooks[0x4B270] = drop
    return c, log


def run(path, inputs, end="ok", years=2, salary=9000, notice=0, day=100, level=3, answer=False):
    """inputs: list of (field, value) with field 'years' or 'salary' and value None = empty input."""
    c, log = setup(path, years=years, salary=salary, notice=notice, day=day, level=level, answer=answer)
    events = list(inputs) + [(end, None)]
    current = [None]

    def jump(cc, target, si):
        cc.r["si"] = si
        cc.ip = cc.at(target)[1]

    def loop(cc):
        kind, value = events.pop(0)
        current[0] = (kind, value)
        if kind == "ok":
            jump(cc, 0x4AB66, 2)
        elif kind == "cancel":
            jump(cc, 0x4AB66, 1)
        else:
            jump(cc, 0x4A692, 0 if kind == "years" else 1)

    def number(cc):
        value = current[0][1]
        cc.wb(cc.s["ss"], (cc.r["bp"] - 0x8C) & 0xFFFF, 0 if value is None else 0x30)
        cc.r["ax"], cc.r["dx"] = (value or 0) & 0xFFFF, (value or 0) >> 16
        cc.ip = (cc.ip + 5) & 0xFFFF

    def refused(cc):
        log["refused"].append(current[0][0])

    def message(text):
        def note(cc):
            log["message"] = text
        return note

    c.pre[0x4A5F1] = loop
    c.pre[0x4A7F1] = number
    c.pre[0x4AA2E] = number
    c.pre[0x4A71B] = refused
    c.pre[0x4ABA1] = message("too long")
    c.pre[0x4AC87] = message("too short")
    c.pre[0x4ACFE] = message("not interested")
    c.allowed = [(START, 0x4ADB0)]
    c.push(0)                                 # argument y
    c.push(5)                                 # argument row
    c.push(emu16.DGROUP)
    c.push(SLOT)
    c.push(0)
    c.push(0)
    c.s["cs"], c.ip = c.at(START)
    c.stop_at = {0x4ADA6}
    try:
        c.run()
    except emu16.Stop:
        pass
    log["result"] = c.r["si"]                 # 2 = failed or cancelled
    log["slot"] = (c.db(SLOT + 0x0B), c.dw(SLOT + 0x28) | c.dw(SLOT + 0x2A) << 16, c.db(SLOT + 0x18))
    return log


def show(path, title, inputs, **kw):
    r = run(path, inputs, **kw)
    asked = "-" if r["asked"] is None else f"{r['asked'][0]} years, {r['asked'][1]} thirds"
    print(f"{title}: refused {r['refused'] or '-'}; 0x49A3B {asked}; message {r['message'] or '-'}; "
          f"slot {r['slot'][0]} years, {r['slot'][1]} thirds, +0x18 = {r['slot'][2]}; open message {'dropped' if r['dropped'] else 'kept'}")


def grid(path):
    print("day;level;years;salary;first;second;asked_years;asked_salary;message;slot_years;slot_salary")
    ys = [None, 0, 1, 2, 3, 5]
    ss = [None, 0, 3000, 3001, 3500]
    firsts = [("", None)] + [("years", y) for y in ys] + [("salary", s) for s in ss]
    for day, level, years, salary in itertools.product((100, 233), (3, 5), (1, 2, 3), (9000, 9001)):
        for a, b in itertools.product(firsts, firsts):
            inputs = [x for x in (a, b) if x[0]]
            if a[0] == "" and b[0] != "":
                continue
            r = run(path, inputs, day=day, level=level, years=years, salary=salary, answer=True)
            asked = r["asked"] or ("", "")
            text = [f"{k}{'' if v is None else v}" for k, v in (a, b)]
            print(";".join(str(v) for v in (day, level, years, salary, *text, *asked, r["message"] or "", r["slot"][0], r["slot"][1])))


def main():
    args = [a for a in sys.argv[1:] if a != "--grid"]
    path = args[0] if args else None
    if "--grid" in sys.argv:
        grid(path)
        return
    show(path, "no input", [])
    show(path, "empty salary", [("salary", None)])
    show(path, "empty salary, 9001 thirds", [("salary", None)], salary=9001)
    show(path, "same salary typed", [("salary", 3000)])
    show(path, "same salary typed, 9001 thirds", [("salary", 3000)], salary=9001)
    show(path, "salary 0", [("salary", 0)])
    show(path, "years 0", [("years", 0)])
    show(path, "years 0, salary 0", [("years", 0), ("salary", 0)])
    show(path, "offer of the player, day 100: years 4", [("years", 4)], years=1, notice=102)
    show(path, "offer of the player, day 100: cancel", [], end="cancel", years=1, notice=102)
    show(path, "offer of the player, day 233: years 4", [("years", 4)], years=1, notice=102, day=233)
    show(path, "day 233: years 3, then empty years", [("years", 3), ("years", None)], years=1, day=233)
    show(path, "day 233: years 3, then empty salary", [("years", 3), ("salary", None)], years=1, day=233)
    show(path, "day 233: years 0", [("years", 0)], years=1, day=233)


if __name__ == "__main__":
    main()
