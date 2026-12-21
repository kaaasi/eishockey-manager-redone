"""Probe für mitschnitt-auswerten.py (ohne Originaldaten): Ein Halt, dessen abgebildete Stelle kein call far zur
Zufallsfunktion ist und den realign nicht korrigieren kann, darf keine Stelle behalten (sonst Scheinstelle in der Ausgabe).
Geprüft werden alle drei Verwerf-Zweige: letzter Halt ohne Nachfolger, Vorgänger des Nachfolgers an zwei Stellen, Grenzen
an der einzigen Stelle nicht eindeutig.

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

# Synthetisches Programmbild: bei 0x100 (Stelle A, Rücksprung 0x105) und 0x300 (Stelle B, Rücksprung 0x305) je ein
# call far random (9A, Versatz 0x0847, Segment 0x099F), sonst Nullen; 0x200 ist kein Aufruf.
exe = bytearray(0x400)
for at in (0x100, 0x300):
    exe[at:at + 5] = b"\x9A" + struct.pack("<HH", 0x0847, 0x099F)
mapper = types.SimpleNamespace(hdr=0, image_end=0x400, load=0)
A, B, X = 0x105, 0x305, 0x205


def probe(name: str, ips: list[int], args: list[list[int]] | None = None) -> bool:
    """Halte mit den Rücksprüngen ips (Stapel ohne verwertbaren Rücksprung); genau der Halt bei X muss verworfen werden,
    alle übrigen behalten ihre Stelle."""
    args = args or [[0, 9]] * len(ips)
    rows = [{"nr": i + 1, "fn": "random", "cs": 0, "ip": ip, "args": list(a), "stack": [0, 0, 0, 0, 0], "kette": [],
             "ctx": b"", "ret": 0} for i, (ip, a) in enumerate(zip(ips, args))]
    mapped = [(ip, "direkt", [ip]) for ip in ips]
    dropped: list[str] = []
    m.realign(rows, mapped, mapper, bytes(exe), dropped)
    ok = (len(dropped) == 1
          and all((mapped[i][0] is None) if ip == X else (mapped[i][0] == ip) for i, ip in enumerate(ips)))
    print(f"{name}: " + ("bestanden" if ok else f"FEHLER: Abbildung {mapped}, verworfen {dropped}"))
    return ok


results = [
    # Halt 2: kein Nachfolger.
    probe("letzter Halt", [A, X]),
    # Nachfolger bei A; die übrigen Halte bei A folgen auf Halte an B und an A – zwei Stellen, also nicht eindeutig.
    probe("zwei Stellen vor dem Nachfolger", [B, A, A, X, A]),
    # Nachfolger bei B; Vorgänger immer A, dort aber zwei verschiedene Grenzen, keine davon im Stapel.
    probe("Grenzen nicht eindeutig", [A, B, A, B, X, B], [[0, 9], [0, 9], [0, 5], [0, 9], [0, 9], [0, 9]]),
]
print("bestanden" if all(results) else "FEHLER")
sys.exit(0 if all(results) else 1)
