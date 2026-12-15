# Review PR #1302 – dosbox-debug: Mitschnitte des Originals im DOSBox-Debugger (Erstreview)

Prüfer: Claude Opus 5.5 (geplanter Lauf, unabhängige Sitzung ohne Mitarbeit am PR). Base `8079cfea7cdbe50df65764882e0c042e5e0724bb`,
Head `c772c5c0aa7b718c4ad2cf93b5bccee08df771b3` (`git rev-parse HEAD` = Head, `git status --porcelain` leer). Daten:
kaaasi/eishockey-manager-referenz `8de4e28`, `original/spielstaende/verlauf/file52/mitschnitt/`. DOSBox nicht neu aufgenommen.

## 1. Merge-Empfehlung

**Nein für genau diesen Head.** Die Mitschnitte sind vollständig und stimmig (Laden, Tag 1–8, Ketten lückenlos, Stände bytegleich,
alle Auswertungen und Abgleiche reproduzieren byte- bzw. zeilengleich), die Werkzeuge bleiben in den Dateigrenzen. Zwei P2 betreffen
aber die Belege, auf die Welle 2 baut: (P2-1) neun Halte mit um ein Wort verschoben gelesenem Stapel erzeugen Schein-Aufrufstellen
und Schein-Abweichungen; (P2-2) „im Tag nicht geschrieben“ gilt nur für Tag 1, zwei Regeln werden an anderen Tagen nachweislich
geschrieben. Beides ist ohne neue Aufnahme bzw. mit zwei lokalen Schreiber-Läufen (oder ausdrücklicher Zurückstellung) behebbar;
danach Delta-Prüfung der Leitstelle (nur P2/P3). Label `review-nein` gesetzt.

## 2. Befunde

**P2-1 – Neun Halte mit verschobenem Stapel: Aufrufstellen 0x235F9, 0x07961, 0x08441 und die 5 „ohne Abbildung“ sind Lesefehler,
keine Stellen des Originals.** [`mitschnitt.ps1` Z. 275](https://github.com/kaaasi/eishockey-manager-redone/blob/c772c5c0aa7b718c4ad2cf93b5bccee08df771b3/tools/dosbox/mitschnitt.ps1#L275)
liest Rücksprung und Argumente ab SS:SP. Bei 9 von 216.161 Zügen (Laden und Tag 1–8; Tag 3: 3, Tag 4: 1, Tag 7: 1, Tag 8: 3 lrandom + 1 rand) ist
`push bp` schon ausgeführt: Wort 0 = alter BP (= erster Wert von `bp_kette`), Rücksprung und Argumente stehen ein Wort weiter.
Beleg (Probe): (a) Opcode an jeder abgebildeten Aufrufstelle in em.exe: 216.152 × `9A` (call far, Ziel 0x847 bzw. 0x7E5), die vier
Stellen 0x235F9 (2×), 0x07961, 0x08441 sind `00`/`75` – kein Aufruf. (b) Rohzeile Tag 3 Nr 9428: `212F:1F3E  07CF 0001 0000 0003…`,
`bp_kette` beginnt mit `1F3E`; um ein Wort verschoben: Rücksprung 07CF:212F, `lrandom(1, 3)`. (c) Für alle 7 lrandom-Fälle mit
Gegenstück im Remake liefert der Zustand des Originals mit den Remake-Grenzen genau das Remake-Ergebnis (Tag 3 Zug 8520 `(1,3)`→2,
10136 `(550,850)`→718, 24465 `(0,12)`→5; Tag 7 Zug 19134 `(0,60)`→59; Tag 8 Zug 1526 `(1,2)`→2, 19708 `(0,7)`→6, 25583
`(−3,−1)`→−3), und die Folge (Strom, Grenzen) ist danach bis zum Tagesende wieder gleich. (d) Tag 8 Nr 657 (`rand` an „0x08441“,
Kette 0x5501C) ist verschoben `rand(0, 2)` mit Rücksprung 2C48:060E, eingebettet zwischen 0x39FA7 und 0x3A05D wie die Züge an 0x39FD9.
Folgen im Head: [`dosbox-debug.md` Z. 46, 76–81, 89](https://github.com/kaaasi/eishockey-manager-redone/blob/c772c5c0aa7b718c4ad2cf93b5bccee08df771b3/docs/analyse/dosbox-debug.md#L76)
nennen für Tag 3, 7, 8 erste lrandom-Abweichungen, die es nicht gibt (die lrandom-Folge von Tag 3, 7 und 8 ist samt Ergebnissen
gleich); 0x39DEC Tag 8 ist 42 statt 41 (auch in `zufall-zugkarte.md` Z. 203), und in `dosbox_tag1_8` fehlen diese 9 Züge an ihren echten
Stellen (Tag 8: 0x39FD9). `spiel-zuege` würde Scheinstellen verfolgen. Fix: im Auswerter Halte mit Stapelwort 0 = erstem
BP der Kette um ein Wort verschieben (oder als Fehler melden), Auswertungen, Abgleiche, CSV-Spalte und Tabellen neu erzeugen
(keine neue Aufnahme nötig); im Treiber dieselbe Erkennung. Damit ist auch „Erwartet offen: lrandom-Züge an 0x235F9 und ohne
Abbildung“ erledigt.

**P2-2 – Teil 3: „nicht geschrieben“ gilt nur für Tag 1; 965B[0]+197 und 5CFB werden an anderen Tagen im Tag geschrieben.**
[`dosbox-debug.md` Z. 123](https://github.com/kaaasi/eishockey-manager-redone/blob/c772c5c0aa7b718c4ad2cf93b5bccee08df771b3/docs/analyse/dosbox-debug.md#L123)
führt u. a. `965B[0]+F3/+197` und `5CFB+00` als „nur Laden und Sichern | im Tag nicht geschrieben“. Beleg (Probe):
`emtool hok diff <TAG(k−1)> <TAGk> --alle` über FILE52→TAG01…TAG08: `965B … Satz 0 +0x197–0x19A zuletzt berechnete Einnahmen:
0 → 40125` in TAG06→TAG07; `5CFB Pokalplätze +0x0–0xF` ändert sich an Tag 5, 6 und 7. Eine bleibende Änderung zwischen zwei
gesicherten Ständen ist ein Schreiber im Tag. Die Abnahme der Spur („Schreiber je #1279-Regel oder ‚nicht geschrieben‘ mit
Beleg“) ist für diese Regeln nicht erfüllt, und für die übrigen „nicht geschrieben“ ist der Beleg ein Byte eines Satzes an einem
Tag. Für `hok-felder-3` reicht der Stand für die 9 Felder mit Schreiber im Tag (Funktion und Kette genügen, den Befehl statisch in
der Funktion zu finden; der exakte Befehl ist dafür nicht nötig → P3), aber nicht als Beleg „nicht geschrieben“. Nötig: Schreiber-Lauf
für Tag 5 und Tag 7 (je ca. 21 min, lokal) mit den Feldern 965B[0]+197 und 5CFB+00, oder die Tabelle auf „Tag 1 (Byte X)“
eingrenzen und Regeln, deren Abweichungen erst außerhalb von FILE52 Tag 1–8 entstehen (z. B. 5D7B Saisonende, FILE13/16; 8253
Poolstatistik), als „mit FILE52 Tag 1–8 nicht belegbar“ ausweisen – letzteres nur mit ausdrücklicher Zurückstellung durch den Nutzer
(`zusammenarbeit.md` §6 Nr. 5).

**P3-1 – Spalte `dosbox_tag1_8` geht bei Neuerzeugung verloren.** `zufall-zugkarte.md` Z. 158 sagt selbst, dass `zugkarte.py` sie
nicht erzeugt; ein späterer Lauf von `zugkarte.py` löscht sie still. Vorschlag: Spalte aus `zuege-original.tsv` per Skript nachtragen
oder in `zugkarte.py` einlesen.

**P3-2 – Schreiber ohne Halt: Befehl unbelegt.** Bestätigt offen (erwartet). Für `hok-felder-3` nicht blockierend (siehe P2-2).

**Erwartet offen, bestätigt:** Schreiber mit exaktem Befehl (Speicher-Haltepunkt) und für Tag 2–8 fehlen. lrandom-Züge an 0x235F9 und
ohne Abbildung: nicht mehr offen, sondern Lesefehler (P2-1).

## 3. Ausgeführte Prüfungen

- **Zugriff:** `git ls-remote https://github.com/kaaasi/eishockey-manager-referenz HEAD` → `8de4e28…`; `fetch-reference.sh original`.
- **Stände:** SHA-256 von `TAG01…08.HOK` = `mitschnitt/tagNN/tag.HOK.sha256` (8/8), `tag01-schreiber` = TAG01; `zustand.txt`
  aller Tage = `original-zustand/zustand.txt` (geladen rand 0xB7F391E9, lrandom 3204375; Endzustände je Tag gleich).
- **Laden:** `python3 -I tools/dosbox/mitschnitt-auswerten.py gamedata/em.exe laden/mitschnitt.tsv` → `lrandom 625, random 5, srand 1`;
  rand-Zustände 0x6C4C → … → 0xB7F391E9 nach 5 Schritten nachgerechnet; Auswertung gleich `auswertung.txt` (bis auf Dateiname).
- **Tag 1–8:** Auswerter mit `--von-rand/--von-lrandom/--bis-rand` aus `zustand.txt`, Ausgabe und `--zuege` je Tag gleich
  `auswertung.txt` bzw. `zuege-original.tsv.gz`; rc 0, keine FEHLER. Tag 1 = 1.706 rand / 25.791 lrandom bestätigt. Eigene
  Kettenprobe: erster Zustand = geladen, Folgezustand jedes Zugs = nächster, letzter Schritt = Endzustand (rand und lrandom, alle Tage;
  rand-Schritte von „geladen“ bis Ende unabhängig gezählt = Zugzahl; lrandom hat Periode 15.625, dort trägt nur die Kette).
- **Gegenprobe Auswerter:** eine lrandom-Zeile (Tag 1 Nr 5000) entfernt → `FEHLER Nr 5001: lrandom-Zustand … folgt nicht`, rc 1.
- **Abgleich:** `zuege-abgleich.py` je Tag gegen `remake-f09a6b1b/einzeln/tagNN/zuege.txt.gz` → gleich `abgleich.md` (8/8). Liest das
  Remake-Protokoll richtig: Kopfzeilen `#` übersprungen, Spalten wie `Verlauf.cs` Z. 96–107 (`Nr Strom von bis Ergebnis Bereich`),
  Bereich = erste Pfadstufe (`Spieltag/Minutenschleife` → `Spieltag`).
- **Zugkarte:** `dosbox_tag1_8` aus den nachgerechneten Zuglisten je Stelle und Tag gleich der CSV (327 Zeilen, 0 Abweichungen); übrige
  Spalten unverändert (Diff nur durch die neue Spalte, CRLF beibehalten); Tabelle in `zufall-zugkarte.md` = Auswertungen (außer P2-1).
- **Dateigrenzen / Regel 2.1:** Diff nur `tools/dosbox/**`, `docs/analyse/dosbox-debug.md`, `zufall-zugkarte.md/.csv`, eigener Status in
  `arbeitspakete.md`; keine Binärdateien, keine Hex-Folgen ≥ 24 Zeichen; Mitschnitte nur im Referenz-Repo.
- **Übersprungener Test (Punkt 3):** `SaveLoadScreenTests` überspringt ohne Linux-sysfs (`OperatingSystem.IsLinux()` und `/sys/kernel`,
  Z. 23); der PR-Lauf war unter Windows. Unter Linux läuft er: 4.548 bestanden, 0 übersprungen.
- **`tools/pruefen.sh`** (alle drei Läufe, SDK 10.0.402, Linux):

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4548 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3028 | 0 | 786 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3029 | 1519 | 0 |

Ergebnis: bestanden (Commit `c772c5c`). Keine Änderung an `src/**`/`tests/**`; die Tests belegen nur, dass die CSV-Spalte
`ZugprotokollTests` nicht stört.

**Akzeptierte `[APPROX]`:** keine neuen. **Annahmen:** Die Ursache der verschobenen Halte (Register gelesen, nachdem `push bp`
lief) ist aus den Rohzeilen abgeleitet, nicht im Debugger nachgestellt; die Korrektur ist durch (a)–(d) belegt.
