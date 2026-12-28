"""Finance screen of em.exe (Datei 0x58A57): what happens to an amount after the mouse has left the strip y 73–100.

Replays the original event loop (loop head 0x58CCC) for a sequence of mouse events and prints after each one the selection [bp-0x16],
the side [bp-0x1c], the amount [bp-0x2a]/[bp-0x28] and the accounts. Executed for real: overlay 0x138 with the amount bar 0x58409
and the C runtime (32-bit arithmetic); everything else (drawing, texts) is stubbed.
Question: does a click into the booking row (0x5911D–0x5914B) ever book an amount left over from an earlier selection?
Result: no. Without an active side the loop skips the booking row (0x58F5A → 0x59531), and activating a side always clears the
amount first (0x596B8). The side becomes active as soon as the mouse moves into the strip, without a click.

Usage: python3 finanzen_betrag.py [em.exe]
"""
import sys

import emu16

SCREEN, LOOP_HEAD = 0x58A57, 0x58CCC
MOUSE_SEG = emu16.FAR_HEAP_SEG
MONEY, RECORD = 0x965B + 0x18F, 0x1AF        # account of manager m, thirds of a DM
MOVE, LEFT = 0, 1
BOX = {1: (130, 20), 2: (200, 20)}            # partner boxes
STOCK = (20, 110)
LEFT_HALF, RIGHT_HALF, BAR, AWAY = (100, 80), (220, 80), (260, 94), (270, 150)

CASES = [
    ("Betrag wählen, Maus weg, anderen Mitmanager wählen, sofort in die Buchungszeile klicken",
     [(LEFT, *BOX[1]), (MOVE, *RIGHT_HALF), (LEFT, *BAR), (MOVE, *AWAY), (LEFT, *BOX[2]), (LEFT, *RIGHT_HALF), (MOVE, *RIGHT_HALF),
      (LEFT, *RIGHT_HALF)]),
    ("dasselbe ohne Zwischenhalt (Klick auf den Mitmanager direkt aus dem Streifen)",
     [(LEFT, *BOX[1]), (MOVE, *RIGHT_HALF), (LEFT, *BAR), (LEFT, *BOX[2]), (LEFT, *RIGHT_HALF), (LEFT, *RIGHT_HALF)]),
    ("Betrag wählen, Aktie wählen, in die linke Hälfte klicken",
     [(LEFT, *BOX[1]), (MOVE, *RIGHT_HALF), (LEFT, *BAR), (LEFT, *STOCK), (LEFT, *LEFT_HALF), (LEFT, *LEFT_HALF)]),
    ("Gegenprobe: buchen, dann noch einmal klicken",
     [(LEFT, *BOX[1]), (MOVE, *RIGHT_HALF), (LEFT, *BAR), (LEFT, *RIGHT_HALF), (LEFT, *RIGHT_HALF)]),
    ("Klick bei x 20, y 239 (unter der vierten Aktie)", [(LEFT, 20, 239), (MOVE, *RIGHT_HALF), (MOVE, *LEFT_HALF)]),
]


def dword(c, offset):
    value = c.dw(offset) | c.dw(offset + 2) << 16
    return value - (1 << 32) if value & 0x80000000 else value


def run(events, path=None):
    c = emu16.load(path)
    overlay = next(r for r in c.regions if r.stub == 0x138)
    c.allowed = [(overlay.start, overlay.end), (emu16.HEADER, emu16.HEADER + 0x2380)]
    for segment in (0xC149, 0xC12D, 0xC111, 0xC145):
        c.sdw(segment, MOUSE_SEG)
    c.sdw(0xC147, 0)
    c.sdb(0x386, 3)
    c.sdb(0xA70E, 0)
    for i in range(4):
        c.sdb(0x553B + i, 0xFF)
        for day in range(36):
            c.sdw(0xD0F4 + 0x48 * i + 2 * day, 300)
        c.sdw(0xD13A + 0x48 * i, 300)
    for m in range(3):
        c.sdw(MONEY + RECORD * m, 3_000_000 & 0xFFFF)
        c.sdw(MONEY + RECORD * m + 2, 3_000_000 >> 16)
    c.hooks[0x0C17D] = lambda cpu: (cpu.r.__setitem__("dx", MOUSE_SEG), 0x100)[1]
    for drawing in (0x57CFB, 0x57ECF, 0x581C2, 0x588CA):   # captions, summary, stock fields, chart
        c.hooks[drawing] = "stub"
    c.int_hook = lambda cpu, n: True
    rows, state = [], {"i": -1, "button": 0}

    def accounts(cpu):
        return [dword(cpu, MONEY + RECORD * m) // 3 for m in range(3)]

    def head(cpu):
        frame = lambda offset, size=2: (cpu.rb if size == 1 else cpu.rw)(cpu.s["ss"], cpu.r["bp"] - offset)
        if state["i"] >= 0:
            amount = frame(0x2A) | frame(0x28) << 16
            rows.append((events[state["i"]], frame(0x16, 1), frame(0x1C), None if amount == 0xFFFFFFFF else amount, accounts(cpu)))
        state["i"] += 1
        if state["i"] >= len(events):
            raise emu16.Stop("events done")
        state["button"], x, y = events[state["i"]]
        cpu.ww(MOUSE_SEG, 0, y)
        cpu.ww(MOUSE_SEG, 2, x)

    def event(cpu):
        cpu.sdw(0x5A16, state["button"])
        state["button"] = 2 if state["button"] == LEFT else 0  # released on the next read
        return cpu.dw(0x5A16)

    c.pre[LOOP_HEAD] = head
    c.hooks[0x0C068] = event
    try:
        c.call(SCREEN)
    except emu16.Stop:
        pass
    except RuntimeError as error:                          # price of the "fifth share" = 0 outside the table
        rows.append((events[state["i"]], None, 0, str(error), []))
    return rows


def main():
    path = sys.argv[1] if len(sys.argv) > 1 else None
    for title, events in CASES:
        print(title)
        before = [1_000_000] * 3
        for (button, x, y), selection, side, amount, money in run(events, path):
            if selection is None:
                print(f"  Maus  ({x:3} | {y:3})  Absturz: {amount}")
                break
            booked = "gebucht" if money != before else ""
            print(f"  {'Klick' if button else 'Maus ':5} ({x:3} | {y:3})  Auswahl {selection:#04x}  Seite {side:3}  Betrag "
                  f"{'-' if amount is None else amount:>9}  Konten {money} {booked}")
            before = money


if __name__ == "__main__":
    main()
