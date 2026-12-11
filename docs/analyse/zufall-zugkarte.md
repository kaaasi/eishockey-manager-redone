# Zufall des Originals – Zugkarte (Runde 31, Spur `re-zufall`)

Grundlage für P1 (Original-Zufall ersetzt `GameRandom`, R30-D2 = A; Startzustand R31-D2 = A). Alle Adressen sind Dateioffsets in
`em.exe` (DGROUP = Datei 0x16DD0, Segment 0x14FD), Werte in DGROUP als „DGROUP 0x…“. Nachbildung und Belege:
[tools/reverse-engineering/zufall/](../../tools/reverse-engineering/zufall/README.md). Stand: Teil 1 fertig, Teil 2 vorläufig.

## Teil 1 – Generatoren

Alle drei Generatoren laufen in `zufall.py pruefen` aus den Bytes von `em.exe` im 8086-Interpreter (`cpu.py`) und werden mit der
Python-Nachbildung verglichen: 3.791 Vergleiche, 0 Abweichungen (Lauf 11.12.2026, `--anzahl 100`; rand/random mit 100 Startwerten,
lrandom mit 1.000 Aufrufen inkl. Bereichen > 536 mit 32-Bit-Überlauf, time(0) an 113 Tagen 1980–2029 inkl. Sommerzeitgrenzen).

| Generator | Adresse | Zustand | Rechnung | Beleg |
|---|---|---|---|---|
| `srand(s)` | Datei 0x24CE | DGROUP 0x5984 (Langwort) | Zustand = `s` (16 Bit, oberes Wort 0) | Interpreter |
| `rand()` | Datei 0x24DF | DGROUP 0x5984 | Zustand = Zustand · 0x015A4E35 + 1 (mod 2³²); Ergebnis (Zustand >> 16) & 0x7FFF | Interpreter |
| `random(lo, hi)` | Datei 0xC037 | – (ruft `rand()`) | vertauscht bei `hi < lo` (vorzeichenbehaftet), dann `rand() % (hi − lo + 1) + lo` (`idiv`, 16 Bit) | Interpreter |
| `lrandom(lo, hi)` | Datei 0xBFD5 | DGROUP 0xE017 (Langwort, eigener Strom) | Zustand = (Zustand · 16 + 0xA7) mod 4.000.000; Ergebnis (Zustand · (hi − lo + 1)) / 4.000.000 + lo, Produkt 32 Bit vorzeichenbehaftet (LXMUL 0x21CA, LDIV 0x227C, LMOD 0x228B) | Interpreter |
| `time(0)` | Datei 0x2658 | – | getdate 0x221A, gettime 0x222D, dostounix 0x39BC; ohne `TZ` setzt tzset 0x3CEA `timezone` = 18.000 s (EST) und `daylight` = 1, Sommerzeit nach __isDST 0x3ED8 (US-Regel der Bibliothek: erster Sonntag im April ab 1987, letzter Sonntag im Oktober). Hundertstel zählen nicht. | Interpreter |

- **Anfangswerte im Programmbild:** rand-Zustand 1 (DGROUP 0x5984), lrandom-Zustand 0 (DGROUP 0xE017). Nur `lrandom` selbst
  schreibt DGROUP 0xE017 (Querverweise 0xBFE0–0xC020); kein `srand` setzt ihn zurück.
- **Aufwärmen 0x25AF9:** `random(100, 300)` Aufrufe von `lrandom(0, 1)`, Ergebnisse verworfen. Damit hängt der lrandom-Strom am
  rand-Strom (einzige Kopplung). Aufrufer: Startfunktion 0x437D5 (nach dem zweiten `srand`), 0x37A62.
- **`srand(time(0))` 0x25B31** ist die einzige Aufrufstelle von `srand`. Sie nimmt die unteren 16 Bit von `time(0)`: der rand-Strom
  hat nach jedem `srand` nur 65.536 mögliche Anfangszustände.
- **`random(n)` von Borland** (Makro) kommt im Spielcode nicht vor: `rand()` hat genau einen Aufrufer (0xC037).

## Teil 2 – Startpfad (vorläufig)

Startfunktion 0x437D5 (Overlay 0x110, Einsprung 0x7F). Die Startfunktion ruft `srand(time(0))` **dreimal**:

| Nr | Stelle | Danach | Bedeutung |
|---|---|---|---|
| 1 | 0x43858 | `random(0, 2)` 0x43864; bei 0 Handbuchfrage 0x4CD46 (höchstens zwei Versuche) | Programmstart |
| 2 | 0x439F5 | Aufwärmen 0x25AF9, 0x35EDD (lrandom), `random(0, 0x8FFF)` zweimal 0x43A2D/0x43A42 → Langwort DGROUP 0x2C4 (`(a << 16) + b + 1`), Spielvorbereitung 0x28165 | nach Titelbild und Vorspann; Uhrzeit hängt an der Dauer bis dorthin |
| 3 | 0x43A79 | nur wenn 0x28165 0 liefert (neues Spiel): 0x9D1B (lrandom), 0x57E3, 0x341AB, 0x494EF, 0x5784A ×90 | Spielstart |

Danach (beide Wege): 0x57480, 0x54C9F. Ein geladener Stand (0x28165 ≠ 0) überspringt `srand` Nr. 3. Der rand-Zustand nach dem
Laden hängt also an der Uhrzeit von `srand` Nr. 2 und an allen Zügen bis zum Ende des Ladens; der lrandom-Zustand an `srand` Nr. 2
(Aufwärmen) und den lrandom-Zügen danach. Zwischen `srand` Nr. 1 und Nr. 2 verbrauchte rand-Züge wirken nicht weiter.

**Handbuchfrage 0x4CD46:** `pos = random(0, 7)`, `eintrag = random(0, 27)`, dann je übrigen Knopf (0…7 ohne `pos`)
`random(0, 27)`, bis der Wert in keinem der acht Felder des lokalen Feldes (bp−0xA) steht. Felder oberhalb des aktuellen Knopfes
sind dabei **nicht** belegt (Stapelinhalt früherer Aufrufe): ein Zufallstreffer darauf erzwingt einen weiteren Zug (unbelegt, im
Skript als „kein Treffer“ angenommen).

**Beleg mit DOSBox (Probe `analyse/dosbox-probe.md`):** `time 08:00:00` stellt die DOS-Uhr auf 07:59:59,91; time(0) liest damit
die Sekunde davor. `zufall.py start` sagt voraus:

| DOS-Uhr (`time`) | time(0) | `random(0, 2)` | Vorhersage | Probe |
|---|---|---|---|---|
| 08:00:00 | 747662399 | 0 | Frage Seite 10 – Zeile 9 – Wort 4 („Regel“) | dieselbe Frage in 4 Starts ✔ |
| 08:00:10 | 747662409 | 1 | keine Frage | keine Frage in 5 Starts ✔ |
| 08:00:20 | 747662419 | 0 | Frage (Seite 13 – Zeile 10 – Wort 5) | Frage ✔ (Seite nicht notiert) |

Die Knopffolge der Frage im Video (`folge23_02308`: Regel, Legen, Bereiche, **Rechts**, Seine, Probieren, Kopie, Bild; Frage
mitten im Spiel, Zustand also beliebig) entsteht genau aus dem rand-Zustand 0x676B154E (bzw. 0xE76B154E) nach dem Zug für
`pos` – gefunden durch Suche über alle 2³² Zustände mit der Regel oben (zwei Wiederholungszüge, kein Stapeltreffer). Das belegt
Reihenfolge und Wiederholungsregel der Knopfzüge.

**Fenster 0xB155 zieht:** mit Kennbit 0x08 im Stilparameter (`[bp+0x14]`) ruft das Fenster `random(0, 2)` (Datei 0xB398) und
verwirft das Ergebnis. Jedes solche Fenster verbraucht also einen rand-Zug – auch in der Spielvorbereitung und im Laden-Dialog.
Welche Fenster das Bit setzen, klärt Teil 3.

Offen in Teil 2: Züge in 0x35EDD, 0x28165 (inkl. Laden 0x5C3E3), 0x9D1B, 0x57E3, 0x341AB, 0x494EF, 0x5784A, 0x57480, 0x54C9F
einzeln; Uhrzeit von `srand` Nr. 2 und Nr. 3 relativ zum Programmstart (DOSBox-Probe mit fester Uhr nötig, Wiederholung je
Klickzeitpunkt).

## Teil 3 – Zugkarte (begonnen)

[zufall-zugkarte.csv](zufall-zugkarte.csv) listet jede direkte Aufrufstelle eines Generators (327: `random` 249, `lrandom` 72,
`rand` 1, Aufwärmen 2, `srand(time(0))` 3), erzeugt mit `tools/reverse-engineering/zufall/zugkarte.py <em.exe> --csv …`.
Spalten: Adresse, umgebende Funktion (Funktionskarte), Bereich, Abdeckungsstatus der Funktion, Generator, konstante Grenzen
(`?` = zur Laufzeit berechnet), Remake-Dateien, deren Kommentare die Funktion nennen. `--pfad 0x437D5` zeigt den Aufrufbaum
unter einer Funktion bis zu den Generatoren (nur direkte Aufrufe; der Fehlerabbruch 0x25B4A ist abgeschnitten).

Noch offen: Bedingung je Zug, berechnete Grenzen, Fenster mit Kennbit 0x08, Reihenfolge der Züge eines Tages
(Tagesablauf, Spiele, Transfer, Saisonwechsel), indirekte Aufrufe über Zeiger.
