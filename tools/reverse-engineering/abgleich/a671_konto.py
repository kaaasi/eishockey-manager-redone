"""A671: account of manager record 0 in mode 1 ("nur Weltkugel") from FILE92 (14.04.1994) to FILE93 (14.04.1995).

Recomputes the account of FILE93 from the bytes of FILE92/FILE93 and the tables of em.exe (DGROUP read from the load image
by emu16; nothing of the save or of em.exe is printed except the numbers used):

1. Oberliga exchange on 29 April (Datei 0x56238-0x5636D, 0x562C1-0x56334): the manager's club record (DGROUP 0x965B+0x14)
   stands on the last or second last place of the place list 0x5CCB + 24 -> account set to 0x00124F80 thirds (400.000 DM),
   not booked.
2. Month closes of the year: the world-cup loop ends with the day close of 29 April (no 30 April, R688S-01), the summer
   break of the season change runs the day close 0x3ED01 from 1 May to 9 September (month closes end of May, June, July,
   August), then the jump to 14 April (Datei 0x54CF7-0x54D38) without day close: 4 month closes.
3. Each month close (Datei 0x3F0BE): salaries and insurance of the squad slots (+0x28, +0x30; 0x3E8DC-0x3E99F), base
   expenses 0x3E811 (130.000 - 10.000 * (5 - level) - 20 * DGROUP 0x52C2[cost league] + price term 175.000 * (index - 25)
   / 100 * (2 - cost league), 2nd league - 60.000), stadium upkeep 0x3EA0B-0x3EA8C (stage * DGROUP 0x94[i] + 15 * seats +
   12 * standing), base income 0x3E657 (5 * players * sum of the club record fields 0x18-0x1B). Team values: those of
   FILE93 (after the drift of 29 April, Datei 0x56448; the summer break has no drift). Training cost 0x97EE = 0 (A408),
   no advertising contracts (DGROUP 0xC15B), no receivables, no loans.

Usage: python3 -I a671_konto.py [FILE92.HOK] [FILE93.HOK] [em.exe]
"""
import struct
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(HERE.parent / "abweichungen"))
import emu16  # noqa: E402
import hokraw  # noqa: E402

SAVES = Path.home() / "referenz/original/spielstaende"
BEFORE = sys.argv[1] if len(sys.argv) > 1 else str(SAVES / "FILE92.HOK")
AFTER = sys.argv[2] if len(sys.argv) > 2 else str(SAVES / "FILE93.HOK")
EXE = sys.argv[3] if len(sys.argv) > 3 else None
MANAGER = 0x1AF
CLUB = 0x3D
SLOT = 0x34
MONTHS = 4
KEPT = 0x00124F80


def load(path):
    near, far = {}, {}
    for dg, is_far, data in hokraw.blocks(path):
        (far if is_far else near)[dg] = data
    return near, far


def i32(b, off):
    return struct.unpack_from("<i", b, off)[0]


def i16(b, off):
    return struct.unpack_from("<h", b, off)[0]


def main():
    c = emu16.load(EXE)
    upkeep = [c.dw(0x94 + 4 * i) | c.dw(0x96 + 4 * i) << 16 for i in range(9)]  # 32-bit entries
    league_factor = [c.dw(0x52C2 + 4 * i) | c.dw(0x52C4 + 4 * i) << 16 for i in range(3)]
    b_near, b_far = load(BEFORE)
    a_near, a_far = load(AFTER)
    level = b_near[0x118][0]
    price_index = struct.unpack_from("<H", b_near[0x2BC])[0] if 0x2BC in b_near else 100
    m = b_near[0x965B][:MANAGER]
    slot_before = m[0x14]
    cost_league = m[0xEB]
    oberliga = list(b_near[0x5CCB][24:36])
    print(f"FILE vorher: {Path(BEFORE).name}, Konto {i32(m, 0x18F)} Drittel = {i32(m, 0x18F) // 3} DM, Level {level}, "
          f"Kostenstufe {cost_league}, Managersatz {slot_before}")
    print(f"Platzliste Oberliga 0x5CCB+24: {oberliga} -> Managersatz auf Platz {oberliga.index(slot_before) + 1}")
    kept = slot_before in oberliga[-2:]
    start = KEPT if kept else i32(m, 0x18F)
    print(f"29. April: {'Letzter/Vorletzter -> Konto gesetzt' if kept else 'nicht betroffen'}: {start} Drittel")

    squad = b_near[0x5DC3][:0x618]
    slots = [squad[k * SLOT:(k + 1) * SLOT] for k in range(0x618 // SLOT)]
    used = [s for s in slots if any(s)]
    salaries = sum(i32(s, 0x28) for s in used)
    insurance = sum(i32(s, 0x30) for s in used)
    base = 130_000 - 10_000 * (5 - level) - 20 * league_factor[cost_league]
    if cost_league < 2:
        base += 175_000 * (price_index - 25) // 100 * (2 - cost_league) - (60_000 if cost_league == 1 else 0)
    stages = [m[0x116 + 2 * i] for i in range(9)]
    seats, standing = i16(m, 0x133), i16(m, 0x137)
    stadium = sum(s * u for s, u in zip(stages, upkeep)) + 15 * seats + 12 * standing
    a_m = a_near[0x965B][:MANAGER]
    record = a_far[0x9657][a_m[0x14] * CLUB:(a_m[0x14] + 1) * CLUB]
    values = list(record[0x18:0x1C])
    income = 5 * len(used) * sum(values)
    print(f"Tabellen em.exe: Unterhalt DGROUP 0x94 {upkeep}, Ligawert DGROUP 0x52C2 {league_factor}")
    print(f"Monat (Drittel): Gehälter {salaries} + Versicherung {insurance} ({len(used)} Spieler), Grundausgaben {base}, "
          f"Stadion {stadium} (Stufen {stages}, Sitz {seats}, Steh {standing}), Grundeinnahmen −{income} "
          f"(5 · {len(used)} · Σ{values} nach der Wanderung, Satz {a_m[0x14]})")
    month = salaries + insurance + base + stadium - income
    end = start - MONTHS * month
    print(f"{MONTHS} Monatsabschlüsse (Mai–August): {start} − {MONTHS} · {month} = {end} Drittel = {end // 3} DM")
    actual = i32(a_m, 0x18F)
    print(f"FILE nachher: {Path(AFTER).name}, Konto {actual} Drittel = {actual // 3} DM -> "
          f"{'gleich' if actual == end else f'Abweichung {actual - end} Drittel'}")
    other = i32(m, 0x18F) - MONTHS * month
    print(f"Gegenprobe ohne Setzen am 29. April: {other} Drittel = {other // 3} DM ({'gleich' if other == actual else 'ungleich'})")


if __name__ == "__main__":
    main()
