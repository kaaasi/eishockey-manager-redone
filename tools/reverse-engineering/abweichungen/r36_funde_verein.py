"""Replays for the club screens of em.exe: advertising 0x2B0C0, youth 0x3A24B, World Cup friendlies 0x3B8F7, stadium 0x3D7F8, champion photo 0x350B6.

Every screen function runs for real with a list of mouse events fed through 0x0C068 (DGROUP 0x5A16 = 1 left, 2 released, 3 right; mouse via the
far pointer DGROUP 0xC147, y first, then x). Drawing primitives are recorded instead of executed.
  Z2-01  advertising: parts of kb\\24 copied for the levels of roof (stadium record +0) and ice plant (+4)
  Z2-14  advertising: colour, shadow and baseline of the lines of the company info
  Z2-04  youth: left click into the void does not end the function, the right button does
  Z2-09  youth: lines and tick marks of the league chart
  Z2-11  friendlies: account too small -> short message 0x0C0B8 (no window with a button)
         and the selected country survives the message (same country clicked again and again)
  Z2-12  stadium: hint line for every mouse position, areas per feature
  Z2-13  stadium: events while a level is selected
  Z2-16  stadium: frame and click area of the level field
  table  stadium 0x3D45F: remaining weeks have a minimum width of 2, the table is cleared up to x 188 only
  Z2-15  champion photo: waits until a mouse button is pressed
Usage: python3 r36_funde_verein.py [em.exe]
"""
import sys

import emu16

PATH = sys.argv[1] if len(sys.argv) > 1 else None
FAR = emu16.FAR_HEAP_SEG
CLUB = 0x9771            # stadium record of manager 0 (stride 0x1AF)
MONEY = 0x97EA           # account of manager 0, thirds of a DM (0x9771 + 0x79)
NONE, LEFT, UP, RIGHT = 0, 1, 2, 3
RECORDED = {0x0B5A7: "outline", 0x0B620: "fill", 0x0B7B5: "line", 0x139C9: "copy", 0x13300: "pixel", 0x0B6A5: "centred", 0x0B651: "text",
            0x0C0B8: "short message", 0x4C246: "question"}


def machine(stub, events):
    """CPU with recorded drawing calls; events: list of (button, x, y), the run stops when they are used up."""
    c = emu16.load(PATH)
    ov = next(r for r in c.regions if r.stub == stub)
    c.allowed = [(ov.start, ov.end), (emu16.HEADER, emu16.HEADER + 0x46E * 16), (0xB908, 0xBAFB), (0x4BA58, 0x4BCCC)]
    c.int_hook = lambda cpu, n: (cpu.r.__setitem__("ax", 0), True)[1]
    for seg in (0xC149, 0xC145, 0xC12D, 0xC119, 0xC131, 0xC111):
        c.sdw(seg, FAR)
    c.sdw(0xC147, 0)
    c.sdb(0xA70E, 0)
    c.sdb(0x386, 1)
    c.sdb(0x1DB, 0)
    log, state = [], {"i": 0}
    c.hooks[0x0C17D] = lambda cpu: (cpu.r.__setitem__("dx", FAR), 0x100)[1]
    for address, name in RECORDED.items():
        def record(cpu, name=name):
            args = [cpu.arg(i) for i in range(14)]
            log.append((name, args, cpu.cstr(args[3], args[2]) if name in ("centred", "text") else None))
            return 0
        c.hooks[address] = record

    def event(cpu):
        if state["i"] >= len(events):
            raise emu16.Stop("events done")
        button, x, y = events[state["i"]]
        log.append(("event", (button, x, y), None))
        state["i"] += 1
        cpu.sdw(0x5A16, button)
        cpu.ww(FAR, 0, y)
        cpu.ww(FAR, 2, x)
        return button
    c.hooks[0x0C068] = event
    return c, log, state


def finish(c, address, *args):
    """True if the function returned on its own, False if it still waited for events."""
    try:
        c.call(address, *args)
        return True
    except emu16.Stop:
        return False


def low(v):
    return v & 0xFF


def advertising():
    print("Z2-01 Werbung 0x2B0C0: Kopien aus kb\\24 (Quelle x|y, Ziel x|y, Breite × Höhe, Maske)")
    for roof, ice in ((1, 1), (2, 1), (1, 2), (2, 2)):
        c, log, _ = machine(0xE0, [])
        c.sdb(CLUB, roof)
        c.sdb(CLUB + 4, ice)
        finish(c, 0x2B0C0)
        parts = [f"({a[2]}|{a[3]}) -> ({a[6]}|{a[7]}) {a[8]}x{a[9]} {low(a[10]):#x}" for n, a, _ in log
                 if n == "copy" and (a[8], a[9]) in ((24, 30), (56, 10))]
        print(f"   Überdachung {roof}, Kühlanlage {ice}: {parts or 'keine'}")
    print("Z2-14 Firmen-Info: x1, x2, Grundlinie, Farbe, Schatten")
    c, log, _ = machine(0xE0, [(LEFT, 50, 40), (NONE, 50, 40), (LEFT, 262, 175), (LEFT, 262, 175), (NONE, 50, 40), (NONE, 50, 40)])
    c.hooks[0x4BEBD] = lambda cpu: 1          # button line: "Info" pressed
    c.sdb(CLUB, 1)
    finish(c, 0x2B0C0)
    rows = [(a[4], a[5], a[6], low(a[7]), low(a[8])) for n, a, _ in log if n == "centred" and (a[4], a[5]) == (30, 290)]
    print("  ", rows or "nicht erreicht")


def youth():
    print("Z2-04 Jugend 0x3A24B: Linksklicks ins Leere, danach rechte Taste")
    clicks = [(LEFT, 2, 2), (UP, 2, 2), (LEFT, 300, 230), (UP, 300, 230)]
    c, log, state = machine(0xF8, clicks)
    print("   nur Linksklicks: Funktion", "beendet" if finish(c, 0x3A24B) else "wartet weiter")
    c, log, state = machine(0xF8, clicks + [(RIGHT, 2, 2), (NONE, 2, 2)])
    print("   mit rechter Taste: Funktion", "beendet" if finish(c, 0x3A24B) else "wartet weiter", f"nach {state['i']} Ereignissen")
    print("Z2-09 Ligatafel: Linien (x1, y1, x2, y2, Farbe)")
    print("  ", [(a[2], low(a[3]), a[4], low(a[5]), low(a[6])) for n, a, _ in log if n == "line"])
    ticks = [(a[2], a[3]) for n, a, _ in log if n == "pixel"]
    print("   Teilstriche: x", sorted({x for x, _ in ticks}), "y", sorted({y for _, y in ticks}))
    print("Z2-14 Förderung, Farbe der Texte:", sorted({a[6] for n, a, _ in log if n == "text"}))


def friendlies():
    print("Z2-11 WM-Vorbereitung 0x3B8F7: Konto 0, dasselbe Land mehrmals angeklickt")
    for clicks in (2, 3, 4):
        c, log, _ = machine(0xF8, [(NONE, 40, 40)] + [(LEFT, 40, 40), (UP, 40, 40)] * clicks + [(RIGHT, 0, 0), (NONE, 0, 0)])
        c.sdb(0x6AC, 60)
        c.sdb(0x6AD, 53)
        c.sdw(0xA055, 0)
        c.sdw(0xA057, 0)
        finish(c, 0x3B8F7)
        messages = [(c.cstr(a[1], a[0]), c.cstr(a[3], a[2])) for n, a, _ in log if n == "short message"]
        print(f"   {clicks} Klicks: {len(messages)}-mal Kurzmeldung 0x0C0B8", sorted(set(messages)))


def hint_at(points):
    """Feature number under the mouse ([bp-0x0D]) at the end of the hit test for each point, 255 = none."""
    c, _, _ = machine(0x100, [(NONE, x, y) for x, y in points])
    c.max_steps = 10 ** 9
    hits = []
    c.pre[0x3DD76] = lambda cpu: hits.append(cpu.rb(cpu.s["ss"], cpu.r["bp"] - 0x0D))
    finish(c, 0x3D7F8)
    return dict(zip(points, hits))


def stadium():
    hits = hint_at([(x, y) for y in range(240) for x in range(320)])
    print("Z2-12 Stadion 0x3D7F8: Bereiche unter der Maus (Nummer: x-Bereich, y-Bereich, Pixel)")
    for feature in sorted(set(hits.values())):
        if feature == 255:
            continue
        for title, points in (("Bild", [p for p, f in hits.items() if f == feature and p[1] <= 168]),
                              ("Tabelle", [p for p, f in hits.items() if f == feature and p[1] > 168])):
            if points:
                xs, ys = [p[0] for p in points], [p[1] for p in points]
                print(f"   {feature:2} {title}: x {min(xs)}-{max(xs)}, y {min(ys)}-{max(ys)}, {len(points)}")

    def play(money, events):
        c, log, state = machine(0x100, events)
        thirds = money * 3 & 0xFFFFFFFF
        c.sdw(MONEY, thirds & 0xFFFF)
        c.sdw(MONEY + 2, thirds >> 16)
        price = 0x10000 - 0x68C1
        c.sdb(price, 12)
        entered = []
        c.pre[0x3E05B] = lambda cpu: entered.append(state["i"])
        ended = finish(c, 0x3D7F8)
        return c, log, ended, entered, c.db(price)

    kino = [(NONE, 40, 50), (LEFT, 40, 50)]
    print("Z2-13 Stufenwahl Kino (Konto 2.000.000 DM)")
    for title, events in (("rechte Taste oben", [(RIGHT, 40, 50), (NONE, 0, 0), (NONE, 0, 0)]),
                          ("rechte Taste unten", [(RIGHT, 40, 230), (NONE, 0, 0), (NONE, 0, 0)]),
                          ("Klick auf Restaurant, Eintrittspfeil", [(LEFT, 30, 125), (LEFT, 196, 193), (NONE, 0, 0)])):
        c, log, ended, entered, price = play(2_000_000, kino + events)
        tables = sum(1 for n, a, _ in log if n == "fill" and (a[2], a[3], a[4], a[5]) == (0, 0xA9, 0xBC, 0xEF))
        print(f"   {title}: Bildschirm {'beendet' if ended else 'offen'}, Stufenwahl läuft vor Ereignis {entered}, Tabelle {tables}-mal gezeichnet, Eintritt {price}")
    frames = [(a[2], a[3], a[4], a[5], low(a[6])) for n, a, _ in log if n == "outline"]
    print("Z2-16 Rahmen der Stufe (x1, y1, x2, y2, Farbe):", sorted(set(frames)))
    inside = []
    for x, y in [(212, 213), (213, 213), (315, 213), (316, 213), (250, 207), (250, 208), (250, 218), (250, 219)]:
        _, log, *_ = play(2_000_000, kino + [(LEFT, x, y), (NONE, x, y)])
        inside.append(((x, y), any(n == "question" for n, _, _ in log)))
    print("   Klick löst die Frage aus:", inside)
    _, log, _, entered, _ = play(1_000, kino + [(LEFT, 250, 213), (NONE, 0, 0), (NONE, 0, 0)])
    print("   Konto 1.000 DM, Klick auf das Feld: Frage", any(n == "question" for n, _, _ in log), "Stufenwahl läuft vor Ereignis", entered)


def build_table():
    print("Stadion, Tabelle „Bau“ 0x3D45F (Modus 1), „%“ = Füllzeichen: Sitzkomfort und Sitzplätze im Bau")
    for weeks in (1, 8, 12):
        c, log, _ = machine(0x100, [])
        c.sdb(0x374, 2)                      # set by the screen at 0x3DA0E
        c.sdb(0x38D, 0)                      # thousands separator on (0x0B98D)
        c.sdb(CLUB + 2 * 3 + 1, 1)           # target level of feature 3
        c.sdb(CLUB + 0x12 + 3, weeks)
        c.sdw(CLUB + 0x1F, 3500)             # seats after the work
        c.sdb(CLUB + 0x1B, weeks)
        finish(c, 0x3D45F, CLUB, emu16.DGROUP, 1)
        print(f"   {weeks} Wochen:", [(a[4], a[5], a[6], t) for n, a, t in log if n == "text" and "(" in t and "kein" not in t])
    print("   gelöschte Flächen (x1, y1, x2, y2):", [(a[2], a[3], a[4], a[5]) for n, a, _ in log if n == "fill"])


def photo():
    print("Z2-15 Meisterfoto 0x350B6")
    waiting = [(NONE, 0, 0)] * 2000
    for title, last in (("ohne Taste", []), ("linke Taste", [(LEFT, 0, 0)]), ("rechte Taste", [(RIGHT, 0, 0)])):
        c, _, state = machine(0xE8, waiting + last)
        c.sdb(0x5A26, 0)
        c.sdb(0x5A24, 1)
        done = finish(c, 0x350B6, 0, 0)
        print(f"   {title}: {'beendet' if done else 'wartet weiter'} nach {state['i']} Abfragen")


if __name__ == "__main__":
    advertising()
    youth()
    friendlies()
    stadium()
    build_table()
    photo()
