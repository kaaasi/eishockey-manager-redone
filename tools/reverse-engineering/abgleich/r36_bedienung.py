"""Input rules checked against em.exe: manager name entry and scroll arrows of the message bar.

Replays the original code with the emulator `abweichungen/emu16.py`; only numbers and addresses are printed (no original data).
1. 0x0BAFB with the arguments of the name entry (0x2939D-0x293D1: 19 characters, 80 pixels, text): which characters are accepted
   and how long a name of equal characters gets. Buffer empty before (new manager).
2. 0x4B7F6-0x4B956 (message bar): which arrow a left click hits, how long it is drawn pressed while the button is held.
Usage: python3 tools/reverse-engineering/abgleich/r36_bedienung.py [em.exe]
"""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE.parent / "abweichungen")]
import emu16  # noqa: E402

PATH = sys.argv[1] if len(sys.argv) > 1 else None
FONT, INFO, NAME, SCREEN = 0x100, 0x140, 0x200, 0x300
MINI = 1
MOUSE = 0x400


def type_name(keys):
    """Bytes in the name buffer after typing the keys and Enter."""
    c = emu16.load(PATH)
    c.allowed = [(0x0BAFB, 0x0BECD), (0x13208, 0x1322A), (0x10421, 0x10485), (0x0FC04, 0x0FC40)]
    heap = emu16.FAR_HEAP_SEG
    c.ww(heap, SCREEN + 8, FONT)
    c.ww(heap, SCREEN + 10, heap)
    c.ww(heap, FONT + 0x0B, INFO)
    c.ww(heap, FONT + 0x0D, heap)
    c.ww(heap, INFO, MINI)
    for i in range(24):
        c.wb(heap, NAME + i, 0)
    queue = iter(list(keys) + [0x0D])
    c.hooks[0x10807] = lambda cc: next(queue)
    c.call(0x0BAFB, SCREEN, heap, NAME, heap, 0x32, 0x2F, 0x13, 0x50, 7, 6, 1)
    out = []
    while c.rb(heap, NAME + len(out)):
        out.append(c.rb(heap, NAME + len(out)))
    return out


def arrow(x, y, path=()):
    """Left click at (x, y), then the mouse goes along path with the button held, then release.

    Returns the source x of every arrow picture drawn (24/36 = pressed up/down, 0/12 = released) with the number of held polls before it,
    and the direction argument of the record search 0x4B9CD."""
    c = emu16.load(PATH)
    c.allowed = [(0x4B7F6, 0x4B97C)]
    heap = emu16.FAR_HEAP_SEG
    c.sdw(0xC147, MOUSE)
    c.sdw(0xC149, heap)
    c.sdb(0x1DB, 0)
    events = iter([(1, x, y)] + [(0, *p) for p in path] + [(2, *(path[-1] if path else (x, y)))])
    polls, drawn, searched = [0], [], []

    def poll(cc):
        event = next(events, None)
        if event is None:
            raise emu16.Stop
        polls[0] += 1
        c.sdw(0x5A16, event[0])
        c.ww(heap, MOUSE + 2, event[1])
        c.ww(heap, MOUSE, event[2])
        return 0

    def blit(cc):
        drawn.append((cc.arg(2), cc.arg(3), cc.arg(6), cc.arg(7), polls[0]))
        return 0

    def search(cc):
        searched.append(cc.arg(1) & 0xFF)
        return 0xFF
    c.hooks[0x0C068] = poll
    c.hooks[0x139C9] = blit
    c.hooks[0x4B9CD] = search
    c.r["bp"], c.r["sp"] = 0xF000, 0xEE00
    ss = c.s["ss"]
    c.ww(ss, 0xF000 - 2, 3)
    c.wb(ss, 0xF000 - 0xC, 3)
    c.wb(ss, 0xF000 - 0xE, 0)
    c.s["cs"], c.ip = c.at(0x4B7F6)
    c.stop_at = {0x4B97C}
    try:
        c.run()
    except emu16.Stop:
        pass
    return drawn, searched


def main():
    print("1. Namenseingabe 0x0BAFB (19 Zeichen, 80 Pixel):")
    accepted = [k for k in range(0x20, 0x100) if type_name([k])]
    print("   angenommen: " + bytes(accepted).decode("cp437"))
    print("   Länge aus lauter gleichen Zeichen: " + ", ".join(f"{ch} {len(type_name([ord(ch)] * 40))}" for ch in "WMAaeil.1I "))
    print("2. Pfeile der Nachrichtenleiste (Trefferflächen, Suchrichtung 1 = höhere Sätze):")
    hits = {}
    for x in range(290, 320):
        for y in range(201, 240):
            drawn, searched = arrow(x, y)
            if searched:
                hits.setdefault(searched[0], []).append((x, y))
    for direction, points in hits.items():
        xs, ys = [p[0] for p in points], [p[1] for p in points]
        print(f"   Richtung {direction}: x {min(xs)}–{max(xs)}, y {min(ys)}–{max(ys)}, {len(points)} Pixel")
    for text, args in (("oben gehalten, los", (305, 212, [(305, 212)] * 3)),
                       ("unten gehalten, los", (305, 224, [(305, 224)] * 3)),
                       ("oben gehalten, hinausgezogen", (305, 212, [(305, 212), (295, 212), (305, 212)])),
                       ("oben auf Zeile 219", (305, 219, [(305, 219)] * 3)),
                       ("unten auf Zeile 220", (305, 220, [(305, 220)] * 3)),
                       ("unten bis Zeile 229", (305, 229, [(305, 229)] * 3)),
                       ("oben, dann nach unten gezogen", (305, 218, [(305, 218), (305, 220)]))):
        print(f"   {text}: (Quelle x, y, Ziel x, y, Abfragen bis dahin) {arrow(*args)[0]}")


if __name__ == "__main__":
    main()
