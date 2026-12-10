#!/usr/bin/env python3
"""Pixelabgleich zweier Ordner mit Bildschirmfotos 320 × 240 (Original aus DOSBox, Remake aus `emtool screens`).

Farben werden auf 6 Bit je Kanal maskiert (VGA-DAC, `Palette.DacToRgb`), damit die Umrechnung von DOSBox (6 → 8 Bit)
und die des Remakes gleich zählen. Je Bildpaar: Zahl der abweichenden Pixel und abweichende Bereiche (Raster 8 × 8,
benachbarte Zellen zusammengefasst, je Bereich Rahmen x0–x1, y0–y1 und Pixelzahl). Nur Standardbibliothek.

Aufruf: tools/pixelvergleich.py <original-ordner> <remake-ordner> [--maske ordner] [--muster pixel_*.png] [--alle]
Pixel (319 | 239) zählt nicht mit (ohne --alle): dort steht im DOSBox-Foto die Spitze des in die Ecke geschobenen Zeigers.
Mit --maske schreibt das Skript je Paar ein Schwarzweißbild der Abweichungen (enthält keinen Originalinhalt).
"""
import argparse
import fnmatch
import os
import struct
import sys
import zlib

W, H, CELL = 320, 240, 8


def read_png(path):
    """Liest ein PNG (8 Bit, Farbtyp 0, 2, 3, 4 oder 6, ohne Interlace) als Liste von (r, g, b)."""
    with open(path, "rb") as f:
        data = f.read()
    if data[:8] != b"\x89PNG\r\n\x1a\n":
        raise ValueError(f"{path}: kein PNG")
    pos, idat, palette = 8, b"", None
    while pos < len(data):
        length, kind = struct.unpack(">I4s", data[pos:pos + 8])
        body = data[pos + 8:pos + 8 + length]
        pos += 12 + length
        if kind == b"IHDR":
            width, height, depth, ctype, _, _, interlace = struct.unpack(">IIBBBBB", body)
        elif kind == b"PLTE":
            palette = [tuple(body[i:i + 3]) for i in range(0, len(body), 3)]
        elif kind == b"IDAT":
            idat += body
        elif kind == b"IEND":
            break
    if depth != 8 or interlace:
        raise ValueError(f"{path}: Bittiefe {depth}/Interlace {interlace} nicht unterstützt")
    channels = {0: 1, 2: 3, 3: 1, 4: 2, 6: 4}[ctype]
    raw = zlib.decompress(idat)
    stride = width * channels
    rows, prev, p = [], bytearray(stride), 0
    for _ in range(height):
        filt = raw[p]
        line = bytearray(raw[p + 1:p + 1 + stride])
        p += 1 + stride
        for i in range(stride):
            a = line[i - channels] if i >= channels else 0
            b = prev[i]
            c = prev[i - channels] if i >= channels else 0
            if filt == 1:
                line[i] = (line[i] + a) & 255
            elif filt == 2:
                line[i] = (line[i] + b) & 255
            elif filt == 3:
                line[i] = (line[i] + ((a + b) >> 1)) & 255
            elif filt == 4:
                pa, pb, pc = abs(b - c), abs(a - c), abs(a + b - 2 * c)
                line[i] = (line[i] + (a if pa <= pb and pa <= pc else b if pb <= pc else c)) & 255
        rows.append(line)
        prev = line
    pixels = []
    for line in rows:
        for x in range(width):
            v = line[x * channels:(x + 1) * channels]
            if ctype == 3:
                pixels.append(palette[v[0]])
            elif ctype in (0, 4):
                pixels.append((v[0], v[0], v[0]))
            else:
                pixels.append((v[0], v[1], v[2]))
    return width, height, pixels


def write_mask(path, diff):
    """Schwarzweißbild 320 × 240 (Abweichung weiß)."""
    raw = b"".join(b"\x00" + bytes(255 if diff[y * W + x] else 0 for x in range(W)) for y in range(H))
    def chunk(kind, body):
        return struct.pack(">I", len(body)) + kind + body + struct.pack(">I", zlib.crc32(kind + body) & 0xFFFFFFFF)
    with open(path, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", W, H, 8, 0, 0, 0, 0))
                + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))


def six(c):
    return (c[0] >> 2, c[1] >> 2, c[2] >> 2)


def regions(diff):
    """Abweichende Zellen (8 × 8) zu zusammenhängenden Bereichen: Liste (x0, y0, x1, y1, pixel)."""
    cols, rows = W // CELL, H // CELL
    count = {}
    for i, d in enumerate(diff):
        if d:
            key = ((i % W) // CELL, (i // W) // CELL)
            count[key] = count.get(key, 0) + 1
    seen, out = set(), []
    for start in sorted(count, key=lambda k: (k[1], k[0])):
        if start in seen:
            continue
        stack, cells = [start], []
        seen.add(start)
        while stack:
            cx, cy = stack.pop()
            cells.append((cx, cy))
            for nx in range(cx - 1, cx + 2):
                for ny in range(cy - 1, cy + 2):
                    if (nx, ny) in count and (nx, ny) not in seen and 0 <= nx < cols and 0 <= ny < rows:
                        seen.add((nx, ny))
                        stack.append((nx, ny))
        xs = [i % W for i, d in enumerate(diff) if d and ((i % W) // CELL, (i // W) // CELL) in set(cells)]
        ys = [i // W for i, d in enumerate(diff) if d and ((i % W) // CELL, (i // W) // CELL) in set(cells)]
        out.append((min(xs), min(ys), max(xs), max(ys), len(xs)))
    return out


def compare(a, b, ignore=()):
    wa, ha, pa = read_png(a)
    wb, hb, pb = read_png(b)
    if (wa, ha) != (W, H) or (wb, hb) != (W, H):
        raise ValueError(f"Größe {wa}×{ha} bzw. {wb}×{hb} statt {W}×{H}")
    diff = [six(x) != six(y) for x, y in zip(pa, pb)]
    for x, y in ignore:
        diff[y * W + x] = False
    return diff


def main():
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("original")
    ap.add_argument("remake")
    ap.add_argument("--maske")
    ap.add_argument("--muster", default="*.png")
    ap.add_argument("--alle", action="store_true", help="auch die Zeigerecke (319 | 239) vergleichen")
    args = ap.parse_args()
    names = sorted(n for n in os.listdir(args.original) if fnmatch.fnmatch(n, args.muster))
    if args.maske:
        os.makedirs(args.maske, exist_ok=True)
    print("| Bild | abweichende Pixel | Bereiche (x0–x1, y0–y1: Pixel) |")
    print("|---|---:|---|")
    missing = 0
    for name in names:
        other = os.path.join(args.remake, name)
        if not os.path.exists(other):
            print(f"| {name} | – | Remake-Bild fehlt |")
            missing += 1
            continue
        diff = compare(os.path.join(args.original, name), other, () if args.alle else ((W - 1, H - 1),))
        n = sum(diff)
        parts = "; ".join(f"{x0}–{x1}, {y0}–{y1}: {p}" for x0, y0, x1, y1, p in regions(diff)) if n else "pixelgleich"
        print(f"| {name} | {n} | {parts} |")
        if args.maske and n:
            write_mask(os.path.join(args.maske, name), diff)
    return 1 if missing else 0


if __name__ == "__main__":
    sys.exit(main())
