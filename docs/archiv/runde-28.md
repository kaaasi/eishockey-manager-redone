# Archiv: Runde 28 – letzte V und Abschlussprüfung vor v1.0 (30.11.–01.12.2026)

Aus `docs/arbeitspakete.md` ausgelagert am 01.12.2026. Inhalt unverändert bis auf Überschrift, „Ergebnis“, „Abschluss“ und
„Entscheidungen während der Runde“, ohne „Zurückgestellt“ und „Vormerkungen“ (bleiben in `arbeitspakete.md`). Die Statuszeilen
der Spuren geben den Stand vor dem jeweiligen Merge wieder. Nur bei Bedarf lesen. Relative Links beziehen sich auf `docs/`.

**Ergebnis:** Plan #1093 (Plan-Review #1094 Ja). Gemergt: `kaputt-anzeige` (#1104, Erstreview #1110), `live-rechtsklick` (#1097,
#1112), `abgleich-a667` (#1096, #1113; Fortsetzung #1099), `weltkugel-satz0` (#1095, #1114), `re-d-reste` (#1098, #1115; Fortsetzung
#1101–#1103), Fix #1107 (#1105, Review #1109), `pruefung-karte` (#1116, #1117 Nein P2-1 #1118, Fixlauf, Delta-Prüfung),
`abschluss-checkliste` (#1119, #1122, Fixlauf P2-1, Delta-Prüfung). Abschlussprüfung durch ChatGPT GPT-6.2 Astra in sieben Teilen:
Laden/Speichern #1125 Nein, Tages-/Saisonwechsel #1123 Nein, Finanzen #1131 Ja, Wettbewerbe #1132 Nein, Kader/Transfer #1133 Nein,
Live-Spiel #1126 Ja, Bedienung #1124 Ja.

**Abschluss (01.12.2026):** Restliste V = 0 (A408, A411, A678 umgesetzt; A671, A667, A713, A945, A912, A949, A896 geklärt), Abweichungsliste
neu (`analyse/abweichungen-v1-stand-r28.md`), Checkliste der Abschlussprüfung (`analyse/abschluss-checkliste.md`). Kein P0/P1. Offen für
Runde 29: P2 #1127 (Startordnung 2. Liga nach doppeltem Zwangsabstieg), #1128 (HOK-Rundreise Markierungstag), #1129 (Sicherndialog ohne
Schreibrecht), #1134 (Neuanlage Poolplatz eine Saison zu früh), #1135 (WM-Endrunde Anzeige Auswärtssieger), #1120 (X-Marker); P3 #1100,
#1121, #1130, #1136. D „offen nach v1.0“ (R28-D3 = B).

**Entscheidungen während der Runde:** Nutzer 30.11.2026: R28-D1 = B, R28-D2 = C, R28-D3 = D (A713, A949, A945, A896, A912) und B für
die übrigen D, R28-D4 = A; Go; R28-E1 = A (#1099 in Runde 28), R28-E2 = A (#1101–#1103 in Runde 28). Nutzer 01.12.2026: Prüfteile
parallel; Leitstelle schaut nicht selbst nach Reviews, Nutzer meldet Eingang. Leitstelle: Erstreview #1116 mit Opus statt Sonnet
(Spielkern geändert); #1105 als eigener Fix #1107; R28-E3 (#1121) zurückgezogen (F068/F076 umgesetzt, nur Doku veraltet).

## Aktuelle Runde (archiviert): Runde 28 – letzte V und Abschlussprüfung vor v1.0 (Plan 30.11.2026, Go 30.11.2026)

Runde 27 abgeschlossen am 30.11.2026: [archiv/runde-27.md](archiv/runde-27.md). Stand: Aufräumen #936 umgesetzt, Spielstände nur
Schema 65; Restliste [analyse/restliste-v1.md](analyse/restliste-v1.md) **V 3** (#1084 A408, #1085 A411, #1086 A678), D 15.
**Auftrag Runde 28:** Abschlussprüfung vor v1.0 (#936: nach dem Aufräumen nur noch die Abschlussprüfung), dazu die drei V, #1088
(A599 = C), #1081 (Testlücke Rauchtest), Auswertung der Aufnahmen A667 (FILE84A–FILE85, Referenz-PR #44) und A671 (FILE92A–FILE93,
Referenz-PR #43; Konto nach einem Jahr 119.200 DM nachrechnen, zusammen mit A408). **Modellwahl (Nutzer 17.11.2026):** je Lauf
möglichst wenig Tokens für ein brauchbares Ergebnis – Haiku, Sonnet, Opus; Fable nur in Ausnahmefällen. **Läufe melden ihr Ende**
per Push-Benachrichtigung (Nutzer 22.11.2026, `prozess/anhang.md` F).

**Entscheidungen Nutzer 30.11.2026** (Optionen im Plan-PR #1093): R28-D1 = B (Zuschnitt nach Bereich, Welle 1 parallel),
R28-D2 = C (Abschlussprüfung geteilt: Claude-Checkliste, dann ChatGPT in Teilen), R28-D3 = D für die aus em.exe beschriebenen D
(A713, A949, A945, A896, A912: Spur `re-d-reste`), B für die übrigen (offen nach v1.0, Aufnahme nach Lust), R28-D4 = A.
**Go Nutzer 30.11.2026** (alle Spuren samt Folgeläufen; Start nach Merge des Plans). **Base:** `main` `b2705c5`.

**Regeln der Runde:**

- Base = aktueller `main` beim Start, ein Branch `paket/<spur>`, ein PR, Teile als Commits, höchstens drei Fortsetzungen; keine
  geplanten Aufgaben aus Läufen (R15-E4); fremde Tests nach R15-E2 = C; erwartete Werte fremder Tests je Testdatei begründen
  (R21-D2 = A).
- Jede V-Spur: roter Regressionstest aus dem Issue zuerst, Marker auf `[ORIGINAL]` mit Fundstelle, `Fixes #<nr>`; Code-Spuren
  `tools/pruefen.sh` alle drei Läufe im Erstreview, sonst `--schnell`. Wer Saisonwechsel, Kader oder Geld berührt: Mehrsaisonprobe
  über 4 Saisonwechsel (passiv/aktiv), im Modus „nur Weltkugel“ zusätzlich mit Modus 1.
- Belege nach `zusammenarbeit.md` §5 Punkt 7 (Nachbildung über die Bytes von em.exe bzw. Spielstandvergleich mit Ausgabe).
- Neue Befunde ohne V-Rang als P3-Issue an `pruefung-karte`; ein neuer V aus einer Auswertung wird dem Nutzer vorgelegt, bevor
  er umgesetzt wird (Ausnahme: A671 in `weltkugel-satz0`, siehe dort). Ist ein solcher V-Vorschlag beim Start von Welle 2 noch
  unentschieden, wartet Welle 2 nicht: er bleibt als V in der Liste und geht in Runde 29.
- Kein `markerliste.py --write` außer in `pruefung-karte` (ein Generatorlauf).
- **Leitstelle vor dem Start:** erledigte P3 prüfen und schließen (#978 → #1069, #980 → #1064/#1076, #1019 → #1067, #1024 →
  #1076, #1063 → #1064, #1066 → #1067); offen bleiben #1075, #1081 (an `pruefung-karte`).

**Folge (R28-D1 = B):** Welle 1 `weltkugel-satz0`, `abgleich-a667`, `live-rechtsklick`, `kaputt-anzeige`, `re-d-reste` parallel (Dateien
disjunkt, siehe Spuren); Welle 2 `pruefung-karte` nach Merge aller Welle-1-Spuren (Generatorlauf, V = 0, Abweichungsliste neu
erzeugt); Welle 3 Abschlussprüfung (R28-D2 = C) auf dem Stand nach Welle 2: `abschluss-checkliste` (Claude), danach die
Prüfteile durch ChatGPT. Befunde der Abschlussprüfung werden in Runde 29 behoben; danach v1.0.

| Spur | Welle | Inhalt | Modell (R28-D4 = A) | Grund |
|---|---|---|---|---|
| `weltkugel-satz0` | 1 | #1085 A411, #1084 A408, A671 (FILE92A–FILE93, Konto 119.200 DM) | Opus 5.5 | Tageslauf, Pool, Konto im Modus 1 |
| `abgleich-a667` | 1 | Auswertung FILE84A–FILE85 (A667) | Opus 5.5 | Saisonwechsel, Spielstandvergleich |
| `live-rechtsklick` | 1 | #1086 A678: Nachbildung Spielrechnung, dann Umbau | Opus 5.5 | Disassembly, Spielkern |
| `kaputt-anzeige` | 1 | #1088 A599 = C: Bildschirm wie Original | Sonnet 5.5 | ein Bildschirm, Bildvergleich trägt den Nachweis |
| `re-d-reste` | 1 | R28-D3 = D: A713, A949, A945, A896, A912 aus em.exe klären | Opus 5.5 | Disassembly (Modellwahl §5) |
| `pruefung-karte` | 2 | Generatorlauf, #1075, #1081, Abweichungsliste | Sonnet 5.5 | mechanisch |
| `abschluss-checkliste` | 3 | Kriterien der Restliste, Prüfläufe, Stichproben | Sonnet 5.5 | Checkliste mit festen Proben |

Erstreviews: Opus 5.5 für `weltkugel-satz0`, `abgleich-a667`, `live-rechtsklick`, `re-d-reste`; Sonnet 5.5 für `kaputt-anzeige`,
`pruefung-karte`, `abschluss-checkliste`. Fixläufe im Modell der Spur. Plan-Review Sonnet 5.5. Prüfteile der Abschlussprüfung
ChatGPT GPT-6.2 Astra (Codex mit Netz), Auswertung Leitstelle.

### Spur `weltkugel-satz0` – Kader und Konto von Satz 0 im Modus „nur Weltkugel“ (Welle 1)

- **Befunde:** #1085 (A411, Aufwand S), #1084 (A408, Aufwand M), A671 (D; Aufnahme FILE92A, FILE92, FILE93, Referenz-PR #43).
- **Teile:** 1. A411: Startkader von Satz 0 im Modus 1 in den Pool (Plätze 2–3, 22–31, 98–110, Besitzer 0), Export ohne
  `AddUnseatedSquadPlayers` (A848 entfällt), Test #780 bleibt grün. 2. A408: Schritt (c) der WM-Schleife im Modus 1 wie sonst
  (Verträge, Heilung, Training, Aufstellung; Bedingung 0xA70E nach A498 unverändert); Trainingskosten und Vertragsmeldungen des
  Satzes 0 gegen das Original (FILE18 → FILE48, FILE19 → FILE20). 3. A671 auswerten: FILE92 → FILE93 (Konto 400.000 DM, beide
  Pfeile; offen laut `analyse/hok-tabellen.md` „Vorlage A671“ nur die Pfeile, weil die Saisonereignisse bei `WorldOnly` nicht
  laufen) und Konto nach einem Jahr (119.200 DM) aus den Buchungen nachrechnen. Bestätigt die Aufnahme eine Abweichung im selben
  Ablauf, setzt die Spur sie hier um (Klasse V, gleicher Bereich); sonst A671 auf X/K mit Beleg.
- **Dateien:** `src/EishockeyManager.Core/` `CupsNational.WorldCupLoop.cs`, `Squad.Setup.cs`, `Transfer.cs`, `Transfer.Pool.cs`,
  `OriginalExport.Squads.cs`, `SeasonFlow.Oberliga.cs`, `SeasonFlow.cs` (minimal, nur A671); `GameState.DailyRun.cs` minimal;
  Tests dazu; Skripte unter `tools/reverse-engineering/abgleich/`; Bericht `docs/analyse/weltkugel-satz0.md`;
  `docs/analyse/restliste-v1-klassen.csv` nur Zeilen A408, A411, A671.
- **Abnahme:** rote Tests aus #1084, #1085; Mehrsaisonprobe Modus 1 (4 Saisonwechsel); Import FILE18/FILE19 mit Tageslauf;
  Rechnung 119.200 DM als Skript mit Ausgabe; Marker A408, A411, A671 auf `[ORIGINAL]` bzw. Klasse mit Beleg.
- **Status:** PR #1095; Teil 1 (A411), Teil 2 (A408) und Teil 3 (A671: Konto 119.200 DM nachgerechnet, Startordnung Modus 1 und Teamwerte des Managersatzes umgesetzt, Bericht `analyse/weltkugel-satz0.md`) fertig – Review. P3 #1108 (Startordnung `Season.cs`); #1106 offen.

### Spur `abgleich-a667` – Auswertung doppelter Zwangsabstieg (Welle 1)

- **Befund:** A667 (D), Aufnahme `runde-22` Sitzung 5: FILE84A, FILE84B, FILE84, FILE85, Bilder (Referenz-PR #44).
- **Teile:** 1. FILE84 → FILE85 gegen die Nachbildung (`analyse/hok-tabellen.md` Fall 3, `zwangsabstieg.py`) und gegen das Remake
  (Import FILE84, Saisonwechsel, Ligen aller drei Klassen und Meldungen vergleichen); Bericht `docs/analyse/abgleich-a667.md`.
  2. Klasse für A667 mit Beleg (X bzw. K/E); weicht das Remake ab: Issue „V (Vorschlag)“ mit rotem Test, Umsetzung erst nach
  Entscheidung des Nutzers (Fortsetzung dieser Spur).
- **Dateien:** `docs/analyse/abgleich-a667.md`, `tools/reverse-engineering/hok/` und `…/abgleich/` (neue Skripte), Test
  `tests/EishockeyManager.Core.Tests/` (eine neue Datei, nur bei Abweichung roter Test); `docs/analyse/restliste-v1-klassen.csv`
  nur Zeile A667. Kein Produktcode in Teil 1/2.
- **Abnahme:** Skript mit Ausgabe (Ligen der neuen Saison Original/Nachbildung/Remake), Bildbelege aus Referenz-PR #44.
- **Status:** Teil 1 und 2 fertig (PR #1096): Ligen gleich, A667 → X; Fenster „Saisonende“ weicht ab → V-Vorschlag #1099, Nebenbefund P3 #1100. Fortsetzung 1 (R28-E1 = A): #1099 umgesetzt (`ShownPromotedInto`, `ShownRelegatedInto` nach Sätzen, `SeasonEndScreen`), Bildschirmfoto Spalten Bundesliga/2. Liga pixelgleich mit `file85_01`; Spur fertig – Review.

### Spur `live-rechtsklick` – Rechtsklick im Live-Spiel (Welle 1)

- **Befund:** #1086 (A678/A899).
- **Teile:** 1. Nachbildung vor dem Umbau (Skript über em.exe): Spielrechnung mit Feldspieler in der Torzelle (Neuzählung
  0x38A36, +0x15 = 1 als Verteidiger der Reihe 1; welche Torhüterwerte gelten) und Torhüter in der Abwehr; Anzeige „TW n“ im
  Gitter. 2. Umbau: rechte Taste im Spiel ohne Art-Prüfung in den Aufstellweg (Verteidiger → Torzelle, falls frei, sonst „Kein
  Platz mehr !“; Torhüter → Abwehr Reihe 1; Stürmer → `Unchanged` ohne Meldung), Kennwert +0x15 = 1, „hat gespielt“ und ein Spiel
  im laufenden Wettbewerb; Verein und Nationalteam. 3. Anzeige im Live-Gitter, Bildschirmfoto gegen `file90_3`.
- **Dateien:** `src/EishockeyManager.Core/` `Squad.Lineup.InMatch.cs`, `CupsNational.Lineup.InMatch.cs`,
  `MatchEngine.LiveLineup.cs`, `MatchEngine.LiveCredit.cs`, Neuzählung 0x38A36 in `MatchEngine.Managed.cs` (`RecountSkaters`) und
  `Squad.Tactics.GoaliePulled.cs` (nur falls Teil 1 es verlangt, im PR begründen); `src/EishockeyManager.UI/
  Screens/Live/LiveIntervention.cs`; Tests; `tools/reverse-engineering/abgleich/a899_*.py`.
- **Abnahme:** rote Tests aus #1086; Nachbildung mit Ausgabe; DOSBox-Beleg FILE89 → FILE90 (MAYR Pokal 0 → 1, +0x15 0 → 1) als Test
  mit Originaldaten; Marker A678 `[ORIGINAL]`.
- **Status:** PR #1097 (Draft). Teil 1 fertig (Nachbildung `abgleich/a899_spiel.py`, Vergleichstest
  `RechtsklickSpielrechnungTests`, Sonderfall vier Verteidiger 0x9B42 nachgezogen); Teil 2 fertig (`Lineup.PlaceInMatchRight`,
  Verein und Nationalteam, `RechtsklickImSpielTests` mit FILE89 und Mehrsaisonprobe); Teil 3 fertig (Torzelle im Gitter,
  `RechtsklickImSpielGitterTests`, Ablauf `live-rechtsklick` gegen `file90_1`/`file90_3`). Spur fertig – Review.

### Spur `kaputt-anzeige` – KAPUTT.HOK wie im Original anzeigen (Welle 1)

- **Befund:** #1088 (A599 = C, Nutzer 28.11.2026).
- **Teile:** 1. Meldung und Bildschirm „Der kleine Mogelguru“ pixelgleich zu den Bildern `kaputt_*` (Referenz-Repo), Rückkehr zum
  Laden-Dialog bleibt (Klasse E, N2 = B). 2. Klassentext A599 in `analyse/restliste-v1-klassen.csv` auf „E, Anzeige wie Original“; A786 nach
  `analyse/abgleich-dosbox-22b.md` (Z. 25) mit einordnen.
- **Dateien:** `src/EishockeyManager.UI/Screens/SaveLoad/MogelguruScreen.cs`, `SaveLoadScreen.cs` (minimal); Meldungstext nur
  falls abweichend: `src/EishockeyManager.Core/OriginalImport.Access.cs` (Fehlercode 5) und `src/EishockeyManager.Tools/HokImport.cs`; Bildschirmfoto-Ablauf
  in `src/EishockeyManager.Tools/Scenarios/` (eigene Datei), UI-Test, `docs/analyse/restliste-v1-klassen.csv` (nur Zeile A599).
- **Abnahme:** Bildvergleich (Template-Matching) mit Ausgabe im PR; Test Laden von `KAPUTT.HOK` → Meldung, Bildschirm, Dialog.
- **Status:** Teil 1 und 2 umgesetzt (PR der Spur), wartet auf Erstreview.

### Spur `re-d-reste` – D aus em.exe klären (Welle 1, R28-D3 = D)

- **Befunde:** A713, A949 (Poolgruppen und Ligen am Saisonwechsel, Datei 0x35EDD), A945 (Neuanlage bei Alter > random(37, 42),
  Datei 0x2787A/0x274A7, Schleifenkopf), A896 (schneller Pokalweg, Merker 0x36FEA), A912 (Live-Merker, Satz 5, DGROUP 0x1DB).
- **Teile:** je ID Nachbildung über die Bytes von em.exe mit Ausgabe (`zusammenarbeit.md` §5 Punkt 7), Gegenstück im Remake,
  Klasse X/K/E bzw. „V (Vorschlag)“ als Issue mit rotem Test; Umsetzung eines V erst nach Entscheidung des Nutzers. Bleibt eine ID
  ohne Ergebnis, gilt R28-D3 = B (offen nach v1.0) mit Begründung. Bericht `docs/analyse/re-d-reste.md`.
- **Dateien:** `docs/analyse/re-d-reste.md`, `tools/reverse-engineering/` (neue Skripte), `docs/analyse/restliste-v1-klassen.csv`
  (nur diese fünf Zeilen). Kein Produktcode.
- **Abnahme:** Skript mit Ausgabe je ID, Klasse mit Beleg.
- **Status:** fertig, Review offen (PR #1098, Bericht `docs/analyse/re-d-reste.md`): A949, A896 → X; A713, A945, A912 → V, nach
  R28-E2 = A in Fortsetzung 1 umgesetzt (#1101, #1102, #1103; Markt-Teil von #1102 war gleich) → X. Erstreview offen.

### Spur `pruefung-karte` – Generatorlauf und P3 (Welle 2, nach Merge aller Welle-1-Spuren)

- **Teile:** 1. `markerliste.py --write` (einziger Lauf), neue IDs einordnen, Ziel V = 0; Funktionskarte neu
  (`funktionskarte.py`). 2. #1075 (`wettbewerbe.md` Zeile 234 an den Code), #1081 (Rauchtest prüft Pflichtnamen bzw. Bildzahl je
  Ablauf; Rückschaltprobe ohne `d.Save("02_saisonende_karriere_03555")` → rot). 3. `markerliste.py --abweichungen` neu erzeugen
  (Datei für den Nutzer: `docs/analyse/abweichungen-v1-stand-r28.md`); in `analyse/restliste-v1.md` „Vorschlag Umfang der
  Abschlussprüfung“ die nach R28-D3 = B offenen D (Liste) als „offen nach v1.0“ nachziehen.
- **Dateien:** `docs/analyse/restliste-v1*`, `docs/re-abdeckung.md`, `docs/wettbewerbe.md`, `tests/EishockeyManager.UI.Tests/`
  (Rauchtest), neue Analysedatei.
- **Status:** fertig, Review offen (PR #1116, Draft bis Prüfung grün). Teil 1: Generatorlauf (V 0, D 8, E 275, K 199, X 4; A1036–A1043),
  Funktionskarte neu; Teil 2: #1075, #1081 (Bildzahl je Ablauf, Rückschaltprobe rot); Teil 3: `docs/analyse/abweichungen-v1-stand-r28.md`,
  D „offen nach v1.0“ in `restliste-v1.md`. P3 erledigt: #1106, #1108, Sammel-P3 #1111 (alle vier Kommentare). **#1100 bleibt offen**
  (Torhüterschlüssel des Originals nicht geklärt, Runde 29; Vermerk in `restliste-v1.md`). Erstreview
  `docs/reviews/2026-11-30-pruefung-karte-r28.md`: P2-1 (#1118, Grenze „erste Saison“ nur in der Startordnung) und P3-1 (A1037-Text)
  im Fixlauf behoben, Delta-Prüfung Leitstelle offen.

### Abschlussprüfung (Welle 3, R28-D2 = C)

- **`abschluss-checkliste` (Claude, Sonnet 5.5):** Kriterien aus `analyse/restliste-v1.md` „Vorschlag Umfang der
  Abschlussprüfung“: V = 0; D je ID entschieden (`re-d-reste`, `abgleich-a667`, A671) bzw. nach R28-D3 = B als „offen nach v1.0“ geführt (Liste); X auf `[ORIGINAL]` (A613, A707); die 24
  ausgeblendeten X-Funktionszeilen (#976) bestätigen; Funktionskarte ohne „dokumentiert“ im Spielcode außer „nicht nötig“; je
  fünf K (Pixel gegen Videobild) und fünf E (Kennung bzw. Quelle der Entscheidung) als Stichprobe; Mehrsaisonprobe über
  4 Saisonwechsel mit Originaldaten (aktiv/passiv, Modus 1); alle drei Läufe `tools/pruefen.sh`; alle Bildschirmfoto-Abläufe;
  Linkprüfung `docs/**`. Bericht `docs/analyse/abschluss-checkliste.md` mit Tabelle je Kriterium (erfüllt/nicht, Beleg). Kein
  Produktcode; Abweichungen als Issues. **Dateien:** Bericht, Linkprüfskript `tools/claude/linkpruefung.py` (neu).
- **Prüfteile ChatGPT (GPT-6.2 Astra):** auf demselben Head, je Teil eine Datei `docs/reviews/<datum>-abschluss-<teil>.md`
  (höchstens 120 Zeilen): 1. Laden/Speichern und HOK-Import/Export, 2. Tages- und Saisonwechsel, 3. Finanzen, 4. Wettbewerbe,
  5. Kader/Transfer, 6. Live-Spiel, 7. Bedienung und Entscheidungen (Abweichungsliste gegen Entscheidungen der Runden 20–28).
  Grundlage ist der Checklistenbericht; Gegenstand sind Originaltreue und konkrete Fehler, Testlücken getrennt; fehlen in Codex
  Originaldaten, steht „Originaldaten nicht geprüft“ im Teilbericht (`anhang.md` C). Die Leitstelle
  gibt die Kurzaufrufe aus `review-anfrage.md` (Gesamtreview, `anhang.md` C) und wertet aus.
- **Status:** Checklistenbericht fertig (PR #1119, Stand `main` f6e3c6c): Kriterien 3 und 5 nicht ganz erfüllt (Issues #1120, #1121), Rest erfüllt; Prüfteile ChatGPT offen.
