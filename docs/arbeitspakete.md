# Arbeitspakete

Die Portierung ist in Pakete aufgeteilt, die parallel in eigenen Chats bearbeitet werden können.
Jedes Paket hat einen Branch `paket/<name>`, eigene Dateien und klare Abnahmekriterien.
Regeln und Einrichtung: [AGENTS.md](../AGENTS.md). Den Status pflegt jedes Paket nur in seinem eigenen Abschnitt.
Abgeschlossene Runden stehen in [archiv/](archiv/) und müssen beim Einstieg nicht gelesen werden.

**Koordination:** Die Leitstelle verteilt Pakete, prüft und mergt Pull Requests und pflegt Fahrplan und Doku
(Rollen: [prozess/zusammenarbeit.md](prozess/zusammenarbeit.md)).

## Aktuelle Runde: Runde 34 – Code nach Fachlichkeit schneiden P5 (Plan, Entscheidungen und Go 22.12.2026)

Runde 33 abgeschlossen am 22.12.2026: [archiv/runde-33.md](archiv/runde-33.md). Auftrag:
[analyse/openem-uebernahme.md](analyse/openem-uebernahme.md) P5 (R30-D5 = A: Runde 34 P5), dazu die Sperre der mutierenden Methoden
und `IReadOnlyList` (R33-E5 = D, Varianten in #1386).

**Inhalt:** Hauptthema ist P5. Welle 1 räumt davor Restbefunde auf (Umfang R34-D1) und stellt den automatischen Nachweis „Verhalten
unverändert“ bereit. Der Umbau P5 beginnt erst, wenn die Codespuren der Welle 1 gemergt sind, und läuft dann
allein; sein Konzept entsteht schon in Welle 1.

**Ausgangslage (Base `main` `aa3787e`):**

- `src/EishockeyManager.Core`: 214 Dateien, rund 37.000 Zeilen, **ein** Ordner, **ein** Namensraum. `GameState` ist auf 119 Dateien
  verteilt (126 Deklarationen); 76 Dateien haben weniger als 60 Zeilen, die größte (`Transfer.Pool.cs`) 1.025.
- `partial`-Teile einer Klasse müssen im selben Namensraum liegen. Unter-Namensräume je Modul gehen deshalb erst, wenn der Zustand aus
  `GameState` herausgelöst ist (R34-D2 C/D).
- Spielstandformat: Felder werden nach Namen sortiert, Typnamen ohne Namensraum geschrieben (`SaveGame.Fields`, `TypeName`). Verschieben
  und Zusammenlegen ändert `*.ems` nicht; geänderte Feldtypen oder -namen ändern das Schema (74 → 75, bis v1.0 erlaubt).
- Risiko beim Zusammenlegen: Statische Felder mit Anfangswert stehen bei mehreren `partial`-Typen (darunter `GameState`) in verschiedenen
  Dateien; ihre Reihenfolge hängt an der Dateireihenfolge.
- Drei Tests lesen Core-Quelltext über Dateinamen (`OriginalImportFieldMapTests`, `BookRouteTests`, `SpielkernQuellenTests`).
- Sperre: 66 Fundstellen `actions.Do` in 22 UI-Dateien; 30 öffentliche Listen/Zuordnungen und 17 öffentliche Arrays im Kern
  (Textsuche, `p5-sperre` zählt über die Typen nach).

**Regeln der Runde:** wie Runde 33 (Base = aktueller `main` beim Start, ein Branch `paket/<spur>`, ein PR, Teile als Commits, höchstens
**fünf** Fortsetzungen (R34-D4, ersetzt in dieser Runde „3“ aus `vorlagen/spur-start.md`: „n von 5“, erschöpft bei n = 5),
Prüfpunkt der Leitstelle nach Fortsetzung 2 bleibt, keine geplanten Aufgaben aus Läufen, R15-E2 = C, R21-D2 = A, Belege nach
`prozess/zusammenarbeit.md` §5 Punkt 7, Mitschnitt schlägt Lesart, kein Code aus OpenEM, keine Originaldaten oder Bilder im Code-Repo,
kein `markerliste.py --write`; Schemawechsel nacheinander mergen). Zusätzlich:

- **Welle 1 darf Verhalten ändern** (Richtung Original, je Befund roter Test), **die P5-Wellen danach nicht.** Dort gilt die feste
  Abnahme P5: `nachweis-umbau` meldet gegen die Base der Spur im **vollen** Vergleich keinen Unterschied (`tag.ems` bytegleich, ohne
  `--schemaunabhaengig`; R34-E1, F4 B), `--schnell` grün. Schema und Abdrücke ändern sich nicht; einzige
  mögliche Ausnahme ist ein eigener Commit in `p5-sperre` (dort geregelt).
- Neue Befunde während P5 werden Issues und nicht im Umbau behoben; P0/P1 sofort an die Leitstelle.
- Verschieben, Zusammenlegen und inhaltliche Änderung stehen nie im selben Commit.

**Entscheidungen** (Problem, Möglichkeiten, Empfehlung; Nutzer 22.12.2026):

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
  - **Entscheidung Nutzer 22.12.2026: B.**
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
  - **Entscheidung Nutzer 22.12.2026: D** (abweichend von der Empfehlung)**.**
- **R34-D3 – Sperre der mutierenden Methoden.** Die Aktionen der Oberfläche sind Lambdas in der UI-Assembly; `internal`-Methoden wären
  dort nicht aufrufbar (#1386).
  - A) **Aktionskatalog im Kern, je Modul:** benannte Aktionen (z. B. `actions.Transfer.Offer(…)`), danach Methoden, die 9 offenen Setter
    und `Do` selbst `internal`; Listen als `IReadOnlyList`. + der Compiler erzwingt alles; − alle 66 Fundstellen werden umgebaut.
  - B) **Methoden öffentlich, Architekturtest über Hilfsmethoden hinweg** (IL-Analyse). + kein Umbau; − heuristisch, kein Compilerfehler.
  - C) **Markierung `[Mutates]`** und Test der Zeichen- und Öffnenwege. + genau; − rund 100 Methoden von Hand markieren und pflegen.
  - D) **Stand belassen.** + keine Arbeit; − die Regel bleibt für Methoden Konvention.
  - **Empfehlung A:** Der Katalog ist zugleich die Schnittstelle aus R34-D2 B.
  - **Entscheidung Nutzer 22.12.2026: A.**
- **R34-D4 – Ablauf von P5.** Fast jede Kerndatei wird bewegt; parallele Spuren träfen dieselben Dateien.
  - A) **Drei Spuren nacheinander:** `p5-schnitt` (Ordner, Zusammenlegen), `p5-aktionen` (Katalog, UI), `p5-sperre` (`internal`, Listen,
    Abhängigkeitstest). Die Modulkarte steht im Plan. + je Spur ein klarer Nachweis, keine Konflikte; − drei Reviews nacheinander.
  - B) **Vorher eigene Konzeptspur** mit weiterer Entscheidungsrunde. + mehr Untersuchung; − kostet eine Welle, die
    Fragen stehen schon hier.
  - C) **Je Modul eine Spur, parallel.** + kürzer; − Konflikte in `GameState` und in den gemeinsamen Tests.
  - D) **Eine Spur für alles.** + keine Übergaben; − drei Fortsetzungen reichen kaum, ein Review über alles.
  - **Empfehlung A.**
  - **Entscheidung Nutzer 22.12.2026: B, höchstens fünf Fortsetzungen je Spur** (abweichend von der Empfehlung)**.**
- **R34-D5 – Gesamtreview am Rundenende.**
  - A) **Risikoorientiert** über die ganze Runde (`prozess/anhang.md` C). + breit; − P5 ist schon maschinell nachgewiesen.
  - B) **Eng:** Verhaltensänderungen aus Welle 1 (Saisonschleife, Import, WM-Kader), Aktionskatalog (gleiche Wirkung, Rücksprung),
    Laden/Speichern. + dort, wo Fehler wahrscheinlich sind; − der reine Dateischnitt bleibt ungeprüft.
  - C) **Keins**, erst in Runde 35 vor 0.91. + spart einen Lauf; − Fehler aus zwei Runden vermischen sich.
  - **Empfehlung B**, durch ChatGPT GPT-6.2 Sol (Verhalten über viele Dateien vergleichen).
  - **Entscheidung Nutzer 22.12.2026: B.**
- **R34-E1 – Module als eigene Klassen** (Varianten und Belege: [analyse/p5-module.md](analyse/p5-module.md)). **Entscheidung Nutzer
  22.12.2026:**
  - **E1-1 = A:** Modulklasse mit eigenem Zustand und Rückverweis auf den Rahmen (F1 A), Tagesablauf ausgeschrieben im Rahmen (F3 A),
    Spielstand flach, Schema bleibt (F4 B), ein Namensraum (F5 A), alle Aufrufer umstellen, keine Weiterleitungen (F6 A), Katalog
    `actions.<Modul>.<Aktion>` (F8 A).
  - **E1-2 = E:** `Club`, `Manager`, `Player` bleiben beim Umzug ganz (F2 A); am Ende der Runde private Setter für `Manager` und `Club`
    (F2 D) in `p5-sperre`; `Player` nach Runde 34.
  - **E1-3 = D:** Import und Export bleiben während des Umbaus zusammen, danach je Modul aufgeteilt in der eigenen Spur `p5-original`.
  - **E1-4 = E:** vier Modulspuren nacheinander, dann `p5-aktionen`, dann `p5-sperre`.
  - **Festlegung der Leitstelle:** Es gibt auch vor `p5-original` keine Klasse `Original`; die Teile und ihre 26 Felder bleiben so lange
    in `GameState` (sonst änderten sich 841 Stellen zweimal).
- **Fehler des Originals in `saisonschleife` und `wm-kader`** (Nutzer 22.12.2026, je `[ABWEICHUNG]` nach `AGENTS.md` 2.9): **O1 = A** –
  Vermerke am richtigen Spieler bei der Rückkehr zu einem Manager ≠ 0 (0x2764B/0x27665). **O2 = A** – überschriebener Schleifenzähler im
  Listenwechsel (0x49683–0x496B5) im Spiel korrigiert, das Originalverhalten nur als Vergleichsschalter für Verlauf und Tests, keine
  Einstellung im Spiel. **O3 = A** – ein Klick in die leere letzte Zeile der WM-Liste bewirkt nichts
  (0x3C93C). `wm-kader` umfasst zusätzlich #1415 (K.-o.-Termine in Modus 1).

**Folge:** Welle 1 parallel, darin `p5-konzept` (nur Doku). Merge nach Fertigstellung, `saisonschleife` als letzte Codespur (ändert die
meisten Abdrücke). Bis die Mitschnitte im Referenz-Repo liegen, arbeiten `verlauf-rest` und `wm-kader` an den übrigen Befunden.
Fehlt ein Mitschnitt noch, wenn die übrigen Teile einer Spur fertig sind, wird sie ohne #1382 bzw. #1392 gemergt; der Rest geht mit
Hinweis im Issue nach Runde 35, oder die Leitstelle legt ihn als kleine Folgespur vor Welle 2 an, falls der Mitschnitt rechtzeitig kommt.
Welle 2 startet nach dem Merge aller Spuren der Welle 1. Ab dann läuft immer nur **eine** P5-Spur; solange ändert keine andere Spur
`src/**` oder `tests/**`. **Go Nutzer 22.12.2026** für Plan, alle Läufe und Folgeläufe (Fortsetzungen, Fixläufe, Reviews) als geplante
Aufgaben, Modelle wie in der Tabelle; Start nach Merge des Plans.

**Umfang (R34-D2 = D):** Acht Module werden eigene Klassen; `Ablauf`, `Spielstand` und `Zufall` bekommen keine Modulklasse, `Originalstand`
wird auf die Module verteilt. `main` ist nach jeder Spur vollständig und ausgabefähig; ein Abbruch ist nach jeder Spur möglich. **Nach
Runde 34 folgen:** private Setter für `Player` (155 Stellen), die 11 statischen Felder, Unter-Namensräume, eigene Projekte je Modul.

| Spur | Welle | Inhalt | Modell | Grund |
|---|---|---|---|---|
| `nachweis-umbau` | 1 | Werkzeug „Verhalten unverändert“ | Opus 5.6, Erstreview Opus 5.6 | trägt die Abnahme von P5, falsches Grün wäre teuer |
| `p5-konzept` | 1 | Module als Klassen: Inventur, Varianten, Spurschnitt (nur Doku) | Opus 5.6, Erstreview Opus 5.6 | Architekturentscheidung für den ganzen Kern |
| `dosbox-mitschnitt` | 1 | Mitschnitte FILE84 und Modus 1 (lokal) | Opus 5.6, Review Sonnet 5.6 | Original bedienen; Review prüft Vollständigkeit und Bericht |
| `saisonschleife` | 1 | #1379 | Opus 5.6, Erstreview Opus 5.6 | Disassembly, Saisonwechsel, Zufallsfolge |
| `verlauf-rest` | 1 | #1380, #1381, #1382 | Opus 5.6, Erstreview Opus 5.6 | Disassembly, Transfermarkt |
| `wm-kader` | 1 | #1390 mit #1394, #1391, #1392 | Opus 5.6, Erstreview Opus 5.6 | Import, Spielregel |
| `p3-reste-34` | 1 | #1350, Rest #1361 | Opus 5.6, Erstreview Opus 5.6 | Session-Fehlerpfade, Import/Export |
| `p5-schnitt` | 2 | Ordner, Zusammenlegen | Sonnet 5.6, Erstreview Opus 5.6 | mechanisch, maschinell nachgewiesen |
| `p5-module-1` | 3 | Werkzeug, `GameModule`, flaches Format; Statistik, Spiel, Kader, Transfer | Opus 5.6, Erstreview Opus 5.6 | Zustand, Spielstandformat, Werkzeug für alle Modulspuren |
| `p5-module-2` | 4 | Finanzen, Wettbewerbe, Nationalmannschaft | Opus 5.6, Erstreview Opus 5.6 | Zustand, zwölf umziehende Felder |
| `p5-module-3` | 5 | Saison | Opus 5.6, Erstreview Opus 5.6 | meiste betroffene Dateien (381) |
| `p5-original` | 6 | Import und Export je Modul | Opus 5.6, Erstreview Opus 5.6 | elf Methoden von Hand teilen, HOK-Format |
| `p5-aktionen` | 7 | Aktionskatalog je Modul, UI umstellen | Opus 5.6, Erstreview Opus 5.6 | Schnittstelle, Transaktionen |
| `p5-sperre` | 8 | `internal`, private Setter, `IReadOnlyList`, Abhängigkeitstest, neue P3 | Opus 5.6, Erstreview Opus 5.6 | Sichtbarkeit im ganzen Kern, Architekturtests |

Plan-Review Sonnet 5.6 (reiner Doku-PR).

### Spur `nachweis-umbau` – automatischer Nachweis „Verhalten unverändert“

- **Ziel:** ein Befehl unter Linux, der zwei Stände (Base, Head) baut, vergleicht und bei jedem Unterschied mit Fehler endet.
- **Teile:** 1. **Laufvergleich:** Verlauf FILE52 Tag 1–8 und FILE84 Tag 1–6 (Modus einzeln, `tag.ems` und `zuege.txt` bytegleich),
  Rundreise je Ausgangsstand, alle Bildschirmfoto-Abläufe (Uhrzeitzeile und Temp-Pfad als benannte Ausnahme, Zahl der Abläufe und Bilder
  Soll = Ist), `SaveGame.SchemaDescription()`. Dazu ein **schemaunabhängiger** Vergleich für Spuren, die Zustand umziehen: Zugprotokoll,
  exportierte HOK und Bilder gleich, `tag.ems` nicht gewertet (eigener Schalter, im Ergebnis genannt). 2. **Strukturvergleich für
  reines Verschieben:** Typen, Mitglieder, Sichtbarkeit und
  IL-Rümpfe der Core-Assembly beider Stände gleich, unabhängig von Dateizuordnung und Mitgliederreihenfolge; Unterschiede in statischen
  Konstruktoren einzeln ausgeben. 3. **Gegenproben:** eine geänderte Konstante, ein zusätzlicher Zufallszug, ein vertauschter
  statischer Anfangswert und ein verschobener Bildpunkt müssen je rot werden; ein unveränderter Stand grün.
- **Dateien:** `tools/umbau-nachweis/**` (neu), `Scenarios/Verlauf.cs` nur falls nötig. Kein `src/**` sonst, nicht `tools/pruefen.sh`.
- **Abnahme:** Gegenproben im PR, Laufzeit genannt.
- **Status (23.12.2026):** gemergt (#1401). Aufruf und Grenzen: `tools/umbau-nachweis/README.md`. Für `p5-schnitt`:
  Umzug ändert die Folge von Feld-Anfangswerten in Konstruktoren (Probe: 12 Einträge); jede wird gemeldet und braucht eine Begründung
  (`--begruendet`).

### Spur `p5-konzept` – Module als eigene Klassen entwerfen (nur Doku, R34-D2 = D, D4 = B)

- **Ziel:** Entscheidungsvorlage R34-E1, Bericht `docs/analyse/p5-module.md` und `.csv` (neu). Grundlage: Modulkarte in `p5-schnitt`.
- **Teile:** 1. **Inventur:** jedes Feld und jede Methode von `GameState`, `Club`, `Manager`, `Player` und der übrigen `partial`-Typen mit
  Modul, dazu Zugriffe je Modulpaar (lesend, schreibend) aus dem IL der Core-Assembly, nicht per Textsuche; Zyklen, Aufrufer in UI,
  Tools und Tests je Modul. 2. **Varianten (je Frage 3–5, Vor-/Nachteile, Empfehlung):** Form einer Modulklasse (eigener Zustand,
  Bezug auf andere Module), Aufteilung von `Club`/`Manager`/`Player`, Reihenfolge im Tageslauf und beim Zufall, Aufbau des
  Spielstands samt Vorbereitung auf P7, Namensräume, Umstellung der Tests, Form des Aktionskatalogs (R34-D3 = A). 3. **Probe:** ein
  kleines Modul auf einem Wegwerf-Branch herauslösen, Aufwand messen (Dateien, Aufrufer, Tests), nicht mergen. 4. **Spurschnitt:**
  Reihenfolge der Module, Dateigrenzen, Modell, Abnahme, was in Runde 34 geht und was folgt; ob `p5-aktionen` vor, mit oder nach den
  Modulen läuft; welche Abdrücke am Spielstandformat hängen und wie deren Gleichheit nachgewiesen wird.
- **Dateien:** nur die zwei Berichtsdateien. Kein `src/**`, keine Tests.
- **Abnahme:** Summe der Inventur = Zahl der Mitglieder in der Assembly (Skript und Zählregel im Bericht); jede Empfehlung mit Zahl aus
  Inventur oder Probe; Bericht höchstens 250 Zeilen ohne CSV.
- **Status (23.12.2026):** gemergt (#1402), Entscheidungen siehe R34-E1.

### Spur `dosbox-mitschnitt` – Mitschnitte für #1382 und #1392 (lokal JK-NUC6CAY)

- **Teile:** 1. FILE84: rand/lrandom-Mitschnitt für Tag 3, 4, 5 und 6 (Tag 1 und 2 liegen vor); Tag 6 hat Vorrang. 2. Modus „nur
  Weltkugel“ (`file80-weltkugel`): WM-Tag TAG07 → „auto“ → `AUTO08` zuerst, dann alle übrigen Tage des Verlaufs ohne Mitschnitt. 3. `felder`
  prüft Adressen vorab (#1361, dosbox-weltkugel P3-3).
- **Dateien:** `tools/dosbox/**`, `docs/analyse/dosbox-verlauf.md`. Daten nur im Referenz-Repo (`original/spielstaende/verlauf/…`, Branch
  `daten/dosbox-mitschnitt`, selbst ablegen und mergen). Kein `src/**`.
- **Abnahme:** je Tag Stand nach dem Mitschnitt inhaltlich gleich dem abgelegten Stand; Liste Soll/Ist der Tage; Kommentar in #1382
  und #1392 mit dem Pfad, sobald der jeweilige Teil liegt (nicht erst am Ende).
- **Status (23.12.2026):** gemergt (#1400). 14 von 14 Tagen mitgeschnitten, alle Stände bytegleich; Liste und Befunde in
  `docs/analyse/dosbox-verlauf.md`, Daten kaaasi/eishockey-manager-referenz#64 bis #67.
- **Kurzaufruf (lokal, Opus 5.6, nach Merge des Plans):**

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
  `Player.Contract.cs`, `FinanceYouth.cs`, `Season.cs`/`GameState.HotSeat.cs`/`GameState.Spielplan.cs` nur für die Ursachen 3 und 4, `Transfer.Pool.cs` nur
  `StartPoolSeason`/`AgeLostPlayers`, `Transfer.cs` nur `StartSeason`, `GameState.Integration.cs` minimal (gemeinsame Datei), Tests dazu.
  Übriges in `Transfer.Pool*.cs` gehört `verlauf-rest`; die Spur wird nach `verlauf-rest` gemergt und rebaset. Ihr gehören auch die
  Abdruck-Chroniken in `GameModeTests`/`JugendTeamsTests` (#1361): auf die heutige Begründung kürzen (`AGENTS.md` 2.8).
- **Abnahme:** rand nach Tag 1 `0x0311BF45`, lrandom unverändert gleich; Felder Tag 1 von 1.015 auf 0 bis auf die Ausnahmen aus R33-E4 = B,
  jeder Rest mit Issue; FILE84 Tag 2–6 je Tag nicht mehr Felder als auf der Base; FILE52 Tag 1–8 weiter 0; Mehrsaisonprobe passiv und aktiv; geänderte Abdrücke je Testdatei begründet.
- **Status (23.12.2026):** gemergt (#1406). Tag 1 rand/lrandom gleich (mit Vergleichsschalter für die
  Ausnahme R33-E4 = B), Felder 1.015 → 62, Tag 3–6 0, Reste #1407–#1411; Schema 76. Listenwechsel behält den Durchgangszähler
  (Fehler des Originals behoben).

### Spur `verlauf-rest` – Verlauf FILE84 Tag 4–6 (#1380, #1381, #1382)

- **Teile:** 1. #1381 Marktnachschub (Wahl des Poolspielers, Platz in Satz 4) aus em.exe, roter Test TAG04 → TAG05. 2. #1380 Schreiber von
  Platz 29 +0x0A suchen, dann nachbilden oder als Rest im Export führen. 3. #1382 nach dem Mitschnitt Tag 6: erste abweichende Zugstelle
  bestimmen, dann beheben – Grenze nach R34-D1.
- **Dateien:** `Transfer.Pool*.cs`, `Transfer.Market*.cs`, `GameState.*Residue.cs`, `OriginalExport.Squads.cs`, in `Transfer.Pool.cs` nicht
  `StartPoolSeason`/`AgeLostPlayers` (gehört `saisonschleife`); für #1382 die Datei der
  belegten Ursache, vorher in den PR schreiben. Nicht die Dateien von `saisonschleife`.
- **Abnahme:** FILE84 Tag 4 und 5 je 0 Felder bis auf die Ausnahmen aus R33-E4 = B, Tag 6 ebenso oder Issue mit belegter Ursache; FILE52
  weiter 0; Mehrsaisonprobe (Markt).
- **Status (23.12.2026):** gemergt (#1403): FILE84 Tag 4, 5 und 6 je 1 Feld (Werbebewertung, R33-E4 = B), rand/lrandom Tag 6 gleich dem
  Original, FILE52 Tag 1–8 je 0 Felder.

### Spur `wm-kader` – WM-Kader des Bundestrainers (#1390, #1394, #1391, #1392)

- **Teile:** 1. #1390 Ausländer aus Pool +0x13, #1394 Kandidaten nur bis Poolplatz 0xB3. 2. #1391 Kondition, Technik und Form aus den
  Poolwerten: Beleg em.exe (0x3C6DC, 0x3C71F, 0x3C762) und das vorhandene Originalbild der Liste zum Stand TAG07
  (`file80-weltkugel/zweite-saison/auto/wmkader_vorher.png`, `wmkader_auto.png`), keine neue Aufnahme nötig.
  3. #1392 nach dem Mitschnitt des WM-Tags – Grenze nach R34-D1.
- **Dateien:** `CupsNational*.cs`, `OriginalImport.cs`/`OriginalImport.National.cs`, `Player.Identity.cs`, für #1392 zusätzlich
  `CupsWorld.cs`/`MatchEngine.National.cs`, `Screens/Competitions/NationalSquadScreen.cs`, Tests dazu.
- **Abnahme:** Kandidatenliste in allen 114 Ständen des Reviews gleich dem Original (Zahl im PR); PURVES nach „auto“ im Kader; Rundreise
  weiter 0; AUTO08 0 Felder oder Issue mit belegter Ursache; Mehrsaisonprobe Modus 1.
- **Status (23.12.2026):** gemergt (#1404). Liste und „auto“ an
  123 Ständen (die 114 des Reviews enthalten) gleich dem Original; AUTO08, Gruppen- und K.-o.-Termine bis auf das Konto von Satz 5 (kein
  Etat beim Laden) feldgleich, die K.-o.-Termine mit der Einstellung „Ganzer Tag“.

### Spur `weltkugel-saison` – Saisonwechsel im Modus „nur Weltkugel“ (#1426)

- **Teile:** 1. Umverteilung 0x07C7E auch in diesem Modus (Beleg: Mitschnitt `file80-weltkugel/mitschnitt/tag07`), Marke berichtigen.
  2. Neue Namen (0x5ACA0/0x5AA34) aus dem Kader, dessen Name im Vereinssatz steht (Satz des Managers heißt „DEUTSCHLAND“). 3. Reste
  TAG06 → TAG07: Ursache bestimmen; beheben, wenn klein und belegt, sonst je Ursache ein Issue.
- **Dateien:** `GameState.Integration.cs` (minimal), `Transfer.cs`, `Transfer.Pool.cs`, `Transfer.PoolNames.cs`, weitere nur für eine
  belegte Ursache aus Teil 3 mit Begründung im PR; Tests dazu; in `docs/arbeitspakete.md` der eigene Abschnitt und die Statuszeilen von
  `saisonschleife` (gemergt #1406) und `wm-kader` (gemergt #1404).
- **Abnahme:** je Punkt rot → grün; TAG06 → TAG07 höchstens 186 Felder (heute 773); TAG00 → TAG06, TAG07 → TAG10 und AUTO08 weiter je
  1 Feld; FILE52 Tag 1–8 je 0, FILE84 Tag 1–6 höchstens 212, 30, 23, 1, 1, 1; andere Modi unverändert (keine geänderten Abdrücke
  außerhalb Modus 1); Mehrsaisonprobe Modus 1 über mindestens vier Wechsel.
- **Modell:** Opus 5.6, Erstreview Opus 5.6.
- **Status (23.12.2026):** Teile 1–3 fertig, PR #1427 zum Review. TAG06 → TAG07: alle 17.982 Züge gleich, Felder 773 → 5 (Konto von Satz 5
  wie bisher, Reste ohne Wirkung im Spiel als P3-Issues); FILE84 Tag 1 212 → 206; Schema unverändert.
  Fixlauf nach dem Erstreview: WKS-01 (W4 = A) und die Entscheidungen W1 bis W3 = A umgesetzt (Ewige Tabelle, vergebene Poolnamen, Zähler neuer
  Spieler), Originalverhalten nur als Vergleichsschalter im Verlauf. Zweiter Fixlauf nach der Nachprüfung: WKS-02 behoben (Rückkehrer aus
  einem Computerkader behält seine Länderspiele); wartet auf die Delta-Prüfung der Leitstelle.

### Spur `p3-reste-34` – gesammelte P3 (#1350, #1361)

- **Inhalt:** #1350 Datumszeile beim Import abtrennen und beim Export voranstellen. Aus dem Gesamtreview Runde 33: P3-1 Abbruch auch bei
  Fehlern in `ScreenHost.Draw`, P3-2 `TransferScreen.Confirm` löst den Spieler nach einem Rücksprung neu auf (andere Bildschirme mit
  gehaltenen Verweisen mitprüfen), Tests zu beiden.
- **Dateien:** `OriginalImport.Messages.cs`, Nachrichtenteil des Exports, `UI/Screen.cs`, `TransferScreen.cs` und belegte weitere
  Bildschirme außer `NationalSquadScreen.cs` (gehört `wm-kader`; Befund dort melden), Tests dazu.
- **Abnahme:** je Punkt rot → grün; Rundreise der Nachrichten bytegleich; Liste der geprüften Bildschirme mit Ergebnis im PR.
- **Status (23.12.2026):** gemergt (#1405).

### Spur `p5-schnitt` – Ordner und Dateien (Welle 2)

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
  Beim Zusammenlegen und Teilen gilt: Keine Datei enthält `GameState`-Teile zweier Module; die zwölf Felder, die `Ablauf` verlassen
  ([p5-module.md](analyse/p5-module.md) 1.2), stehen danach in einer Datei ihres Zielmoduls (CSV, Spalte `Ziel`).
- **Dateien:** `Core/**` (nur Ort der Mitglieder), die drei Quelltexttests, der neue Test aus Teil 4, Doku mit Pfadverweisen.
- **Nicht dabei:** Namensräume, Bezeichner, Ordner der Tests, UI, Formats, Herauslösen von Klassen (Modulspuren).
- **Abnahme:** feste Abnahme P5 samt Strukturvergleich ohne Unterschied (statische Konstruktoren einzeln begründet); im PR eine Liste
  Datei → Modul gegen die CSV als Beleg für die Regeln aus Teil 3; `git log --follow`
  findet die Geschichte verschobener Dateien (Stichprobe je Ordner).
- **Status (23.12.2026):** Teile 1–4 fertig, PR #1433 zum Review. 222 → 165 Dateien in zwölf Modulordnern, keine über 600 Zeilen;
  Strukturvergleich ohne Unterschied (9 Reihenfolgen begründet). Dabei `umbau-nachweis` um die drei Spielstände des Ablaufs
  `wm-kader-original` ergänzt.
  Fixlauf 24.12.2026: P5S-01 bis P5S-03 behoben (Gegenproben 15 von 15, keine Verweise auf entfallene Dateien mehr); wartet auf
  die Delta-Prüfung der Leitstelle.

### Modulspuren `p5-module-1` bis `-3` und `p5-original` (Wellen 3 bis 6, nacheinander)

- **Ziel:** acht Modulklassen (Statistik, Spiel, Kader, Transfer, Finanzen, Wettbewerbe, Nationalmannschaft, Saison), erreichbar als
  `Statistics`, `Matches`, `Squads`, `Transfers`, `Finances`, `Cups`, `National`, `Seasons`; `GameState` bleibt Rahmen (Einrichtung,
  Tageslauf, Zufall). Grundlage ist [analyse/p5-module.md](analyse/p5-module.md), Abschnitte 1.2, 2 und 4.
- **Regeln:** Je Modul zwei Commits: erst nur die Ausgabe des Werkzeugs, dann die Änderungen von Hand. Das Review lässt das Werkzeug auf
  dem Vorgänger laufen, vergleicht mit dem ersten Commit und liest nur den zweiten. Rebase heißt: Werkzeug neu laufen lassen. Keine
  Umbenennung, keine Verhaltensänderung, kein neues Schema.
- **Gemeinsame Abnahme:** feste Abnahme P5 (voller Vergleich); Rundreise `*.ems` und HOK; Mehrsaisonprobe passiv und aktiv; Test
  „`GameState` hat kein Zustandsfeld eines herausgelösten Moduls“; Zahl der auf `internal` geöffneten Mitglieder im PR.

| Spur | Inhalt | Dateigrenzen | Abnahme zusätzlich |
|---|---|---|---|
| `p5-module-1` | Teil 1: Werkzeug nach Abschnitt 4.2 des Berichts (Abbruch vor dem Schreiben, Reflexion, Kommentarverweise), `GameModule`, flaches Format, gemeinsame Feldliste für `SaveGame` und `HokCompareSnapshot`. Teil 2: Statistik, Spiel, Kader, Transfer samt deren Felder aus 1.2 | Ordner dieser Module, `Ablauf` (nur umziehende Felder), `GameModule.cs`, `Spielstand`, `HokCompareSnapshot.cs`, `tools/umbau-modul/` (neu); Aufrufer in `src/**` und `tests/**` nur durch das Werkzeug und für dessen Meldungen; neue Tests zur Abnahme | Test: `GameModule` trägt nur den Rückverweis; doppelter Feldname bricht ab; Gegenproben zu 4.2 rot |
| `p5-module-2` | Finanzen, Wettbewerbe, Nationalmannschaft samt deren Felder aus 1.2 | Ordner dieser Module, `Ablauf` (nur umziehende Felder), `GameModule.cs`, `tools/umbau-modul/` (nur Fehler); Aufrufer wie oben | alle zwölf Felder aus 1.2 stehen in ihrem Modul |
| `p5-module-3` | Saison | Ordner `Saison` und `Ablauf`, `GameModule.cs`, `tools/umbau-modul/` (nur Fehler); Aufrufer wie oben | `GameState` hat nur Felder des Rahmens und die 26 des Originalstands |
| `p5-original` | 1. zehn Dateien und elf Methoden teilen, 2. Methoden und 24 der 26 Felder nach CSV in die Module umziehen (`LoadCounterOffset` und `_importedHighscoreKey` bleiben im Rahmen), 3. Mitglieder wieder schließen; das Werkzeug lernt den Umzug in bestehende Klassen | `Originalstand`, `GameModule.cs`, `tools/umbau-modul/`, Sichtbarkeit in allen Modulordnern; Aufrufer wie oben | `GameState` hat nur Felder des Rahmens; Zuordnung = CSV, Abweichungen begründet; 46 Mitglieder wieder `private`; HOK jedes Ausgangsstands nach Import und Export bytegleich zur Base |

**Status `p5-module-1` (24.12.2026):** Teile 1 und 2 fertig, Fixlauf zum Erstreview fertig (P5M1-01), PR #1435 zur Delta-Prüfung. `Statistics`, `Matches`, `Squads`, `Transfers` sind eigene
Klassen (127 Mitglieder, 24 auf `internal` geöffnet), Schema 76 und alle 28 Verlaufsläufe bytegleich. Werkzeug, Aufruf und Gegenproben:
`tools/umbau-modul/README.md`. Für `p5-module-2` und `-3`: sechs tote Kommentarverweise zuerst berichtigen (`Ablauf/GameState.Watch.cs` 19–20,
`Nationalmannschaft/CupsNational.AutoLineup.cs` 16 und 20), sonst bricht das Werkzeug ab; `Schedules` (`required`) braucht in `Wettbewerbe`
Handarbeit an zwei Objektinitialisierern.

**Status `p5-module-2` (24.12.2026):** fertig, PR #1438 zum Review. `Finances`, `Cups`, `National` sind eigene Klassen (292 Mitglieder, 61 auf
`internal` geöffnet); alle zwölf Felder aus 1.2 stehen in ihrem Modul. Schema 76 unverändert, alle 28 Verlaufsläufe bytegleich. Die toten
Kommentarverweise sind berichtigt, auch der für `Saison`; für `p5-module-3` bleiben dort vier Teilmethoden (`partial void On…`) von Hand.

**Status `p5-module-3` (24.12.2026):** fertig, PR #1440 zum Review. `Seasons` ist eine eigene Klasse (114 Mitglieder, 17 auf `internal`
geöffnet); `CurrentDay` und `Continue()` liegen jetzt in `Ablauf`, weil sie nach 1.2 im Rahmen bleiben. `GameState` hat nur noch die acht Felder des
Rahmens und die 26 des Originalstands (Test). Schema 76 unverändert, alle 28 Verlaufsläufe bytegleich. Hinweise für `p5-original` in der Übergabe.

**Status `p5-original` (24.12.2026):** fertig, PR #1444 zum Review. Import, Export und Restfelder stehen in den acht Modulklassen (158 Mitglieder
umgezogen, darunter 24 der 26 Felder; alle Ziele wie in der CSV), `GameState` hält nur noch zehn Felder des Rahmens (Test). 25 Mitglieder sind wieder
`private`. Schema 76 unverändert, alle 28 Verlaufsläufe und der Export aller Original-Spielstände bytegleich. Weitere 17 schließbare Mitglieder
für `p5-sperre` nennt `umbau-modul --schliessbar`.

### Spur `p5-aktionen` – Aktionskatalog je Modul (Welle 7, R34-D3 = A)

- **Form (R34-E1, F8 A):** je Modul eine kleine Struktur an `GameActions`, z. B. `actions.Transfers.Offer(player)`; jede Methode ist genau
  ein `Session.Do`.
- **Teile:** 1. Transfer und Kader (29 Aufrufe); `analyse/p8-muster.md` nachziehen. 2. Finanzen (11). 3. Nationalmannschaft, Ablauf,
  Saison, Wettbewerbe, Spiel (26).
- **Regeln:** eine Aktion im Katalog = eine Transaktion wie heute; Prüfungen und Texte wandern nicht zwischen UI und Kern; Verweise auf
  Spieler und Vereine werden in der Aktion am aktuellen Stand aufgelöst.
- **Dateien:** `Ablauf`/`Spielstand` für `GameActions`, je Modulordner eine Katalogdatei, die 22 UI-Dateien mit `actions.Do`, Tests dazu.
- **Abnahme:** feste Abnahme P5 (Laufvergleich); Test zählt `Do` mit Lambda in der UI: 0; jede Katalogaktion hat einen Test über die Session
  (Test vergleicht Zahl der Aktionen mit Zahl der Tests); mehrteilige Aktionen mit Rücksprung bei Fehler.

**Status (24.12.2026):** fertig, PR #1447 zum Review. Alle 66 Aufrufe von `Do` in 22 UI-Dateien laufen über 83 Aktionen in acht Katalogen
(`Transfers` 14, `Squads` 20, `Finances` 15, `National` 13, `Options` 8, `Seasons` 5, `Cups` 1, `Matches` 7), je Aktion ein Test; die Oberfläche
ruft `Do` nicht mehr auf (Test über das IL). Dazu P5O-01. Schema 76 unverändert. Für `p5-sperre`: `Do` an `GameActions` braucht nur noch
der Werkzeugzugang der Tests; die neun Setter aus `SperreTests` setzt die Oberfläche nicht mehr (nur Kern, Tests und `emtool`).

### Spur `p5-sperre` – Schreibwege schließen (Welle 8)

- **Teile:** 1. Mutierende Methoden, die 9 offenen Setter aus `SperreTests` und `Do` `internal`; Werkzeugzugang bleibt bei `UI.Tests` und
  `emtool`. 2. Öffentliche Listen, Zuordnungen und Arrays nur lesend (Ausnahme Spielvorbereitung `GameSetup`, einzeln benannt),
  möglichst ohne Schemawechsel (gleicher Feldname und Feldtyp, Lesesicht nach außen); sonst eigener Commit mit nächster Schemanummer. 3. Abhängigkeitstest: Zugriffe auf Mitglieder und Zustand anderer Module je Modulpaar,
  Obergrenze im Test ist die Messung auf der Base dieser Spur (im PR neben Bericht 1.3 stellen). 4. Private Setter für `Manager` und `Club`, Schreiben nur im `partial`-Teil des
  Besitzers (R34-E1, F2 D; `init` und `required` ausgenommen). 5. Von den Modulspuren geöffnete Mitglieder schließen, soweit kein anderes
  Modul sie braucht; `tools/umbau-modul/` entfernen. 6. Neue P3 der Runde, die kein Verhalten ändern (#1414); die übrigen bleiben Issues.
- **Dateien:** `Core` (Sichtbarkeit, Rückgabetypen, Schreibstellen auf `Manager` und `Club`), `tests/**/Architektur/**`,
  `tools/umbau-modul/`, `Tools` und Tests nur für Aufrufe und Schreibstellen.
- **Abnahme:** feste Abnahme P5; für einen Commit mit Schemawechsel `--schemaunabhaengig` und zusätzlich ein eigener Feldvergleich der `tag.ems`
  (alle Felder außer Schemanummer und benannten gleich, Skript im PR), weil das Werkzeug das nicht kann; `SperreTests` um Methoden und
  Listen erweitert, `Allowed` leer; kein Setter von `Manager` und `Club` von außen erreichbar (`init` ausgenommen);
  Gegenprobe: Aufruf einer gesperrten Methode aus der UI baut nicht; alle drei Läufe von `tools/pruefen.sh`.
- **Status (25.12.2026):** fertig, PR #1451, Erstreview „Nein“ (2× P2, 2× P3), Befunde P5S-01 bis P5S-04 behoben. Schema 76 unverändert.
  Rund 360 ändernde Methoden, die neun Setter und `Do` sind `internal`, sieben öffentliche Ausnahmen einzeln begründet
  (`SperreTests.AllowedWrites`); kein öffentliches Mitglied gibt eine veränderbare Sammlung heraus; Setter von `Manager` und `Club` privat;
  die Oberfläche wandelt keine Lesesicht zurück, in `GameSetup` schreibt nur `SetupScreen` (beides Test). Zugriffe zwischen Modulen 5.810 →
  5.743, davon schreibend 653 → 593 (`ModulzugriffeTests`). P5O-02 und die schließbaren Mitglieder erledigt, `tools/umbau-modul/` entfernt.
  Für Runde 35: `Player`, statische Felder, Unter-Namensräume; offen in #1414: P3-1 und P3-2 aus #1405, P5M1-03, P5A-01.

### Spur `fehlerbericht` – Fehler im Spiel melden `[REMAKE]` (#1441, parallel zu P5; Ausnahme Nutzer 24.12.2026)

- **Bedienung:** **F12** öffnet das Fenster auf jedem Bildschirm, auch in der Meldung „Spielordner fehlt“ (dann ohne Spielstand). Das Spiel hält an, solange es offen ist, auch das Live-Spiel. Text frei eintippen: **Enter** neue Zeile, Rücktaste, Umbruch, Rollen bei langem Text, Umlaute. **ESC** bricht ab, es bleibt keine Datei zurück. **Strg+Enter** sendet ab, danach kurze Meldung mit dem Ablageort. Beide Tasten stehen im Fenster. Leerer Text wird nicht gesendet. Keine KI, kein Netz.
- **Keine Wirkung auf das Spiel:** Öffnen, Tippen, Abbrechen und Absenden ändern weder Spielstand noch Zufall; keine Eingabe gelangt an den Bildschirm darunter, auch nicht die Taste, die schließt.
- **Ablage:** `Fehlerberichte/<JJJJ-MM-TT_HHMMSS>/` im Programmordner; ist er nicht beschreibbar, im Benutzerprofil neben den Spielständen. Kein Überschreiben bei gleicher Sekunde. Fehler beim Schreiben → Meldung im Fenster, Text bleibt erhalten, kein Absturz.
- **Inhalt:**
  - `bericht.md`: Text des Nutzers, Zeit, Version und Commit, Betriebssystem, Fenstergröße und Vollbild, Bildschirm (Klasse), Saison, Datum, Modus, Manager am Zug, Mausposition, Einstellungen, letzte Ausnahme (falls gefangen), Verweis auf die übrigen Dateien, Bild eingebunden, kurze Anleitung zum Nachstellen.
  - `bild.png`: das Bild beim Druck auf F12, ohne das Fenster, 320 × 240 in den Palettenfarben.
  - `spielstand.ems`: Stand beim Druck auf F12. `tagesanfang.ems` und `vortag.ems`: Stand am Anfang des laufenden und des vorigen Tages (im Speicher gehalten, erst mit dem Bericht geschrieben).
  - `eingaben.txt`: die letzten 200 Eingaben (Klick mit Koordinaten, Taste) mit Bildschirm und Spieltag, älteste zuerst; Text, der im Berichtsfenster getippt wird, gehört nicht dazu.
  - Keine Benutzernamen, Rechnernamen oder vollständigen Pfade.
- **Dateien:** neu `src/EishockeyManager.UI/BugReport/**` (Fenster, Protokoll, Schreiber; ohne MonoGame testbar), `DesktopGame.cs` und `Program.cs` minimal, Tests in neuer Datei, `.gitignore` (`Fehlerberichte/`), Tastenliste in README bzw. Anleitung, eigener Abschnitt in `docs/arbeitspakete.md`. **Nicht** in `src/EishockeyManager.Core/**` und nicht in von P5 bewegten Dateien; geht es ohne Core nicht, Grund in die Übergabe.
- **Abnahme:** Tests für Bedienung, Abbruch ohne Datei, Inhalt, Ausweichordner, Schreibfehler, Namensgleichheit; `spielstand.ems` lädt und ist bytegleich mit einem direkt gesicherten Stand; Abdruck des Spielstands und Folge des Zufalls vor und nach dem Fenster gleich, mitten im Live-Spiel; Nachstellprobe: `tagesanfang.ems` laden und `eingaben.txt` von Hand oder im Test abspielen führt zum selben Bildschirm; Dauer der Sicherung am Tageswechsel gemessen (Ziel höchstens 50 ms). Bildschirmfoto-Ablauf für das Fenster; Umbau-Nachweis ohne Unterschied im Spielkern.
- **Modell:** Opus 5.6, Erstreview Opus 5.6.
- **Regel:** Berichte enthalten Originalgrafik und Spielstände: nie in dieses Repo, nur ins private Referenz-Repo.
- **Status:** gemergt (#1442). Kein Eingriff in `src/EishockeyManager.Core/**`. Ein Tag beginnt im Bericht mit seinem ersten Hauptmenü, weil auch das
  Laden dort endet; gesichert wird unmittelbar vor dessen Aufbau.

### Spur `absturzbericht` – Bericht nach einem Absturz `[REMAKE]` (#1450, parallel zu P5; Ausnahme und Go Nutzer 25.12.2026)

- **Auslöser:** jede nicht gefangene Ausnahme im Desktop-Programm: Start, `Update`, `Draw`, Ton, andere Threads. Ein Bericht je Absturz, auch wenn mehrere Ausnahmen folgen. Normales Beenden und gefangene Ausnahmen lösen nichts aus.
- **Inhalt:** wie bei F12, soweit noch verfügbar: `bericht.md` mit der Überschrift „Absturz“, Ausnahme samt innerer Ausnahmen und Aufrufliste, Bildschirm, Saison, Tag; `bild.png` (letztes gezeigtes Bild), `spielstand.ems`, `tagesanfang.ems`, `vortag.ems`, `eingaben.txt`. Statt des Nutzertextes steht dort, dass der Bericht automatisch entstand und die Beschreibung im Chat ergänzt wird.
- **Robust:** Jeder Teil wird einzeln versucht. Scheitert einer (z. B. Spielstand mitten in einer Transaktion), steht das im Bericht, die übrigen entstehen trotzdem. `spielstand.ems` nur, wenn er sich wieder laden lässt; sonst Hinweis auf `tagesanfang.ems`. Ein Fehler im Bericht selbst verdeckt nie die ursprüngliche Ausnahme und lässt das Programm nicht hängen.
- **Danach:** Das Programm endet wie bisher mit Fehler (Rückgabe ≠ 0). Eine kurze Meldung des Betriebssystems nennt den Ordner, falls das ohne neue Abhängigkeit geht; sonst Ausgabe auf der Konsole und Grund in die Übergabe.
- **Ablage, Personenbezug:** wie #1441 (`Fehlerberichte/<Zeit>/`, Ausweichordner, keine Namen, keine vollständigen Pfade, auch nicht in Ausnahme und Aufrufliste). Vorhandene Automatik zum Speichern bleibt unverändert, vorhandene Spielstände werden nie überschrieben.
- **Dateien:** `src/EishockeyManager.UI/BugReport/**`, `Program.cs` und `DesktopGame.cs` minimal, Tests in neuer Datei, Anleitung bzw. README, eigener Abschnitt in `docs/arbeitspakete.md`. **Nicht** in `src/EishockeyManager.Core/**`.
- **Abnahme:** Tests je Auslöser und je Teil, der scheitert; Desktop-Programm unter Xvfb mit eingebauter Ausnahme (nur in der Probe) in `Update` und `Draw`: Bericht vollständig, Rückgabe ≠ 0, kein Hänger; F12-Bericht unverändert.
- **Modell:** Opus 5.6, Erstreview Opus 5.6.
- **Status (25.12.2026):** umgesetzt; Erstreview nein (AB-01, P2), AB-01 bis AB-05 im Fixlauf behoben, PR #1452 wartet auf die
  Delta-Prüfung der Leitstelle. Kein Eingriff in `src/EishockeyManager.Core/**`. Nicht abfangbar:
  Stapelüberlauf, `Environment.FailFast` und Abstürze in Systembibliotheken. Meldung unter Windows nicht ausprobiert.

### Spur `anzeige-animation` – Name im Fehlerbericht, Porträt-Rand, rollende Regler, Pokalauslosung (Meldungen und Go des Nutzers 25.12.2026)

- **Teile (Reihenfolge der Bearbeitung):**
  - Teil 4, zuerst: #1458, Ordnername des Fehlerberichts mit dem Namen des Bildschirms, `[REMAKE]`.
  - Teil 1: #1454, Rand um das gewählte Porträt rundum gelb (N1 = A); vorher am em.exe prüfen, was das Original zeichnet.
  - Teil 2: #1455, Regler der Spielvorbereitung rollen wie im Original von Wert zu Wert (Verstellen Datei 0x2890A, Erstzeichnung
    0x28571); alle vier Regler und die Moduswahl prüfen, ebenso andere Stellen, die dieselbe Routine nutzen.
  - Teil 3: #1456, Animation beim Aufdecken der DEB-Pokal-Auslosung (0x34521 ff., Endspiel 0x349E3 ff.).
- **Regeln:** Ablauf, Bildfolge und Tempo aus em.exe und den Originalgrafiken belegen (`[ORIGINAL]` mit Fundstelle); hängt das Tempo
  im Original an der Rechenzeit, `[APPROX]` mit Grund und Vergleich mit dem Video. Klicks während einer Bewegung wie im Original.
  Zufallszüge, Spielstand und Endbild bleiben gleich. Nicht Belegbares nicht erfinden, sondern in die Übergabe mit der Frage, welche
  DOSBox-Aufnahme fehlt. Höchstens fünf Fortsetzungen (R34-D4).
- **Dateien:** `src/EishockeyManager.UI/Screens/SetupScreen.cs` und zugehörige Hilfsklassen, `Screens/Competitions/DebCupDrawLive*.cs`,
  neue Dateien in `src/EishockeyManager.UI/`; Tests; Bildschirmfoto-Abläufe in `src/EishockeyManager.Tools/Scenarios/`; betroffene Doku.
  Für Teil 4 zusätzlich `src/EishockeyManager.UI/BugReport/**`, zugehörige Tests und die Anleitung (`README.md`). **Nicht**
  `src/EishockeyManager.Core/**`.
- **Abnahme:** je Teil roter Test zuerst und eigener Commit; Zwischenbilder in den Bildschirmfoto-Abläufen, Vergleich mit
  `speedrun_t1_00057`, `eisbaeren_f01_00204`, `folge01_00217`, `eisbaeren_f28_00706`; Umbau-Nachweis: Spielkern und Verlauf unverändert,
  geänderte Bilder einzeln erklärt; die Berichte unter `fehlerberichte/` im Referenz-Repo nachgestellt.
- **Modell:** Opus 5.6, Erstreview Opus 5.6.
- **Status (25.12.2026):** alle vier Teile umgesetzt (PR #1460), Erstreview „ja“, Befunde AA-01 bis AA-03 (P3) behoben, wartet auf die
  Delta-Prüfung der Leitstelle. Ergebnis der Prüfung am em.exe: Das Original
  zeichnet nur zwei Linien (0x28111); es gibt keine rollende Kugel, der Streifen gleitet nach unten weg (0x33E5E, alle Runden mit
  mindestens vier Plätzen; 0x349E3 sind die Runden 2–5, das Endspiel hat keine Anzeige). Dieselbe Rolle benutzen Taktik und
  Bandenwerbung (nur mit der Option „Scrolling“); dort nicht umgesetzt.

### Spur `bedienung-rollen` – Wappenrand, Option „Scrolling“, Pfeile (Funde aus `anzeige-animation`)

- **Teile, je ein Commit:** 1. #1464: gelegentlichen Ausfall nachstellen, Ursache belegen, beheben (keine Wartezeit, kein Wiederholen). 2. #1461 (F1 = A): Rand bei der Vereinsauswahl am Wappen, rundum gelb. 3. #1463 (F3 = A): Pfeil gedrückt zeigen, Wert erst beim Loslassen ändern, Klick auf das Feld ohne Wirkung; auch Loslassen außerhalb des Pfeils und die rechte Taste wie im Original. 4. #1462 (F2 = B): Option „Scrolling“ im Bildschirm der Spielstand-Optionen (Index 14, DGROUP 0x120 je Manager, Anfangswert 1), Rollen in Taktik (0x482E9, 0x48C88) und Bandenwerbung (0x2AA6B). Zuerst alle Leser von DGROUP 0x120 suchen: Was die Option sonst schaltet, wird gleich behandelt; ob sie für die Spielvorbereitung gilt, am em.exe belegen.
- **Regeln:** Bildfolge, Tempo und Klickverhalten aus em.exe belegen (`[ORIGINAL]` mit Fundstelle). Den vorhandenen Baustein für das Rollen aus #1460 nutzen, nicht kopieren. Option aus: der neue Wert steht sofort. Schreiben der Option nur über den vorgesehenen Weg der Spielstand-Optionen (Sperre aus #1451). Zufallszüge bleiben gleich. Zweifelsfälle in die Übergabe.
- **Spielstand:** Option je Manager speichern; ältere Stände laden mit „an“. Schema nur erhöhen, wenn nötig, dann mit Test für das Laden eines Stands der bisherigen Version. Import und Export des Originalstands: Fundstelle prüfen; steht die Option dort nicht oder ist das unklar, nichts erfinden.
- **Dateien:** `src/EishockeyManager.UI/Screens/SetupScreen.cs`, Taktik-, Bandenwerbungs- und Optionsbildschirm samt Hilfsklassen; in `Core` nur `Ablauf/GameOptions.cs`, der Manager-Zustand für die Option, die zugehörige Aktion, `Spielstand/**` und `Originalstand/**` für dieses eine Feld; Tests, Bildschirmfoto-Abläufe, betroffene Doku (A051, B04, `reverse-engineering.md`).
- **Abnahme:** je Teil roter Test zuerst; Umbau-Nachweis: Verlauf 28 von 28 gleich bis auf das neue Feld, geänderte Bilder einzeln erklärt; `tools/pruefen.sh --schnell` mit Originaldaten; der betroffene Test aus #1464 zwanzigmal hintereinander grün.
- **Modell:** Opus 5.6, Erstreview Opus 5.6.
- **Status (26.12.2026):** alle vier Teile umgesetzt, Erstreview „ja“, BR-01 bis BR-03 (P3) im Fixlauf behoben; PR #1466 wartet auf die
  Delta-Prüfung der Leitstelle. #1464: Vollbild blieb nach dem Bildschirmfoto-Ablauf
  „einstellungen“ im Rauchtest an, nicht `SettingsScreenTests`; beim Absturzbericht bestätigte sich die Rundung. #1462: „Scrolling“ gilt nur für
  Taktik und Bandenwerbung, nicht für die Spielvorbereitung; ohne die Option bremst in der Bandenwerbung eine Pause (0x2AE6F). Schema 77,
  Schema 76 lädt weiter mit „an“, HOK-Block `0120`. Die Modusfelder der Taktik sind jetzt punktgleich mit dem Original.

### Spur `taktik-live` – Taktik im Spiel bei Nationalteam und Verein (H1 = C, Nutzer 27.12.2026)

- **Teile, je ein Commit:** 1. „automatisch aufstellen“ beim Nationalteam: Einstellung des Bundestrainers (DGROUP 0x375 + 2 · 5 = 0x37F) statt der des Vereins, auch beim Verlassen (0x47CA0, 0x5434C). 2. Gewählter Block im Taktikbildschirm des Vereins im Spiel: Block des Managers am Zug statt des Bundestrainers (0xCAE3 + Zug, 0x4832A, 0x48570).
- **Vorgehen:** Beide Punkte zuerst am em.exe nachrechnen, sie sind bisher nur gelesen. Seit #1470 ist der Knopf im Spiel gesperrt; Anzeige und Wirkung beim Verlassen gehören trotzdem dazu. Alle Leser und Schreiber von 0x37F suchen: Wo setzt das Original den Wert, welcher Anfangswert gilt, wirkt er außerhalb des Spiels?
- **Regeln:** Was sich nicht bestätigt, bleibt unverändert, der Beleg kommt ins Issue. Beim Eingriff als Bundestrainer darf der eigene Verein nicht neu aufgestellt werden, sofern em.exe das bestätigt. Schreibwege nur über den Aktionskatalog. Zweifelsfälle in die Übergabe.
- **Spielstand:** möglichst ohne neues Feld; ist eines nötig, Schema erhöhen, mit Test für das Laden von Schema 77. In diesem Fall in der Übergabe hervorheben, weil `werbung-original` das Schema auch ändern könnte.
- **Dateien:** `src/EishockeyManager.UI/Screens/Team/TacticsScreen.cs`, `LiveIntervention` und Hilfsklassen; in `Core` nur `Kader/**` und `Ablauf/GameState.MatchDayFields.cs` für diese zwei Werte, `Spielstand/**` und `Originalstand/**` nur falls ein Feld dazukommt; Tests, betroffene Doku. Nicht `Finanzen/**`, nicht `AdvertisingScreen.cs`.
- **Abnahme:** je Teil roter Test zuerst, mit mehreren Managern, Verein und Nationalteam, im Spiel und außerhalb; Umbau-Nachweis, jeder Unterschied erklärt; `tools/pruefen.sh --schnell` mit Originaldaten.
- **Modell:** Opus 5.6, Erstreview Opus 5.6.
- **Status (27.12.2026):** beide Funde bestätigt und umgesetzt, kein neues Feld, Schema 77 bleibt; PR #1476, Erstreview „Ja“, TL-01 und TL-02 (P3)
  behoben, wartet auf die Delta-Prüfung. Teil 1: In den Spielen des Tageslaufs steht beim Nationalteam immer „MANUELL“,
  weil der Tageslauf 0x37F vor den Spielen nach 0x380 sichert und auf 0 setzt (0x54FE8, 0x555C5);
  Verlassen stellt im Spiel niemanden neu auf. Teil 2: Block je Zug. Offen (Frage in der Übergabe): Beim Verein ist das Byte im Spiel ebenfalls 0,
  das Remake zeigt dort die Einstellung des Managers.

### Spur `original-klicks` – Angebot in der Bandenwerbung, „automatisch aufstellen“ im Spiel

- **Teile, je ein Commit:** 1. #1467 (G2 = C): Zeigt das Original nach dem Klick auf eine Fläche gleich das letzte vorhandene Angebot (0x2B92E–0x2B995, 0x2BE3E)? 2. #1468 (G3 = C): Ist „automatisch aufstellen“ in der Taktik während des Spiels nicht anklickbar (Schleife ab Feld 1, 0x486F1)?
- **Vorgehen:** Zuerst am em.exe belegen, bei beiden den ganzen Weg vom Klick bis zur Anzeige, samt Sonderfällen (kein Angebot, belegte Fläche, ein oder mehrere Angebote; Taktik außerhalb des Spiels, Nationalteam, Tastatur). Trifft der Fund zu: angleichen, `[ORIGINAL]` mit Fundstelle. Trifft er nicht zu: Beleg in das Issue, Code unverändert. Bleibt es offen: nicht ändern, Frage in die Übergabe.
- **Regeln:** Öffnen und Anklicken ändern keinen Spielzustand, ziehen keinen Zufall und buchen nichts. Die Taktik außerhalb des Spiels bleibt unverändert, sofern em.exe nichts anderes belegt. „Automatisch aufstellen“ muss an seinen übrigen Stellen erreichbar bleiben; ist die Einstellung bei Spielbeginn an, bleibt ihre Wirkung.
- **Dateien:** Bildschirme der Bandenwerbung und der Taktik samt Hilfsklassen in `src/EishockeyManager.UI/Screens/`, Tests, Bildschirmfoto-Abläufe, betroffene Doku. Nicht `src/EishockeyManager.Core/**`; braucht es das doch, in die Übergabe.
- **Abnahme:** je Teil roter Test zuerst; Umbau-Nachweis: Schema und Verlauf unverändert, geänderte Bilder einzeln erklärt; `tools/pruefen.sh --schnell` mit Originaldaten.
- **Modell:** Opus 5.6, Erstreview Opus 5.6.
- **Status (26.12.2026):** beide Funde treffen zu und sind umgesetzt, Erstreview „Ja“, OK-01 (P3) behoben, PR wartet auf die
  Delta-Prüfung. #1467: Den Vertrag zeigt das Original schon beim Zeigen auf die Fläche; das gehört zum Weg und ist mit umgesetzt,
  ebenso die rechte Taste zurück zum Zeigen und das nächste Angebot nach „Annehmen“. #1468: Im Spiel ist nur der Knopf gesperrt,
  Anzeige und Wirkung der Einstellung bleiben.

### Spur `werbung-original` – Reihenfolge der Banden, Eistafeln, Anzeige (H1 = C, Nutzer 27.12.2026)

- **Teile, je ein Commit:** 1. #1474: Trefferfläche der Banden (Zeilen 29–53) und alter Vertrag im Feld bei Absage und Antwort bis zum Wechsel der Fläche. 2. #1472: nach „Annehmen“ alle sieben Felder aufsteigend nach Betrag, freie Felder links (0x2BB80–0x2BC91). 3. #1473: zuerst den Angebotswurf 0x3FB47 und alle Leser und Schreiber der Angebotsreihen belegen, dann entscheiden: gleiche Reihe für beide Eistafeln nur, wenn auch der Wurf dazu passt.
- **Zu klären bei #1472:** Verhalten bei gleichem Betrag, bei Verträgen über mehrere Banden, bei Ablauf und Verlängerung; welche anderen Stellen die Feldnummer lesen (Geld, Werbebewertung, Halle, Import, Export). Sortiert das Original nur nach „Annehmen“, sortiert auch das Remake nur dort.
- **Zu klären bei #1473:** Was geschieht mit dem Angebot der Reihe nach „Annehmen“ auf einer Tafel; Zahl der Zufallszüge. Ändert sich die Zugfolge, muss sie danach belegt die des Originals sein; Unterschiede im Verlauf einzeln erklären.
- **Regeln:** Was sich nicht bestätigt, bleibt unverändert, der Beleg kommt ins Issue. Eindeutige Fehler des Originals (Geld aus dem Nichts, Datenverlust, Absturz) nicht nachbauen (`AGENTS.md` 2.9), Zweifelsfälle in die Übergabe. Schreibwege nur über den Aktionskatalog.
- **Spielstand:** Ältere Stände (Schema 77 und 76) laden weiter, laufende Verträge und Einnahmen bleiben gleich. Schema nur erhöhen, wenn nötig, mit Test.
- **Dateien:** `src/EishockeyManager.Core/Finanzen/**`, `Originalstand/OriginalImport.Finance.cs` und der zugehörige Export, `Spielstand/**` nur für diese Felder; `src/EishockeyManager.UI/Screens/Manager/AdvertisingScreen.cs` samt Hilfsklassen, `Screens/MenuLamps.cs`; Tests, Bildschirmfoto-Abläufe, betroffene Doku. Nicht `TacticsScreen.cs`, `Kader/**`, `Ablauf/**` (Spur `taktik-live`).
- **Abnahme:** je Teil roter Test zuerst; Mehrsaisonprobe über mindestens 4 Saisonwechsel, passiver und aktiver Manager; Umbau-Nachweis, jeder Unterschied erklärt; Verlauf gegen die Mitschnitte FILE52 und FILE84 nicht schlechter; `tools/pruefen.sh --schnell` mit Originaldaten.
- **Modell:** Opus 5.6, Erstreview Opus 5.6.
- **Status (27.12.2026):** alle drei Funde treffen zu und sind umgesetzt; Erstreview von PR #1475 mit Ja, die drei P3 (WO-01 bis WO-03) sind behoben. #1472: genau das Verfahren des
  Originals, auch bei gleichem Betrag (FILE76 bestätigt die Reihenfolge); sortiert wird nur nach „Annehmen“ einer Bande. #1473: Der Wurf füllt eine
  eigene Reihe für die zweite Tafel, das Original liest sie aber nirgends; Zugfolge, Schema und Spielstand bleiben gleich. Ob das ein Fehler
  des Originals ist, steht als Frage an den Nutzer in der Übergabe.

### Spur `werbung-rest` – „automatisch aufstellen“ im Spiel, Verfall der Optionen, zweite Eistafel (J1 = A, J2 = B, J3 = B, J4 = A, Nutzer 27.12.2026)

- **Teile, je ein Commit:**
  1. #1482: Trefferflächen von Trikot und Fernseher wie im Original (x 4–79, y 86–161 und 162–239).
  2. #1481 (J3 = B): Die zweite Eistafel zeigt und nimmt ihre eigene Angebotsreihe, die das Original würfelt, aber nie liest. Fehler des Originals, `[ABWEICHUNG]` mit Fundstelle. Zugfolge des Wurfs bleibt gleich. Das nimmt den Teil #1473 aus #1475 zurück; Doku und Tests mitziehen, die Lampe im Hauptmenü liest für die zweite Tafel ihre eigene Reihe.
  3. #1480 (J2 = B): Verträge mit Restlaufzeit 0 und Option ≠ 0 verfallen am Zugende wie im Original (0x45996–0x45A4F), aber vorher kommt ein Hinweis (`[ABWEICHUNG]`): Verlässt der Manager das Hauptmenü mit solchen Verträgen, nennt eine Meldung im Stil des Spiels Fläche und Partner und lässt ihm die Wahl, zurückzugehen und zu verhandeln oder weiterzumachen; dann verfallen sie. Je Zug eine Meldung, auch bei mehreren Verträgen.
  4. #1477 (J1 = A): „automatisch aufstellen“ gilt während der Spiele des Tageslaufs für alle Manager nicht und danach wieder (0x54FCE–0x54FE8, 0x54D8C–0x54D9A). Folgen wie im Original: Die Taktik zeigt im Spiel „MANUELL“, ein Eingriff in die Aufstellung schaltet die gesicherte Einstellung nicht ab und bringt keine Meldung.
- **Regeln:** Fundstellen zuerst nachrechnen. Der Verfall ist ein Ereignis im Spielkern am Zugende, nicht im Bildschirm; der Hinweis zeichnet und fragt nur. Reihenfolge am Zugende gegenüber Einnahmen und Monatswechsel am em.exe belegen. Mehrere Manager: jeder bekommt nur seinen Hinweis. Teil 4 wirkt auch beim Speichern, Laden und Rücksprung während eines Spieltags richtig: Die gesicherte Einstellung geht nie verloren. Schreibwege nur über den Aktionskatalog. Zweifelsfälle in die Übergabe.
- **Spielstand:** Schema nur erhöhen, wenn nötig. Schema 77 und 76 laden weiter; ein alter Stand mit längst abgelaufenen Optionsverträgen bekommt beim ersten Zugende den Hinweis wie jeder andere. Import und Export des Originalstands bleiben passend.
- **Dateien:** `src/EishockeyManager.Core/Finanzen/**`, `Kader/**`, `Ablauf/**` nur für Zugende und Spieltag, `Spielstand/**` und `Originalstand/**` nur für diese Werte; `AdvertisingScreen.cs`, `MenuLamps.cs`, `MainMenuScreen.cs` (minimal), `TacticsScreen.cs`, Aufstellung im Spiel, neue Dateien in `src/EishockeyManager.UI/`; Tests, Bildschirmfoto-Abläufe, betroffene Doku.
- **Abnahme:** je Teil roter Test zuerst; Mehrsaisonprobe über mindestens 4 Saisonwechsel, passiver und aktiver Manager; Umbau-Nachweis und Verlauf FILE52 und FILE84, jeder Unterschied erklärt; `tools/pruefen.sh --schnell` mit Originaldaten.
- **Modell:** Opus 5.6, Erstreview Opus 5.6.
- **Status (28.12.2026):** alle vier Teile umgesetzt, Erstreview von PR #1483 „Ja“, einziger Befund WR-01 (P3, Testlücke) behoben. Schema 77 bleibt, Verlauf FILE52 und FILE84 bytegleich. #1481:
  Lampe 4 las schon den eigenen Vertrag der zweiten Tafel, Angebote liest sie nicht. #1480: Der Hinweis kommt bei jedem Klick auf „Tag weiter“, solange
  Verträge verfallen würden, und nennt alle in einer Meldung. #1477: Das Remake hält durchgehend die gesicherte Einstellung; im Spiel zeigen und
  ändern Taktik und Aufstellung sie nicht.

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
