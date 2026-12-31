"""Pool set-up at the start of a game (0x5AF50) replayed from the bytes of em.exe: every random draw of 200 starts.

Runs 0x5AF50 with its helpers 0x5AA34, 0x5AAA0, 0x42CB1 and 0x4907A in the emulator `abweichungen/emu16.py`; replaced are only
random(lo, hi) 0x0C037 (same Borland formula), string and memory copies, the string comparison, the long multiplication and the
loader of kb\\23 (the file is in memory). One manager, start league Bundesliga, the club records 0-63 in the order of the database.
Eight clubs with 25 start values each (state DGROUP 0x5984 = club * 1000003 + k * 7919 + 1, k = 1..25). Printed per start: number
of draws and CRC-32 over (lo, hi, value) of every draw as little-endian 16-bit words - numbers only, no names.
The table is the expected value of `PoolaufbauZugfolgeTests` (tests/EishockeyManager.Core.Tests/Random).
Usage: python3 tools/reverse-engineering/abgleich/r36_poolaufbau.py [gamedata folder [club ...]]
"""
import struct
import sys
import zlib
from multiprocessing import Pool
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / "abweichungen"))
import emu16  # noqa: E402

CLUBS = (0, 3, 8, 11, 14, 20, 27, 33)
STARTS = 25
DATABASE_SEG, POOL_SEG, CLUB_SEG = 0xB000, 0xC000, 0xC800


def start_state(club, k):
    return (club * 1000003 + k * 7919 + 1) & 0xFFFFFFFF


def run(job):
    folder, club, k = job
    c = emu16.load(str(folder / "em.exe"))
    c.max_steps = 60_000_000
    c.allowed = [(0x5AA34, 0x5AC03), (0x5AF50, 0x5B4CB), (0x42CB1, 0x42FC5), (0x4907A, 0x490DE)]
    data = (folder / "kb" / "23.vga").read_bytes()
    c.mem[DATABASE_SEG * 16:DATABASE_SEG * 16 + len(data)] = data
    c.sdw(0x8253, 0)
    c.sdw(0x8255, POOL_SEG)
    c.sdw(0x9657, 0)
    c.sdw(0x9659, CLUB_SEG)
    for record in range(64):                              # club record 0x3D bytes, the name first (loader 0x2EF1B)
        name = data[0x4AE + 523 * record:][:23]
        at = CLUB_SEG * 16 + 0x3D * record
        c.mem[at:at + 23] = name
    c.sdb(0x386, 1)                                       # one manager
    c.sdb(0x11A, 0)                                       # start league Bundesliga
    c.sdb(0xD0B9, 0)
    c.sdw(0x5A14, 1994)
    c.sdb(0x966F, club)
    state, draws = start_state(club, k), []

    def rnd(cc):
        nonlocal state
        lo, hi = cc._s16(cc.arg(0)), cc._s16(cc.arg(1))
        state = (state * 0x015A4E35 + 1) & 0xFFFFFFFF
        a, b = min(lo, hi), max(lo, hi)
        value = ((state >> 16) & 0x7FFF) % (b + 1 - a) + a
        draws.append((lo, hi, value))
        return value

    def text(cc, i):
        at = cc.lin(cc.arg(i + 1), cc.arg(i))
        return bytes(cc.mem[at:cc.mem.index(0, at)])

    def move(cc):                                         # 0x0B830(from, to, long count)
        a, b, n = cc.lin(cc.arg(1), cc.arg(0)), cc.lin(cc.arg(3), cc.arg(2)), cc.arg(4)
        cc.mem[b:b + n] = cc.mem[a:a + n]
        return 0

    def copy(cc):                                         # 0x0390B strcpy(to, from)
        t = text(cc, 2) + b"\0"
        at = cc.lin(cc.arg(1), cc.arg(0))
        cc.mem[at:at + len(t)] = t
        return cc.arg(0), cc.arg(1)

    def product(cc):                                      # 0x021CA LXMUL dx:ax * cx:bx
        v = (cc.r["dx"] << 16 | cc.r["ax"]) * (cc.r["cx"] << 16 | cc.r["bx"])
        return v & 0xFFFF, (v >> 16) & 0xFFFF

    c.hooks.update({0x0C037: rnd, 0x0B830: move, 0x0390B: copy, 0x021CA: product,
                    0x038DB: lambda cc: int(text(cc, 0) != text(cc, 2)),
                    0x5AC03: lambda cc: (0, DATABASE_SEG)})
    c.call(0x5AF50)
    crc = 0
    for d in draws:
        crc = zlib.crc32(struct.pack("<3h", *d), crc)
    return club, k, len(draws), crc, draws


def main():
    folder = Path(sys.argv[1]) if len(sys.argv) > 1 else Path.home() / "referenz/original/gamedata"
    clubs = [int(x) for x in sys.argv[2:]] or CLUBS
    jobs = [(folder, club, k) for club in clubs for k in range(1, STARTS + 1)]
    with Pool() as pool:
        rows = pool.map(run, jobs, chunksize=1)
    for club in clubs:
        mine = [r for r in rows if r[0] == club]
        print(f"Verein {club}: Züge {min(r[2] for r in mine)}-{max(r[2] for r in mine)}, CRC " + " ".join(f"{r[3]:08X}" for r in mine))


if __name__ == "__main__":
    main()
