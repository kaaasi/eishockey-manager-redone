# Review PR #1214 – Spur `statistik-tabelle` (Erstreview)

Reviewer: Claude Code (Sonnet 5.5, geplanter Lauf, frische Sitzung ohne Mitarbeit am PR). Base `519133f`, Head
`07f89f5e86d5ce60e054e49c13a1d6bf1c485b8a` (`git rev-parse HEAD` = Head, `git status --porcelain` leer, SDK 10.0.402,
Originaldaten aus `kaaasi/eishockey-manager-referenz` geladen).

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Alle drei Läufe von `tools/pruefen.sh` grün, Kachelzuordnung und Seitenfolge stimmen mit dem
Beleg überein, die gemeinsamen Dateien sind minimal. Keine P0–P2-Befunde. Die Lücken unten sind P3 bzw. ehrlich als nicht
geprüft vermerkt (Mutationsprobe, Bildabgleich).

## 2. Befunde

Keine P0/P1/P2. Bestätigt (wie erwartet offen, nicht neu bewertet): die zwei P3 außerhalb der Spur aus dem PR-Text
(`TableScreen` zeichnet den gewählten Knopf gedrückt; „n. Platz“ der Minute-60-Seite) und `[APPROX]` Esc schließt die Tabelle
nach dem Spieltag (`TableScreen.cs`, `Update`).

- **P3 (Verdacht, ohne Beleg): Laden/Speichern mitten in der Seitenfolge.** Die Warteschlange der Seiten (`MatchDayScreen._items`)
  liegt nur im Bildschirm, `PlayedMatchDays` ist beim Anzeigen schon weitergezählt. Aus der Seitenfolge heraus ist ein Speichern
  laut Code nicht erreichbar (Tabelle schließt nur per Rechtsklick/Esc), ein Test dafür fehlt aber. Ich habe es nicht
  nachgestellt, daher kein höherer Rang.
- **P3 (Verdacht): Pokal-/Play-off-Tage.** `LeagueTablesAfterMatchDay` hängt nur im Zweig `DayEvents.League && !RegularSeasonOver`
  (`SeasonFlow.cs` Z. ~299); an Pokal-, Europapokal- und Play-off-Tagen entsteht kein Schritt – entspricht dem PR-Vermerk
  (0x37841 `[bp+8] = 0`). Kein Test belegt „Tag mit Pokal und Liga am selben Datum“; im PR korrekt als nicht geprüft genannt.
- **P3: Ablauf ohne Manager-Spieltag.** Der Schritt entsteht unabhängig vom Manager (nur Schalter je Liga, `MatchDayTables.After`),
  das deckt der Core-Test „Schalter je Liga“ ab. Ein Ablauf ganz ohne Manager im Verlauf (`ActiveManagers` leer) ist nicht
  eigens getestet; `Continue()` läuft in diesem Fall nicht über `MatchDayScreen`. Nur Hinweis.

## 3. Prüfungen

**Abnahme der Spur (`docs/arbeitspakete.md`, `statistik-tabelle`) gegen `dosbox-belege-1194-1195.md`**
- Kacheln: Belegtabelle (Totale → 0x2D5AE Serien, Früher → 0x2E356 Ewige Tabelle, Verein → 0x2C1EE Verlauf) = Anmeldungen
  `ClubStatisticsMenuEntries`/`EternalTableMenuEntries`/`HistoryMenuEntries`; Namen exakt wie in `MenuTiles.cs` (Test
  `StatistikKachelnTests`, 3 Fälle). Stimmt.
- Seitenfolge: Beleg `et_1…7` = Ergebnisse 1. Liga → 2. Liga → Oberliga, dann Tabellen in derselben Folge, dann Hauptmenü.
  Umsetzung: `LeagueTablesStep` direkt hinter `MatchesStep`, Ligen `Order()` 0 → 2, im Bildschirm nach den Live-/Ergebnisseiten
  eingereiht; `UI.Tests/TabelleNachSpieltagTests` prüft die Folge und den Schalter je Liga (auch Liga ohne Manager). Stimmt.
- Rechtsklick-only: Beleg Z. 84 (Linksklick blieb stehen) = `!AfterMatchDay && input.LeftClick` in `TableScreen.Update`. Stimmt.
- Titel „Gesamt n.Spieltag“: Stand wird im Schritt festgehalten (`tables.MatchDay`) statt beim Öffnen gelesen – gut für mehrere
  Tage je `Continue()`.

**Regeln**
- Kein Zustand beim Öffnen: `TableScreen`/`MatchDayScreen` lesen nur; der Schritt entsteht in `ProcessDayCore` (`Continue()`), nicht
  im Bildschirm. `LeagueTablesAfterMatchDay` liest nur (`Results`, `Options`). OK (AGENTS.md §4).
- Zeit nur über `Continue()`: kein neuer Zähler, kein neuer Zeitpfad. OK.
- Gemeinsame Dateien: `SeasonFlow.cs` +2 Zeilen, `GameState.Integration.cs` nur Kommentarwort, `ScreenDriver.cs` ein Zweig
  (Rechtsklick auf der Nachspieltags-Tabelle, sonst hinge der Treiber). Alle begründet im PR, minimal. OK.
- Prozesshistorie in Kommentaren: Prüfschritt `tools/kommentarpruefung.py` grün. Neue `[ORIGINAL]` mit Fundstelle, `[APPROX]` Esc
  benannt.

**Fremde Tests (R15-E2 = C)** – geändert: `StatisticsScreenTests`, `StatistikenVereinScreenTests`,
`ChampionPhotoHistoryBarsTests`, `HistoryBarsDosboxTests` (UI) sowie nur Kommentare/Namen in `StatisticsHistoryTests`,
`StatistikenVereinTests`, `SummerBreakCountersTests`, `PowerPlayCountersTests` (Core). Begründung je Test im PR (Kachelzuordnung
0x457E1, Handbuch S. 32–33) passt zum Belegbericht; die Änderungen sind reine Kachelnamen-Umstellung (Totale↔Früher↔Verein),
keine Abschwächung von Erwartungen (Diff gelesen).

**Ausgeführt** (`tools/pruefen.sh`, ohne Option, Head `07f89f5`, SDK 10.0.402):

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4315 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 2960 | 0 | 725 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2961 | 1354 | 0 |

Ergebnis des Skripts: bestanden. Build in Release mit Warnungen als Fehler, Kommentarprüfung grün. Zahlen decken sich mit dem PR
(4315).

**Nicht ausgeführt / nicht belegt (ehrlich getrennt)**
- Gegenprobe (Mutation): zwei Mutationen in `TableScreen.cs`/`MatchDayScreen.cs` (Linksklick-Schutz entfernt, Matchday-Stand
  nicht übergeben) mit gefiltertem `dotnet test` angesetzt; der Lauf überschritt das Zeitlimit der Sitzung (8 Min.) und wurde
  abgebrochen, Änderung zurückgesetzt (`git status` sauber). **Kein Ergebnis**; die Rückschaltprobe des PR (Core 2 rot, UI 3 rot)
  habe ich nicht unabhängig bestätigt.
- Bildschirmfotos aus FILE85 gegen `file85_skript_et_*` habe ich nicht neu gerendert; die Pixelzahlen im PR (Tabellen 5,6–5,8 %
  Abweichung durch Spielergebnisse und die beiden P3) sind ungeprüft übernommen. Die Belegbilder sind vorhanden (16 Dateien
  `file85_skript_*`), die Beschreibung im Bericht stimmt mit dem Code überein.
- Stände mit Manager in der Oberliga, Pokal/Play-off am selben Tag: wie im PR als offen gekennzeichnet.

**Akzeptierte `[APPROX]`:** Esc schließt die Tabelle nach dem Spieltag (Original nur Rechtsklick belegt; Taste sonst unbekannt);
Schluss „Managerliga spielt keine Rolle“ aus der Oberliga-Seite ohne Manager (Beleg Z. 127–128).
