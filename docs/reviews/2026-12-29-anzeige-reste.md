# Review: Spur `anzeige-reste` (PR #1525, Runde 35)

Erstreview, 29.12.2026, Claude Opus 5.6 (frische Sitzung ohne Anteil an der Umsetzung).
Base `e8291c088a0b6976d46240de18a75bb17d9c55e3`, Head `fb55b46c1026935b4afed4d10e9e1b8e297ab4c8` (`git rev-parse HEAD` gleich, Arbeitsbaum sauber).

## 1. Merge-Empfehlung

**Ja** für Head `fb55b46c1026935b4afed4d10e9e1b8e297ab4c8`. Alle elf Punkte stimmen mit em.exe überein, „LÖSCHEN“ traf in allen Proben die in der Rückfrage
genannte Datei, bis auf den Sonderfall AR-02 b. Alle drei Läufe sind wie verlangt. Kein P0, P1 oder P2; vier P3.

## 2. Befunde

Die Proben sind Tests in einer Kopie des Heads (`ScreenDriver`, Originaldaten).

### AR-01 (P3): Kachel „Neuer“: Verein zuerst gewählt, „Los jetzt!“ bleibt stumm

[`SetupScreen.cs`, Zeile 312](https://github.com/kaaasi/eishockey-manager-redone/blob/fb55b46c1026935b4afed4d10e9e1b8e297ab4c8/src/EishockeyManager.UI/Screens/SetupScreen.cs#L312)
(`TryAdd`). Probe: 250 zufällige Klickfolgen je Modus, danach „Los jetzt!“; gezählt sind Klicks ohne Wirkung und ohne Meldung.

| Modus | Base | Head |
|---|---|---|
| Neues Spiel | nur ohne Spielmodus (wie im Original, 0x295DF) | ebenso |
| Kachel „Neuer“ | Zeile mit Kopf und Namen, ohne Verein | zusätzlich nur Verein; Verein und Name ohne Kopf |

Der neue Weg ist der Klick auf das leere Wappenfeld (Punkt 9). Das Original lehnt dieselben Zeilen ebenso stumm ab (0x29617–0x29693), der Code sagt das auch.
Deshalb kein Fehler gegenüber dem Original, aber die Vorgabe „kein Klickweg sperrt stumm“ gilt hier nicht. Abhilfe für den Spieler: Zeile vervollständigen,
Rechtsklick auf das Feld oder Esc. Vorschlag: kurze Meldung wie beim neuen Spiel (`[REMAKE]`) oder Entscheidung „wie im Original“.

### AR-02 (P3): „LÖSCHEN“: zwei seltene Namen, bei denen nicht die angeklickte Datei gemeint ist

[`SaveLoadScreen.cs`, Zeile 695](https://github.com/kaaasi/eishockey-manager-redone/blob/fb55b46c1026935b4afed4d10e9e1b8e297ab4c8/src/EishockeyManager.UI/Screens/SaveLoad/SaveLoadScreen.cs#L695)
und [`SaveFiles.cs`, Zeile 197](https://github.com/kaaasi/eishockey-manager-redone/blob/fb55b46c1026935b4afed4d10e9e1b8e297ab4c8/src/EishockeyManager.UI/Screens/SaveLoad/SaveFiles.cs#L197):

- a) Ordner mit `NAME.ems.HOK` und `NAME.HOK`, `NAME.ems.HOK` anklicken, „LÖSCHEN“, Enter. „FILENAME“ zeigt `NAME.EMS.HOK`, die Rückfrage nennt `NAME.HOK`,
  gelöscht wird `NAME.HOK`. Ursache: `NormalizeName` entfernt `.ems` auch vor `.HOK`.
- b) Nur bei Dateisystemen mit Groß- und Kleinschreibung (Linux): `NAME.HOK` und `name.hok` nebeneinander, `name.hok` anklicken. Die Rückfrage nennt `NAME.HOK`,
  gelöscht wird `NAME.HOK`; `name.hok` bleibt. `FindFile` nimmt den ersten Treffer. Für `.ems` nutzt schon die Base dieselbe Suche.

Vorschlag: beim Klick den Dateinamen der Platte merken und genau diesen löschen.

### AR-03 (P3): Verzeichniszeile und Laufwerke ohne Knopf (ab „H:“)

[`SaveLoadScreen.cs`, Zeile 344](https://github.com/kaaasi/eishockey-manager-redone/blob/fb55b46c1026935b4afed4d10e9e1b8e297ab4c8/src/EishockeyManager.UI/Screens/SaveLoad/SaveLoadScreen.cs#L344)
und Zeile 321. Probe mit nachgestellten Laufwerken, Dialog in `C:\SUB`:

- `H:\SUB` tippen, danach Knopf „C:“. Ergebnis: `C:\` statt `C:\SUB`. Der Wechsel merkt sich das verlassene Verzeichnis nicht, `ChangeDrive` tut es. Unter Windows
  liegt der Spielstandordner im versteckten `AppData`, das die Liste nicht zeigt: Zurück geht es nur durch Tippen oder nach einem Neustart.
- In `H:\OBEN` bezieht sich `H:UNTEN` auf die Wurzel statt auf `H:\OBEN` (auch unter Wine): „Kein Zugriff auf das Verzeichnis !“. `UNTEN` allein geht.

Verloren geht nichts. Vorschlag: vor dem Wechsel `DriveDirectories[current]` setzen und den Buchstaben aus dem gezeigten Pfad nehmen.

### AR-04 (P3): Testlücken bei richtigem Verhalten

Diese Mutationen blieben im gefilterten Lauf grün (Filter in Teil 3):

| Mutation | Was fehlt |
|---|---|
| Laufwerk ab „H:“ nur merken statt zeigen | Fall mit einem Laufwerk ohne Knopf |
| `FileNameLine` 8 statt 9 hoch, `DirectoryLine` ab x 42 | feste Zahlen; der Test klickt die Ränder der Konstante selbst an |
| `WindowOpen` ohne `_message.Visible` bzw. ohne `_contract` | Zeile unter dem Kader bei offener Meldung und Verhandlung |
| Hinweiszeile in Farbe 7 bzw. mit Rändern 1 … 168 | Farbe und Lage (0x46A70, 0x46A7F, 0x41BD9) |
| Kopfzeile lässt eine leere Zeile zurück (`_mode = Normal` statt `LeavePicker`) | Klick auf die Kopfzeile bei offener Auswahl |

**Bestätigt offen, keine neuen Befunde:** „Wer weiß...“ ohne Kopf ist bewusst anders (`[ABWEICHUNG]`, R35-E5); echtes Windows nicht ausgeführt. Die Unterschiede (i) bis
(m) und die Frage zu `D:\SPIELE` stehen in der Übergabe. Zu (j): Im Dialog „Sichern“ lässt sich `*.HOK` nicht auswählen und nicht löschen, im Original schon
(0x5E66A–0x5E6AA prüft keinen Modus). Ob R35-E9 auch dort gelten soll, entscheidet der Nutzer.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh`, alle drei Läufe auf dem Head, SDK 10.0.402, Ergebnis „bestanden“; keine unzuverlässigen Tests gesehen. CI (`build`) auf dem Head grün.

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 5976 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3653 | 0 | 1103 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3654 | 2322 | 0 |

**em.exe, am Disassembly gelesen, nicht nachgebildet** (`ndisasm`, Dateioffsets), keine Abweichung gefunden:

| Nr. | Gelesen | Ergebnis |
|---|---|---|
| 1 | 0x4CB2D–0x4CB3D, 0x3136F | Vergleich nur mit der Satznummer |
| 2 (a) | 0x58F50–0x58F57, 0x59531–0x5957E, 0x59ADD–0x59B34 | Seite ohne Taste, y 73–100, Grenze x 159; außerhalb aus |
| 3 (b) | 0x35E4C–0x35E99, 0x34F73–0x34F76 | Banner fehlt nur ab dem zweiten Termin ohne offene Paarung |
| 4 (c) | 0x5E42E–0x5E5DF | 42 < x < 266, y 184–193 und 194–202; ohne Namen keine Wirkung |
| 5 (d) | 0x4B53D–0x4B5D7, 0x4B810–0x4B8AC, 0x4B9CD–0x4BA57 | erster freier Satz, ▲ aufwärts, ▼ abwärts, kein Umlauf |
| 6 (e) | 0x0FC04–0x0FC32, Tabelle Datei 0x0E0AA | 0xE1 wird 0x7F; Glyphen gleich (`SharpSGlyphTests`) |
| 7 (f) | 0x46A60–0x46A83, 0x46BB2–0x46CCD, 0x41BD6–0x41BF2 | x 1–168, Grundlinie 216, Farbe 7; Hinweis x 7–155, Farbe 1 |
| 8 (g) | 0x47546–0x47655, 0x47AB6–0x47AC6 | Antwort in AX wird nicht gelesen, Merker gesetzt: abgelehnt ohne Sperre |
| 9 (h) | 0x28A6D–0x28B95, 0x2924E–0x29455, 0x295D5–0x297CD | Feld bestimmt das Fenster; Name nach jeder Kopfwahl, mindestens zwei Zeichen |
| 10 | 0x5E705–0x5E783 | Rückfrage mit dem Namen, löschen, Feld leeren, Liste neu |
| 11 | 0x46CF3–0x46D12, 0x54CC4, 0x04982–0x049C7 | Satz 4 ohne Verein: Gehalt 0, Marktwert nach Level |

**„LÖSCHEN“, Zufallsfolgen:** 5 × 4.000 Schritte (Einträge, Tippen, Verzeichnis- und Laufwerkswechsel) in 6 Ordnern auf zwei Laufwerken, je mit `NAME.HOK` und `NAME.ems`.
901 Rückfragen, 344-mal „Ja“, davon 93 `*.HOK`: jedes Mal verschwand genau die genannte Datei im gezeigten Ordner. Nach „Nein“, Esc, Rechtsklick und
jedem anderen Schritt blieb alles gleich, ebenso der Spielzustand. Vorbelegtes Feld nach Laden eines HOK: „Laden“ nennt `NAME.HOK`, „Sichern“ `NAME.EMS`.

**Laden/Sichern unter Wine 9.0** (Kern und Oberfläche des Heads, Windows-Laufzeit aus Release v0.9; Ersatz, kein Nachweis für echtes Windows): relative, ganze und
Laufwerkspfade wie beschrieben; `G:`, `Q:`, `a|b`, `a*?`, `CON`, `\\server\frei` und `\\` ergeben eine Meldung, kein Absturz. Löschen nach Laufwerkswechsel trifft nur `D:\`.
Schreibgeschützte und gesperrte Datei: Meldung, Datei bleibt.

**Kein Spielzustand:** Überfahren und Zeichnen auf je 12.800 Stellen in Finanzen (ohne und mit Auswahl), Transfer, Laden, Sichern und „Neuer“: Spielstand bytegleich.
„unfair“: „Nie“ und „Nein“ ändern nichts und sperren nicht, auch im Spiel keine Folge.

**Mutationen:** 46 Rückschaltungen, 37 rot, 9 grün: acht in AR-04, eine gleichwertig (Seitenwechsel nach Klick auf den Balken; das nächste Bild holt ihn durch
Überfahren nach). Filter je Datei: `SaveLoad`, `Setup`, `TransferScreen`, `TransferListKlicksTests`, `TransferBuyWindowDosboxTests`, `FinanceScreenTests`,
`FinanceAmountBarTests`, `SeasonEndTitleManagerTests`, `NewsBar`, `WorldCupMatchDayTests`; nicht die ganze Suite.

**Bildvergleich:** `FILE40.HOK` importiert, gegen `file40_06` bis `_09`: Herkunftszeile x 7–163, y 210–218 in allen vier Bildern 0 abweichende Pixel, bei `_08` (Kaufen) und
`_09` (Leihen) unter offenem Fenster. `pixel-file85` und `pixel-a706-saisonende`, Base gegen Head: unverändert bis auf die Pfadzeile in `pixel_laden` und
`pixel_sichern` (nur der Name des Zielordners). Für „unfair“, Verzeichniseingabe und Leiste am Saisonende habe ich kein Original-Bild verglichen.

**Nummernliste im PR:** vollständig, 11 von 11, Teile 5 und 6 aus dem Nachtrag sind dabei. **Angepasste ältere Tests (R15-E2):** durch die Fundstellen begründet, keine
Prüfung ersatzlos abgeschwächt. `src/EishockeyManager.Core/**` unverändert.

**Akzeptierte `[APPROX]`:** keine neuen. **Annahmen:** Die Meldung am Saisonende liegt hinter allen anderen Sätzen; am selben Tag frei gewordene Sätze davor bildet
das Remake nicht nach. Echtes Windows verhält sich bei Pfaden wie Wine.
