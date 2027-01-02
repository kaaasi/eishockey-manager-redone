# Arbeitspakete

Die Portierung ist in Pakete aufgeteilt, die parallel in eigenen Chats bearbeitet werden können.
Jedes Paket hat einen Branch `paket/<name>`, eigene Dateien und klare Abnahmekriterien.
Regeln und Einrichtung: [AGENTS.md](../AGENTS.md). Den Status pflegt jedes Paket nur in seinem eigenen Abschnitt.
Abgeschlossene Runden stehen in [archiv/](archiv/) und müssen beim Einstieg nicht gelesen werden.

**Koordination:** Die Leitstelle verteilt Pakete, prüft und mergt Pull Requests und pflegt Fahrplan und Doku
(Rollen: [prozess/zusammenarbeit.md](prozess/zusammenarbeit.md)).

## Aktuelle Runde: Runde 36 – gezielte Fehlersuche und Testversion 0.92 (Plan, Entscheidungen und Go 31.12.2026)

Runde 35 abgeschlossen am 31.12.2026: [archiv/runde-35.md](archiv/runde-35.md), Testversion 0.91 veröffentlicht.

**Inhalt (Auftrag Nutzer 29.12.2026):** Unterschiede zum Original suchen und beheben, Ergebnis ist die Testversion 0.92. Keine neuen Funktionen,
kein Umbau. v1.0 folgt danach.

**Ausgangslage (Base `main` `3330476`):**

- Offene Issues außer „nach v1.0“: #1565 (Befund des Nutzers), #1276 (Zweigabdeckung) und die Sammlungen #1414 und #1361. Deren Punkteliste (#1494) lässt nur
  noch das Nachklicken in `tools/dosbox/ablauf.ps1` offen (nur lokal prüfbar).
- Zweigliste: 2.557 von 5.935 Zweigen offen (165 Funktionen, vor allem Bildschirme). In den geprüften Themen fehlten im Remake 5 %, in den Bildschirmen mit
  Regeln 8 % der Zweige. Die Liste ist hinter dem Code zurück: 121 Zweige stehen auf `fehlt`, obwohl die Funde Z-01 bis Z-56 in Runde 35
  umgesetzt oder entschieden sind, und `zweige.py pruefen` meldet 103 veraltete Fundstellen.
- Verlaufsvergleich mit dem Original: bisher 39 Tage (FILE52 8, FILE73 15, FILE84 6, `file80-weltkugel` 10). Eine Saison am Stück und der Modus „nur
  Fahne“ wurden nie verglichen. Ein Tag dauert im Original ohne Debugger rund 1,5 Minuten, mit Mitschnitt aller Zufallszüge 13 bis 30 Minuten.
- Emulator: `emu16.py` führt einzelne Funktionen aus, nicht den ganzen Tag. Die schnelle Bibliothek Unicorn lässt sich in der Cloud installieren (Probe der
  Leitstelle: rund 700 Millionen einfache Befehle je Sekunde); Rechenzeit ist also kein Hindernis. Ungeklärt sind DOS-, Grafik- und Eingabedienste.
- Spielstand: Schema 81 ist die erste zugesagte Stufe. Jede Formatänderung braucht einen Umstellungsschritt.

**Regeln der Runde:** Base = aktueller `main` beim Start, ein Branch `paket/<spur>`, ein PR, Teile als Commits, höchstens drei Fortsetzungen
(Prüfpunkt der Leitstelle nach der zweiten), keine geplanten Aufgaben aus Läufen, R15-E2 = C, R21-D2 = A, Belege nach `prozess/zusammenarbeit.md` §5
Punkt 7, Mitschnitt schlägt Lesart, kein Code aus OpenEM, keine Originaldaten oder Bilder im Code-Repo. Zusätzlich:

- **Gelesene Punkte zuerst bestätigen** (Nachbildung am em.exe); widerlegte Punkte mit Beleg im PR nennen, Code unverändert.
- **Verlauf:** FILE52, FILE73, FILE84 und `file80-weltkugel` haben je Tag nicht mehr abweichende Felder als auf der Base; Zugfolgen gleich.
- **Stufen:** Ändern zwei Spuren das Format, werden sie nacheinander gemergt; die zweite nimmt beim Rebase die nächste freie Stufe.
- **Generatoren:** `markerliste.py --write` und `funktionskarte.py --write` nur in `version-092`, `zweige.py liste --write` nur in `zweige-liste` und `version-092`.

**Entscheidungen** (Problem, Möglichkeiten, Empfehlung):

- **R36-D1 – Wie vergleichen wir ganze Spieltage mit dem Original?** Der Vergleich Tag für Tag fand bisher die meisten versteckten Fehler, deckt aber nur 39 Tage ab.
  - A) **DOSBox über Nacht** auf dem Rechner des Nutzers: eine ganze Saison am Stück und zehn Tage „nur Fahne“, höchstens rund 105 Tage, etwa drei Stunden.
    Nur abweichende Tage werden danach mit Mitschnitt wiederholt. + erprobt, echtes Original; − der Rechner ist so lange belegt, nur Tage ohne Eingriffe des Spielers.
  - B) **Emulator in der Cloud:** zuerst ein begrenzter Machbarkeitsversuch, Ausbau nach neuer Entscheidung. + später Hunderte Tage ohne den Rechner des
    Nutzers; − kann scheitern, Nachbau von DOS, Grafik und Eingabe nötig, für 0.92 vielleicht zu spät.
  - C) **Beides:** A für 0.92, B als einzelner Versuch daneben. + Ergebnis sicher, Zukunft geklärt; − mehr Aufwand.
  - D) **Keins von beiden,** nur Zweigliste und bekannte Punkte. + schnell; − Rechenfehler und falsche Reihenfolgen bleiben unentdeckt.
  - **Empfehlung A.** Der Versuch B lohnt erst, wenn A noch viele Abweichungen zeigt.
  - **Entscheidung Nutzer 31.12.2026: A.** Kein Emulatorversuch in dieser Runde.
- **R36-D2 – Wie viele der 2.557 offenen Zweige prüfen wir?**
  - A) **Alle,** in drei Spuren. + Zweigabdeckung vollständig, klares Ende der Suche; − viel Lesearbeit, ein Teil betrifft nur das Zeichnen.
  - B) **Nur Funktionen mit Klicks, Regeln oder Geld,** reine Zeichenfunktionen gesammelt als „nur Anzeige“. + spart Lesearbeit (Umfang nicht gemessen); − Anzeigefehler bleiben liegen.
  - C) **Keine,** nur Tagesvergleich und bekannte Punkte. + am billigsten; − bei 5 bis 8 % Fehlerquote bleiben vermutlich über hundert Zweige unentdeckt.
  - **Empfehlung A.**
  - **Entscheidung Nutzer 31.12.2026: A.**
- **R36-D3 – Was geschieht mit neuen Funden?**
  - A) **Eindeutiges ohne Rückfrage wie im Original umsetzen,** eindeutige Fehler des Originals beheben (`AGENTS.md` 2.9); nur Zweifelsfälle, neue Bedienelemente und
    Änderungen an früheren Entscheidungen kommen einmal gesammelt zum Nutzer. + wenig Fragen, kein Warten; − der Nutzer sieht die Liste erst im PR und Changelog.
  - B) **Ganze Liste einmal vorlegen,** dann umsetzen. + volle Kontrolle; − Pause bis zur Antwort.
  - C) **Nur Funde mit Wirkung im Spiel umsetzen,** reine Anzeige nach v1.0. + kürzer; − bekannte Unterschiede bleiben.
  - **Empfehlung A.**
  - **Entscheidung Nutzer 31.12.2026: A.**
- **R36-D4 – Go Nutzer 31.12.2026** für Plan, alle Läufe und Folgeläufe (Fortsetzungen, Erstreviews, Fixläufe, Nachprüfungen, Umsetzungsspuren der Welle 2), Modelle wie in der Tabelle.

**Festlegungen der Leitstelle:**

- **Ende der Suche:** alle 5.935 Zweige zugeordnet, `zweige.py pruefen` ohne Fehler, kein `fehlt` ohne Entscheidung; jeder verglichene Tag ohne
  unerklärte Abweichung. Eine zweite, blinde Zuordnung nur als Stichprobe im Erstreview (40 Zweige je Spur); mehr als zwei übersehene Unterschiede: Spur nacharbeiten.
- **Veröffentlichung wie 0.91** (R35-D3 = A): Entwurf, Probe des Nutzers unter Windows (mit #1565), dann öffentlich. Gesamtreview eng durch ChatGPT GPT-6.2 Sol:
  Regeländerungen der Runde, Laden von Ständen aus 0.91, Tages- und Saisonwechsel. Plan-Review Sonnet 5.6 (reiner Doku-PR).
- **Neue Befunde des Nutzers aus 0.91** (`nutzer-befund`): bis zum Start von `version-092` nehmen die Umsetzungsspuren der Welle 2 sie auf, später nach 0.92.

**Folge:**

- **Welle 1** parallel: `fenster-bedienung`, `aufstellung-reste`, `regel-reste`, `zweige-liste`, `zweige-1` bis `zweige-3`, `dosbox-saison`. Merge nach Fertigstellung,
  `zweige-liste` vor `zweige-1` bis `zweige-3`; diese lesen und sammeln schon vorher (Teil 1 dort).
- **Welle 2:** `verlauf-saison` nach dem Merge von `dosbox-saison`, `aufstellung-reste` und `regel-reste`; Umsetzungsspuren `funde-<bereich>` nach dem Merge aller drei `zweige`-Spuren. Die Leitstelle
  schneidet sie nach Bereich mit getrennten Dateien (eingetragen, Abschnitt „Welle 2 – Nachtrag“). Jede Codespur der Runde, die einen Zweig `fehlt` umsetzt oder entscheidet, ordnet ihn
  im selben PR mit `zweige.py zuordnen` neu zu und trägt das Ergebnis im Bericht ein;
  dafür darf sie `docs/analyse/zweigabdeckung.csv` und `docs/analyse/zweigabdeckung*.md` ändern, nur zu diesen Zweigen.
- **Welle 3:** `version-092`, dann Gesamtreview, dann Release.

| Spur | Welle | Inhalt | Modell | Grund |
|---|---|---|---|---|
| `fenster-bedienung` | 1 | #1565, verlorene Klicks, Ordnerdialog, F12-Fenster | Opus 5.6, Erstreview Opus 5.6 | Fensterverhalten unter Windows, Eingabe aller Bildschirme |
| `aufstellung-reste` | 1 | Aufstellung, Verletzung, Taktik im Halt | Opus 5.6, Erstreview Opus 5.6 | Disassembly, Spielrechnung |
| `regel-reste` | 1 | Statistik, Wettbewerbe, Spielstart, Laden/Sichern | Opus 5.6, Erstreview Opus 5.6 | Disassembly, Regeln, Spielstand |
| `zweige-liste` | 1 | Liste und Werkzeug auf den Stand des Codes bringen (121 `fehlt`, 103 Meldungen) | Opus 5.6, Erstreview Opus 5.6 | je Zweig em.exe und Code vergleichen |
| `zweige-1` | 1 | 662 Zweige | Opus 5.6, Erstreview Opus 5.6 | Disassembly |
| `zweige-2` | 1 | 914 Zweige | Opus 5.6, Erstreview Opus 5.6 | Disassembly |
| `zweige-3` | 1 | 981 Zweige | Opus 5.6, Erstreview Opus 5.6 | Disassembly |
| `dosbox-saison` | 1 | eine Saison und zehn Tage „nur Fahne“ im Original (lokal) | Opus 5.6, Review Sonnet 5.6 | Original bedienen; Review prüft Vollständigkeit |
| `verlauf-saison` | 2 | Abweichungen der neuen Tage klären und beheben | Opus 5.6, Erstreview Opus 5.6 | Zufallsfolge, Disassembly |
| `funde-<bereich>` | 2 | Funde aus `zweige-liste` und `zweige-1` bis `zweige-3`, sieben Spuren im Abschnitt „Welle 2 – Nachtrag“ | Opus 5.6, Erstreview Opus 5.6 | Regeln, Bildvergleich |
| `version-092` | 3 | Generatorläufe, Klassen, Version, Changelog | Sonnet 5.6, Erstreview Opus 5.6 | mechanisch; das Review prüft die Klassen |

### Spur `fenster-bedienung` – Vollbild und Eingabe unter Windows

- **Teile:** 1. **#1565:** randloses Vollbild in der Auflösung des Desktops (`HardwareModeSwitch = false`); Start im Vollbild, mehrfaches F11, Umschalten in den Einstellungen,
  Mausposition und Größe des Fensters nach der Rückkehr. 2. **Sehr kurze Klicks und Tastendrücke** gehen teils verloren: Ursache in der Abfrage je Bild belegen, dann Drücken und Loslassen
  zwischen zwei Bildern erfassen, ohne Doppelauslösung. 3. **Ordnerdialog** beim ersten Start über dem Spielfenster statt links oben. 4. **F12-Fenster:** Einfügen mit Strg+V;
  die Beschriftung sagt, dass der Bericht nur auf dem Rechner abgelegt wird, statt „Absenden“.
- **Dateien:** `src/EishockeyManager.Desktop/**`, `src/EishockeyManager.UI/BugReport/**`, `GameFolderNotice.cs`, `ScreenHost` und Eingabetypen der Oberfläche nur für Teil 2; Tests, `README.md` nur bei geänderter Bedienung.
- **Abnahme:** Teile 1 bis 4 mit Test, soweit ohne Fenster prüfbar (Logik der Eingabe und Umschaltung herauslösen), rot → grün; CI baut `win-x64`. Was nur unter Windows prüfbar ist, steht als
  Prüfliste in der Übergabe für die Probe (F11 zwölfmal, Auflösung danach jedes Mal unverändert). Bis zur Probe bleibt #1565 offen.
- **Status:** Befunde des Erstreviews behoben, wartet auf die Delta-Prüfung der Leitstelle (PR #1572); Probe unter Windows offen, Prüfliste in der Übergabe.
- **Status `ordnerdialog-lage`** (Einzelfix zu Punkt 4 der Windows-Probe, #1588): fertig, wartet auf Review (PR #1597); Nachprobe auf dem NUC offen, Schritte in der Übergabe.
- **Status `testpaket-092`** (Fixlauf zu den lokalen Tests am Testpaket 0.92, #1588): F1 bis F7 und O5-1 sowie T092-1 und T092-2 aus dem Erstreview behoben (#1620), wartet auf die Nachprüfung; Probe unter Windows zu F4 bis F6 offen, Schritte in der Übergabe.

### Spur `aufstellung-reste` – Aufstellung, Verletzung und Taktik

Alle Punkte bisher nur gelesen, außer Teil 5 (nachgebildet, `docs/analyse/dosbox-verlauf.md`).

- **Teile:** 1. Ändert der Spieler im Halt eines Vereins ohne Reihe die Taktik, gelten Einsatz und Angriff sofort (0x26/0x2C, 0x48E62). 2. Nach einem Eingriff per Klick auf Kopf oder Logo
  die Vereinsfelder 0x18–0x1D neu berechnen (0x952C bei jedem Verlassen der Aufstellung, 0x41513–0x4151A). 3. Ein ersetzter Verletzter im Nationalteam behält seine alte Reihe (+0x15), auch im Export.
  4. „VERL.“ in Farbe 0x10 (0x422E3). 5. Nimmt man einen der beiden gezeichneten Verteidiger der Reihe 3 heraus, rückt der dritte beim erneuten Öffnen in die freie Zelle (0x40478–0x404D7).
  6. 0x952C zählt die Feldspieler +0x32 auch außerhalb des Spiels neu (0x9567 → 0x38A36), sichtbar nur im Export.
- **Dateien:** `src/EishockeyManager.Core/Kader/**` (ohne Torhüterzähler beim Platzwechsel), `Spiel/**`, `Nationalmannschaft/**` ohne `CupsNational.GameState.cs`, `Originalstand/**` nur für die genannten Felder,
  `LineupScreen.cs`, `NationalLineupScreen.cs`, `TacticsScreen.cs`, `TeamUi.cs`, Live-Bildschirme; Tests, betroffene Doku. In `OriginalExport.Squads.cs` nur das Feld +0x32 (der Kommentar zu A1134 gehört `regel-reste`).
- **Abnahme:** je Teil Nachbildung am em.exe und Test rot → grün oder widerlegt mit Beleg (Soll 6); Halt ohne Änderung weiter bytegleich; Felder der Strafbank-Vergleiche nicht schlechter;
  FILE73 Tag 6 ohne das Feld Verein 3 +0x32; Mehrsaisonprobe passiv und aktiv.
- **Status:** gemergt 31.12.2026 (#1573, Erstreview ja); P3-1, P3-2, P3-4 und offene Punkte in `funde-mannschaft`.

### Spur `regel-reste` – Statistik, Wettbewerbe, Spielstart, Laden/Sichern

- **Teile:** 1. **Gegentore des Torhüters,** der am Spieltag auf den Markt kommt (`ScorersMultiSeasonTests`, Saat 8 und 10; Ursache vermutet): Ursache belegen, danach 50 Saaten grün. 2. **Play-off mit
  Penaltyschießen:** Endstand mit Zusatztor statt Gleichstand speichern und auf „Play-Off Spiele“ zeigen (0x39770–0x397B3; `KnockoutMatch.FromReport`). Stände aus 0.91 enthalten den Gleichstand: Laden und Anzeige alter Ergebnisse
  prüfen, wenn nötig Umstellungsschritt. 3. **Aufstiegsseite,** Knopf „Liga“ ohne Minute (`docs/analyse/live-spieltag.md` §11 (2)): Stand prüfen, angleichen. 4. **Start ohne Bundestrainer:** 0x5ACA0 zieht Deutschland neu,
  `NameNationalSlots` nicht (A1189, A1218); `docs/transfer.md` Z. 240 berichtigen oder bestätigen. 5. **„nur Weltkugel“:** Rechtsklick auf den Kopf in einer tieferen Zeile leert die unsichtbare Zeile 1 (0x28ACF); am em.exe bestätigen, was mit
  R35-E15 (kein Verein in diesem Modus) davon sichtbar bleibt. 6. **Laden/Sichern** nach „Der kleine Mogelguru“: Markierung folgt der gewählten Datei, auch wenn sich der Ordner geändert hat; ein Klick führt nie eine andere Datei aus.
  7. Veraltete Kommentare in `Highscore.cs` (A1123), `OriginalExport.Squads.cs` (A1134), `TransferScreen.cs` zu 0x46DEF (A1357/A816).
- **Dateien:** `src/EishockeyManager.Core/Statistik/**`, `Wettbewerbe/**`, `Transfer/**`, `Nationalmannschaft/CupsNational.GameState.cs`, `Kader/**` nur Torhüterzähler beim Platzwechsel, `Originalstand/Highscore.cs` nur Kommentar, `Originalstand/OriginalExport.Squads.cs` nur der Kommentar zu A1134 (das Feld +0x32 gehört `aufstellung-reste`),
  Session `Spielstand/**` nur für einen Umstellungsschritt; `PlayoffGamesScreen.cs`, `PromotionRoundScreen.cs`, `SetupScreen.cs`, `SaveLoad/**`, `TransferScreen.cs` nur Kommentar; Tests, betroffene Doku.
- **Abnahme:** je Teil 1 bis 6 Beleg am em.exe (Teil 6: Ablauf im Remake) und Test rot → grün oder widerlegt mit Beleg (Soll 6); eingefrorene Stände der Stufe 81 laden; Mehrsaisonprobe passiv und aktiv; geänderte Abdrücke je Testdatei begründet.
- **Status:** umgesetzt (#1574), Erstreview „ja“ mit zwei P3, beide behoben; wartet auf Delta-Prüfung. Teile 2, 3, 4 und 6 behoben, 1 und 5 widerlegt bzw. bestätigt (Code unverändert), 7 erledigt.

### Spur `zweige-liste` – Zweigliste und Werkzeug auf den Stand des Codes (#1276, kein Spielcode)

- **Teile:** 1. **Werkzeug zuerst:** `zuordnen` schreibt nur die drei Handspalten der genannten Zeilen; `pruefen` sucht Zweige `fehlt` auch in `zweigabdeckung-36-*.md` und zeigt alle Meldungen (heute nur die ersten 50). Dann einmal
  `liste --write`. 2. Die 103 Meldungen von `pruefen` beheben. 3. Die 121 Zweige `fehlt` gegen Code und Entscheidungen aus Runde 35 prüfen: umgesetzt, ohne Wirkung, bewusst anders oder wirklich noch fehlend; was noch fehlt, als Fund im Bericht. Zahlen im Bericht nachziehen.
- **Dateien:** `tools/reverse-engineering/zweige/**`, `docs/analyse/zweigabdeckung.csv` (erzeugte Spalten aller Zeilen, Handspalten nur der schon zugeordneten Zeilen), `docs/analyse/zweigabdeckung.md`. Kein `src/**`.
- **Abnahme:** `pruefen` mit Rückgabe 0; eine Zuordnung mit `zuordnen` ändert genau eine Zeile der CSV (Probe im PR); Aufteilung der 121 Zweige im PR (Soll = umgesetzt + ohne Wirkung + bewusst anders + fehlt); 2.557 Zweige weiter offen.
- **Status:** gemergt 31.12.2026 (#1571, Erstreview ja).

### Spuren `zweige-1`, `zweige-2`, `zweige-3` – Zweigabdeckung schließen (#1276, nur Liste und Doku)

- **Aufteilung** nach Anfang der Funktion (Soll 2.557 Zweige in 165 Funktionen):

| Spur | Funktionen ab | Zweige | Funktionen |
|---|---|---:|---:|
| `zweige-1` | 0x00000–0x29FFF, 0x57800–0x5FFFF | 662 | 69 |
| `zweige-2` | 0x2A000–0x3EFFF | 914 | 35 |
| `zweige-3` | 0x3F000–0x577FF | 981 | 61 |

- **Teile:** 1. Je Spur ihre Zweige zuordnen wie in Runde 35 und in `tools/reverse-engineering/zweige/zuordnung-36-<1|2|3>.tsv` sammeln (Format von `zuordnen`), ohne die CSV zu ändern. Bei Zeichenfunktionen zählt, ob dasselbe Bild unter derselben Bedingung entsteht.
  2. Funde als Liste mit Wirkung im Spiel, Fundstelle auf beiden Seiten und Beleg; P0/P1 und jeder Fund, der Geld, Regeln oder Zufall berührt, am em.exe nachgebildet. Zweifelsfälle („Eigenheit oder Fehler?“) getrennt auflisten.
  3. Nach dem Merge von `zweige-liste`: rebasen, die TSV mit `zuordnen` in die CSV übernehmen, TSV löschen, `pruefen`. Ist `zweige-liste` dann noch offen: Übergabe mit `spur-wartet`, die Leitstelle legt Teil 3 später an.
- **Dateien:** eigene TSV (nur bis Teil 3), Handspalten der eigenen Zeilen in `docs/analyse/zweigabdeckung.csv`, Bericht `docs/analyse/zweigabdeckung-36-<1|2|3>.md` (neu). Kein `src/**`, kein Werkzeug.
- **Abnahme:** Soll und Ist je Spur im PR (Soll siehe Tabelle), kein eigener Zweig offen, `pruefen` ohne Meldung zu eigenen Zeilen; jeder Zweig `fehlt` steht im eigenen Bericht. Erstreview: blinde Zuordnung von 40 Zweigen je Spur.
- **Status:** gemergt 31.12.2026 (#1575, #1576, #1577, Erstreviews ja): 2.557 von 2.557 zugeordnet, 200 `fehlt`; Korrekturen der Reviews im Nachtrag zu Welle 2.

### Spur `dosbox-saison` – eine ganze Saison im Original (lokal)

- **Teile:** 1. **Rechner wählen:** auf Optiplex und NUC (JK-NUC6CAY) je einen Tag ohne Debugger und zwei Minuten Mitschnitt messen (Sekunden je Tag, Halte je Sekunde). Den schnelleren nehmen; ist der Optiplex nicht eingerichtet
  (beide Klone, DOSBox Staging 0.83.1), nennt die Session dem Nutzer die Schritte. `docs/vorlagen/spur-start.md` nachziehen. 2. **Probe:** FILE73 Tag 1 bytegleich mit dem abgelegten `TAG01.HOK`, sonst nicht weiter. 3. **Saison:**
  `tage-sichern.ps1` ab `verlauf/file73/TAG15.HOK` bis zum ersten Spieltag nach dem Saisonwechsel, höchstens 95 Tage; Fragen des Spiels (Pokalauslosung, WM) mit festen, im Bericht genannten Antworten. 4. **„nur Fahne“:** zehn Tage ab FILE10, der Rest bleibt gleich.
  5. **Nachklicken** (`ablauf.ps1`, `seiten`, #1414): bei stehendem Bild nie doppelt klicken. 6. Je Tag Zufallszustand nach dem Laden prüfen; abweichende Startsekunde: Tag wiederholen.
- **Dateien:** `tools/dosbox/**`, `docs/analyse/dosbox-verlauf.md`, `docs/vorlagen/spur-start.md` nur der Rechner; Daten nur im Referenz-Repo (`original/spielstaende/verlauf/file94-saison/`, `file10-fahne/`). Kein `src/**`.
- **Abnahme:** `verlauf.txt` mit Prüfsumme und Startuhr je Tag, Zahl der Tage je Verlauf, Tage mit Play-off, Pokal, Europapokal, WM und Monatsende einzeln gezählt; Stichprobe von fünf Tagen zweimal gespielt, bytegleich bis auf bekannte Speicherreste.
- **Status:** fertig, wartet auf Review (PR #1578): 61 Tage ab `FILE94.HOK` statt FILE73 (FILE73 endet nach einer Saison) in `verlauf/file94-saison/`, zehn Tage in `verlauf/file10-fahne/`.

### Welle 2 – Nachtrag 31.12.2026: Funde der Zweigabdeckung

Grundlage: `docs/analyse/zweigabdeckung-36-1.md`, `-36-2.md`, `-36-3.md`, `zweigabdeckung.md` (Z-57) und die Reviews `docs/reviews/2026-12-31-zweige-1.md`, `-2.md`, `-3.md`, `2026-12-31-aufstellung-reste.md`.
Go nach R36-D4. Umgesetzt wird nach R36-D3 = A.

**Entscheidungen des Nutzers (31.12.2026):**

- **R36-E1 – Fehler des Originals nicht nachbauen** (`[ABWEICHUNG]`): Stadionausbau mit negativem Konto (Z2-10), drittes Pokalendspiel (Z2-07), Tendenzgesicht in „Heim“ und „Auswärts“ (Z3-15), Blockreiter der Taktik bei „AUTOM.“ (Z3-02)
  und Überschreiben der eigenen Werte durch „2 Reihen“ (Z3-01b).
- **R36-E2 – Laden/Sichern bleibt bequem:** Der Dialog bleibt nach „Bloß nicht !“ und nach Fehlern offen (Z1-07, `[ABWEICHUNG]`), die gewählte Datei bleibt weiß hervorgehoben (Z1-11, `[REMAKE]`).
- **R36-E3 – Wiederholung einer Torszene** zeigt weiter dieselbe Szene ohne Zufallszug (Z3-17, `[ABWEICHUNG]`; bestätigt R19-E1, die Befristung auf den bitgenauen Zufall entfällt).
- **R36-E4 – Spielvorbereitung bei „nur Weltkugel“:** Der Rechtsklick auf Kopf oder Wappenfeld leert die angeklickte Zeile, nicht die erste (`[ABWEICHUNG]`, ersetzt „wie im Original“ aus `regel-reste` Teil 5).

**Festlegungen der Leitstelle:** Eigenheiten ohne Nachteil werden wie im Original umgesetzt: „SEMI“ beginnt mit den Werten der Automatik (Z3-01a), Vereinsname bei Verletzungen (Z3-11), Kürzung der Zuschläge (Z3-20). Alle Spuren: je Fund Beleg am em.exe
(vorhandener genügt, wenn er „nachgebildet“ ist, sonst selbst), Test rot → grün; Soll und Ist der Nummern im PR; Bildvergleich, wo ein Original-Bild vorliegt; Zweige in der CSV neu zuordnen, `zweige.py pruefen` ohne Meldung. Konflikt in der CSV:
beim Rebase die Datei von `main` nehmen und `zuordnen` erneut ausführen. Verlauf und Stufen nach den Regeln der Runde. Start nach dem Merge von `regel-reste` und `fenster-bedienung`, `funde-knoepfe` nach allen anderen `funde`-Spuren.

| Spur | Funde | Dateien (dazu Tests, Bildschirmfoto-Abläufe, Doku, eigene Zeilen der Zweigliste) | Modell |
|---|---|---|---|
| `funde-mannschaft` | **zuerst Z1-01 und Z3-01 (P1)**; Z3-02, Z3-03, Z3-20, Z3-14 (Taktik samt Knopf „Aufstellung“), Z1-12, Z1-13, Z3-09 (nur Spalte ART in beiden Aufstellungen); Zeilenklick `RowAt` (Beifang) in beiden Aufstellungen; aus `aufstellung-reste`: P3-1, P3-2, P3-4, lückenloses Ordnen der Aufstellung, im Halt verletzter Verteidiger der Reihe 3 | `Core/Kader/**`, `Core/Nationalmannschaft/**`, `Core/Ablauf/GameState.DailyRun.cs` nur Trainingsplan, `Core/Spiel/MatchEngine.Intervention.cs`, `TacticsScreen.cs`, `TrainingScreen.cs`, `LineupScreen.cs`, `NationalLineupScreen.cs`, `PlayerHintLine.cs` | Opus 5.6, Erstreview Opus 5.6 |
| `funde-live` | Z3-24, Z3-06, Z3-11, Z3-16, Z3-17 (nur Marke), Z3-18, Z2-08 | `Core/Spiel/**` ohne `MatchEngine.Intervention.cs`, `Basics/Spiel/**`, `Core/Originalstand/ManagerResidue.cs`, `Screens/Live/**`, `LiveMatchScreen.cs`, `CupPairingsScreen.cs`, `WorldCupKnockoutScreen.cs`, `Session/Spiel/**` und `GameSession.Live.cs` nur für Z3-24 | Opus 5.6, Erstreview Opus 5.6 |
| `funde-vertrag-markt` | Z1-02, Z1-03, Z1-04 (nur, falls `regel-reste` die Zweige offen ließ), Z1-06 (Gehalt), Z1-10, Z3-07, Z3-08, Z3-09 (ohne die Aufstellungen), Z3-14 (Verträge), Z3-21, Z3-23; Zeilenklick `RowAt` (Beifang) in „Verträge“ | `Core/Transfer/**`, `ContractsScreen.cs`, `ContractDialog.cs`, `TransferScreen.cs`, `TransferDialog.cs`, `PlayerInfoPopup.cs`, `PlayerDataWindow.cs`, `TeamUi.cs`; `LineupScreen.cs` und `NationalLineupScreen.cs` nur die Aufrufe der Markierungslinie (Z3-23) | Opus 5.6, Erstreview Opus 5.6 |
| `funde-tabellen` | Z1-09, Z2-02, Z2-03, Z2-04 (ohne Jugend), Z2-05, Z2-06, Z2-07 (nur Marke), Z2-17, Z3-04, Z3-05, Z3-10, Z3-14 (Tabelle, Stärken), Z3-15 (nur Marke), Z3-19 | `Core/Statistik/**`, `Screens/Statistics/**`, `TableScreen.cs`, `RankCurve.cs`, `Screens/Competitions/**` ohne die Dateien der übrigen Spuren | Opus 5.6, Erstreview Opus 5.6 |
| `funde-verein` | Z1-08, Z2-01, Z2-04 (Jugend), Z2-09, Z2-10 (nur Marke), Z2-11, Z2-12, Z2-13, Z2-14, Z2-15, Z2-16 | `Core/Finanzen/**`, `Screens/Manager/**` ohne `NewsBar.cs`, `FriendliesScreen.cs`, `SeasonEndTrophyScreen.cs` | Opus 5.6, Erstreview Opus 5.6 |
| `funde-bedienung` | Z1-05, Z1-06 (Managername), Z1-07 (nur Marke), Z1-11, Z-57, R36-E4, Z3-12, Z3-22 | `SetupScreen.cs`, `SetupRoll.cs`, `Screens/SaveLoad/**`, `NewsBar.cs`, `InfoFileScreen.cs` | Opus 5.6, Erstreview Opus 5.6 |
| `funde-knoepfe` | Z3-13: Knöpfe wirken beim Loslassen auf dem Knopf, Herausziehen bricht ab | `UI/Screen.cs`, `Widgets.cs`, `OriginalDialog.cs`, Bildschirme nur, soweit ihre Knöpfe es brauchen | Opus 5.6, Erstreview Opus 5.6 |

- **Zusätzliche Abnahme:** `funde-mannschaft` und `funde-vertrag-markt`: Mehrsaisonprobe passiv und aktiv. `funde-mannschaft`: eigener Trainingsplan bei Level 5 bleibt über 60 Trainingstage; „SEMI“ ergibt nach dem ersten Wechsel einen Einsatz ungleich 0, vor dem Spiel und im
  Halt. `funde-vertrag-markt`: 200 Spielstarts mit derselben Zufallsfolge wie die Nachbildung von 0x5AF50 (Z1-02, Z1-03). `funde-live`: Züge im Penaltyschießen gleich der Nachbildung (Tempo unter und ab 70). `funde-knoepfe`: Test zählt alle Bildschirme mit Knöpfen
  (Soll = Ist); sehr kurze Klicks aus #1572 wirken weiter genau einmal.
- **Berührungen:** Braucht ein Fund eine Datei einer anderen Spur, nur minimal und im PR begründet. `verlauf-saison` startet, sobald `dosbox-saison` gemergt ist, und stimmt Überschneidungen im Kern mit der Leitstelle ab.
- **Status `funde-live`:** Erstreview „ja“, zwei P3 behoben, wartet auf die Delta-Prüfung der Leitstelle (#1590): alle sieben Funde; elf Zweige der Liste erledigt, Nachbildung `r36_funde_live.py`.
- **Status `funde-verein`:** Erstreview „ja“, drei P3 behoben, wartet auf die Delta-Prüfung der Leitstelle (Claude Code, 31.12.2026, #1593).
- **Status:** offen.
  - `funde-vertrag-markt`: umgesetzt (#1591), Erstreview ja, zwei P3 behoben, wartet auf die Delta-Prüfung. Z1-02, Z1-03, Z1-06 (Gehalt), Z1-10, Z3-07, Z3-08, Z3-09 (ohne die Aufstellungen), Z3-14 (Verträge), Z3-21, Z3-23 und der Zeilenklick in „Verträge“.
  - `funde-bedienung` (#1594): alle Funde umgesetzt, Review „ja“, beide P3 behoben.
  - `funde-mannschaft` (#1589): alle Funde umgesetzt, Befunde des Erstreviews behoben (Stufe 82), wartet auf die Delta-Prüfung.
- **Status `funde-tabellen`:** umgesetzt (#1592), Erstreview „ja“, P3-1 bis P3-3 behoben, wartet auf Delta-Prüfung. 14 von 14 Funden, 70 Zweige neu zugeordnet.
- **Status `funde-knoepfe`:** umgesetzt (#1609), Erstreview „ja“, P3-2 und P3-3 behoben; offen: P3-1 (Entscheidung des Nutzers), P2-1 der Nachprüfung. Z3-13, neun Zweige; 19 von 19 Dateien mit Knöpfen im Test, kein Zweig mehr auf `fehlt`.
- **Status `maus-loslassen`** (Fixlauf zum Gesamtreview, #1619): R36-1, R36-2 und die Testlücke behoben; wartet auf die Nachprüfung.

### Spur `verlauf-saison` – Abweichungen der neuen Tage klären

- **Teile:** 1. Vergleich aller neuen Tage (`verlauf-tag`, je Tag aus dem Stand des Originals vom Vortag), Felderzahl je Tag. 2. Abweichungen nach Ursache gruppieren, am em.exe belegen, nach R36-D3 beheben (erst roter Test). 3. Braucht eine Ursache die Zugfolge,
  die Tage nennen; die Leitstelle legt dafür eine lokale Session an (Mitschnitt, höchstens zehn Tage).
- **Dateien:** Kern nach Ursache (Module im PR nennen), `src/EishockeyManager.Tools/**`, Tests, `docs/analyse/dosbox-verlauf.md`, `docs/analyse/zweigabdeckung.csv` und `zweigabdeckung*.md` nur für neu zugeordnete Zweige; Überschneidung mit laufenden `funde`-Spuren vor Beginn mit der Leitstelle klären (Kommentar im PR).
- **Abnahme:** Tabelle Soll = alle Tage aus `dosbox-saison`, je Tag Felder vorher und nachher, jeder Rest begründet; ältere Verläufe nicht schlechter; Mehrsaisonprobe; geänderte Abdrücke je Testdatei begründet.
- **Status:** Erstreview „ja“, vier P3 behoben, dazu R36-E5 (Torhüterwert ohne Gegentore); wartet auf die Nachprüfung (#1596). Zufallszustand an allen 71 Tagen mit der Originalformel gleich dem Original, Reste begründet; sieben Mitschnitte Zug für Zug gleich.

### Spur `funde-reste` – kleine Punkte aus #1604

- **Teile:** alle 18 offenen Punkte aus #1604 (Stand 01.01.2027, 11 Unterschiede zum Original, 7 im Remake), Go des Nutzers 01.01.2027. Nur gelesene Punkte (0x939A, 0x48A9E) erst nach Nachbildung.
- **Dateien:** berührte Dateien in `src/EishockeyManager.UI/**`, `WindowsFolderDialog.cs`; im Kern `Kader`, `Finanzen`, `Spiel`, `Spielstand`; Tests, `Scenarios/`, `docs/analyse/zweigabdeckung*` nur für neu zugeordnete Zweige.
- **Abnahme:** je Punkt behoben, widerlegt oder Frage; Bildvergleiche in Pixeln; Verläufe nicht schlechter; `zweige.py pruefen` ohne Meldung; `--schnell` mit Originaldaten.
- **Status:** Erstreview „ja“ (#1614), zwei P3 behoben; wartet auf die Delta-Prüfung. 18 Punkte: 14 behoben, 1 auf `main` schon erledigt, 3 bewusst anders (Zahlenpfeile, R36-E1; Ziehen im Vertragsfenster, R36-E6; fremde Dateien in Laden/Sichern, R36-E7).

### Spur `live-tempo` – Geschwindigkeit des Live-Spiels wie im Original (Nachtrag 01.01.2027)

- **R36-E8 – Tempo des Live-Spiels (O6-1, #1588): A mit Ergänzung (Nutzer 01.01.2027).** Die Rechenzeit des Originals je live gezeigter Minute (rund 0,2 s) wird
  ergänzt. Ergänzung: „Alle Geschwindigkeitseinstellungen im Original ermitteln und dann im Remake passend umsetzen.“
- **Teile:** 1. Alle Leser der Geschwindigkeit (DGROUP 0x262) in em.exe gegen das Remake, Rechenzeit je Minute für alle acht Stufen und die Lampe „Schnelldurchlauf“.
  2. O6-2: „Ihr Angebot wurde angenommen !“ mit Enter und Esc schließen, ebenso andere eigene Meldungen des Remakes.
- **Dateien:** `src/EishockeyManager.UI/Screens/Live/`, Transfer-Bildschirm, Tests, Markerliste, `CHANGELOG.md`; keine Spielregeln, kein Spielstand.
- **Abnahme:** jede Stufe höchstens 0,06 s neben dem Median des Originals (Auftrag Optiplex 8); Zufallszüge, Verlauf und Ergebnis unverändert; keine Eingabe geht verloren.
- **Status:** Erstreview „ja“ (#1625), zwei P3 behoben (LT-1 Uhr nach einer Torszene, LT-2 Tests zur gezeichneten Uhr); wartet auf die Prüfung des Deltas (#1623). Alle acht Stufen und die Lampe höchstens 0,06 s neben dem Original, ein Spiel bei 70 rund 14,6 s, alle Leser von 0x262 gleich
  (`analyse/live-spieltag.md` §13). Ergänzung der Leitstelle umgesetzt: Uhr in Minute 20/40 und O8-1. O6-2 behoben.
- **Offen, nicht umgesetzt:** „Spiele laufen“ (ohne Live-Anzeige) zeigt die laufende Minute; im Original folgt die Uhr auch dort der Rechnung (Datei 0x52C00, §13).

### Spur `live-stand` – Spielstand und Tafel im Live-Spiel erst nach der Meldung (Nachtrag 02.01.2027)

- **Teile:** 1. O10-1 (#1588): Der Spielstand im Kopf wechselt vor „Chance:“, im Original erst nach „TOR!“. 2. O9-1 (#1588): Die Balken für Einsatz und Angriff
  wechseln sofort statt mit dem Neuzeichnen der Tafel; ebenso die übrigen Anzeigen der Tafel, soweit em.exe es belegt.
- **Dateien:** `src/EishockeyManager.UI/Screens/Live/`, Tests, `docs/analyse/live-spieltag.md`, `CHANGELOG.md`, Markerliste samt Generatoren bei berührten Marken.
- **Abnahme:** je Punkt ein Test auf die gezeichnete Anzeige, rot vor dem Fix; Spielverlauf, Ergebnis, gespeicherte Werte, beide Zufallszustände, Tempo und Meldungen unverändert.
- **Status:** Erstreview „ja“ (#1628), P3-1, P3-2 und O12-1 im Fixlauf behoben (#1627); wartet auf die Nachprüfung. Beleg und Umsetzung: `analyse/live-spieltag.md` §14, Nachbildung `live/tafel.py`; die Messung von Auftrag Optiplex 12 stimmt damit überein.
- **O12-1** (#1588, Entscheidung der Leitstelle, `ScreenTransition.cs` freigegeben): Im Dauer-Eisfeld bleibt das Eis nach jeder Szene ohne Zwischenbild stehen.
- **Offen, nicht umgesetzt:** Beim Penaltyschießen mit Darstellung 1 läuft die Szene auch im Original in Modus 2, das Eis bliebe also nach jedem Schuss stehen; das Remake behält dort
  das Zwischenbild (Darstellung 1 war vom Auftrag ausgenommen).

### Spur `spieltag-gemeinsam` – alle Spiele eines Tages gemeinsam rechnen (Nachtrag 02.01.2027)

- **R36-E10 – Spiele ohne Manager an Managertagen: B (Nutzer 02.01.2027, „jetzt umsetzen“, noch in 0.92).** Spielt an einem Tag ein Managerverein (bzw. das
  Land des Bundestrainers), werden alle Spiele des Tages gemeinsam Minute für Minute gerechnet wie im Original. Hebt R14-D4 = A und R26-D2 = A insoweit auf
  (A1015, für den Europapokal auch A1010).
- **Teile:** 1. Beleg em.exe (Merker 0x36FEA–0x3700B, geprüft 0x37028) je Wettbewerb. 2. `GameOptions.ManagerDayMinuteLoop` wird das einzige Verhalten, Schalter „Ganzer
  Tag“ entfällt; beide Europapokalgruppen in einer Schleife. 3. Spielstände aller Stufen laden weiter. 4. Ergebnislisten vollständig. 5. Nachweise.
- **Dateien:** Kern `Spiel`, `Saison`, `Wettbewerbe`, `Nationalmannschaft`, `Spielstand`, `Originalstand`; `GameOptions`, Ergebnisseiten, Tests, Markerliste samt
  Generatoren, `docs/tagesablauf.md`, `docs/formate/spielstand.md`, `CHANGELOG.md`.
- **Abnahme:** Mitschnitte des Originals gleich, Ligaspieltage bytegleich, Mehrsaisonprobe, Ergebnislisten in allen Wettbewerben und Darstellungen vollständig.
- **Status:** fertig, wartet auf Review (PR #1631). Beleg und Umsetzung: `analyse/live-spieltag.md` §15, Nachbildung `live/spieltag_gemeinsam.py`; Spielstand Stufe 83. 110 Tage
  der Mitschnitte gleich, 264 Ligaspieltage bytegleich, Ergebnislisten in Darstellung 0 und 1 vollständig.
- **Offen:** Ergebnislisten in Darstellung 2 nach dem Merge von #1630 zusammenführen (Hinweise im PR). Nicht umgesetzt: Auf dem schnellen Weg rechnet das Original eine
  Spielwertung mit und überschreibt sie dann (Datei 0x3743A, 0x369C7); betrifft nur die Zufallsfolge.

### Spur `version-092` – Generatorlauf und Testversion

- **Teile:** 1. `markerliste.py --write` (0 Stellen ohne Klasse), `funktionskarte.py --write`, `zweige.py liste --write` auf dem letzten Codestand. 2. `Version` 0.92, `CHANGELOG.md` aus Sicht des Spielers, darunter behobene Fehler des Originals und #1565; Hinweis, dass Stände aus 0.91 laden.
  3. Sind Stufen dazugekommen: eingefrorene Stände der letzten Stufe vorhanden (Soll 2 je Stufe).
- **Dateien:** `docs/analyse/restliste-v1*`, `docs/re-abdeckung.md`, `docs/analyse/zweigabdeckung.*`, `README.md`, `CHANGELOG.md`, `Directory.Build.props`.
- **Abnahme:** `markerliste.py` und `zweige.py pruefen` mit Rückgabe 0, kein Zweig offen, jeder Zweig `fehlt` mit Entscheidung im Bericht (sonst zurück an die Leitstelle); `release.yml` läuft auf dem Branch mit `release=keins` grün und liefert genau ein Paket ohne Originaldateien; alle drei Läufe von `tools/pruefen.sh`.
- **Status:** fertig, wartet auf Review (PR #1616).

### Release 0.92 (Leitstelle, nach dem Gesamtreview)

`release.yml` auf `main` mit `entwurf`, Probe unter Windows (Prüfliste aus `fenster-bedienung`, neues Spiel, Stand aus 0.91 laden, Spieltag live, Sichern), danach `veroeffentlichen`.
**Offen beim Nutzer aus 0.91:** Sichern auf vollen USB-Stick (etwa ab 07.01.2027), Ton mit F8 hörbar aus/an, rechte Maustaste.

### Zurückgestellt (Entscheidung Nutzer bzw. fehlende Grundlage)

- R8-A01 (Spielstände aus Spurbranches laden nicht): Spurbranches sind keine Ausgabestände.

### Vormerkungen

- **DOSBox-Aufnahme `runde-22`:** erledigt bzw. ersetzt durch die lokalen DOSBox-Sessions der Runde 30 (A625, A706 belegt;
  A095 im Original nicht herstellbar, bleibt D).
- **Vor v1.0 (R20-D3-Zusatz):** Abweichungsliste vorgelegt und entschieden (24.11.2026, Runde 24).
- **Letzter Schritt vor v1.0 (Nutzer 17.11.2026, #936):** Aufräumen (Runde 27), Abschlussprüfung (Runde 28) und deren Fixes
  (Runde 29) erledigt; Testversion 0.9 veröffentlicht. Nach R30-D5 = A: Testversion 0.91 in Runde 35, Testversion 0.92 in Runde 36, v1.0 danach.
- **Testlücke Gesamtreview #848:** Speichern/Laden mitten in einer angehaltenen Live-Paarung (über die Oberfläche nicht
  erreichbar; prüfen, sobald ein Speicherweg im Live-Spiel dazukommt).
- **Nach v1.0 (Nutzer 02.12.2026):** Unabhängigkeit von den Originaldateien (#1169: Import beim ersten Start, dann eigene
  Ersatzdaten), Bugfixes der Community-Version V1.50 übernehmen und Extras untersuchen (#1170), Android-Version (#1171, nach #1169),
  Tooltips für Einstellungen (#1148), Native AOT zuletzt erneut diskutieren (#1172).
- **Nach v1.0:** Einstellungen aus R15-E3, Sprachen und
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
