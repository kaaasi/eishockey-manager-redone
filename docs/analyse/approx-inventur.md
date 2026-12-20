# Inventur der Marken `[APPROX]`, `[REMAKE]` und `[ABWEICHUNG]` in `src/**`

Spur `approx-inventur` (Runde 32, Welle 2, Entscheidung R32-D3 = B). Liste aller Marken: [approx-inventur.csv](approx-inventur.csv),
eine Zeile je Marke. Erstellt am Base `main` 1b268ed8a09d71ced10e1834ec4cf807da8f004f (484 Marken in 195 Dateien); **nachgeführt** mit der Spur
`marken-remake` (#1311): Zeilen auf den Head gebracht, die 149 Stellen „Remake-eigen“ (132) und „Bewusst“ (17) auf `[REMAKE]` bzw.
`[ABWEICHUNG]` umgestellt (nur Kommentarzeilen), Urteile P3-1–P3-5 der Review eingearbeitet. Stand: **518 Marken** (364 `[APPROX]`,
134 `[REMAKE]`, 20 `[ABWEICHUNG]`). Sonst keine Codeänderung; umgestellt auf `[ORIGINAL]` wird nur, wo eine Spur den Vergleichstest
ohnehin baut (R32-D3).

„Per Mitschnitt/Haltepunkt prüfbar“ heißt nach R32-D1 = D: im DOSBox-Debugger mit Haltepunkt auf `rand`/`lrandom` (Zugfolge), auf
einer Funktion (Ablauf, Formel) oder als Speicher-Haltepunkt auf ein Feld belegbar. Beurteilt nach **Art der Stelle**, nicht nach
vorhandenen Mitschnitten.

## Spalten der CSV

| Spalte | Inhalt |
|---|---|
| `nr`, `datei`, `zeile` | laufende Nummer (stabil; Nr. 129 entfällt, 485 ff. neu), Datei und Zeile der Marke am Head (zwei Marken in einer Zeile = zwei Zeilen der CSV) |
| `marke` | Marke am Head: `[APPROX]`, `[REMAKE]` (Art „Remake-eigen“) oder `[ABWEICHUNG]` (Art „Bewusst“) |
| `stelle` | C#-Member bzw. Typ an der Marke (nächste Deklaration nach einem Doku-Kommentar, sonst die umschließende) |
| `bereich_remake` | Bereich des Remakes (aus Pfad und Dateiname, siehe Teil 2) |
| `funktion` | bis zu drei Funktionsanfänge der Funktionskarte (`tools/reverse-engineering/funktionskarte.py`), Dateioffsets in em.exe |
| `bereich_emexe` | Basissegment bzw. Overlay dieser Funktionen |
| `status_karte` | Status der Funktionen in der Karte (umgesetzt/genähert/dokumentiert; Körnung beachten, `re-abdeckung.md`) |
| `zuordnung` | Herkunft der Funktion: `Marke` = Adresse im selben Abschnitt des Kommentars hinter bzw. vor der Marke (312), `Block` = anderswo im selben Kommentarblock (31), `Umfeld` = nächste Adresse in Kommentaren derselben Datei, höchstens 30 Zeilen entfernt (98), `Datei` = häufigste Funktion der Datei (23), `—` = keine (20) |
| `art` | Art der Stelle (Tabelle unten) |
| `pruefbar` | per Mitschnitt/Haltepunkt prüfbar: `ja`/`nein` |
| `aufwand` | S/M/L (Regeln unten) |
| `grund` | Begründung aus dem Kommentar hinter der Marke (gekürzt auf 220 Zeichen; zu kurze Texte mit dem Satz davor ergänzt) |

### Art der Stelle und Urteil

| Art | Bedeutung | prüfbar | Anzahl |
|---|---|---|---:|
| Zugfolge | Zahl, Ort oder Zeitpunkt von Zufallszügen | ja (Haltepunkt `rand`/`lrandom`, Aufrufer) | 26 |
| Speicherfeld | Wert, Zeitpunkt oder Deutung eines Felds (HOK, DGROUP, Kader-/Vereinsfeld), Import/Export | ja (Speicher-Haltepunkt) | 166 |
| Formel/Wert | Konstante, Grenze, Rechenregel | ja (Haltepunkt in der Funktion, Register/Speicher lesen) | 25 |
| Ablauf | Reihenfolge oder Zeitpunkt eines Schritts im Tag/Saisonlauf | ja (Haltepunkte auf den Funktionen) | 40 |
| Bildschirm | Lage, Farbe, Text, Bedienung (Tasten, Klickflächen) | nein – Bildvergleich bzw. Bedienprobe in DOSBox | 98 |
| Zeit/Takt | Echtzeit: Dauer, Bildtakt, Wiederholrate | nein – Zeitmessung am Video | 9 |
| Remake-eigen | ohne Gegenstück im Original: alte Spielstände, Tests/Werkzeuge, Computerkader des Remakes, Erweiterungen, Komfort (Esc), Plattform | nein | 134 |
| Bewusst | bewusste Abweichung vom belegten Original: `GameState.Book` statt Kontoschreiben, Öffnen ändert nichts, Schutz gegen Überlauf, Hänger oder Division durch 0 | nein (Original bekannt, Abweichung gewollt) | 20 |

**Aufwand** (Umstellen auf `[ORIGINAL]` bzw. Bestätigen): Remake-eigen und Bewusst `S` (kein Umbau, höchstens Marke klären).
Prüfbar `ja`: `S` = Funktion an der Marke genannt, bis 3000 Byte (Zugfolge/Ablauf bis 1500); `M` = Funktion nur aus Umfeld/Datei,
größer, oder Zugfolge/Ablauf in großer Funktion; `L` = keine Funktion. Prüfbar `nein`: `M` mit Funktion, `L` ohne.

**Zustandekommen:** Art nach Stichwörtern in Begründung und Kommentarblock, je Bereich gewichtet (in der Oberfläche gilt Bildschirm,
außer Zufall, HOK/DGROUP-Feld oder Takt sind genannt); danach jede Zeile von Hand gelesen und 105 Zeilen berichtigt (vor allem
Computerkader und Altstände → Remake-eigen, Oberflächenfelder → Bildschirm, Buchungen → Bewusst). `funktion` ist rein mechanisch;
`Umfeld`/`Datei` sind Hinweise, keine Belege.

### Abnahme: Zeilenzahl = Markenzahl

```bash
python3 - <<'PY'
import csv, collections, re, pathlib
src = collections.Counter()
for p in pathlib.Path("src").rglob("*.cs"):
    for i, l in enumerate(p.read_text(encoding="utf-8-sig").splitlines(), 1):
        for m in re.findall(r"\[(APPROX|REMAKE|ABWEICHUNG)\]", l):
            src[(p.as_posix(), i, "[" + m + "]")] += 1
csv_ = collections.Counter((r["datei"], int(r["zeile"]), r["marke"]) for r in csv.DictReader(open("docs/analyse/approx-inventur.csv", encoding="utf-8")))
print(sum(src.values()), sum(csv_.values()), "gleich" if src == csv_ else "ABWEICHUNG")
PY
```

Am Stand der Nachführung: `518 518 gleich` (`grep -rnoE '\[(APPROX|REMAKE|ABWEICHUNG)\]' src | wc -l` = 518). Die Probe prüft auch die Marke je Zeile. Die Ausführung unter `src/**/bin` und `obj` entfällt, dort liegen keine Quellen.

## Teil 2: Gruppierung nach Bereich

| Bereich | Marken | Zugfolge | Speicherfeld | Formel/Wert | Ablauf | Bildschirm | Zeit/Takt | Remake-eigen | Bewusst | prüfbar ja | S/M/L (ja) |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---|
| Oberfläche (`UI/**` außer Live) | 127 | 2 | 10 | 0 | 2 | 77 | 6 | 28 | 2 | 14 | 4/10/0 |
| Kader/Transfer (`Transfer*`, `Player*`, `Squad*` …) | 118 | 2 | 29 | 12 | 9 | 0 | 0 | 61 | 5 | 52 | 15/36/1 |
| Laden/Speichern (`OriginalImport*`/`OriginalExport*`) | 64 | 2 | 55 | 4 | 2 | 0 | 0 | 1 | 0 | 63 | 11/47/5 |
| Spielkern (`GameState*`, `Manager*`, `Highscore` …) | 60 | 6 | 27 | 2 | 10 | 0 | 0 | 12 | 3 | 44 | 8/17/19 |
| Saison/Wettbewerbe (`Season*`, `Cups*`, `Playoffs` …) | 39 | 6 | 14 | 0 | 11 | 0 | 0 | 8 | 0 | 30 | 10/20/0 |
| Live-Spiel (`UI/Screens/Live`, `*Live*`) | 30 | 1 | 2 | 0 | 0 | 20 | 3 | 4 | 0 | 3 | 0/3/0 |
| Spiel-Engine (`MatchEngine*`, `Match*`) | 33 | 4 | 17 | 2 | 4 | 0 | 0 | 5 | 1 | 27 | 17/7/3 |
| Finanzen (`Finance*`, `Stadium*` …) | 25 | 3 | 9 | 1 | 2 | 1 | 0 | 2 | 7 | 15 | 5/8/2 |
| Formate (`EishockeyManager.Formats`) | 11 | 0 | 3 | 4 | 0 | 0 | 0 | 2 | 2 | 5 | 2/3/0 |
| Werkzeuge (`EishockeyManager.Tools`) | 8 | 0 | 0 | 0 | 0 | 0 | 0 | 8 | 0 | 0 | 0/0/0 |
| Plattform (Desktop, Audio) | 3 | 0 | 0 | 0 | 0 | 0 | 0 | 3 | 0 | 0 | 0/0/0 |
| **Summe** | **518** | 26 | 166 | 25 | 40 | 98 | 9 | 134 | 20 | **253** | 72/151/30 |

**Funktionen mit den meisten prüfbaren Marken** (erste Funktion der Zeile): 0x54C9F Tageslauf (Ov 0x130) 29, 0x28165 Spielstart
(Ov 0xD8) 9, 0x40364 Aufstellung im Spiel 7, 0x42CB1 Kaderplatz 7, 0x26F20 Saisonende 7, 0x544C0 Spielende/Abrechnung 7, 0x36B5D
WM-/Spielablauf 6, 0x37A62 Pokal-/Gruppenspiele 5, 0x3B8F7 WM-Vorbereitung 5, 0x07169 Heiltag/Tageswechsel 5, 0x4E7C7 Spielplan 5,
0x08EF2 Reihenwechsel 5. Eine Debugger-Sitzung je Funktion klärt hier mehrere Marken zugleich.

### Vorschlag der Reihenfolge für spätere Runden

1. **Spiel-Engine und Zugfolge des Tags** (Zugfolge 26 Zeilen, nach der Review der Inventur ohne die acht Fehlzuordnungen; Spiel-Engine 33): läuft in Runde 32 mit `spiel-zuege`; was dort übrig
   bleibt, zuerst nachziehen – die Mitschnitte von `dosbox-debug` decken genau diese Art.
2. **Tageslauf 0x54C9F und Saison/Wettbewerbe** (29 Zeilen an einer Funktion, 31 im Bereich): Speicher-Haltepunkte über einen
   ganzen Tag, passt zu `dosbox-verlauf` (Abnahme D4) und zu #1276 (Zweigabdeckung zuerst Tagesablauf, Saisonwechsel, Wettbewerbe).
3. **Kader/Transfer und Finanzen** (50 + 13 prüfbar): mit P8 in Runde 33 (Geld, Kader, Saisonwechsel; Mehrsaisonprobe); Schwerpunkte
   0x42CB1, 0x26F20, 0x07169.
4. **Laden/Speichern** (64 prüfbar, meist `M`, 5 `L` ohne Funktion): Feldbelege für Import/Export; gehört zu den `hok-felder`-Spuren,
   Speicher-Haltepunkt auf dem Schreiber des Felds.
5. **Oberfläche und Live-Spiel** (98 Bildschirm, 9 Zeit/Takt): nicht per Haltepunkt; nur über Bildvergleich bzw. Bedienprobe in
   DOSBox (lokale Spur), niedrigste Priorität.
6. **Remake-eigen und Bewusst** (155): umgestellt auf `[REMAKE]` und `[ABWEICHUNG]` (R32-E2 = B), damit `[APPROX]` nur noch offene
   Originaltreue zählt. Die Funktionskarte führt die Stellen weiterhin als „genähert“ (Status unverändert, Zahlen stabil).

**Bezug #1276:** Die 250 prüfbaren Zeilen sind Kandidaten für die Zweigabdeckung; die Funktion der Spalte `funktion` ist die
Einstiegsstelle, der Zweig selbst ist noch zuzuordnen. Die 125 Zeilen mit `Umfeld`/`Datei` und die 52 ohne Funktion brauchen dort
zuerst eine Adresse im Kommentar (`Datei 0x…`).

## Grenzen

- Körnung der Funktionskarte: eine Fundstelle zählt die ganze Funktion; 460 der 484 Zeilen zeigen auf „umgesetzte“ Funktionen,
  die Marke betrifft dann nur einen Teil.
- `art`, `pruefbar`, `aufwand` sind ein Urteil (Stichwörter plus Durchsicht), kein Beleg; `grund` ist ein gekürzter Auszug.
- Mehrdeutige Kommentare (Marke für mehrere Sätze, Marke am Zeilenende im Code) sind der nächsten Deklaration zugeordnet.

## Nachführung (Spur `marken-remake`)

- **Zeilen:** jede der 484 Zeilen über den Wortlaut der Marke am Stand 1b268ed auf den Head gebracht; Nr. 129 (Siegbyte 0x14 des
  fünften Termins) ist als Marke entfallen, Nr. 84, 130, 144, 258 sind umformuliert (Zeile von Hand zugeordnet).
- **Neu seit der Inventur:** 29 `[APPROX]` (Nr. 485–513, meist die „Reste“ der Spuren `hok-felder`), nach denselben Regeln eingeordnet; zwei
  davon `Bewusst` (Nr. 489, 495: Anzeigen ändern keinen Spielzustand), eine `Remake-eigen` (Nr. 485: Ordnerdialog); alle drei umgestellt.
  Nr. 514–516 sind die drei schon vorhandenen `[REMAKE]` der Abspannanzeige. `funktion`, `bereich_emexe`, `status_karte` der neuen Zeilen
  sind leer (die Funktionskarte braucht die em.exe-Disassembly), `prüfbar = ja` ohne Funktion zählt daher `L`.
- **P3-1:** Art von Nr. 5, 19, 63, 106, 118, 220, 222 → `Ablauf`, Nr. 285 → `Formel/Wert` (Zugfolge 32 → 24, +2 neue).
  **P3-2:** Aufwand von Nr. 346, 484 → `S`; die Art bleibt `Bildschirm` (Umstellung auf `[REMAKE]` bliebe eine Entscheidung des Reviews).
  **P3-3:** Herkunft Nr. 359 → `Block`, Nr. 96 → `Block`, Nr. 106 und Nr. 1, 236, 444 → `Datei` (Adresse im Kommentar nicht in der Nähe).
  **P3-4:** `prüfbar` Nr. 214, 333 → `nein` (333: Aufwand `M`). **P3-5:** `stelle` Nr. 138 → `WriteManagers`, `grund` Nr. 399 ergänzt.
- **Fixlauf nach Erstreview:** Nr. 251 und 443 getrennt (offener Satz bzw. Palette und Tastatur als `[APPROX]`, neue Nr. 518–520); Nr. 68 zurück auf
  `[APPROX]` (Verweis auf `PlayerValue`), Nr. 97 auf Zeile 217 mit neuem Wortlaut; Nr. 286 und 333 → `[ABWEICHUNG]`, Nr. 325 und 326 → `[APPROX]`
  (hörbarer Klang des Originals), Nr. 484 → `[REMAKE]`; Nr. 214 und 346 bleiben `[APPROX]`. Stand 518 Marken.
