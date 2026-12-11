# Review PR #1255 – Spur `hok-bytegleich` (Erstreview)

Geprüft: Head `76505d7066a13ced2cebb639379a1a19552809f9`, Base `c174f6c` (= `origin/main`, Merge-Base), Checkout sauber
(`git rev-parse HEAD` = Head, `git status --porcelain` leer). Reviewer: Claude Opus 5.5, geplanter Lauf, neue Sitzung ohne
Implementierungskontext. SDK 10.0.402 (Release `claude-werkzeuge`), Originaldaten aus `kaaasi/eishockey-manager-referenz`
(`original/`, verknüpft nach `gamedata/`). Mutationen und Proben nur in einer temporären Kopie.

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Alle drei Läufe von `tools/pruefen.sh` grün, CI `build` success auf dem Head. Alle verlangten
Gegenbeispiele (#1235–#1239, #1219) werden durch Rückschaltung rot, die sechs abgebauten Rundreise-Regeln meldet
`AllowedRules_EachCoversADifference` einzeln als „ohne Treffer“, `emtool hok diff` liefert 0/1/2 wie dokumentiert, die
Bildschirmfotos stimmen mit den Angaben im PR überein. Schema 66 übersteht Sichern/Laden verlustfrei (Export vor und nach dem
Laden byte-gleich), die Mehrsaisonprobe nach dem Import (4 Saisonwechsel, passiv/aktiv, FILE85 und FILE46) ist grün. Die
Fundstellen in em.exe stimmen in den Stichproben. Kein P0–P2; zwei P3 (Testlücke, Gleichstandsfolge).

## 2. Befunde

- **P3-1 – Tauschsortierung (Stärken, Ewige Tabelle) ohne Test, der sie von einer stabilen Sortierung trennt.**
  [StatisticsStrength.cs#L77](https://github.com/kaaasi/eishockey-manager-redone/blob/76505d7066a13ced2cebb639379a1a19552809f9/src/EishockeyManager.Core/StatisticsStrength.cs#L77),
  [StatisticsHistory.cs#L99](https://github.com/kaaasi/eishockey-manager-redone/blob/76505d7066a13ced2cebb639379a1a19552809f9/src/EishockeyManager.Core/StatisticsHistory.cs#L99).
  Beleg (Mutationen in der Kopie):
  - `StrengthScreen.cs` `exchangeSort: true` → `false`: `StrengthFile85Tests` 2/2 grün, `pixel_staerken_1liga/2liga/oberliga`
    weiter pixelgleich. Rot wird `File85_Oberliga_TieOrderAsInOriginal` nur, wenn auch die Satzfolge zurückgeschaltet wird
    (`LeagueSlots` → `LeagueClubs`: 1 rot). Die PR-Angabe „je rot ohne Änderung“ gilt also für die Satzfolge, nicht für den Tausch.
  - `EternalTable`: Tauschschleife durch `list.OrderByDescending(e => e.Points)` (stabil über `ClubRecordOrder`) ersetzt:
    `HokImportEwigeTabelleTests` 5/5 und `EternalTableFile85Tests` 2/2 grün, `pixel_frueher` pixelgleich. (Ein Gleichstand nach
    Vereinsindex macht `HokImportEwigeTabelleTests` dagegen rot.)

  Die Lesart 0x51429/0x2E36B ist plausibel (siehe Stichproben), aber kein Test belegt die Instabilität. Vorschlag: je ein
  synthetischer Test mit drei Zeilen gleicher Summe/Punkte hinter einer größeren (z. B. 5, 3a, 3b, 7 → Tausch ergibt 7, 3a, 5, 3b
  bzw. die Folge, die die Schleife liefert), der bei stabiler Sortierung rot wird.

- **P3-2 – Gleichstandsfolge der Ewigen Tabelle nach einem Saisonwechsel weicht zwischen Remake und seinem eigenen HOK ab.**
  `EternalTable` ordnet jetzt in jedem Spiel über
  [`ClubRecordOrder()`](https://github.com/kaaasi/eishockey-manager-redone/blob/76505d7066a13ced2cebb639379a1a19552809f9/src/EishockeyManager.Core/GameState.AddManager.cs#L49);
  deren Folge der Plätze ohne Liga (Satz 36–41) stimmt nach einem Saisonwechsel nicht mit der Satzfolge überein, die der Export
  schreibt. Beleg (Probe `ReviewProbeTests`, nicht committet: FILE85/FILE46 importieren, Saison zu Ende spielen,
  `ImportOriginal(Export(game))`): FILE85 passiv, Saison 1995 – Remake ab Satz 36 `36,34,38,25,39,41`, Reimport `36,25,38,39,34,41`;
  die Ewige Tabelle hat gleiche Punkte je Verein, aber andere Folge bei Gleichstand (FILE46 aktiv: Vereine 40/38 mit je 15
  Punkten vertauscht). Welche Folge das Original zeigt, ist nicht belegt (kein Originalbild nach Saisonwechsel) → nur P3. Die
  Abweichung der Satzfolge selbst bestand schon vor dem PR; sichtbar wird sie hier erstmals in der Ewigen Tabelle.
  Vorschlag: an `hok-felder` bzw. die Spur der Satzfolge (Mischung 0x5644E) geben; für die Anzeige reicht die Klärung, ob
  `OutsidePlaces` die Satzfolge des Originals nach dem Saisonwechsel trifft.

**Erwartet offen, bestätigt:** Rest-Regeln an `hok-felder` (Liste im PR; `AllowedRules_EachCoversADifference` grün, also deckt
jede verbliebene Regel eine Abweichung); `pixel_staerken_laender` 318 Pixel (DEUTSCHLAND-Werte, Zufall); FILE11 0x387 = 0x0B
ungedeutet (im Code als Herkunft ungedeutet vermerkt, Import übernimmt den Wert); #1261 offen (P2, `befund`).

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` (alle drei Läufe, Head `76505d7`, Ergebnis: bestanden):

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4454 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 2988 | 0 | 770 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2989 | 1465 | 0 |

Kommentarprüfung (Regel 2.8) im selben Lauf grün; Diff zusätzlich nach `#NNN`, „Runde“, Spur-/Review-Namen durchsucht: keine
Treffer. „Vorher …“-Sätze in Regressionstests folgen der bestehenden Praxis.

Rückschaltproben (Kopie, `dotnet test … --filter`, `EM_REQUIRE_GAMEDATA=1`), jede Mutation einzeln:

| Befund | Mutation | Ergebnis |
|---|---|---|
| #1237 | `club.Tactics.ImportAutoLine(shownEffort, …)` entfernt | `HokImportTaktikTests` 36 rot |
| #1239 Zug | `MarkEarlierManagersReady(current)` entfernt | `HokImportZugTests` 1 rot |
| #1239 A706 | `bids.Add(new TransferBid(…))` entfernt | `HokImportGebotTests` 2 rot |
| #1239 A706 | Zusatzbedingung in `FinanceInbox.ExpireMessages` entfernt | `HokImportGebotTests` 1 rot |
| #1238 | `ApplyPoolStatistics(p, e)` entfernt | `HokImportScorerTests` 1 rot |
| #1235 Tabelle | Zweig `ImportedPlaceList` in `Season.StartOrder` aus | `HokImportPlatzlisteTests` 1 rot |
| #1235 Stärken | Satzfolge → `LeagueClubs` | `StrengthFile85Tests` 1 rot (Tausch allein: grün, P3-1) |
| #1236 | `ApplyEternalStatistics` entfernt | `HokImportEwigeTabelleTests` 5 rot |
| #1236 Folge | Gleichstand nach Vereinsindex | `HokImportEwigeTabelleTests` 1 rot (stabil über Satzfolge: grün, P3-1) |
| Titel | `ApplyTitleHolders` entfernt | `HokImportTitelTests` 6 rot; Rundreise meldet `0387`/`D0E6`/`0388` (FILE18/46/49) |
| Zuschauer | `_curve.Clear()` in `NewSeason` zurück | `HokImportZuschauerkurveTests` 1 rot |
| #1219 | `("Strain", …)` in `HokCompare` zurück | `OriginalPairsTests` 30 rot |

Rundreise: je eine abgebaute Regel zurück in `Allowed` (`0387`, `D0E6`, `0388` LaterSeason, `965B +0x18–0xE3`,
`965B +0xFE–0x13A`, `8257 +0x4D–0x4E`) → `AllowedRules_EachCoversADifference` je rot, z. B. „Regeln ohne Treffer: 8257
+0x4D–0x4E (probe)“; ohne Zusatz grün.

`emtool hok diff` (Release-Build): FILE05↔FILE06 rc 1 (8 Felder, u. a. `far:9657 … +0x26 … 30 → 37`); FILE85↔A706 rc 1
(6781 Felder); FILE05↔FILE05 und FILE85↔Kopie rc 0 („Keine Abweichung.“); Toleranzdatei mit allen vier Blöcken rc 0
(„0 … abweichend, 8 toleriert“); Fehlerfälle rc 2: ein Argument, fehlende Datei, gekürzte Datei („Länge 1000 Byte, erwartet
47949“), gekipptes Byte („Prüfsumme falsch“), Satzangabe bei Block ohne Sätze, unbekannter Block.

Bildschirmfotos `pixel-file85` und `pixel-a706-saisonende` gegen `original/spielstaende/bilder` (`tools/pixelvergleich.py`):
pixelgleich u. a. `pixel_frueher`, `pixel_verein`, `pixel_wm_statistik`, `pixel_spieler`, `pixel_tabelle_1liga/2liga/oberliga`,
`pixel_staerken_1liga/2liga/oberliga`, `pixel_paarungen_1liga/2liga/oberliga`, Saisonende `frage_pokal`, `ereignisse_spieler2`,
`weltmeister`; `pixel_taktik` 5834, `pixel_staerken_laender` 318, übrige Abweichungen außerhalb der Befunde – wie im PR.

Schema 66 / Mehrsaisonprobe (Probe in der Kopie, nicht committet): FILE85/FILE46 importieren → `SaveGame.Save/Load` → Export
byte-gleich; dann 4 Saisonwechsel passiv und aktiv (Halbautomatik, Kader gehalten): je Saison Sichern/Laden mit byte-gleichem
Export, `ImportedPlaceList` nach dem ersten Wechsel null, Ewige Punkte je Verein nicht fallend und nach Export→Import gleich,
Saisonverlauf je Manager +1 (auch nach Reimport), `Curve.Count == Games`. 4/4 grün. Fingerabdruck und Ladeprobe
(`SaveGameTests`) grün; Schema 65 wird abgewiesen.

em.exe-Stichproben (`ndisasm -b16 -e <Datei>`): 0x2E3AE liest `[bx-0x7d5d]`/`[bx-0x7d5b]` mit `bx = Satz · 0x50` (Doppelwort
0x82A3); 0x48003 `mov al,[es:bx+0x2d]` → `[es:bx+0x26]`, 0x48660 Gegenrichtung; 0x07358 `or byte [es:bx+0x9],0x80`, danach
`call 0x238:0x1838` → `[es:bx+0x16]`; 0x3B239 liest `+0x34` im Tabellensatz (0x8257 + 0x34 = 0x828B); 0x55A86 setzt nur
0x9748 (Zähler) und 0x97E2 (Summe), nicht die Verlaufsplätze 0x9759.

Fremde Dateien ohne Import: `CupsEurope.Entrants`, Export der Titel und `Season.StartOrder` greifen nur bei Import bzw. bei leerer
`History`; `StadiumStatistics.Curve` zeigt weiter nur die Saison. Verhalten ändert sich ohne Import nur bei der Gleichstandsfolge
der Ewigen Tabelle und der Stärken (Satzfolge, im PR genannt; siehe P3-1/P3-2) und beim Rang in den Paarungen vor dem ersten
Spieltag (`StoredTableRank`, nach jedem Spieltag fortgeschrieben).

**Akzeptierte `[APPROX]`:** Export älterer Remake-Taktiken (0x2D = 0x26, Zuschläge 0); Poolangebote mit einem Wertesatz;
Saisonverlauf mit heutigem Verein und 0xFF-Einträgen als 0 im Export; Länder mit WM-Platz 11 nach Satzplatz; Bundestrainer-Zug.
**Annahmen (nicht geprüft):** Rang „1. Platz“ in den Paarungen vor dem ersten Spieltag eines neuen Spiels (nur aus FILE85
erschlossen, wie im PR vermerkt).
