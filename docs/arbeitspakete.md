# Arbeitspakete

Die Portierung ist in Pakete aufgeteilt, die parallel in eigenen Chats bearbeitet werden können.
Jedes Paket hat einen Branch `paket/<name>`, eigene Dateien und klare Abnahmekriterien.
Regeln und Einrichtung: [AGENTS.md](../AGENTS.md). Den Status pflegt jedes Paket nur in seinem eigenen Abschnitt.
Abgeschlossene Runden stehen in [archiv/](archiv/) und müssen beim Einstieg nicht gelesen werden.

**Koordination:** Die Leitstelle verteilt Pakete, prüft und mergt Pull Requests und pflegt Fahrplan und Doku
(Rollen: [prozess/zusammenarbeit.md](prozess/zusammenarbeit.md)).

## Aktuelle Runde: Runde 34 – Code nach Fachlichkeit schneiden P5 (Plan 22.12.2026, Entscheidungen offen)

Runde 33 abgeschlossen am 22.12.2026: [archiv/runde-33.md](archiv/runde-33.md). Auftrag:
[analyse/openem-uebernahme.md](analyse/openem-uebernahme.md) P5 (R30-D5 = A: Runde 34 P5), dazu die Sperre der mutierenden Methoden
und `IReadOnlyList` (R33-E5 = D, Varianten in #1386).

**Inhalt:** Hauptthema ist P5. Welle 1 räumt davor Restbefunde auf (Umfang R34-D1) und stellt den automatischen Nachweis „Verhalten
unverändert“ bereit. P5 beginnt erst, wenn Welle 1 gemergt ist, und läuft dann allein.

**Ausgangslage (Base `main` `aa3787e`):**

- `src/EishockeyManager.Core`: 214 Dateien, rund 37.000 Zeilen, **ein** Ordner, **ein** Namensraum. `GameState` ist auf 126 Dateien
  verteilt; 76 Dateien haben weniger als 60 Zeilen, die größte (`Transfer.Pool.cs`) 1.025.
- `partial`-Teile einer Klasse müssen im selben Namensraum liegen. Unter-Namensräume je Modul gehen deshalb erst, wenn der Zustand aus
  `GameState` herausgelöst ist (R34-D2 C/D).
- Spielstandformat: Felder werden nach Namen sortiert, Typnamen ohne Namensraum geschrieben (`SaveGame.Fields`, `TypeName`). Verschieben
  und Zusammenlegen ändert `*.ems` nicht; geänderte Feldtypen oder -namen ändern das Schema (74 → 75, bis v1.0 erlaubt).
- Risiko beim Zusammenlegen: Statische Felder mit Anfangswert stehen bei 12 `partial`-Typen in mehreren Dateien (`GameState`: 15); ihre
  Reihenfolge hängt an der Dateireihenfolge.
- Drei Tests lesen Core-Quelltext über Dateinamen (`OriginalImportFieldMapTests`, `BookRouteTests`, `SpielkernQuellenTests`).
- Sperre: 66 Fundstellen `actions.Do` in 22 UI-Dateien; 30 öffentliche Listen/Zuordnungen und 17 öffentliche Arrays im Kern
  (Textsuche, `p5-sperre` zählt über die Typen nach).

**Regeln der Runde:** wie Runde 33 (Base = aktueller `main` beim Start, ein Branch `paket/<spur>`, ein PR, Teile als Commits, höchstens
drei Fortsetzungen, Prüfpunkt nach Fortsetzung 2, keine geplanten Aufgaben aus Läufen, R15-E2 = C, R21-D2 = A, Belege nach
`prozess/zusammenarbeit.md` §5 Punkt 7, Mitschnitt schlägt Lesart, kein Code aus OpenEM, keine Originaldaten oder Bilder im Code-Repo,
kein `markerliste.py --write`; Schemawechsel nacheinander mergen). Zusätzlich:

- **Welle 1 darf Verhalten ändern** (Richtung Original, je Befund roter Test), **Welle 2–4 nicht.** Dort gilt die feste Abnahme P5:
  `nachweis-umbau` meldet gegen die Base der Spur keinen Unterschied, kein Abdruck geändert, `--schnell` grün.
- Neue Befunde während P5 werden Issues und nicht im Umbau behoben; P0/P1 sofort an die Leitstelle.
- Verschieben, Zusammenlegen und inhaltliche Änderung stehen nie im selben Commit.

**Entscheidungen** (Problem, Möglichkeiten, Empfehlung; Nutzer: offen):

- **R34-D1 – Umfang der Restbefunde vor P5.** Offen sind Verlauf FILE84 (#1379–#1382), WM-Kader (#1390, #1391, #1392, #1394) und P3
  (#1350, Rest von #1361). #1379 ist groß (Saisonschleife je Manager, viele Abdrücke). Bei #1382 und #1392 ist die Ursache unbekannt, es
  fehlt je ein DOSBox-Mitschnitt.
  - A) **Alle, ohne Grenze.** P5 wartet, bis jeder Befund behoben ist. + R33-D4 wird voll nachgeholt; − zwei Befunde unbekannter Größe
    können P5 beliebig verzögern.
  - B) **Alle, mit Grenze für #1382 und #1392.** Die Mitschnitte entstehen in Welle 1; behoben werden beide dort nur, wenn je eine
    Fortsetzung reicht, sonst Runde 35 mit dem vorhandenen Beleg. + fast alles vor P5, Dauer begrenzt; − ein Rest kann bleiben.
  - C) **Nur kleine Befunde** (#1380, #1381, #1390, #1391, #1394, P3); #1379, #1382, #1392 nach Runde 35. + kurze Welle; − der größte
    bekannte Unterschied beim Saisonwechsel bleibt, Runde 35 (P7, 0.91, #1276) wird voll.
  - D) **Keine**, P5 sofort. + schnellster Start; − alle zehn Issues vor 0.91 in Runde 35, die Abdrücke ändern sich
    nach dem Umbau noch einmal.
  - **Empfehlung B.**
- **R34-D2 – Tiefe des Schnitts.** P5 verlangt fachliche Module mit klaren Schnittstellen und keine Riesendateien.
  - A) **Nur Ordner:** 12 Modulordner, Splitterdateien zusammenlegen. + maschinell beweisbar, klein; − keine Schnittstellen.
  - B) **Ordner, Schnittstelle nach außen, Abhängigkeitszahl:** wie A, dazu je Modul ein Aktionskatalog als einziger Schreibweg der
    Oberfläche (R34-D3 A) und ein Test, der Zugriffe auf private Mitglieder anderer Module je Modulpaar zählt; die Zahl darf nur sinken.
    + klare Schnittstelle zur Oberfläche, Spielstand und die meisten Tests bleiben; − im Kern trennt nur der Test, nicht der Compiler.
  - C) **Wie B, dazu Finanzen und Transfer als eigene Klassen** mit eigenem Zustand. + echte Kapselung an zwei Modulen mit großer
    öffentlicher Fläche; − Schemawechsel, viele Aufrufer und Tests, etwa eine Welle mehr.
  - D) **Alle Module als eigene Klassen** (`GameState` nur noch Rahmen). + sauberster Schnitt; − berührt fast jeden Test und jede
    Regeldatei, in einer Runde nicht verlässlich zu schaffen.
  - E) **Eigene Projekte je Modul.** + der Compiler erzwingt die Richtung; − die Module hängen heute gegenseitig
    voneinander ab, setzt D voraus.
  - **Empfehlung B:** C bleibt danach je Modul möglich, wenn die Zahlen zeigen, wo es sich lohnt.
- **R34-D3 – Sperre der mutierenden Methoden.** Die Aktionen der Oberfläche sind Lambdas in der UI-Assembly; `internal`-Methoden wären
  dort nicht aufrufbar (#1386).
  - A) **Aktionskatalog im Kern, je Modul:** benannte Aktionen (z. B. `actions.Transfer.Offer(…)`), danach Methoden, die 9 offenen Setter
    und `Do` selbst `internal`; Listen als `IReadOnlyList`. + der Compiler erzwingt alles; − alle 66 Fundstellen werden umgebaut.
  - B) **Methoden öffentlich, Architekturtest über Hilfsmethoden hinweg** (IL-Analyse). + kein Umbau; − heuristisch, kein Compilerfehler.
  - C) **Markierung `[Mutates]`** und Test der Zeichen- und Öffnenwege. + genau; − rund 100 Methoden von Hand markieren und pflegen.
  - D) **Stand belassen.** + keine Arbeit; − die Regel bleibt für Methoden Konvention.
  - **Empfehlung A:** Der Katalog ist zugleich die Schnittstelle aus R34-D2 B.
- **R34-D4 – Ablauf von P5.** Fast jede Kerndatei wird bewegt; parallele Spuren träfen dieselben Dateien.
  - A) **Drei Spuren nacheinander:** `p5-schnitt` (Ordner, Zusammenlegen), `p5-aktionen` (Katalog, UI), `p5-sperre` (`internal`, Listen,
    Abhängigkeitstest). Die Modulkarte steht im Plan. + je Spur ein klarer Nachweis, keine Konflikte; − drei Reviews nacheinander.
  - B) **Vorher eigene Konzeptspur** mit weiterer Entscheidungsrunde. + mehr Untersuchung; − kostet eine Welle, die
    Fragen stehen schon hier.
  - C) **Je Modul eine Spur, parallel.** + kürzer; − Konflikte in `GameState` und in den gemeinsamen Tests.
  - D) **Eine Spur für alles.** + keine Übergaben; − drei Fortsetzungen reichen kaum, ein Review über alles.
  - **Empfehlung A.**
- **R34-D5 – Gesamtreview am Rundenende.**
  - A) **Risikoorientiert** über die ganze Runde (`prozess/anhang.md` C). + breit; − P5 ist schon maschinell nachgewiesen.
  - B) **Eng:** Verhaltensänderungen aus Welle 1 (Saisonschleife, Import, WM-Kader), Aktionskatalog (gleiche Wirkung, Rücksprung),
    Laden/Speichern. + dort, wo Fehler wahrscheinlich sind; − der reine Dateischnitt bleibt ungeprüft.
  - C) **Keins**, erst in Runde 35 vor 0.91. + spart einen Lauf; − Fehler aus zwei Runden vermischen sich.
  - **Empfehlung B**, durch ChatGPT GPT-6.2 Sol (Verhalten über viele Dateien vergleichen).

**Folge (bei den Empfehlungen):** Welle 1 parallel; Merge nach Fertigstellung, `saisonschleife` zuletzt (ändert die meisten Abdrücke). Die
lokale Session startet der Nutzer; bis ihre Mitschnitte im Referenz-Repo liegen, arbeiten `verlauf-rest` und `wm-kader` an den übrigen
Befunden. Danach Welle 2 → 3 → 4 einzeln, dann Gesamtreview. Start erst nach Go des Nutzers und Merge des Plans.

| Spur | Welle | Inhalt | Modell | Grund |
|---|---|---|---|---|
| `nachweis-umbau` | 1 | Werkzeug „Verhalten unverändert“ | Opus 5.6, Erstreview Opus 5.6 | trägt die Abnahme von P5, falsches Grün wäre teuer |
| `dosbox-mitschnitt` | 1 | Mitschnitte FILE84 und Modus 1 (lokal) | Opus 5.6, Review Sonnet 5.6 | Original bedienen; Review prüft nur Vollständigkeit und Bericht |
| `saisonschleife` | 1 | #1379 | Opus 5.6, Erstreview Opus 5.6 | Disassembly, Saisonwechsel, Zufallsfolge |
| `verlauf-rest` | 1 | #1380, #1381, #1382 | Opus 5.6, Erstreview Opus 5.6 | Disassembly, Transfermarkt |
| `wm-kader` | 1 | #1390 mit #1394, #1391, #1392 | Opus 5.6, Erstreview Opus 5.6 | Import, Spielregel |
| `p3-reste-34` | 1 | #1350, Rest #1361 | Opus 5.6, Erstreview Opus 5.6 | Session-Fehlerpfade, Import/Export |
| `p5-schnitt` | 2 | Ordner, Zusammenlegen | Sonnet 5.6, Erstreview Opus 5.6 | mechanisch, maschinell nachgewiesen |
| `p5-aktionen` | 3 | Aktionskatalog je Modul, UI umstellen | Opus 5.6, Erstreview Opus 5.6 | Schnittstelle, Transaktionen |
| `p5-sperre` | 4 | `internal`, `IReadOnlyList`, Abhängigkeitstest, neue P3 | Opus 5.6, Erstreview Opus 5.6 | Schemawechsel, Architekturtests |

Plan-Review Sonnet 5.6 (reiner Doku-PR).

### Spur `nachweis-umbau` – automatischer Nachweis „Verhalten unverändert“

- **Ziel:** ein Befehl unter Linux, der zwei Stände (Base, Head) baut, vergleicht und bei jedem Unterschied mit Fehler endet.
- **Teile:** 1. **Laufvergleich:** Verlauf FILE52 Tag 1–8 und FILE84 Tag 1–6 (Modus einzeln, `tag.ems` und `zuege.txt` bytegleich),
  Rundreise je Ausgangsstand, alle Bildschirmfoto-Abläufe (Uhrzeitzeile und Temp-Pfad als benannte Ausnahme, Zahl der Abläufe und Bilder
  Soll = Ist), `SaveGame.SchemaDescription()`. 2. **Strukturvergleich für reines Verschieben:** Typen, Mitglieder, Sichtbarkeit und
  IL-Rümpfe der Core-Assembly beider Stände gleich, unabhängig von Dateizuordnung und Mitgliederreihenfolge; Unterschiede in statischen
  Konstruktoren einzeln ausgeben. 3. **Gegenproben:** eine geänderte Konstante, ein zusätzlicher Zufallszug, ein vertauschter
  statischer Anfangswert und ein verschobener Bildpunkt müssen je rot werden; ein unveränderter Stand grün.
- **Dateien:** `tools/umbau-nachweis/**` (neu), `Scenarios/Verlauf.cs` nur falls nötig. Kein `src/**` sonst, nicht `tools/pruefen.sh`.
- **Abnahme:** Gegenproben im PR, Laufzeit genannt.

### Spur `dosbox-mitschnitt` – Mitschnitte für #1382 und #1392 (lokal JK-NUC6CAY)

- **Teile:** 1. FILE84: rand/lrandom-Mitschnitt für Tag 3, 4, 5 und 6 (Tag 1 und 2 liegen vor); Tag 6 hat Vorrang. 2. Modus „nur
  Weltkugel“ (`file80-weltkugel`): WM-Tag TAG07 → „auto“ → `AUTO08` zuerst, dann alle übrigen Tage des Verlaufs ohne Mitschnitt. 3. `felder`
  prüft Adressen vorab (#1361, dosbox-weltkugel P3-3).
- **Dateien:** `tools/dosbox/**`, `docs/analyse/dosbox-verlauf.md`. Daten nur im Referenz-Repo (`original/spielstaende/verlauf/…`, Branch
  `daten/dosbox-mitschnitt`, selbst ablegen und mergen). Kein `src/**`.
- **Abnahme:** je Tag Stand nach dem Mitschnitt inhaltlich gleich dem abgelegten Stand; Liste Soll/Ist der Tage; Kommentar in #1382
  und #1392 mit dem Pfad, sobald der jeweilige Teil liegt (nicht erst am Ende).
- **Kurzaufruf (lokal, Opus 5.6, nach dem Go):**

  > EM R34 dosbox-mitschnitt – Repo kaaasi/eishockey-manager-redone. Arbeite nach `docs/vorlagen/spur-start.md`. Spur:
  > `dosbox-mitschnitt`. Agent: Claude Code (lokal, JK-NUC6CAY). Zuerst in beiden Klonen unter `C:\Github-Repos\`
  > (`eishockey-manager-redone`, `eishockey-manager-referenz`) `git fetch origin` und `main` auf `origin/main` bringen (nur ohne
  > lokale Änderungen, sonst Rückfrage). Originaldaten aus dem Referenz-Klon; Software nur nach Rückfrage installieren; Rückfragen
  > an den Nutzer erlaubt. Bilder und Spielstände legst du selbst im Referenz-Repo ab und mergst sie selbst (Branch
  > `daten/<name>`, PR und Merge per `gh api`); Link im Code-PR; nichts davon ins Code-Repo (Regel 2.1).

### Spur `saisonschleife` – Saisonende je Manager wie 0x26F20 (#1379)

- **Teile:** 1. Disassembly Datei 0x26F20–0x27B64 (Schleife je Manager, Poolschleife 0x2769E–0x279EA) als Nachbildung mit Ausgabe gegen
  den Mitschnitt FILE84 Tag 1. 2. Umbau in der Reihenfolge der Ursachen 1–5 aus #1379, nach jedem Schritt die rand-Folge weiter gleich
  (`VerlaufFile84ZuegeTests`). 3. Restfelder Tag 1: beheben oder je Ursache ein Issue.
- **Dateien:** `SeasonFlow*.cs`, `GameState.SeasonEnd*.cs`, `Transfer.SeasonEnd.cs`, `Transfer.Squads.cs`, `Player.Factory.cs`,
  `Player.Contract.cs`, `FinanceYouth.cs`, `Season.cs`/`GameState.HotSeat.cs` nur für die Ursachen 3 und 4, Tests dazu. Nicht
  `Transfer.Pool*.cs` (gehört `verlauf-rest`).
- **Abnahme:** rand nach Tag 1 `0x0311BF45`, lrandom unverändert gleich; Felder Tag 1 von 1.015 auf 0 bis auf die Ausnahmen aus R33-E4 = B,
  jeder Rest mit Issue; FILE52 Tag 1–8 weiter 0; Mehrsaisonprobe passiv und aktiv; geänderte Abdrücke je Testdatei begründet.

### Spur `verlauf-rest` – Verlauf FILE84 Tag 4–6 (#1380, #1381, #1382)

- **Teile:** 1. #1381 Marktnachschub (Wahl des Poolspielers, Platz in Satz 4) aus em.exe, roter Test TAG04 → TAG05. 2. #1380 Schreiber von
  Platz 29 +0x0A suchen, dann nachbilden oder als Rest im Export führen. 3. #1382 nach dem Mitschnitt Tag 6: erste abweichende Zugstelle
  bestimmen, dann beheben – Grenze nach R34-D1.
- **Dateien:** `Transfer.Pool*.cs`, `Transfer.Market*.cs`, `GameState.*Residue.cs`, `OriginalExport.Squads.cs`; für #1382 die Datei der
  belegten Ursache, vorher in den PR schreiben. Nicht die Dateien von `saisonschleife`.
- **Abnahme:** FILE84 Tag 4 und 5 je 0 Felder bis auf die Ausnahmen aus R33-E4 = B, Tag 6 ebenso oder Issue mit belegter Ursache; FILE52
  weiter 0; Mehrsaisonprobe (Markt).

### Spur `wm-kader` – WM-Kader des Bundestrainers (#1390, #1394, #1391, #1392)

- **Teile:** 1. #1390 Ausländer aus Pool +0x13, #1394 Kandidaten nur bis Poolplatz 0xB3. 2. #1391 Kondition, Technik und Form aus den
  Poolwerten: Beleg em.exe (0x3C6DC, 0x3C71F, 0x3C762) und das vorhandene Originalbild der Liste zum Stand TAG07
  (`file80-weltkugel/zweite-saison/auto/wmkader_vorher.png`, `wmkader_auto.png`), keine neue Aufnahme nötig.
  3. #1392 nach dem Mitschnitt des WM-Tags – Grenze nach R34-D1.
- **Dateien:** `CupsNational*.cs`, `OriginalImport.cs`/`OriginalImport.National.cs`, `Player.Identity.cs`, für #1392 zusätzlich
  `CupsWorld.cs`/`MatchEngine.National.cs`, `Screens/Competitions/NationalSquadScreen.cs`, Tests dazu.
- **Abnahme:** Kandidatenliste in allen 114 Ständen des Reviews gleich dem Original (Zahl im PR); PURVES nach „auto“ im Kader; Rundreise
  weiter 0; AUTO08 0 Felder oder Issue mit belegter Ursache; Mehrsaisonprobe Modus 1.

### Spur `p3-reste-34` – gesammelte P3 (#1350, #1361)

- **Inhalt:** #1350 Datumszeile beim Import abtrennen und beim Export voranstellen. Aus dem Gesamtreview Runde 33: P3-1 Abbruch auch bei
  Fehlern in `ScreenHost.Draw`, P3-2 `TransferScreen.Confirm` löst den Spieler nach einem Rücksprung neu auf (andere Bildschirme mit
  gehaltenen Verweisen mitprüfen), Tests zu beiden. Abdruck-Chroniken in `GameModeTests`/`JugendTeamsTests` auf die heutige Begründung
  kürzen (`AGENTS.md` 2.8).
- **Dateien:** `OriginalImport.Messages.cs`, Nachrichtenteil des Exports, `UI/Screen.cs`, `TransferScreen.cs` und belegte weitere
  Bildschirme, Tests dazu.
- **Abnahme:** je Punkt rot → grün; Rundreise der Nachrichten bytegleich; Liste der geprüften Bildschirme mit Ergebnis im PR.

### Spur `p5-schnitt` – Ordner und Dateien (Welle 2, nach Merge der ganzen Welle 1)

- **Modulkarte (Ordner unter `src/EishockeyManager.Core/`, Zahl der Dateien auf `aa3787e`):**

  | Ordner | Dateien | Inhalt (heutige Dateinamen) |
  |---|---:|---|
  | `Ablauf` | 11 | `GameState`, `.DailyRun`, `.HotSeat`, `.Integration`, `.MainMenu`, `.Manager`, `.MatchDayFields`, `.Watch`, `Manager.Season`, `ClubIdentity`, `GameOptions` |
  | `Saison` | 15 | `SeasonFlow*`, `SeasonDismissal`, `SeasonRecord`, `GameState.SeasonEnd*`, `GameState.AddManager*`, `NewGame`, `GameSetup` |
  | `Spiel` | 30 | `MatchEngine*`, `MatchGate`, `LiveClock` |
  | `Kader` | 29 | `Squad*`, `Player*` (ohne `OfferResidue`), `Club.LineEnergy`, `GameState.TacticsLeft`, `GameState.TeamForm` |
  | `Transfer` | 18 | `Transfer*` (ohne `MarketResidue`) |
  | `Finanzen` | 16 | `Finance*`, `ManagerFinance.LastIncome`, `StadiumStatistics`, `GameState.CompareStockDay` |
  | `Wettbewerbe` | 14 | `Cups`, `Cups.*`, `CupsDeb*`, `CupsEurope`, `CupsGroup`, `Playoffs`, `Season`, `MeetingHistory`, `MatchDayTables`, `GameState.DebCupReached`, `.Spielplan`, `.TableBackup` |
  | `Nationalmannschaft` | 17 | `CupsNational*`, `CupsWorld`, `GameState.NationSlots`, `.NationalPowerPlay`, `.WorldCupSquad` |
  | `Statistik` | 4 | `Statistics*` |
  | `Originalstand` | 47 | `OriginalImport*`, `OriginalExport*`, `*Residue`, `Highscore`, `Manager.HokFields`, `GameState.LoadQuirk`, `.HighscoreKey`, `.HistoryEmpty`, `.RecordOpponentFill`, `.VacantGoals`, `.WorldCupRow` |
  | `Spielstand` | 7 | `SaveGame*`, `GameSession*` |
  | `Zufall` | 6 | `Rng*`, `DayCounter` |

- **Teile:** 1. Dateien verschieben (`git mv`, nur Pfade), die drei Tests und Doku-Verweise mit Pfad anpassen; `BookRouteTests` und
  `SpielkernQuellenTests` müssen nach dem Umzug weiter dieselben Dateien erfassen (Zahl vorher und nachher). 2. Splitterdateien unter 60
  Zeilen mit der fachlich zugehörigen Datei zusammenlegen; Ergebnis höchstens 600 Zeilen, fachlicher Name; getrennt bleibt, was keinen
  Partner hat (Liste im PR). 3. Dateien über 600 Zeilen teilen, wo eine fachliche Naht besteht, sonst begründen. 4. Test „jede Core-Datei
  liegt in genau einem Modulordner“ (Soll = Ist); `AGENTS.md` §2.5 und §4 (Ort neuer Dateien, Dateigrenzen je Modul).
- **Nicht dabei:** Namensräume, Bezeichner, Ordner der Tests, UI, Formats.
- **Abnahme:** feste Abnahme P5 samt Strukturvergleich ohne Unterschied (statische Konstruktoren einzeln begründet); `git log --follow`
  findet die Geschichte verschobener Dateien (Stichprobe je Ordner).

### Spur `p5-aktionen` – Aktionskatalog je Modul (Welle 3, R34-D3)

- **Teile:** 1. Form des Katalogs in `GameActions` festlegen (`Ablauf`/`Spielstand`) und an Kader und Transfer umsetzen;
  `analyse/p8-muster.md` nachziehen. 2. Finanzen, Stadion, Sponsoren, Posteingang, Jugend. 3. Nationalmannschaft, Live-Eingriffe, Optionen, Saisonende, Rest.
- **Regeln:** eine Aktion im Katalog = eine Transaktion wie heute; Prüfungen und Texte wandern nicht zwischen UI und Kern; Verweise auf
  Spieler und Vereine werden in der Aktion am aktuellen Stand aufgelöst.
- **Dateien:** je Modulordner eine Katalogdatei, die 22 UI-Dateien mit `actions.Do`, Tests dazu.
- **Abnahme:** feste Abnahme P5 (Laufvergleich); Test zählt `Do` mit Lambda in der UI: 0; jede Katalogaktion hat einen Test über die Session
  (Test vergleicht Zahl der Aktionen mit Zahl der Tests); mehrteilige Aktionen mit Rücksprung bei Fehler.

### Spur `p5-sperre` – Schreibwege schließen (Welle 4)

- **Teile:** 1. Mutierende Methoden, die 9 offenen Setter aus `SperreTests` und `Do` `internal`; Werkzeugzugang bleibt bei `UI.Tests` und
  `emtool`. 2. Öffentliche Listen, Zuordnungen und Arrays nur lesend (Ausnahme Spielvorbereitung `GameSetup`, einzeln benannt); Schema 75,
  falls sich Feldtypen ändern. 3. Abhängigkeitstest: Zugriffe auf private Mitglieder anderer Module je Modulpaar, Zahlen als Obergrenze im
  Test. 4. Neue P3 der Runde.
- **Dateien:** `Core` (Sichtbarkeit, Rückgabetypen), `tests/**/Architektur/**`, `Tools` und Tests nur für Aufrufe.
- **Abnahme:** feste Abnahme P5 – bei neuem Schema `tag.ems` bis auf Schemanummer und benannte Felder gleich; `SperreTests` um Methoden und
  Listen erweitert, `Allowed` leer; Gegenprobe: Aufruf einer gesperrten Methode aus der UI baut nicht; alle drei Läufe von
  `tools/pruefen.sh`.

### Zurückgestellt (Entscheidung Nutzer bzw. fehlende Grundlage)

- R8-A01 (Spielstände aus Spurbranches laden nicht): Spurbranches sind keine Ausgabestände.

### Vormerkungen

- **DOSBox-Aufnahme `runde-22`:** erledigt bzw. ersetzt durch die lokalen DOSBox-Sessions der Runde 30 (A625, A706 belegt;
  A095 im Original nicht herstellbar, bleibt D).
- **Vor v1.0 (R20-D3-Zusatz):** Abweichungsliste vorgelegt und entschieden (24.11.2026, Runde 24).
- **Letzter Schritt vor v1.0 (Nutzer 17.11.2026, #936):** Aufräumen (Runde 27), Abschlussprüfung (Runde 28) und deren Fixes
  (Runde 29) erledigt; Testversion 0.9 veröffentlicht. Nach R30-D5 = A: Testversion 0.91 in Runde 35, v1.0 danach.
- **Testlücke Gesamtreview #848:** Speichern/Laden mitten in einer angehaltenen Live-Paarung (über die Oberfläche nicht
  erreichbar; prüfen, sobald ein Speicherweg im Live-Spiel dazukommt).
- **Runde 35 (Nutzer 11.12.2026):** #1196 (Europapokal-Symbol am Saisonende), #1247 („und tschüß“, E5 = C), #1248 („.“/„..“
  beim Laden/Sichern, E6 = D).
  Zusätzlich eigene RE-Spur „Zweigabdeckung von em.exe“ (#1276, Nutzer 12.12.2026; Abdeckung je Zweig statt je Funktion, Opus 5.6).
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
