# Arbeitspakete

Die Portierung ist in Pakete aufgeteilt, die parallel in eigenen Chats bearbeitet werden können.
Jedes Paket hat einen Branch `paket/<name>`, eigene Dateien und klare Abnahmekriterien.
Regeln und Einrichtung: [AGENTS.md](../AGENTS.md). Den Status pflegt jedes Paket nur in seinem eigenen Abschnitt.
Abgeschlossene Runden stehen in [archiv/](archiv/) und müssen beim Einstieg nicht gelesen werden.

**Koordination:** Die Leitstelle verteilt Pakete, prüft und mergt Pull Requests und pflegt Fahrplan und Doku
(Rollen: [prozess/zusammenarbeit.md](prozess/zusammenarbeit.md)).

## Aktuelle Runde: Runde 28 – letzte V und Abschlussprüfung vor v1.0 (Plan 30.11.2026, Go 30.11.2026)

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

### Zurückgestellt (Entscheidung Nutzer bzw. fehlende Grundlage)

- R8-A01 (Spielstände aus Spurbranches laden nicht): Spurbranches sind keine Ausgabestände.

### Vormerkungen

- **DOSBox-Aufnahme `runde-22`:** offen nur noch Sitzung 2, Sitzung 3 Nr. 1/2 und Sitzung 7 Nr. 2/3 (`vorlagen/dosbox-aufnahme.md`,
  Stand nach `abgleich-dosbox-22b`); Sitzungen 1, 4, 5, 6, 7 Nr. 4 und Nr. 6 aufgenommen. Aufnahme nach Lust, Auswertung spätestens
  in der Abschlussprüfung.
- **Abschlussprüfung:** 24 X-Funktionszeilen sind im Generator ausgeblendet (#976) – dort bestätigen. P3 #978, #980 im Aufräumen
  (R24-D2 = B).
- **Vor v1.0 (R20-D3-Zusatz):** Abweichungsliste vorgelegt und entschieden (24.11.2026, Runde 24).
- **Letzter Schritt vor v1.0 (Nutzer 17.11.2026, #936):** Aufräumen erledigt (Runde 27), jetzt nur noch die Abschlussprüfung.
- **Testlücke Gesamtreview #848:** Speichern/Laden mitten in einer angehaltenen Live-Paarung (über die Oberfläche nicht
  erreichbar; prüfen, sobald ein Speicherweg im Live-Spiel dazukommt).
- **Mit v1.0 und dem bitgenauen Zufallsmodus (N6 = A, Nutzer 16.11.2026):** eigene Zufallsquellen der Darstellung (A061, A271,
  A274, A438, A452) erneut prüfen.
- **Nach v1.0:** Einstellungen aus R15-E3, bitgenauer Zufallsmodus (`anforderungen/zusatzfunktionen.md` C), Sprachen und
  Währungen (N1 = B, `anforderungen/zusatzfunktionen.md` A 2).

## Paket `hok-format` – Original-Spielstände `*.HOK`

Branch: `paket/hok-format` · Status: Analyse gemergt (#176, Review #178): Verschlüsselung, Prüfsummen, Kopf und Blockfolge
belegt, `emtool hok dump`, Doku `docs/formate/spielstand-original.md` (offene Liste dort). Entscheidung Nutzer:
Sicher-/Ladesperre des Originals nicht übernehmen. Weiter in Runde 7 mit `hok-patch` (Spielstände fürs Original);
Import/Export ins Remake danach.

- Nachtrag (#197, Branch `paket/hok-format-2`): Kaderplätze, Spielerpool, Training und Taktik an FILE05 belegt;
  Kaderausgabe in `emtool hok dump`. Spielstände FILE01–05 und `KAPUTT.HOK` im Referenz-Repo `original/spielstaende/`.

## Paket `wettbewerbe` – Paarungen, Stärken, Statistiken, Pokale

Branch: `paket/wettbewerbe` · Status: PR 1–7 gemergt (Runde 3); Restarbeiten in Runde 4 gemergt; PR 8 in Runde 5 gemergt (`paarungen-liga`, #128). Regeln und Belege: [wettbewerbe.md](wettbewerbe.md)

| PR | Inhalt | Stand |
|---|---|---|
| 1 | DEB-Pokal: Auslosung, Heimrecht, „best of three“, Abrechnung, Bildschirm „DEB-Pokal Auslosung“ | gemergt (Runde 3, #54) |
| 2 | Europapokal (Gruppe + Endrunde), Bildschirm Gruppen/Endrunde | gemergt (Runde 3, #54) |
| 3 | WM (2 Gruppen + K.-o.), Bildschirm Gruppe/Tabelle WM | gemergt (Runde 3, #54) |
| 4 | Stärken (Ligen, Länderteams) | gemergt (Runde 3, #54) |
| 5 | Statistiken: Ewige Tabelle (Totale), Früher | gemergt (Runde 3, #54) |
| 6 | Bundestrainer: WM-Kader, „WM Vorbereitung“ (Freundschaftsspiele), Etat; WM: Werte Deutschlands neu ausgewürfelt, Länder 20-mal getauscht | gemergt (Runde 3, #54) |
| 7 | Spielmodus „nur Weltkugel“: Spielvorbereitung, Vereinssaison überspringen, Menü des Bundestrainers | gemergt (#87 über #89) |
| 8 | Paarungen Liga | gemergt (Runde 5, #128); Pixelvergleich Runde 6 (`pixel-wettbewerbe`) |
| – | Statistiken Spieler, Verein, Fairplay, WM-Statistik | Runde 8 (`statistiken`, `nationalteam`) |

- Paarungen (Liga, Playoffs, DEB-Pokal, Europapokal, WM), Freundschaftsspiele.
- Stärken (Ligen, Länderteams: Gesamt/Abwehr/Sturm, Smileys), Statistiken (Totale, Früher, Verein, Spieler, Fairplay, WM).
- DEB-Pokal (32 Teams), Europapokal (Gruppe + Endrunde), WM (2 Gruppen + K.-o.).
- Eigene Dateien: `Core/Cups*.cs`, `Core/Statistics*.cs`, `UI/Screens/Competitions/*`, `UI/Screens/Statistics/*`.

## Paket `speichern` – Laden und Sichern

Branch: `paket/speichern` · Status: Format, Dialog und automatisches Speichern gemergt (Runde 3, [archiv/runde-3.md](archiv/runde-3.md)); #80 in Runde 4 behoben (#105)

- Eigenes Spielstandformat, Laden/Sichern-Dialog wie im Original (Dateiliste, Verzeichnis, Dateiname).
- Optional: Import von Original-Spielständen `*.HOK` (Verschlüsselung in `dateiformate.md`) und Export per Vorlage (`hok-format`) – wartet auf Original-Spielstände des Nutzers.

## Später (nach v0.5)

- `livespiel` – Anzeigetafel, Reporter, Torszenen auf den Ereignissen aus `spielberechnung` (optional abschaltbar, letzter Schritt vor v1.0)
- Zusatzfunktionen nach `docs/anforderungen/zusatzfunktionen.md`
