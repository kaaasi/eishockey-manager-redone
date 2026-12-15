# Inventur aller `[APPROX]` in `src/**`

Spur `approx-inventur` (Runde 32, Welle 2, Entscheidung R32-D3 = B). Liste aller Marken: [approx-inventur.csv](approx-inventur.csv),
eine Zeile je Marke. Stand: Base `main` 1b268ed8a09d71ced10e1834ec4cf807da8f004f, **484 Marken in 195 Dateien**. Keine
Codeänderung; umgestellt wird nur, wo eine Spur den Vergleichstest ohnehin baut (R32-D3).

„Per Mitschnitt/Haltepunkt prüfbar“ heißt nach R32-D1 = D: im DOSBox-Debugger mit Haltepunkt auf `rand`/`lrandom` (Zugfolge), auf
einer Funktion (Ablauf, Formel) oder als Speicher-Haltepunkt auf ein Feld belegbar. Beurteilt nach **Art der Stelle**, nicht nach
vorhandenen Mitschnitten.

## Spalten der CSV

| Spalte | Inhalt |
|---|---|
| `nr`, `datei`, `zeile` | laufende Nummer, Datei und Zeile der Marke (zwei Marken in einer Zeile = zwei Zeilen der CSV) |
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
| Zugfolge | Zahl, Ort oder Zeitpunkt von Zufallszügen | ja (Haltepunkt `rand`/`lrandom`, Aufrufer) | 32 |
| Speicherfeld | Wert, Zeitpunkt oder Deutung eines Felds (HOK, DGROUP, Kader-/Vereinsfeld), Import/Export | ja (Speicher-Haltepunkt) | 146 |
| Formel/Wert | Konstante, Grenze, Rechenregel | ja (Haltepunkt in der Funktion, Register/Speicher lesen) | 21 |
| Ablauf | Reihenfolge oder Zeitpunkt eines Schritts im Tag/Saisonlauf | ja (Haltepunkte auf den Funktionen) | 29 |
| Bildschirm | Lage, Farbe, Text, Bedienung (Tasten, Klickflächen) | nein – Bildvergleich bzw. Bedienprobe in DOSBox | 98 |
| Zeit/Takt | Echtzeit: Dauer, Bildtakt, Wiederholrate | nein – Zeitmessung am Video | 9 |
| Remake-eigen | ohne Gegenstück im Original: alte Spielstände, Tests/Werkzeuge, Computerkader des Remakes, Erweiterungen, Komfort (Esc), Plattform | nein | 132 |
| Bewusst | bewusste Abweichung vom belegten Original: `GameState.Book` statt Kontoschreiben, Öffnen ändert nichts, Schutz gegen Überlauf, Hänger oder Division durch 0 | nein (Original bekannt, Abweichung gewollt) | 17 |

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
    for i, l in enumerate(p.read_text(encoding="utf-8").splitlines(), 1):
        src[(p.as_posix(), i)] += len(re.findall(r"\[APPROX\]", l))
src = +src
csv_ = collections.Counter((r["datei"], int(r["zeile"])) for r in csv.DictReader(open("docs/analyse/approx-inventur.csv", encoding="utf-8")))
print(sum(src.values()), sum(csv_.values()), "gleich" if src == csv_ else "ABWEICHUNG")
PY
```

Am Base-Head: `484 484 gleich` (`grep -rno '\[APPROX\]' src | wc -l` = 484).

## Teil 2: Gruppierung nach Bereich

| Bereich | Marken | Zugfolge | Speicherfeld | Formel/Wert | Ablauf | Bildschirm | Zeit/Takt | Remake-eigen | Bewusst | prüfbar ja | S/M/L (ja) |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---|
| Oberfläche (`UI/**` außer Live) | 121 | 2 | 10 | 0 | 0 | 77 | 6 | 24 | 2 | 12 | 2/10/0 |
| Kader/Transfer (`Transfer*`, `Player*`, `Squad*` …) | 115 | 3 | 27 | 11 | 9 | 0 | 0 | 62 | 3 | 50 | 15/35/0 |
| Laden/Speichern (`OriginalImport*`/`OriginalExport*`) | 65 | 2 | 56 | 4 | 2 | 0 | 0 | 1 | 0 | 64 | 12/47/5 |
| Spielkern (`GameState*`, `Manager*`, `Highscore` …) | 41 | 8 | 9 | 1 | 7 | 0 | 0 | 12 | 4 | 25 | 8/17/0 |
| Saison/Wettbewerbe (`Season*`, `Cups*`, `Playoffs` …) | 39 | 10 | 14 | 0 | 7 | 0 | 0 | 8 | 0 | 31 | 10/21/0 |
| Live-Spiel (`UI/Screens/Live`, `*Live*`) | 30 | 1 | 2 | 0 | 0 | 20 | 3 | 4 | 0 | 3 | 0/3/0 |
| Spiel-Engine (`MatchEngine*`, `Match*`) | 30 | 4 | 16 | 2 | 2 | 0 | 0 | 5 | 1 | 24 | 17/7/0 |
| Finanzen (`Finance*`, `Stadium*` …) | 22 | 2 | 8 | 1 | 2 | 1 | 0 | 2 | 6 | 13 | 5/8/0 |
| Formate (`EishockeyManager.Formats`) | 11 | 0 | 4 | 2 | 0 | 0 | 0 | 4 | 1 | 6 | 3/3/0 |
| Werkzeuge (`EishockeyManager.Tools`) | 8 | 0 | 0 | 0 | 0 | 0 | 0 | 8 | 0 | 0 | – |
| Plattform (Desktop, Audio) | 2 | 0 | 0 | 0 | 0 | 0 | 0 | 2 | 0 | 0 | – |
| **Summe** | **484** | 32 | 146 | 21 | 29 | 98 | 9 | 132 | 17 | **228** | 72/151/5 |

**Funktionen mit den meisten prüfbaren Marken** (erste Funktion der Zeile): 0x54C9F Tageslauf (Ov 0x130) 29, 0x28165 Spielstart
(Ov 0xD8) 9, 0x40364 Aufstellung im Spiel 7, 0x42CB1 Kaderplatz 7, 0x26F20 Saisonende 7, 0x544C0 Spielende/Abrechnung 7, 0x36B5D
WM-/Spielablauf 6, 0x37A62 Pokal-/Gruppenspiele 5, 0x3B8F7 WM-Vorbereitung 5, 0x07169 Heiltag/Tageswechsel 5, 0x4E7C7 Spielplan 5,
0x08EF2 Reihenwechsel 5. Eine Debugger-Sitzung je Funktion klärt hier mehrere Marken zugleich.

### Vorschlag der Reihenfolge für spätere Runden

1. **Spiel-Engine und Zugfolge des Tags** (24 + 32 Zeilen, überwiegend `S`): läuft in Runde 32 mit `spiel-zuege`; was dort übrig
   bleibt, zuerst nachziehen – die Mitschnitte von `dosbox-debug` decken genau diese Art.
2. **Tageslauf 0x54C9F und Saison/Wettbewerbe** (29 Zeilen an einer Funktion, 31 im Bereich): Speicher-Haltepunkte über einen
   ganzen Tag, passt zu `dosbox-verlauf` (Abnahme D4) und zu #1276 (Zweigabdeckung zuerst Tagesablauf, Saisonwechsel, Wettbewerbe).
3. **Kader/Transfer und Finanzen** (50 + 13 prüfbar): mit P8 in Runde 33 (Geld, Kader, Saisonwechsel; Mehrsaisonprobe); Schwerpunkte
   0x42CB1, 0x26F20, 0x07169.
4. **Laden/Speichern** (64 prüfbar, meist `M`, 5 `L` ohne Funktion): Feldbelege für Import/Export; gehört zu den `hok-felder`-Spuren,
   Speicher-Haltepunkt auf dem Schreiber des Felds.
5. **Oberfläche und Live-Spiel** (98 Bildschirm, 9 Zeit/Takt): nicht per Haltepunkt; nur über Bildvergleich bzw. Bedienprobe in
   DOSBox (lokale Spur), niedrigste Priorität.
6. **Remake-eigen und Bewusst** (149): keine Umstellung möglich. Entscheidungsbedarf für den Nutzer: eigene Marke (z. B.
   `[REMAKE]`) statt `[APPROX]`, damit `[APPROX]` nur noch offene Originaltreue zählt und die Funktionskarte diese Stellen nicht als
   „genähert“ führt.

**Bezug #1276:** Die 228 prüfbaren Zeilen sind Kandidaten für die Zweigabdeckung; die Funktion der Spalte `funktion` ist die
Einstiegsstelle, der Zweig selbst ist noch zuzuordnen. Die 121 Zeilen mit `Umfeld`/`Datei` und die 20 ohne Funktion brauchen dort
zuerst eine Adresse im Kommentar (`Datei 0x…`).

## Grenzen

- Körnung der Funktionskarte: eine Fundstelle zählt die ganze Funktion; 460 der 484 Zeilen zeigen auf „umgesetzte“ Funktionen,
  die Marke betrifft dann nur einen Teil.
- `art`, `pruefbar`, `aufwand` sind ein Urteil (Stichwörter plus Durchsicht), kein Beleg; `grund` ist ein gekürzter Auszug.
- Mehrdeutige Kommentare (Marke für mehrere Sätze, Marke am Zeilenende im Code) sind der nächsten Deklaration zugeordnet.
