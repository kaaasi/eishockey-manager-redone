#!/usr/bin/env python3
"""Minimal 8086 interpreter that runs single functions of em.exe directly from its bytes.

Purpose: evidence for the random number generators of the original (track `re-zufall`). The interpreter is not a
DOS emulator. It loads the image of em.exe (file 0x1E00 up to the end of the load module) unrelocated at linear
address 0, so the segment values inside the code (base segments, DGROUP 0x14FD) are valid as they are. It runs one
function from a far call until the matching return and stops at INT instructions or unknown opcodes; DOS calls
(INT 21h) are answered by a hook of the caller.

Only the instructions that the examined C library functions use are implemented (8086 subset, no 386 opcodes).
Unknown opcodes raise an error instead of guessing, so a result is either the original computation or nothing.
Nothing from em.exe is stored; the caller passes the path of em.exe.
"""
from __future__ import annotations

import struct

HEADER = 0x1E00          # size of the MZ header of em.exe (paragraphs 0x1E0)
DGROUP = 0x14FD          # unrelocated DGROUP segment (docs/reverse-engineering.md)
STACK_SEG = 0x9000       # free memory above the image
RET_MAGIC = (0xF000, 0xFFF0)  # far return address that ends a call


class CpuError(RuntimeError):
    pass


def load_image(exe: bytes) -> bytearray:
    """Load module of the MZ file at linear 0 (no relocation needed: load segment 0)."""
    last, pages = struct.unpack_from("<HH", exe, 2)
    size = (pages - 1) * 512 + last if last else pages * 512
    mem = bytearray(0x100000)
    body = exe[HEADER:size]
    mem[:len(body)] = body
    return mem


class Cpu:
    REG16 = ("ax", "cx", "dx", "bx", "sp", "bp", "si", "di")
    SREG = ("es", "cs", "ss", "ds")

    def __init__(self, mem: bytearray, int_hook=None, call_hook=None):
        self.mem = mem
        self.r = dict(ax=0, cx=0, dx=0, bx=0, sp=0xFFFE, bp=0, si=0, di=0, es=DGROUP, cs=0, ss=STACK_SEG, ds=DGROUP,
                      ip=0)
        self.cf = self.zf = self.sf = self.of = self.df = 0
        self.int_hook = int_hook
        self.call_hook = call_hook  # (seg, off) of a far/near call target -> True if handled, (seg, off) to redirect a far call
        self.steps = 0
        self.trace: list[tuple[int, int]] = []

    # -------------------------------------------------------------- memory
    def lin(self, seg: int, off: int) -> int:
        return ((seg << 4) + (off & 0xFFFF)) & 0xFFFFF

    def rb(self, seg, off):
        return self.mem[self.lin(seg, off)]

    def rw(self, seg, off):
        return self.rb(seg, off) | (self.rb(seg, off + 1) << 8)

    def wb(self, seg, off, v):
        self.mem[self.lin(seg, off)] = v & 0xFF

    def ww(self, seg, off, v):
        self.wb(seg, off, v)
        self.wb(seg, off + 1, v >> 8)

    def push(self, v):
        self.r["sp"] = (self.r["sp"] - 2) & 0xFFFF
        self.ww(self.r["ss"], self.r["sp"], v)

    def pop(self):
        v = self.rw(self.r["ss"], self.r["sp"])
        self.r["sp"] = (self.r["sp"] + 2) & 0xFFFF
        return v

    def fetch(self):
        v = self.rb(self.r["cs"], self.r["ip"])
        self.r["ip"] = (self.r["ip"] + 1) & 0xFFFF
        return v

    def fetchw(self):
        lo = self.fetch()
        return lo | (self.fetch() << 8)

    # -------------------------------------------------------------- registers
    def get8(self, i):
        v = self.r[self.REG16[i & 3]]
        return (v >> 8) & 0xFF if i & 4 else v & 0xFF

    def set8(self, i, v):
        name = self.REG16[i & 3]
        if i & 4:
            self.r[name] = (self.r[name] & 0x00FF) | ((v & 0xFF) << 8)
        else:
            self.r[name] = (self.r[name] & 0xFF00) | (v & 0xFF)

    def get16(self, i):
        return self.r[self.REG16[i]]

    def set16(self, i, v):
        self.r[self.REG16[i]] = v & 0xFFFF

    # -------------------------------------------------------------- ModR/M
    def modrm(self, seg_override):
        m = self.fetch()
        mod, reg, rm = m >> 6, (m >> 3) & 7, m & 7
        if mod == 3:
            return mod, reg, rm, None
        r = self.r
        bases = [(r["bx"] + r["si"], "ds"), (r["bx"] + r["di"], "ds"), (r["bp"] + r["si"], "ss"),
                 (r["bp"] + r["di"], "ss"), (r["si"], "ds"), (r["di"], "ds"), (r["bp"], "ss"), (r["bx"], "ds")]
        if mod == 0 and rm == 6:
            off, seg = self.fetchw(), "ds"
        else:
            off, seg = bases[rm]
            if mod == 1:
                d = self.fetch()
                off += d - 0x100 if d & 0x80 else d
            elif mod == 2:
                off += self.fetchw()
        seg = seg_override or seg
        return mod, reg, rm, (self.r[seg], off & 0xFFFF)

    def rm_get(self, ea, rm, w):
        if ea is None:
            return self.get16(rm) if w else self.get8(rm)
        return self.rw(*ea) if w else self.rb(*ea)

    def rm_set(self, ea, rm, w, v):
        if ea is None:
            (self.set16 if w else self.set8)(rm, v)
        elif w:
            self.ww(ea[0], ea[1], v)
        else:
            self.wb(ea[0], ea[1], v)

    # -------------------------------------------------------------- flags
    def flags_logic(self, v, w):
        bits = 16 if w else 8
        v &= (1 << bits) - 1
        self.cf = self.of = 0
        self.zf = int(v == 0)
        self.sf = (v >> (bits - 1)) & 1
        return v

    def alu(self, op, a, b, w):
        bits = 16 if w else 8
        mask = (1 << bits) - 1
        sign = 1 << (bits - 1)
        if op in (0, 2):      # add, adc
            c = self.cf if op == 2 else 0
            res = a + b + c
            self.cf = int(res > mask)
            res &= mask
            self.of = int(((a ^ res) & (b ^ res) & sign) != 0)
        elif op in (3, 5, 7):  # sbb, sub, cmp
            c = self.cf if op == 3 else 0
            res = a - b - c
            self.cf = int(res < 0)
            res &= mask
            self.of = int(((a ^ b) & (a ^ res) & sign) != 0)
        elif op == 1:
            return self.flags_logic(a | b, w)
        elif op == 4:
            return self.flags_logic(a & b, w)
        elif op == 6:
            return self.flags_logic(a ^ b, w)
        self.zf = int(res == 0)
        self.sf = int((res & sign) != 0)
        return res

    def cond(self, c):
        t = [self.of, self.cf, self.zf, self.cf or self.zf, self.sf, 0, self.sf != self.of,
             self.zf or (self.sf != self.of)][c >> 1]
        return bool(t) ^ bool(c & 1)

    # -------------------------------------------------------------- run
    def call_far(self, seg, off, args=(), max_steps=2_000_000):
        """Push args (C order, last pushed first), far-call seg:off and run until it returns."""
        for a in reversed(args):
            self.push(a)
        self.push(RET_MAGIC[0])
        self.push(RET_MAGIC[1])
        self.r["cs"], self.r["ip"] = seg, off
        self.run(max_steps)
        self.r["sp"] = (self.r["sp"] + 2 * len(args)) & 0xFFFF
        return self.r["ax"], self.r["dx"]

    def run(self, max_steps):
        limit = self.steps + max_steps   # per call; self.steps counts all instructions
        while (self.r["cs"], self.r["ip"]) != RET_MAGIC:
            self.steps += 1
            if self.steps > limit:
                raise CpuError("step limit")
            self.step()

    def step(self):
        r = self.r
        start = (r["cs"], r["ip"])
        seg_override = None
        rep = None
        op = self.fetch()
        while op in (0x26, 0x2E, 0x36, 0x3E, 0xF2, 0xF3):
            if op in (0xF2, 0xF3):
                rep = op
            else:
                seg_override = {0x26: "es", 0x2E: "cs", 0x36: "ss", 0x3E: "ds"}[op]
            op = self.fetch()

        if op < 0x40 and (op & 7) < 6:  # ALU r/m forms and immediates to al/ax
            alu, form = op >> 3, op & 7
            w = form & 1
            if form < 4:
                mod, reg, rm, ea = self.modrm(seg_override)
                regv = self.get16(reg) if w else self.get8(reg)
                rmv = self.rm_get(ea, rm, w)
                if form & 2:   # reg = reg op r/m
                    res = self.alu(alu, regv, rmv, w)
                    if alu != 7:
                        (self.set16 if w else self.set8)(reg, res)
                else:
                    res = self.alu(alu, rmv, regv, w)
                    if alu != 7:
                        self.rm_set(ea, rm, w, res)
            else:
                imm = self.fetchw() if w else self.fetch()
                a = r["ax"] if w else r["ax"] & 0xFF
                res = self.alu(alu, a, imm, w)
                if alu != 7:
                    (self.set16 if w else self.set8)(0, res)
            return
        if op in (0x06, 0x0E, 0x16, 0x1E):
            self.push(r[self.SREG[(op >> 3) & 3]])
            return
        if op in (0x07, 0x17, 0x1F):
            r[self.SREG[(op >> 3) & 3]] = self.pop()
            return
        if 0x40 <= op <= 0x4F:  # inc/dec r16 (CF unchanged)
            i = op & 7
            cf = self.cf
            v = self.alu(0 if op < 0x48 else 5, self.get16(i), 1, 1)
            self.set16(i, v)
            self.cf = cf
            return
        if 0x50 <= op <= 0x57:
            v = self.get16(op & 7)
            if op == 0x54:
                v = r["sp"]
            self.push(v)
            return
        if 0x58 <= op <= 0x5F:
            self.set16(op & 7, self.pop())
            return
        if 0x70 <= op <= 0x7F:
            d = self.fetch()
            if self.cond(op & 0xF):
                r["ip"] = (r["ip"] + (d - 0x100 if d & 0x80 else d)) & 0xFFFF
            return
        if op in (0x80, 0x81, 0x83):
            w = op != 0x80
            mod, reg, rm, ea = self.modrm(seg_override)
            if op == 0x81:
                imm = self.fetchw()
            else:
                imm = self.fetch()
                if op == 0x83 and imm & 0x80:
                    imm |= 0xFF00
            res = self.alu(reg, self.rm_get(ea, rm, w), imm, w)
            if reg != 7:
                self.rm_set(ea, rm, w, res)
            return
        if op in (0x84, 0x85):
            w = op & 1
            mod, reg, rm, ea = self.modrm(seg_override)
            self.flags_logic(self.rm_get(ea, rm, w) & (self.get16(reg) if w else self.get8(reg)), w)
            return
        if op in (0x86, 0x87):
            w = op & 1
            mod, reg, rm, ea = self.modrm(seg_override)
            a = self.rm_get(ea, rm, w)
            b = self.get16(reg) if w else self.get8(reg)
            self.rm_set(ea, rm, w, b)
            (self.set16 if w else self.set8)(reg, a)
            return
        if 0x88 <= op <= 0x8B:
            w = op & 1
            mod, reg, rm, ea = self.modrm(seg_override)
            if op & 2:
                (self.set16 if w else self.set8)(reg, self.rm_get(ea, rm, w))
            else:
                self.rm_set(ea, rm, w, self.get16(reg) if w else self.get8(reg))
            return
        if op == 0x8C:
            mod, reg, rm, ea = self.modrm(seg_override)
            self.rm_set(ea, rm, 1, r[self.SREG[reg & 3]])
            return
        if op == 0x8E:
            mod, reg, rm, ea = self.modrm(seg_override)
            r[self.SREG[reg & 3]] = self.rm_get(ea, rm, 1)
            return
        if op == 0x8F:  # pop r/m16
            mod, reg, rm, ea = self.modrm(seg_override)
            self.rm_set(ea, rm, 1, self.pop())
            return
        if op == 0x8D:
            mod, reg, rm, ea = self.modrm(seg_override)
            self.set16(reg, ea[1])
            return
        if op == 0x90:
            return
        if 0x91 <= op <= 0x97:
            i = op & 7
            r["ax"], v = self.get16(i), r["ax"]
            self.set16(i, v)
            return
        if op == 0x98:
            al = r["ax"] & 0xFF
            r["ax"] = al | (0xFF00 if al & 0x80 else 0)
            return
        if op == 0x99:
            r["dx"] = 0xFFFF if r["ax"] & 0x8000 else 0
            return
        if op == 0x9A:
            off = self.fetchw()
            seg = self.fetchw()
            self.push(r["cs"])
            self.push(r["ip"])
            res = self.call_hook(self, seg, off) if self.call_hook else False
            if isinstance(res, tuple):     # hook redirects the call (overlay stub -> loaded code)
                r["cs"], r["ip"] = res
                return
            if res:
                r["ip"] = self.pop()
                r["cs"] = self.pop()
                return
            r["cs"], r["ip"] = seg, off
            return
        if op == 0xA0:
            off = self.fetchw()
            self.set8(0, self.rb(r[seg_override or "ds"], off))
            return
        if op == 0xA1:
            off = self.fetchw()
            r["ax"] = self.rw(r[seg_override or "ds"], off)
            return
        if op == 0xA2:
            off = self.fetchw()
            self.wb(r[seg_override or "ds"], off, r["ax"])
            return
        if op == 0xA3:
            off = self.fetchw()
            self.ww(r[seg_override or "ds"], off, r["ax"])
            return
        if op in (0xA4, 0xA5, 0xAA, 0xAB, 0xAC, 0xAD, 0xAE):
            self.string_op(op, rep, seg_override)
            return
        if op in (0xA8, 0xA9):
            w = op & 1
            imm = self.fetchw() if w else self.fetch()
            self.flags_logic((r["ax"] if w else r["ax"] & 0xFF) & imm, w)
            return
        if 0xB0 <= op <= 0xB7:
            self.set8(op & 7, self.fetch())
            return
        if 0xB8 <= op <= 0xBF:
            self.set16(op & 7, self.fetchw())
            return
        if op in (0xC2, 0xC3):
            n = self.fetchw() if op == 0xC2 else 0
            r["ip"] = self.pop()
            r["sp"] = (r["sp"] + n) & 0xFFFF
            return
        if op in (0xCA, 0xCB):
            n = self.fetchw() if op == 0xCA else 0
            r["ip"] = self.pop()
            r["cs"] = self.pop()
            r["sp"] = (r["sp"] + n) & 0xFFFF
            return
        if op in (0xC4, 0xC5):
            mod, reg, rm, ea = self.modrm(seg_override)
            self.set16(reg, self.rw(*ea))
            r["es" if op == 0xC4 else "ds"] = self.rw(ea[0], ea[1] + 2)
            return
        if op in (0xC6, 0xC7):
            w = op & 1
            mod, reg, rm, ea = self.modrm(seg_override)
            self.rm_set(ea, rm, w, self.fetchw() if w else self.fetch())
            return
        if op == 0xCD:
            n = self.fetch()
            if not self.int_hook or not self.int_hook(self, n):
                raise CpuError(f"INT {n:02X}h at {start[0]:04X}:{start[1]:04X}")
            return
        if op in (0xD0, 0xD1, 0xD2, 0xD3):
            w = op & 1
            mod, reg, rm, ea = self.modrm(seg_override)
            cnt = (r["cx"] & 0xFF) if op & 2 else 1
            self.rm_set(ea, rm, w, self.shift(reg, self.rm_get(ea, rm, w), cnt, w))
            return
        if op == 0xE8:
            d = self.fetchw()
            self.push(r["ip"])
            target = (r["ip"] + d) & 0xFFFF
            if self.call_hook and self.call_hook(self, None, target):
                r["ip"] = self.pop()
                return
            r["ip"] = target
            return
        if op == 0xE9:
            d = self.fetchw()
            r["ip"] = (r["ip"] + d) & 0xFFFF
            return
        if op == 0xEB:
            d = self.fetch()
            r["ip"] = (r["ip"] + (d - 0x100 if d & 0x80 else d)) & 0xFFFF
            return
        if op == 0xE2:  # loop
            d = self.fetch()
            r["cx"] = (r["cx"] - 1) & 0xFFFF
            if r["cx"]:
                r["ip"] = (r["ip"] + (d - 0x100 if d & 0x80 else d)) & 0xFFFF
            return
        if op == 0xE3:
            d = self.fetch()
            if r["cx"] == 0:
                r["ip"] = (r["ip"] + (d - 0x100 if d & 0x80 else d)) & 0xFFFF
            return
        if op == 0xF5:
            self.cf ^= 1
            return
        if op == 0xF8:
            self.cf = 0
            return
        if op == 0xF9:
            self.cf = 1
            return
        if op == 0xFC:
            self.df = 0
            return
        if op == 0xFD:
            self.df = 1
            return
        if op in (0xF6, 0xF7):
            self.group3(op & 1, seg_override)
            return
        if op in (0xFE, 0xFF):
            self.group45(op & 1, seg_override)
            return
        raise CpuError(f"opcode {op:02X} at {start[0]:04X}:{start[1]:04X}")

    def shift(self, kind, v, cnt, w):
        bits = 16 if w else 8
        mask = (1 << bits) - 1
        if cnt == 0:
            return v
        for _ in range(cnt):
            if kind == 4 or kind == 6:    # shl
                self.cf = (v >> (bits - 1)) & 1
                v = (v << 1) & mask
            elif kind == 5:  # shr
                self.cf = v & 1
                v >>= 1
            elif kind == 7:  # sar
                self.cf = v & 1
                v = (v >> 1) | (v & (1 << (bits - 1)))
            elif kind == 0:  # rol
                self.cf = (v >> (bits - 1)) & 1
                v = ((v << 1) | self.cf) & mask
            elif kind == 1:  # ror
                self.cf = v & 1
                v = (v >> 1) | (self.cf << (bits - 1))
            elif kind == 2:  # rcl
                c = self.cf
                self.cf = (v >> (bits - 1)) & 1
                v = ((v << 1) | c) & mask
            elif kind == 3:  # rcr
                c = self.cf
                self.cf = v & 1
                v = (v >> 1) | (c << (bits - 1))
        if kind >= 4:
            self.zf = int(v == 0)
            self.sf = (v >> (bits - 1)) & 1
        return v

    def group3(self, w, seg_override):
        r = self.r
        mod, reg, rm, ea = self.modrm(seg_override)
        if reg == 0:
            imm = self.fetchw() if w else self.fetch()
            self.flags_logic(self.rm_get(ea, rm, w) & imm, w)
            return
        v = self.rm_get(ea, rm, w)
        if reg == 2:
            self.rm_set(ea, rm, w, ~v)
            return
        if reg == 3:
            res = self.alu(5, 0, v, w)
            self.rm_set(ea, rm, w, res)
            self.cf = int(v != 0)
            return
        if not w:
            raise CpuError("8-bit mul/div not needed")
        if reg in (4, 5):   # mul / imul
            if reg == 4:
                p = r["ax"] * v
            else:
                sa = r["ax"] - 0x10000 if r["ax"] & 0x8000 else r["ax"]
                sv = v - 0x10000 if v & 0x8000 else v
                p = (sa * sv) & 0xFFFFFFFF
            r["ax"], r["dx"] = p & 0xFFFF, (p >> 16) & 0xFFFF
            self.cf = self.of = int(r["dx"] != 0)
            return
        num = (r["dx"] << 16) | r["ax"]
        if v == 0:
            raise CpuError("divide by zero")
        if reg == 6:
            q, m = divmod(num, v)
        else:
            sn = num - (1 << 32) if num & 0x80000000 else num
            sv = v - 0x10000 if v & 0x8000 else v
            q = abs(sn) // abs(sv)
            if (sn < 0) != (sv < 0):
                q = -q
            m = sn - q * sv
        if not (-0x8000 <= q <= 0xFFFF):
            raise CpuError("divide overflow")
        r["ax"], r["dx"] = q & 0xFFFF, m & 0xFFFF

    def group45(self, w, seg_override):
        r = self.r
        mod, reg, rm, ea = self.modrm(seg_override)
        if reg in (0, 1):
            cf = self.cf
            self.rm_set(ea, rm, w, self.alu(0 if reg == 0 else 5, self.rm_get(ea, rm, w), 1, w))
            self.cf = cf
            return
        if reg == 6:
            self.push(self.rm_get(ea, rm, 1))
            return
        raise CpuError(f"group FF /{reg} not needed")

    def string_op(self, op, rep, seg_override):
        r = self.r
        w = op & 1
        step = (2 if w else 1) * (-1 if self.df else 1)
        while True:
            if rep and r["cx"] == 0:
                return
            if op in (0xA4, 0xA5):
                v = (self.rw if w else self.rb)(r[seg_override or "ds"], r["si"])
                (self.ww if w else self.wb)(r["es"], r["di"], v)
                r["si"] = (r["si"] + step) & 0xFFFF
                r["di"] = (r["di"] + step) & 0xFFFF
            elif op in (0xAA, 0xAB):
                (self.ww if w else self.wb)(r["es"], r["di"], r["ax"])
                r["di"] = (r["di"] + step) & 0xFFFF
            elif op in (0xAC, 0xAD):
                v = (self.rw if w else self.rb)(r[seg_override or "ds"], r["si"])
                if w:
                    r["ax"] = v
                else:
                    self.set8(0, v)
                r["si"] = (r["si"] + step) & 0xFFFF
            elif op == 0xAE:
                self.alu(7, r["ax"] & 0xFF, self.rb(r["es"], r["di"]), 0)
                r["di"] = (r["di"] + step) & 0xFFFF
            if not rep:
                return
            r["cx"] = (r["cx"] - 1) & 0xFFFF
            if op == 0xAE and ((rep == 0xF3 and not self.zf) or (rep == 0xF2 and self.zf)):
                return
