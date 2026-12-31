# Zweigabdeckung, Teil 1: Funktionen 0x00000–0x29FFF und 0x57800–0x5FFFF

Spur `zweige-1` (#1276), Stand `main` c7fe2fb, 31.12.2026. Alle Adressen sind Dateioffsets in `em.exe`. Klassen und Belegarten wie in
[zweigabdeckung.md](zweigabdeckung.md); die Zuordnung je Zweig steht in [zweigabdeckung.csv](zweigabdeckung.csv).

## Ergebnis

| Bereich | Funktionen | Zweige (Soll) | zugeordnet (Ist) | umgesetzt | ohne Wirkung | bewusst anders | fehlt |
|---|---:|---:|---:|---:|---:|---:|---:|
| 0x04180–0x0C788 (Fenster, Text, Eingabe, Bilder) | 32 | 257 | 257 | 132 | 109 | 8 | 8 |
| 0x255C0–0x280DA (Programmende, Spielvorbereitung) | 12 | 42 | 42 | 3 | 39 | 0 | 0 |
| 0x57CFB–0x5A65E (Finanzen, Training) | 8 | 145 | 145 | 137 | 7 | 0 | 1 |
| 0x5A820–0x5E911 (Poolaufbau, Spielstände, Bestenliste) | 17 | 218 | 218 | 154 | 33 | 13 | 18 |
| **Summe** | 69 | 662 | 662 | 426 | 188 | 21 | 27 |

„Ohne Wirkung“ ist hier so häufig, weil der Bereich die Hilfsfunktionen enthält (Bilder laden, Fensterliste, Speicher, Programmende).

**Wie sicher ist das?** Beide Seiten wurden gelesen. „nachgebildet“ = die Bytes der Funktion im Emulator (`emu16.py`) ausgeführt; „nachgestellt“ = im Remake mit einem
Wegwerftest gezeigt; „Bild“ = am DOSBox-Bild aus dem Referenz-Repo gemessen. Die Skripte und Wegwerftests sind nicht eingecheckt.

Nach dem Erstreview stehen drei Zweige von „umgesetzt“ auf „fehlt“ (Z1-13), und die zwei Zweige von Z1-04 sind inzwischen umgesetzt; die Tabellen dieses Berichts zeigen den Stand davor, die CSV den heutigen.

## Funde

Umgesetzt durch `funde-mannschaft`: Z1-01, Z1-12, Z1-13. Die Spalte „Remake“ beschreibt den Stand davor.

| Nr. | Rang | Zweige | Original | Remake | Wann | Beleg |
|---|---|---|---|---|---|---|
| Z1-01 | **P1** | 0x06B53 0x06BDE | Der freie Plan bei Level 5 und der Standardplan gelten nur beim Spielstart: 0x06B33 hat einen einzigen Aufrufer (0x29B66, Managerschleife). Danach gehört der Plan dem Spieler. | `GameState.DailyRun.cs:ManagerSquadRun` ruft vor jedem Training `PrepareTraining` → `TrainingPlan.Prepare`. **Bei Level 5 wird der Plan des Spielers an jedem Trainingstag wieder auf „frei“ gesetzt; Training ist dort unmöglich.** Bei den übrigen Leveln ersetzt es einen Plan aus 28-mal „Special“ durch den Standardplan (Kosten und Wirkung ändern sich). | jedes Spiel mit Level 5, dem höchsten; „nur Special“ selten | nachgebildet und nachgestellt, siehe unten |
| Z1-02 | P2 | 0x5ABA7 | Beim Spielstart bekommt ein leerer Datenbankplatz des Managerkaders einen gezogenen Namen. Wird dieser Name später für den Pool noch einmal gezogen, gilt er als doppelt, und der Verein kommt für diesen Platz ab dann aus allen drei Ligen (0 bis 35). | **Umgesetzt** (`funde-vertrag-markt`, #1591): `Transfer.Pool.cs:DrawLeagueName` zieht danach aus allen drei Ligen. Vorher hielt es den Platz für leer und zog weiter aus 0 bis 11. Andere Namen im Pool, die Zufallsfolge des Spielstarts weicht ab. | etwa drei von vier neuen Spielen (gemessen am Start in der Bundesliga) | nachgebildet und nachgestellt, siehe unten |
| Z1-03 | P3 | 0x5AB7B | Ein leerer Datenbankplatz bleibt leer, der Zug wird wiederholt. | **Umgesetzt** (`funde-vertrag-markt`, #1591): `Transfer.Pool.cs:CaptureDatabaseNames` behält die Lücke. Vorher rückte es die Spieler je Art zusammen. Betroffen ist nur der EC Harz Braunlage (Platz 7 leer, Platz 8 besetzt); der Datenbankplatz ist seit A394 bekannt (`SquadSetup.DatabaseSlotOf`). | Spielstart, wenn Harz gezogen wird | nachgebildet: erste Abweichung in 5 von 200 Starts |
| Z1-04 | P3 | 0x5ADA9 0x5ADC0 | Ohne Bundestrainer wird Deutschland beim Benennen der Nationalspieler neu gezogen, auch beim Spielstart. | **Umgesetzt** (`regel-reste` Teil 4, #1574): `Transfer.Pool.cs:NameNationalSlots` zieht Deutschland neu. Vorher prüfte es das nicht; der Saisonwechsel stimmte schon. | jeder Spielstart | bekannt (A1189, A1218); 0x5ACA0 nachgebildet (`abgleich/r36_regeln.py`) |
| Z1-05 | P2 | 0x5E225 0x5E22F 0x5E237 0x5E240 0x5E264 | Laden/Sichern: Der rote Marker und der Klick benutzen dieselbe Zeile, (y − 54) / 7, auf der ganzen Breite x 43 bis 265. | **Umgesetzt** (`funde-bedienung`): `EntryRect` und `CellAt` gelten für Marker, Links- und Rechtsklick. Vorher: `SaveLoadScreen.cs:EntryRect` beginnt bei y 56 und ist 74 Pixel breit. **In den oberen zwei der sieben Pixel einer Zeile wählt der Klick die Datei darüber, obwohl der Marker auf der richtigen steht**; „LÖSCHEN“ und das Überschreiben gelten dann der falschen. Zwischen den Spalten geschieht nichts, ein Rechtsklick bricht dort ab. | bei zwei von sieben Pixeln jeder Zeile | nachgestellt: Klick (60 \| 75), Marker auf `S01`, gewählt wird `S00` |
| Z1-06 | P3 | 0x0BCBA 0x0BCFA 0x0BD39 0x0BEB6 0x0BEC6 | Managername: höchstens 19 Zeichen und schmaler als 80 Pixel; erlaubt sind Buchstaben, Ziffern, Leerzeichen, Umlaute, ß und `. , ' : _ \`. Gehalt: höchstens 6 Ziffern. | **Umgesetzt:** Managername (`funde-bedienung`): `Fits`, `IsAllowed`; nachgebildet mit `abgleich/r36_bedienung.py`; Gehalt (`funde-vertrag-markt`, #1591). Vorher: `SetupScreen.cs:UpdateNameEntry`: 16 Zeichen ohne Breitenprüfung (16-mal „W“ sind 96 Pixel, breiter als das Feld), fast alle ASCII-Zeichen erlaubt, `\` nicht. `ContractDialog.cs:Update`: 7 Ziffern. | Namenseingabe; Gehalt ab 1.000.000 DM | gelesen (Aufrufe ab 0x2933B und 0x4A9FA), Breite gemessen |
| Z1-07 | P3 | 0x5BAEA 0x5BB16 0x5C489 0x5C4D4 0x5C547 0x5CDC8 | Nach „Bloß nicht !“ und nach jedem Fehler beim Laden oder Sichern endet der Dialog (Rückgabe 0 bei 0x5BA8F und 0x5C470); es folgt das Hauptmenü (0x458FE, 0x4591C) bzw. die Spielvorbereitung (0x28F0B). | **Bewusst anders** (R36-E2, `funde-bedienung`): `[ABWEICHUNG]` bei `AskOverwrite`. Vorher: `SaveLoadScreen.cs` bleibt offen. Der Kommentar bei `AskOverwrite` („bei Nein zurück in den Dialog“) und der bei „falscher Version“ geben das als Original aus; das stimmt nicht. | selten; siehe Zweifelsfälle | gelesen, Aufrufer geprüft |
| Z1-08 | P3 | ohne eigenen Zweig: 0x57D36, 0x57EDC (DGROUP 0x374 = 9), 0x581D1, 0x582FD ff. | Finanzen: Beträge werden auf neun Stellen aufgefüllt und dann zentriert, große und negative Beträge stehen deshalb weiter links. Aktientexte ab x 48, Werte ab x 70, erste Zeile Oberkante y 106. | **Umgesetzt** (`funde-verein`, #1593). Vorher: `FinanceScreen.cs`: Beträge der vier Kästen fest um x 75 + 71 · i zentriert und 1 Pixel zu hoch, ebenso Hinweis und Betrag im Balken; negative Beträge rechts rechtsbündig statt ab x 246; Aktientexte ab x 47 in einem Stück, erste Aktie 1 Pixel zu hoch. | immer | Bild: `file08_2` (−701.000 DM: x 31 bis 80 statt um 75), `pixel_finanzen`, `file41_3` bis `_7` (Oberkanten 76, 82, 91 statt 75, 81, 90) |
| Z1-09 | P3 | 0x5DA2D 0x5DA33 | Bestenliste: Farbe 7 nur, wenn die Kennung der Zeile gleich DGROUP 0xA9A3 ist. Dieses Feld schreibt niemand, es ist 0; praktisch steht jede Zeile in Farbe 10. | `HighscoreScreen.cs` zeigt Einträge der Sitzung im Menü in Farbe 7 (`[APPROX]`, A870), nur am Spielende in 10. | jeder Aufruf der Kachel | gelesen (alle Zugriffe auf 0xA9A3) und Bild: `pixel_highscore` (Kachel) und `file54_4` nur Farbe 10 |
| Z1-10 | P3 | 0x047F9; Balken ohne Zweig: 0x04BB3–0x04BDD | Spielerdaten: „Spiele“ hat auch beim Torhüter drei Spalten, nur „GTore“ eine. Tendenzbalken: (Wert − 30) · 100 / 38 sind schon Pixel. | **Umgesetzt** (`funde-vertrag-markt`, #1591). Vorher: `PlayerInfoPopup.cs:Draw` zeigt beim Torhüter nur die Liga-Spiele. Der Tendenzwert wird zusätzlich mit 94 / 99 gestaucht, der Zeiger steht bis zu 4 Pixel zu weit links (Wert 60: 74 statt 78). | jedes Fenster eines Torhüters bzw. jeder Balken | gelesen, nachgestellt |
| Z1-11 | P3 | 0x5E192 | Laden/Sichern: Verzeichnisse Farbe 6, Spielstände 24, andere Dateien Farbe 1. Die gewählte Datei ist nicht hervorgehoben. | **Umgesetzt** (`funde-bedienung`): andere Dateien in Farbe 1; die weiße Auswahl bleibt (`[REMAKE]`, R36-E2). Vorher: `SaveLoadScreen.cs:DrawList` zeichnet andere Dateien in 6 und die Auswahl weiß, beides ohne Marke. | sobald andere Dateien im Ordner liegen | Bild: `a338_1` (`EM.EXE`, `INFOFILE` hell), `oberflaeche_0102` |
| Z1-12 | P3 | 0x5A377 | Training: Beim Wechsel der Art übermalt Farbe 2 die alte Unterstreichung; der Strich bleibt. Beim Öffnen steht er schon unter der zweiten Art. | `TrainingScreen.cs:Draw` zeichnet nur die gelbe Linie. | immer | Bild: `pixel_training`, einziger Unterschied (56 bis 84 \| 238) |
| Z1-13 | P3 | 0x59FAE 0x5A088 0x5A13D | Training: Die Balken rücken 2 Pixel nach links, wenn eine Gruppe im Kader leer ist; die x-Lage zählt nur weiter, wo ein Balken gezeichnet wird. | `TrainingScreen.cs:BarX` rechnet mit festen Plätzen (148 + 9 · Wert + 2 · Gruppe). | nur mit einer leeren Gruppe | Review `docs/reviews/2026-12-31-zweige-1.md` P3-1: nachgebildet und nachgestellt |

### Nachbildung zu Z1-01

0x0659C (Training) über 60 Trainingstage, ein Verteidiger mit Kondition und Technik 50, Level 5 (DGROUP 0xED8 = 0), gleicher Zufall:

| Plan | Kondition / Technik | Plan danach |
|---|---|---|
| frei (Vorgabe) | 42 / 40 | frei |
| eigener Plan | 42 / 58 | unverändert |
| eigener Plan, danach 0x06B33 wie im Remake | 42 / 40 | frei |

Remake (Wegwerftest, neues Spiel mit Level 5, eigener Plan gesetzt): nach dem ersten Tag wieder 28-mal „frei“. Level 3 mit eigenem Plan: bleibt; Level 3 mit 28-mal
„Special“: nach dem ersten Tag der Standardplan. Der Test `SetupLevelTests.Level5_ReachesGameAndTraining` prüft nur den Spielstart und bleibt gültig.

### Nachbildung zu Z1-02 und Z1-03

Poolaufbau 0x5AF50 ganz aus den Bytes von `em.exe` (Datenbank `kb\23`, ein Manager, Bundesliga) gegen `NewGame.Create`, je 25 Startwerte für acht Vereine; verglichen
sind Grenzen und Ergebnis jedes Zufallszugs (rund 2.200 je Start):

| Starts | gleich | erste Abweichung bei 0x5ABA7 (Z1-02) | erste Abweichung bei 0x5AB7B (Z1-03) |
|---:|---:|---:|---:|
| 200 | 46 | 149 | 5 |

Die 46 gleichen Starts belegen zugleich Reihenfolge und Grenzen aller übrigen Züge des Poolaufbaus.

**Umgesetzt** (Spur `funde-tabellen`, #1592): Z1-09.

## Zweifelsfälle für den Nutzer

1. **Z1-07:** Dialog Laden/Sichern nach „Bloß nicht !“ oder einem Fehler schließen wie im Original, oder offen lassen (bequemer) und als `[ABWEICHUNG]` kennzeichnen?
2. **Z1-11:** Die weiße Hervorhebung der gewählten Datei hat das Original nicht. Entfernen oder als `[REMAKE]` behalten?

Kein Fund ist ein Fehler des Originals.

**Entscheidung des Nutzers (31.12.2026):** beides so lassen. Der Dialog bleibt offen (`[ABWEICHUNG]`), die weiße Hervorhebung bleibt (`[REMAKE]`). Andere Dateien bekommen Farbe 1 wie im Original.

## Beifang ohne eigenen Zweig

- **A870 geklärt:** DGROUP 0x2C4 ist die Spielstand-ID. Sie wird beim Spielstart gewürfelt (0x43A5A), beim Sichern neu gewürfelt (0x5BBDB) und beim Laden übernommen
  (0x5C52E). Die Marken in `HighscoreScreen.cs` („Herkunft nicht geprüft“) können mit Z1-09 weg.
- **Spielstart, Vereinssatz:** 0x5AAA0 zieht den Satz nach der Ligamischung (0x43A17), `DrawLeagueName` nimmt den Datenbankindex. Alle zwölf Vereine sind gleich wahrscheinlich;
  bei gleichem Startwert kommen aber andere Namen heraus (nachgebildet: elf vertauschte Sätze, 165 von 199 Namen anders). Für Länder steht das am Code, für Vereine nicht.
- **Marken fehlen:** Rechtsklick, Escape und Enter schließen das Spielerdaten-Fenster (Komforttasten, B11); `SaveLoadScreen.ShownDirectory` kürzt vorn statt hinten.
- `docs/tagesablauf.md` (letzter Punkt zum Trainingsplan) und `docs/reverse-engineering.md` („bei Level 5 immer frei“) vermuten das Verhalten aus Z1-01 als Original; beide sind mit
  der Umsetzung zu berichtigen.

## Grenzen

- „umgesetzt“ heißt gelesen; im Lauf verglichen ist nur der Poolaufbau 0x5AF50 mit seinen Unterfunktionen.
- Geschwindigkeit und Dauer (Bilder laden, Zwischenbild) sind nicht verglichen.
