"""Pace of the live display (docs/analyse/live-spieltag.md §13): order of clock, pause and computation per minute, reporter without a player name.

1. Runs the minute loop 0x37A62 (stubs of minutenschleife.py) over the minutes 1-20 and 21-40 and logs, in the order of the original code: build-up
   0x5353C with the minute the scoreboard shows at that moment, clock 0x51E90, pause 0x130EE, computation of a pairing 0x09F5C, scoreboard 0x52BD6
   (it draws the clock with DGROUP 0xE19E, Datei 0x5304D).
2. Runs the reporter 0x52520 with and without a player (0xFF) and logs what is copied from the helper surface to the screen (0x13B23) and every pause.
3. Runs the end of the goal scene player 0x567C8 (from Datei 0x56E9F) in mode 0 and logs the build-up 0x5353C and the minute of every clock it draws.
Only addresses, numbers and the short event texts of the reporter are printed (no original data).
Usage: python3 tools/reverse-engineering/live/tempo.py [em.exe]
"""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(HERE.parent / "abweichungen"))
import minutenschleife as loop  # noqa: E402
import emu16  # noqa: E402
import r35_verletzung as rep  # noqa: E402


def clock(first, last, before, speed):
    """Steps of one period; before = DGROUP 0xE19E left by the previous one."""
    c, _ = loop.make(rows={0, 1}, managed={0}, speed=speed)
    loop.league_day(c, leagues=1, pairs=1)
    c.sdb(0x5A56, 1)
    c.sdb(0xE19E, before)
    steps = []
    minute = lambda: c.db(0xE19E)  # noqa: E731
    c.hooks[0x5353C] = lambda cc: steps.append(f"Aufbau mit Uhr {minute()}") or 0
    c.hooks[0x51E90] = lambda cc: steps.append(f"Uhr {cc.arg(1) & 0xFF}") or 0
    c.hooks[0x130EE] = lambda cc: steps.append(f"Pause {cc.arg(0)}") or 0
    c.hooks[0x09F5C] = lambda cc: steps.append("Rechnung") or 3
    c.hooks[0x52BD6] = lambda cc: steps.append(f"Tafel mit Uhr {minute()}") or 0
    c.call(0x37A62, 1, 0, 1, first, last, 1, 0)
    return [s for i, s in enumerate(steps) if i == 0 or s != steps[i - 1]]


def reporter(event, player, speed):
    c = rep.prepare((0x5224E, 0x522EC), (0x52430, 0x52B91))
    c.sdb(0x5A56, 1)
    c.sdw(0x262, speed)
    c.sdb(0x226, 0)
    rep.text(c, rep.CLUBS + 0x3D * rep.CLUB, "VEREIN")
    box, steps = [], []
    c.hooks[0x0BFD5] = lambda cc: (1, 0)                             # no wink
    c.hooks[0x0B620] = lambda cc: box.clear() or 0                   # helper surface cleared
    c.hooks[0x0B6A5] = lambda cc: box.append(cc.cstr(cc.arg(3), cc.arg(2))) or 0
    c.hooks[0x13B23] = lambda cc: steps.append("Bild " + (" / ".join(box) or "leer")) or 0
    c.hooks[0x130EE] = lambda cc: steps.append(f"Pause {cc.arg(0)}") if cc.arg(0) > 6 else 0
    c.call(0x52520, rep.CLUB, event, player, 0xFF, rep.TEXT, rep.HEAP)
    return steps


def after_scene(minute):
    """Live screen rebuilt after a single goal scene (mode 0)."""
    c = rep.prepare((0x567C8, 0x56EDD), (0x5353C, 0x53BF9), (0x52BD6, 0x53234))
    c.max_steps = 50_000_000
    for offset, value in ((0x386, 1), (0xA762, 1), (0xA75C, 1), (0x5CFB, rep.CLUB), (0x5CFC, 6), (0x5A56, 1), (0x226, 1), (0xE19E, minute)):
        c.sdb(offset, value)
    for club in (rep.CLUB, 6):
        c.wb(emu16.FAR_HEAP_SEG, rep.CLUBS + 0x3D * club + 0x34, 0x80 | club)
    steps = []
    c.hooks[0x0C17D] = lambda cc: (0, emu16.FAR_HEAP_SEG)
    c.hooks[0x51E90] = lambda cc: steps.append(f"Uhr {cc.arg(1) & 0xFF}") or 0
    c.pre[0x5353C] = lambda cc: steps.append("Aufbau")
    rep.frame(c, 0x56E9F, 0x40, (0,) * 16)
    c.ww(c.s["ss"], (c.r["bp"] + 0x1C) & 0xFFFF, 1)
    rep.run(c, 0x56EB9)
    return steps


def main():
    for speed in (0, 70):
        print(f"1. Minutenschleife 0x37A62, Geschwindigkeit {speed}")
        for first, last, before in ((1, 20, 0), (21, 40, 20)):
            steps = clock(first, last, before, speed)
            print(f"   Minuten {first}-{last}, Anfang:", "; ".join(steps[:9]))
            print("   Ende:", "; ".join(steps[-4:]))
    print("2. Reporter 0x52520, Darstellung 0, ab dem Ereignistext (nur Pausen über 6)")
    for speed in (0, 50, 60):
        for event, name in ((0, "vergeben"), (1, "Tor"), (2, "2 Minuten")):
            for player in (3, 0xFF):
                steps = reporter(event, player, speed)
                print(f"   Geschwindigkeit {speed}, {name}, {'ohne Spieler' if player == 0xFF else 'mit Spieler'}:", "; ".join(steps[-8:]))
    print("3. Ende des Abspielers 0x567C8 in Minute 17, Modus 0:", "; ".join(after_scene(17)))


if __name__ == "__main__":
    main()
