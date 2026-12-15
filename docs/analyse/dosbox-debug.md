# Mitschnitte des Originals im DOSBox-Debugger

Zugfolge von `rand`/`lrandom` je Aufrufstelle und Schreiber von HOK-Feldern, aufgenommen im Debugger von DOSBox Staging 0.83.1
beim Laden von FILE52 und an den Tagen 1–8 (Modus einzeln, Ausgangsstand je Tag `TAG(k−1).HOK` bzw. FILE52). Werkzeuge:
`tools/dosbox/` (`ablauf.ps1 -Mitschnitt`, `mitschnitt.ps1`, `mitschnitt-auswerten.py`, `zuege-abgleich.py`, Anleitung in
`tools/dosbox/README.md`). Mitschnitte, Zuglisten und Stände liegen im Referenz-Repo unter
`original/spielstaende/verlauf/file52/mitschnitt/` (Inhalt dort in `LIESMICH.txt`).

## 1. Einrichtung und Belege

- **Debugger:** `dosbox_with_debugger.exe` liegt DOSBox Staging 0.83.1 bei; nichts installiert. Befehle gehen per Fenster-
  nachricht an das Debugger-Fenster, Register und Speicher liest der Treiber `mitschnitt.ps1` aus dem Prozessspeicher.
- **Start wie ohne Debugger:** Das Spiel startet normal (Ladesegment 0x01A3, DGROUP 0x16A0); `debug em.exe` lädt bei 0x01EF und
  ändert damit den Speicher, der in Stände geht (17 Kopfbytes anders). Der Treiber bricht erst nach dem erkannten Titelbild mit
  Alt+Pause ein (Scancodes nötig), setzt die Haltepunkte und lässt weiterlaufen; im Halt steht die emulierte Uhr, die DOS-Uhr
  holt nichts nach.
- **srand-Probe:** Startwert von srand Nr. 2 (`srand(time(0))`) = 0x6C4C wie ohne Debugger (fester Start 09/10/1993 08:00:10).
  Ein Einbruch vor dem Titelbild verschob ihn um eine Sekunde (0x6C4D); deshalb der Einbruch danach.
- **Bytegleich:** Der gesicherte Stand nach Tag k ist an allen acht Tagen bytegleich mit `TAG0k.HOK` aus `dosbox-verlauf`
  (SHA-256 gleich); Zustände nach dem Laden (rand 0xB7F391E9, lrandom 3204375) und nach jedem Tag gleich
  `original-zustand/zustand.txt`.
- **Laden vollständig:** von srand bis zum ersten Hauptmenü 5 rand-Züge (0x437D5 × 2, 0x25AF9, 0x44E22, 0x54C9F), Zustand danach
  0xB7F391E9 (#1290), dazu 625 lrandom-Züge (Mischung 0x35EDD 370, Aufwärmen 0x25AF9 255).
- **Tag 1 vollständig:** 1.706 rand-Züge vom Hauptmenü nach dem Laden bis zum Hauptmenü nach dem Tag (Zählweise wie
  `dosbox-verlauf.md`), 25.791 lrandom-Züge. Jeder Zug ist ein Halt; der Auswerter rechnet das Ergebnis aus dem Zustand davor
  nach und prüft, dass zwischen zwei Halten genau ein Zug liegt (ein doppelt gemeldeter Halt wird verworfen).

## 2. Zugzahlen

Züge im Abschnitt Hauptmenü → Hauptmenü nach dem Tag:

| Tag | rand | lrandom | 0x36B5D rand | 0x36B5D lrandom | 0x3F833 | 0x39DEC | 0x3ED01 (Aufrufe) |
|---|---:|---:|---:|---:|---:|---:|---|
| 1 | 1.706 | 25.791 | 1.164 | 25.260 | 87 | 42 | 88 (30 + 58) |
| 2 | 2.571 | 26.137 | 1.812 | 25.606 | 116 | 42 | 262 (62 + 200) |
| 3 | 1.951 | 26.203 | 1.396 | 25.666 | 87 | 42 | 98 (32 + 66) |
| 4 | 1.588 | 25.301 | 1.358 | 25.301 | 58 | 42 | 65 (29 + 36) |
| 5 | 1.303 | 22.603 | 881 | 22.069 | 58 | – | 72 (26 + 46) |
| 6 | 1.922 | 23.639 | 1.426 | 23.100 | 87 | – | 94 (11 + 83) |
| 7 | 1.868 | 25.505 | 1.046 | 24.973 | 116 | 42 | 278 (41 + 237) |
| 8 | 1.458 | 25.985 | 906 | 25.447 | 87 | 42 | 93 (31 + 62) |

Züge samt Unteraufrufen über die Aufrufkette (BP-Kette); 0x36B5D wird je Tag einmal gerufen, 0x3ED01 zweimal (zwei Manager).
0x3F833 zieht je Tag ein Vielfaches von 29 (58, 87, 116); die Kette zeigt einen Aufruf je Tag, die Schleife darin ist nicht aufgeschlüsselt. Je Aufrufstelle und Tag stehen die Zahlen in
`zufall-zugkarte.csv` (Spalte `dosbox_tag1_8`, nachgetragen mit `tools/dosbox/zugkarte-spalte.py`). Jeder Zug liegt an einer
Stelle der Zugkarte, keiner ist ohne Abbildung.

**Verschobene Halte.** Bei 9 von 216.161 Halten (Laden und Tag 1–8) stammen SS:SP und BP nicht aus dem Augenblick des Halts:
Rücksprung und Grenzen stehen 1 Wort (`push bp` schon ausgeführt; Tag 3 Nr 9428, 11171, Tag 4 Nr 9605, Tag 8 Nr 657, 2236,
20693) oder 2 Wörter (Tag 8 Nr 27393) weiter, oder gar nicht auf dem gelesenen Stapel (Tag 3 Nr 25994, Tag 7 Nr 20439). Früher
ergaben sie Scheinstellen (0x235F9, 0x07961, 0x08441, die keine Aufrufe sind) und 5 Züge ohne Abbildung. Der Auswerter erkennt sie
daran, dass vor dem Rücksprung kein `call far` zu `random`/`lrandom` steht, und nimmt den Rücksprung dort, wo ein solcher Aufruf
davorsteht; fehlt er ganz, die Stelle aus dem Nachfolger (alle übrigen Halte vor derselben Stelle im selben Rahmen kommen von
genau einer Stelle: 647 bzw. 79 Fälle; bei Nr 20439 stehen die Grenzen `(0, 60)` noch im Stapel). Ergebnis: Tag 3 0x0A1EA
`lrandom(1, 3)`, 0x0A58B `(550, 850)`, 0x358C2 `(0, 12)`; Tag 4 0x25B20 `(0, 1)`; Tag 7 0x08944 `(0, 60)`; Tag 8 0x39FD9
`random(0, 2)`, 0x0A1EA `(1, 2)`, 0x0A000 `(0, 7)`, 0x09DFB `(−3, −1)`. Der Treiber `mitschnitt.ps1` prüft dasselbe schon bei der
Aufnahme (Meldung „Stapel um n Wörter verschoben“); die Aufnahmen Tag 1–8 sind mit dem Auswerter korrigiert, nicht neu
aufgenommen.

Schritte der Tagesfunktion 0x54C9F (Tag 1): Tagesabschluss 175, Wanderung lrandom 531, Takt 274, Listenwechsel 1, Hauptmenü 1,
Jugend 42, Spieltag rand 1.164 / lrandom 25.260; außerhalb der Schritte 49 rand-Züge (25 an 0x548D3 in 0x544C0 zwischen Jugend
und Spieltag, 24 an 0x4F564 in 0x4F527 über 0x50CB1 zwischen Spieltag und Tagesabschluss).

## 3. Abgleich mit dem Remake

`zuege-abgleich.py` vergleicht die Zugliste des Originals mit `zuege.txt` des Remakes (Stand `remake-f09a6b1b`, Modus einzeln) je
Strom und je Remake-Bereich: Zahl der Züge, erste Stelle, an der Strom oder Grenzen abweichen, und wie weit die Ergebnisse
gleich sind. Der Zustand nach dem Laden weicht im Remake ab (#1290: 0x38787F0B statt 0xB7F391E9), daher sind die rand-Ergebnisse
ab Zug 1 verschieden; verglichen wird die Folge (Strom, Grenzen).

Tag 1:

| Bereich | rand Original | rand Remake | lrandom Original | lrandom Remake | erste Abweichung (Folge) |
|---|---:|---:|---:|---:|---|
| Jugend | 42 | 44 | – | – | Zug 22: Original `rand(0, 4)` an 0x39F60, Remake `rand(0, 8)` |
| ohne Bereich | 49 | – | – | – | 0x548D3 `rand(0, 4)` und 0x4F564: im Remake ohne eigenen Bereich (Remake zieht sie im Spieltag) |
| Spieltag | 1.164 | 3.140 | 25.260 | 25.260 | rand Zug 1: Original `random(100, 300)` an 0x25B06 (Aufwärmen), Remake `rand(0, 4)`; lrandom gleich |
| Tagesabschluss | 175 | 170 | – | – | Zug 12: Original `rand(0, 400)` an 0x579B2, Remake `rand(35, 55)` |
| Wanderung | – | – | 531 | 531 | keine, Ergebnisse gleich |
| Takt | 274 | 276 | – | – | Zug 8: Original `rand(0, 312)` an 0x0748C, Remake `rand(0, 262)` |
| Listenwechsel, Hauptmenü | 1 / 1 | 1 / 1 | – | – | keine |

Die lrandom-Folge von Tag 1 ist samt Ergebnissen gleich (25.791 Züge). Tage 2–8 (erste Abweichung der Gesamtfolge):

| Tag | rand Orig./Remake | erste rand-Abweichung | lrandom Orig./Remake | erste lrandom-Abweichung (Ergebnisse gleich bis) |
|---|---|---|---|---|
| 2 | 2.571 / 4.346 | Zug 22, Jugend 0x39F60 | 26.137 / 26.101 | Zug 129, Aufwärmen 0x25B20 `lrandom(0, 1)`, Remake `lrandom(0, 7)` |
| 3 | 1.951 / 3.967 | Zug 22, Jugend 0x39F60 | 26.203 / 26.203 | keine, Ergebnisse alle gleich |
| 4 | 1.588 / 3.659 | Zug 22, Jugend 0x39F60 | 25.301 / 25.420 | Zug 129, Aufwärmen 0x25B20 |
| 5 | 1.303 / 4.080 | Zug 36, Spieltag 0x378FC `rand(0, 24)`, Remake `rand(0, 3000)` | 22.603 / 22.784 | Zug 107, 0x09FB9 `lrandom(0, 7)`, Remake `lrandom(0, 1)` (Aufwärmen) |
| 6 | 1.922 / 3.696 | Zug 4, 0x3F408 `rand(50, 91)`, Remake `rand(50, 133)` | 23.639 / 23.437 | Zug 142, Aufwärmen 0x25B20 |
| 7 | 1.868 / 3.779 | Zug 22, Jugend 0x39F60 | 25.505 / 25.505 | keine, Ergebnisse alle gleich |
| 8 | 1.458 / 3.441 | Zug 22, Jugend 0x39F60 | 25.985 / 25.985 | keine, Ergebnisse alle gleich |

Befunde für `spiel-zuege` und `laden-zuege` (Folgen, keine Bewertung der Ursache):

- **Jugend 0x39DEC:** Das Original zieht an Zug 22 `rand(0, 4)` (0x39F60), das Remake `rand(0, 8)`; an allen Tagen mit Jugend.
- **Spieltag rand:** Das Remake zieht im Spieltag rund 2,7-mal so viele rand-Züge (Tag 1: 3.140 gegen 1.164). Der erste Zug
  des Originals ist `random(100, 300)` des Aufwärmens (0x25B06); dessen Ergebnis bestimmt die Zahl der `lrandom(0, 1)` danach.
  Weil das rand-Ergebnis wegen #1290 abweicht, weicht an den Tagen 2, 4, 5, 6 auch die lrandom-Folge ab dem Aufwärmen ab.
- **lrandom an Tag 1, 3, 7, 8:** Folge samt Ergebnissen gleich (nach Korrektur der verschobenen Halte, Abschnitt 2); an den
  Tagen 2, 4, 5, 6 weicht sie erst über das Aufwärmen ab.
- **Tagesabschluss 0x579B2 `rand(0, 400)`** und **Takt 0x0748C** (Grenze abhängig vom Stand) weichen an Zug 12 bzw. 8 ab.

## 4. Schreiber der HOK-Felder

Feldliste `tools/dosbox/ablaeufe/schreiber-felder.txt`: je Regel aus `OriginalExportRoundTripTests.Allowed` (#1279, #1294) ein
Byte eines Satzes (36 Felder). Lauf: Tag 1 aus FILE52, Stand danach bytegleich mit TAG01; Auswertung
`mitschnitt/tag01-schreiber/schreiber.txt` im Referenz-Repo.

**Methode und Grenze.** Speicher-Haltepunkte (`BPM`) taugen im Debugger von DOSBox Staging 0.83.1 nur für ein Feld je Lauf,
gesetzt erst nach dem Laden (siehe „Genauer Befehl“): Schon ein Feld
bremst die Emulation am Titelbild etwa zwölffach, mit 6 Feldern stehen die BIOS-Ticks fast still (0–3 in 5 s), mit 18 oder 36
bleibt das Spiel am Titelbild stehen. Ein Lauf mit einem Feld (CC73) lief durch und zeigt: CC73 wird nur beim Laden (DOS-
Dateizugriff F140:0005, dann 0x29FF:0009) und beim Sichern geschrieben, im Tag nicht. Für alle 36 Felder liest der Treiber die
Bytes daher bei laufender Emulation und notiert bei jeder Änderung CS:IP und BP-Kette **im Augenblick des Erkennens**: Das ist
der schreibende Code oder Code kurz danach (bei 0x0BFD5/0x0C037 = `lrandom`/`random` lief schon der nächste Zug, der Schreiber
ist dann der Aufrufer in der Kette). Änderungen, die vor dem nächsten Lesen zurückgenommen werden, entgehen dem Lesen (CC73
beim Laden). Die Bedingung je Feld folgt deshalb aus Funktion und Kette, nicht aus dem Befehl.

**Laden und Sichern:** Fast alle Felder ändern sich beim Laden zweimal (DOS-Lesen F140:0005, dann Entschlüsselung in 0x5A9AE)
und beim Sichern zweimal in 0x5A894 (verschlüsseln, schreiben, zurück). Das sind keine Schreiber im Sinne der Regeln.

**Im Tag (Hauptmenü → Hauptmenü):**

| Feld (Regel) | Schreiber im Tag (Funktion, Kette) | Bedingung, soweit erkennbar |
|---|---|---|
| 5CCB+00 Tabellenfolge | 0x50E67 in 0x50B45, Kette 0x37C57 (Spieltag) | einmal nach den Spielen, Tabelle neu geordnet (0B → 02) |
| 5DC3[0]+03 Kaderplatz | 0x10AAB in 0x1093B, 0x119E4/0x11994/0x119C1 in 0x11935, 0x11647 in 0x1160E; Kette 0x132E4 0x0B7F0 0x5343C 0x51EBE 0x53053 0x541C9 0x0AB90 0x37F54 | im Spiel je Ereignis um 1 hochgezählt (00 → 05) |
| 5DC3[0]+1A Kaderplatz (Sperre) | beim Erkennen in `random` (0x0C037), Schreiber also im Aufrufer im Spieltag | einmal zu Beginn des Spieltags (00 → 80) |
| 9657[0]+26 Automatik-Anzeige | 0x09CFB in 0x0977F, Kette 0x368FD (Spieltag 0x36B5D) | vor dem Spiel gesetzt (00 → 28), passt zu „vor jedem Spiel neu“ |
| 9657[7]+32 Vereinssatz | 9× beim Erkennen in `lrandom` (Kette 0x3809C 0x37190 0x35ED3 0x55039), 3× in `random` (Kette 0x35B2A 0x35C89 … 0x37190), 0x38A00 in 0x388F6, 0x4BE6E in 0x4BE17 (Kette 0x4CE65) | im Spiel wechselnd 04/05; die Änderung bei 0x4BE17 ist laut Haltepunkt die letzte aus dem Spieltag, nur spät erkannt |
| 5D7B+00 Paarungen | im Tag nicht; nach dem Tag 0x50D8D in 0x50B45 (Kette 0x44EFD, Hauptmenü), dann Sichern | beim Aufbau des Hauptmenüs nach dem Tag |
| 026C+00, 06AC+00 Länder | nur vor dem Tag: 0x0BFD5/0x3672D/0x36169/0x036AB (Laden, Weltkugel-Start) | im Tag nicht |
| 5CFB+00, CED8+00, AB7B+00, 965B[0]+F3/+197, 8257[0]/[52]+49, 8253[0]+19/+1B/+1D, 8253[3]+13, 8253[31]+06, C313[0]+04/[5]+00, D294[0]+10, CCA4, CDB8, 5DC3[0]+09/+15/+16/+22 | an Tag 1 nur Laden und Sichern | an Tag 1 im Tag nicht geschrieben; 5CFB+00 und 965B[0]+197 an anderen Tagen doch (Tage 1–8 unten) |
| CC73, 0375+01, CD88, CD58, CD28, CCF8, CFFC | keine bleibende Änderung beobachtet (CC73 mit Speicher-Haltepunkt: nur Laden/Sichern) | im Tag nicht geschrieben; ohne Halt nicht ausgeschlossen, dass eine sofort zurückgenommene Änderung fehlt |

**Genauer Befehl (Speicher-Haltepunkt, ein Feld je Lauf).** Neun Läufe Tag 1 aus FILE52 mit `-SchreiberMitHalt`, je ein Feld:
die sechs Felder mit Schreiber im Tag und die drei, die nur vor dem Tag (026C, 06AC) oder gar nicht (0375+01) geschrieben wurden.
Der Haltepunkt wird erst im Hauptmenü nach dem Laden gesetzt; gesetzt vor dem Laden bremst er die zeitabhängige Startanimation,
der Stand lädt dann falsch (Zustand 0x0EADC3C4 statt 0xB7F391E9, Tag weicht ab). Alle neun Läufe: Zustand nach dem Laden
0xB7F391E9, Stand nach dem Tag bytegleich mit TAG01. „Befehl danach“ ist die Datei-Adresse nach dem schreibenden Befehl
(Overlays über die Codebytes abgebildet). Mitschnitte und Auswertungen: `mitschnitt/tag01-einzel/<feld>/` im Referenz-Repo (referenz#57).

| Feld | Schreiber im Tag (Befehl danach, Funktion) | Werte, Kette |
|---|---|---|
| 5CCB+00 | 2× 0x50FD2 in 0x50B45 | 0B → 04 → 02 (das Lesen sah nur 0B → 02) |
| 5D7B+00 | 0x4E86B in 0x4E7C7 | 00 → 03 nach dem Tag beim Aufbau des Hauptmenüs (Lesen: Kette 0x44EFD) |
| 5DC3[0]+03 | 5× 0x0A479 in 0x0A3F7, Schritt 7 Spieltag | 00 → 01 … → 05, Kette 0x0A9D0 0x37F54 0x37190 0x35ED3 0x55039 |
| 5DC3[0]+1A | 0x5492E in 0x544C0 | 00 → 80 zu Beginn des Tags (Lesen erkannte es erst in `random`) |
| 9657[0]+26 | 0x0847D in 0x08365 | 00 → 28 zu Beginn des Tags, Kette 0x36D12 0x35ED3 |
| 9657[7]+32 | 7× 0x35945 in 0x35818, 7× 0x35726 in 0x35691, Schritt 7 Spieltag | 05 → 04 bzw. 04 → 05; Ketten 0x35C89 … 0x37190 und 0x355B3 0x35846 0x3809C 0x37190; danach keine Änderung mehr |
| 026C+00, 06AC+00 | keiner | Haltepunkt ab Hauptmenü: nur Sichern (0x5A894) |
| 0375+01 | keiner | nur Sichern (0x5A894); damit ist auch eine sofort zurückgenommene Änderung im Tag ausgeschlossen |

Bei 5D7B, 5CCB und 5DC3+1A ist die BP-Kette am Halt leer (Funktion ohne eigenen Rahmen beim Schreiben oder Kette nicht
lesbar). Mit Haltepunkt gehen einzelne lrandom-Halte verloren (0–11 je Lauf, Auswerter „folgt nicht auf“); die Zugzahlen gelten
daher nur aus dem Lauf ohne Haltepunkt (Abschnitt 1).

**Tage 1–8 (Lesen, alle 36 Felder).** Je Tag ein Lauf aus dem Stand des Vortags (FILE52, TAG01 … TAG07) mit
`-Mitschnitt -Schreiber ablaeufe/schreiber-felder.txt`; jeder Lauf: Zustand nach dem Laden 0xB7F391E9, Stand nach dem Tag
bytegleich mit TAGkk, Zugzahlen im Abschnitt gleich dem Lauf ohne Feldliste (Abschnitt 1). Auswertungen
`mitschnitt/tagNN-schreiber/schreiber.txt` im Referenz-Repo (referenz#58). „Im Tag“ heißt: zwischen Zustand nach dem Laden und Zustand nach
dem Tag (Auswerter `[im Abschnitt]`); Laden (0x5A9AE, DOS-Lesen) und Sichern (0x5A894) sind ausgenommen. Wie bei Tag 1 ist die
Stelle der Ort des Erkennens; bei 0x0BFD5/0x0C037 (`lrandom`/`random`) schrieb der Aufrufer.

| Feld | Im Tag geschrieben an Tag | Beleg (Erkannt in Funktion, Nr, Werte; Kette) |
|---|---|---|
| 5CFB+00 | 5, 6, 7 | Tag 5: 0x34B76, Nr 23652, 18 → 1B; Tag 6: 0x0CC8E, Nr 25247, 1B → 18, Kette 0x34C5C; Tag 7: 0x0D085, Nr 26921, 18 → 1B, Kette 0x33BDF 0x348CF 0x34F62, dann in `random` Nr 26943, 1B → 1E, Kette 0x34F62. Jeweils gegen Ende des Abschnitts nach den Spielen. Tag 1–4 und 8 nicht; der Stand trägt den Wert weiter (TAG07 1E, Tag 8 unverändert). |
| 965B[0]+197 | 7 | Tag 7: in `random` (0x0CC8E) Nr 27139, 00 → BD, Schritt 10 Tagesabschluss, Kette 0x3F861 0x55230 0x43B09. An den übrigen Tagen nur Laden und Sichern. |
| 5CCB+00 | 1, 2, 7 | Tag 1/2: 0x50B45 (0B → 02, 02 → 0B); Tag 7: in `random`, Nr 26433, 0B → 06 |
| 5DC3[0]+03 | 1, 3, 4, 7, 8 | je Spieltag um 1 bis 3 hochgezählt (Tag 8 bis 11); 0x1093B, 0x11935, 0x0FC33, 0x52BD6, 0x13187, 0x53234, 0x11283 |
| 5DC3[0]+1A | 1 | in `random`, Nr 717, 00 → 80 (genau: 0x5492E in 0x544C0, oben) |
| 8253[0]+1B | 3 | Tag 3: 0x52BD6 Nr 6608 (Schritt 7 Spieltag), 0x1093B Nr 20815; 00 → 01 → 02 |
| 9657[0]+26 | 1, 2, 3, 4, 8 | jeweils zu Beginn des Tags (0x0977F, 0x0CC8E, 0x08365); Tag 3 im Spieltag 16× in `lrandom` |
| 9657[7]+32 | 1–8 | jeden Tag im Spieltag (0x388F6, 0x4BE17, 0x35540, 0x04180 u. a., 04 ↔ 05) |
| alle übrigen 26 Felder | keinem | 026C, 06AC, 5D7B, 5DC3[0]+09/+15/+16/+22, 8253[0]+19/+1D, 8253[31]+06, 8253[3]+13, 8257[0]+00, 8257[52]+49, 965B[0]+F3, AB7B, C313[0]+04, C313[5]+00, CCA4, CDB8, CED8, D294[0]+10, CD88, CFFC, CD28, CC73: an Tag 1–8 im Tag nicht geschrieben (ohne Halt: eine sofort zurückgenommene Änderung entgeht dem Lesen) |

Nach dem Tag, vor dem Sichern (Aufbau des Hauptmenüs), schreibt das Original außerdem 5D7B+00 an Tag 1, 2, 3, 4 und 8 (Ketten
0x44EFD bzw. 0x450EA; Tag 2 und 3 im Overlay ohne eindeutige Abbildung) und 8257[0]+00 an Tag 4 (00 → C8, Overlay ohne
Abbildung). Im Schreiber-Lauf von Tag 5 bleibt ein lrandom-Halt ohne Aufrufstelle (Nr 20509, Stapel ohne Rücksprung, Grenzen
(0,7) und (4,7) beide möglich; im Lauf ohne Feldliste 0x09FB9 `lrandom(0, 7)`); für die Felder ohne Bedeutung.

Genauer Befehl per Speicher-Haltepunkt (`-SchreiberMitHalt`, ein Feld je Lauf, je aus `TAG(k-1).HOK`; alle vier Läufe:
Zustand nach dem Laden 0xB7F391E9, `tag.HOK` bytegleich mit `TAGkk.HOK`). Der Halt kommt nach dem schreibenden Befehl; der
Befehl ist aus den Codebytes davor gelesen:

| Feld | Tag | Befehl (Datei) | Funktion | Was |
|---|---|---|---|---|
| 5CFB+00 | 5, 6 | 0x34DD7 `mov [bx+5CFB], dl` | 0x34B76 | 18 → 1B (Tag 5), 1B → 18 (Tag 6); `bl` = `[bp-3]`, `dl` = `[bp-0A]`, gleich danach `[bx+5CFC]` = `[bp-9]`: Paar 5CFB/5CFC je Eintrag neu gesetzt |
| 5CFB+00 | 7 | 0x34D30 `mov [bx+5CFB], al` | 0x34B76 | 18 → 1B; `al` = `[bx+5CFC]` des Eintrags `[bp-3]` (nach `cmp byte [D074], 2` und `cmp byte [bx+D075], 2`), Tausch des Paars |
| 5CFB+00 | 7 | 0x349C9 `mov [bx+5CFB], dl` | 0x3489D | 1B → 1E; Index `(arg << cl) + [bp-4]`, Tausch zweier Einträge einer Zeile nach dem `random`-Zug (Kette 0x34F62) |
| 965B[0]+197 | 7 | 0x3E805 `mov [si+97F2], bx` | 0x3E657 | 00 → BD; Satz `[A70E]` × 0x1AF, Langwert `dx:bx` aus `[bp-2]:[bp-4]` (davor negativ → 0), Hochwort 0x3E801 `mov [si+97F4], dx`; Kette 0x3F09C |

Daneben in allen vier Läufen nur Laden (0x5A9AE) und Sichern (0x5A894: Verschlüsseln und sofort zurück). Einzelne
lrandom-Halte gehen mit Speicher-Haltepunkt verloren („folgt nicht auf“); die Zugzahlen stammen aus den Läufen ohne Haltepunkt.
Ablage: [referenz#59](https://github.com/kaaasi/eishockey-manager-referenz/pull/59) (`tag05-bpm-5cfb`, `tag06-bpm-5cfb`,
`tag07-bpm-5cfb`, `tag07-bpm-965b197`).

## 5. Was ein Harness (D1 = A) zusätzlich brächte

- **Einzelne Funktionen mit gesetztem Zustand:** Der Mitschnitt zeigt nur, was an FILE52 Tag 1–8 tatsächlich passiert. Seltene
  Zweige (Saisonwechsel, WM-Schleife, Pokalrunden, Verletzungen, Angebote) kommen nur vor, wenn ein Stand sie auslöst; ein
  Harness ruft 0x36B5D, 0x3ED01 usw. mit beliebigem Speicherbild auf.
- **Schnelle Wiederholung:** Ein Tag im Debugger dauert rund 20 Minuten (28.000 Halte) und braucht den Rechner des Nutzers
  ungestört; ein Harness liefe in der CI und als Test.
- **Gleicher Zufallszustand wie im Remake:** Mit gesetztem Zustand ließen sich Ergebnisse statt nur Folgen vergleichen, solange
  #1290 offen ist.
- **Schreiber je Befehl:** Speicher-Haltepunkte gehen nur für ein Feld je Lauf (rund 20 Minuten, Abschnitt 4); ein
  Harness könnte jeden Schreibzugriff auf alle Felder in einem Lauf ohne Halt protokollieren.
- **Was der Mitschnitt besser kann:** echte Abläufe samt Overlay-Verwaltung, Eingaben und Bildschirm ohne nachgebaute Umgebung.
