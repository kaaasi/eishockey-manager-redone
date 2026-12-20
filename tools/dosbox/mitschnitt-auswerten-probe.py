"""Probe für mitschnitt-auswerten.py (ohne Originaldaten): Ein Halt, dessen abgebildete Stelle kein call far zur
Zufallsfunktion ist und den realign nicht korrigieren kann, darf keine Stelle behalten (sonst Scheinstelle in der Ausgabe).

Aufruf: py -3 -I tools/dosbox/mitschnitt-auswerten-probe.py [pfad/zu/mitschnitt-auswerten.py]; Rückgabe 0 = bestanden.
"""
import importlib.util
import struct
import sys
import types
from pathlib import Path

path = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).with_name("mitschnitt-auswerten.py")
spec = importlib.util.spec_from_file_location("auswerter", path)
m = importlib.util.module_from_spec(spec)
spec.loader.exec_module(m)

# Synthetisches Programmbild: bei 0x100 ein call far random (9A, Versatz 0x0847, Segment 0x099F), sonst Nullen.
exe = bytearray(0x400)
exe[0x100:0x105] = b"\x9A" + struct.pack("<HH", 0x0847, 0x099F)
mapper = types.SimpleNamespace(hdr=0, image_end=0x400, load=0)


def row(nr: int, ip: int) -> dict:
    return {"nr": nr, "fn": "random", "cs": 0, "ip": ip, "args": [0, 9], "stack": [0, 0, 0, 0, 0], "kette": [],
            "ctx": b"", "ret": 0}


# Halt 1 gültig (Rücksprung 0x105). Halt 2: Stelle 0x200 ohne call far, kein Rücksprung im Stapel, kein Nachfolger.
rows = [row(1, 0x105), row(2, 0x205)]
mapped = [(0x105, "direkt", [0x105]), (0x205, "direkt", [0x205])]
dropped: list[str] = []
m.realign(rows, mapped, mapper, bytes(exe), dropped)
ok = mapped[0][0] == 0x105 and mapped[1][0] is None and len(dropped) == 1
print("bestanden" if ok else f"FEHLER: Abbildung {mapped}, verworfen {dropped}")
sys.exit(0 if ok else 1)
