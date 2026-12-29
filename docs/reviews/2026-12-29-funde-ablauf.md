# Review PR #1513 – Spur `funde-ablauf` (Runde 35)

Reviewer: Claude Opus 5.6 (frische Sitzung, Erstreview) · Base `f46e2ed3f8ae78e7279c4552ddabd32c6bfa4a71` · Head `1cf2362caea85d67ff7c3a018211c1cc1c01133e` (Checkout geprüft, Arbeitsbaum sauber)

## 1. Merge-Empfehlung: **ja**

Alle Punkte der Spur sind umgesetzt oder mit Nutzerentscheidung bewusst anders. Z-13, Z-14, Z-15, Z-17, Z-19 und Z-21 habe ich selbst an em.exe
nachgelesen, das Skript `r35_ablauf.py` liefert dasselbe. Saisonwechsel, Europapokal und Geld stimmen in allen drei Modi, mit mehreren Managern und
nach dem Laden. Keine P0–P2; zwei P3 (Testlücken, überholte Texte). `main` ist inzwischen weiter (nur DOSBox-Werkzeug, Konflikte: keine).

## 2. Befunde

**P3-1 – Drei Regeln des PR sind richtig, aber von keinem Test gedeckt.** Jede Rückmutation bleibt grün:

| Mutation | Lauf | Ergebnis |
|---|---|---|
| Export +0xE7 wieder fest 30 ([OriginalExport.Managers.cs:58](https://github.com/kaaasi/eishockey-manager-redone/blob/1cf2362caea85d67ff7c3a018211c1cc1c01133e/src/EishockeyManager.Core/Originalstand/OriginalExport.Managers.cs#L58)) | Core: Hok, OriginalImport, OriginalExport, Highscore, `AblaufSaisonFundeTests`; UI: Hok, Export, Import | 955 und 11 grün |
| Bestenliste zählt am Spielende die letzte Saison mit ([Highscore.cs:451](https://github.com/kaaasi/eishockey-manager-redone/blob/1cf2362caea85d67ff7c3a018211c1cc1c01133e/src/EishockeyManager.Core/Originalstand/Highscore.cs#L451)) | Core: Highscore, GameMode, `AblaufSaisonFundeTests`; UI: Highscore, GameOver, SeasonEnd | 114 und 61 grün |
| „Nur Weltkugel“ lässt die Meldungsschalter an ([SeasonFlow.SeasonFinish.cs:133](https://github.com/kaaasi/eishockey-manager-redone/blob/1cf2362caea85d67ff7c3a018211c1cc1c01133e/src/EishockeyManager.Core/Saison/SeasonFlow.SeasonFinish.cs#L133)) | Core wie Zeile 1 | 955 grün |

- *Der Code stimmt:* Zeile 1: Probe mit der DEG, Exportbyte je Halt: Tag 0 `30`, Tag 56 `2`, Tag 70 `4`, auch im Modus „nur Fahne“. Kein Originalstand
  deckt das ab: In allen 243 Managersätzen der HOK-Dateien steht 30. Zeile 2: em.exe ruft die Bestenliste am Spielende bei Datei 0x5642E auf, erst 0x56476
  erhöht den Saisonzähler 0x3BD; die letzte Saison zählt dort also nicht. Vor dem PR zählte sie im Remake mit. Zeile 3: In Modus 1 beginnt die
  Managerschleife bei der Managerzahl (Datei 0x26F35–0x26F4C, 0x26FA7), die Zähler je Liga bleiben 0, 0x27AF2–0x27B07 schaltet alles aus.
- *Vorschlag:* je ein Test; dazu ein Satz in `docs/highscore.md`, dass am Spielende die letzte Saison im Verlauf nicht mitzählt. Die Änderung fehlt auch in der PR-Beschreibung.

**P3-2 – Doku und Kommentare sagen an vier Stellen noch das Gegenteil von Z-43 und Z-14.** Beleg: `grep -rnE "nie Platz 0: Der|tauscht auf Platz 0|nur Platz 0\); keine|bis Platz 0 fällt|nach den Vereinsmanagern" src docs`
- [transfer.md:543](https://github.com/kaaasi/eishockey-manager-redone/blob/1cf2362caea85d67ff7c3a018211c1cc1c01133e/docs/transfer.md?plain=1#L543)
  „sieht beim Spielstart eine leere Tabelle“ und Zeile 548 „tauscht auf Platz 0 der Bundesliga“: Der Meisterplatz fehlt.
- [reverse-engineering.md:1076](https://github.com/kaaasi/eishockey-manager-redone/blob/1cf2362caea85d67ff7c3a018211c1cc1c01133e/docs/reverse-engineering.md?plain=1#L1076): „Filter 0x45CD0(r, 1) trifft beim Start nur Platz 0“.
- [NewGame.cs:310](https://github.com/kaaasi/eishockey-manager-redone/blob/1cf2362caea85d67ff7c3a018211c1cc1c01133e/src/EishockeyManager.Core/Saison/NewGame.cs#L310): „bis Platz 0 fällt“, zwei Zeilen unter dem berichtigten Satz.
- [CupsNationalMode.cs:73](https://github.com/kaaasi/eishockey-manager-redone/blob/1cf2362caea85d67ff7c3a018211c1cc1c01133e/src/EishockeyManager.Core/Nationalmannschaft/CupsNationalMode.cs#L73)
  (Marke `[ORIGINAL]`) und Zeile 154: Zug des Bundestrainers an WM-Tagen „nach den Vereinsmanagern“; das gilt nur am ersten.

### Gegenbeispiele

- **Z-01 behoben.** Ganze Saison mit Originaldatenbank, DEG und ein weiterer Verein, je drei Startwerte: „nur Fahne“ 36 Europapokalspiele und Sieger. Titel, Konto und
  eigene Termine (DEG 6 oder 12) sind gleich wie mit Weltkugel, nur die WM fehlt.
- **Z-43 behoben.** Je 60 Starts: Köln 0-mal auf Platz 0 oder dem Meisterplatz (Bericht zur Base: 7-mal Meisterplatz), vier Manager 0 von 240.
  „Eine Saison, ein Manager“: Köln 20-mal Platz 0, 40-mal Meisterplatz; Verein 4 30/30; DEG 32/28; nie ein anderer Platz.

### Besonders geprüft

- **Z-14 an em.exe:** Tagesmarken DGROUP 0x828: Index 216 = 0xFF, 217, 219 … 231 = 0x10. Die Vereinsmanager ziehen an Index 216 (0x55399 → 0x55342 → 0x55350). Danach zählt
  0x55724 den Index hoch, 0x55731 und 0x55740 springen nach 0x55570, und dort ruft 0x555A3 nur das Menü von Satz 5 auf; ohne Bundestrainer
  (0x5558C) keines. Die Managerschleife 0x54E3F wird nicht mehr erreicht. Tests und Doku sagten vorher also das Falsche. Remake mit drei Managern, vier Startwerten,
  mit und ohne Laden an jedem Halt: `216:M0 216:M1 216:M2 216:BT 218:BT … 230:BT`; ohne Ernennung und bei „nur Fahne“ nur die drei Züge an Tag 216.
- **Z-17 gegen A059/R21-E1:** 0x30950–0x309A2 schreibt für beide Vereine der Paarung 2 · (Wettbewerb − 1) nach Managersatz +0xE7, über einen berechneten Zeiger
  (0x94AC + 0xE6 + 0x1AF · Vereinsfeld 0x16). Eine Suche nach der direkten Adresse findet das nicht; die frühere Lesart ist widerlegt.
- **Z-19:** Tagweise durch die Play-offs (sechs Saisons), an jedem Tag Export und Import: 252 Rundreisen, keine gescheitert, Meister und Europapokalstufe gleich. 13-mal war
  das Endspiel vorzeitig entschieden, nach dem Import wurde jedes Mal der richtige Verein Meister.
- **Laden, Modi, mehrere Manager:** „beide“ und „nur Fahne“ mit drei Managern, „nur Weltkugel“ mit einem, je endlos (vier Saisons) und drei Saisons: Lauf mit
  Sichern und Laden an jedem dritten Halt und ab Tag 196 an jedem Halt ist an jedem Saisonende bytegleich mit dem Lauf ohne Laden.
- **Geld:** 24 Saisons mit vier starken Managervereinen, 20 Pokalsiege: 500.000 DM stehen genau einmal im Buch, auch neben Meisterschaft und Fair-Play.
- **Z-15:** Nach jeder Saison exportiert und neu importiert: Spielende nach 1, 3 und 5 Saisons (1993, 1995, 1997).
- **Nummernliste vollständig:** 17 Z-Nummern, PR35-01 bis -03, R35-E3 und Beifang gegen den Plan abgeglichen. Alle 38 geänderten Testdateien sind im PR genannt
  und begründet. Gelockert sind nur `PoolRedistributionTests` und `NationalValuesDayOrderTests`, beide mit Grund aus der neuen Regel.

### Erwartet offen – bestätigt

- **Z-05** bleibt bewusst anders: DEG in 60 von 60 Starts im Europapokal; im Export zeigen 0xD0E6 (DEG) und 0x387 (EV Landshut) auf den Platz des Managervereins. Marke an beiden Stellen.
- **Verlauf „nur Weltkugel“:** neue Einträge „1. Platz“ ohne Play-offs und Pokal, Export `01 00 1E 00`. Einträge aus importierten DOS-Ständen (z. B. FILE21,
  FILE93) behalten das Original; die Kachel „Verein“ ist in diesem Modus gesperrt, zu sehen ist das nicht.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh`, alle drei Läufe auf dem Head (SDK 10.0.402), CI `build` auf dem Head grün:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 5751 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3507 | 0 | 1046 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3508 | 2243 | 0 |

**Verlauf** (`verlauf-tag`, `hok export`, `hok diff`; Uhr 08:00:10, srand + 2 s; Base und Head selbst gerechnet), abweichende Felder. Das Zugprotokoll jedes Tags ist auf Base und Head bytegleich:

| Schritte | Base | Head |
|---|---|---|
| FILE52 Tag 1–8 | je 0 | je 0 |
| FILE84 Tag 1–6 | 177, 30, 23, 1, 1, 1 | 176, 30, 23, 1, 1, 1 |
| FILE84 Tag 1, `EM_VERLAUF_MEISTERREST=1` | 27 | 26 |
| `file80-weltkugel` Tag 1–7 | 1, 1, 1, 1, 1, 1, 2 | 1, 1, 1, 1, 1, 1, 3 |

An FILE84 Tag 1 entfällt eine Zeile (Satz 0 Platz 10 „eingesetzt“), keine kommt dazu. Das neue Feld an Tag 7 ist der Verlauf aus R35-E3 (`965B` +0x18–0x1A).

**Rückmutationen:** 31 eigene, 27 rot, je mindestens der Test der Regel. Grün sind die drei aus P3-1 und der alte Spielzähler im Export der
Play-offs ([OriginalExport.Cups.cs:287](https://github.com/kaaasi/eishockey-manager-redone/blob/1cf2362caea85d67ff7c3a018211c1cc1c01133e/src/EishockeyManager.Core/Originalstand/OriginalExport.Cups.cs#L287)).
Dieser vierte Fall ist kein Befund: Er unterscheidet sich nur, wenn alle Serien einer Runde vor dem fünften Termin entschieden sind, und an diesen Tagen hält das Spiel nicht (Codelesen).

**Nachbildung:** `python3 tools/reverse-engineering/abweichungen/r35_ablauf.py gamedata/em.exe`: Ausgabe wie im PR beschrieben. **Kommentarprüfung** grün.

**Akzeptierte `[APPROX]`:** keine neuen; zwei weggefallen (Saisonzahl der Bestenliste, Europapokalstufen).

**Annahmen, nicht selbst nachgewiesen:** Z-41, dass 0xA70E beim ersten Tageslauf auf dem letzten Manager steht, ist gelesen (0x29B69, 0x49812), nicht als ganzer Spielstart
nachgebildet. Zu Z-14 und Symbol 11 gibt es kein DOSBox-Bild. Die im PR genannten Suchbereiche der neuen Saaten habe ich nicht nachgerechnet.
