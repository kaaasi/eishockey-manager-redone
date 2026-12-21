# Review #1365 – verlauf-saison-fix (Runde 33), Erstreview

Geprüft: Head `ad438bb05df7cd3d168c237932ac5fb49ddae128`, Base `ba4b999b436d735637248667e5c26a59190a4d1a`; Checkout
`git rev-parse HEAD` = Head, `git status --porcelain` leer; ohne Konflikt mit `main` `f07b579` (`git merge-tree`). Reviewer:
Claude Code (Opus 5.5, geplanter Lauf, eigene Sitzung ohne Implementierungskontext).

## 1. Merge-Empfehlung

**Ja** für genau `ad438bb`. Alle drei Läufe von `tools/pruefen.sh` grün mit den Zahlen der PR-Beschreibung; jede Regel des
PR hat einen Regressionstest, der bei Rücknahme rot wird (Abschnitt 3); die Nachrechnung FILE84 Tag 1–6 und FILE52 Tag 1–8
stimmt Feld für Feld mit Bericht und PR. Der Vergleichsschalter wirkt nur in Szenario `verlauf-tag` und Tests. Die
angepassten fremden Tests sind begründet; die Stichproben zeigen echte Ursachen, keine bloß neu eingetragenen Sollwerte.
Offen bleiben nur zwei P3.

## 2. Befunde

**P3-1 Zusicherung der Marken in `TieShootoutScoreTests` zu weit gelockert.**
[TieShootoutScoreTests.cs#L110](https://github.com/kaaasi/eishockey-manager-redone/blob/ad438bb05df7cd3d168c237932ac5fb49ddae128/tests/EishockeyManager.Core.Tests/Competitions/TieShootoutScoreTests.cs#L110):
`Assert.Equal(m.PenaltyWinner is null ? 0 : i == 0 && marks == 1 ? 1 : 2, marks)`. Für `i == 0` und `marks == 1` ist der
Sollwert der Istwert selbst, also immer erfüllt. Ein echtes Penaltyschießen nach Gleichstand (zwei Marken, C07) in der ersten
Paarung eines Termins mit fälschlich einer Marke fiele nicht mehr auf. Beleg: Die Bedingung ist für `marks == 1` tautologisch;
das folgt aus dem Ausdruck selbst, eine Probe ist nicht nötig. Vorschlag: Sollwert 1 nur, wenn der Zusatzwurf vorlag (Stufe < 3,
`KnockoutPairings` > 1, Ergebnis vor dem Wurf ungleich). Dazu fehlt dieser Test (ebenso `CoachCandidatesTests`, Saat 22
ergänzt) in der Liste der fremden Tests der PR-Beschreibung; die Begründungskommentare im Code sind vorhanden.

**P3-2 (Verdacht) `default`-Bereich im Szenario setzt den Schalter auf aus.**
[Verlauf.cs#L61](https://github.com/kaaasi/eishockey-manager-redone/blob/ad438bb05df7cd3d168c237932ac5fb49ddae128/src/EishockeyManager.Tools/Scenarios/Verlauf.cs#L61):
Mit `EM_VERLAUF_BOERSE_SPIEL=1` entsteht `default(StockDayScope)`. Dessen `Dispose` setzt den Schalter auf `false`, nicht auf
den Wert vor dem Bereich. Heute folgenlos, weil das Szenario nie in einem äußeren Bereich läuft; robuster ist ein nullbarer Bereich
(`StockDayScope?`). Gilt ebenso für `RemakeDay` in `BoersentagJeManagerTests`.

Kein P0–P2.

## 3. Ausgeführte Prüfungen

**`tools/pruefen.sh` (alle drei Läufe)** auf `ad438bb`, SDK 10.0.402, Originaldaten aus dem Referenz-Repo; Build Release mit
Warnungen als Fehler und die Kommentarprüfung grün:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4987 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3095 | 0 | 869 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3096 | 1891 | 0 |

CI auf `ad438bb`: `build` success.

**Nachrechnung** (Bash-Nachbau von `verlauf-remake.ps1 -Modus einzeln`: je Tag Rundreise, Tag, `hok export`, `hok diff`; srand +2 s;
Szenario mit Schalter, Vorgabe):

| FILE84 | nach dem Laden | nach dem Tag (rand / lrandom) | Original (`original-zustand`) | Felder | Rundreise |
|---|---|---|---|---:|---:|
| Tag 1 | `0x8B8C5DB3` / 3.204.375 = | `0xC3C97C56` / 1.277.975 | `0x0311BF45` / 1.277.975 | 1015 | 105 |
| Tag 2 | `0xB7F391E9` = | `0x976F9D0E` / 1.413.143 = | = | 30 | 0 |
| Tag 3 | = | `0x5675DAA9` / 1.604.375 = | = | 23 | 0 |
| Tag 4 | = | `0x37C5793D` / 1.419.287 = | = | 2 | 0 |
| Tag 5 | = | `0x63CAFE46` / 646.167 = | = | 60 | 0 |
| Tag 6 | = | `0xB082EE03` / 2.418.199 | `0x614EBFD8` / 2.191.127 | 318 | 0 |

Das deckt sich mit PR und `docs/analyse/dosbox-verlauf.md` (Fortsetzung 3: 1.015, 30, 23, 2, 60, 318). **FILE52 Tag 1–8:** je
0 Felder, Rundreise 0.

**Gegenbeispiele per Rückschaltprobe** (Mutation in einer Worktree-Kopie, gefilterte Tests mit `EM_REQUIRE_GAMEDATA=1`; vorher
alle 144 Tests der neuen bzw. erweiterten Klassen grün):

| Probe | Mutation | Ergebnis |
|---|---|---|
| Schalter #1355 | `StockDayInDayClose` ohne `|| s_stockDayPerManager.Value` | 5 rot (Boersentag, VerlaufFile84) |
| Schalter aus | `File84Tag2…` prüft ohne Schalter Abweichung an Zug 2.459 | grün; Spiel ruft den Schalter nirgends (`grep` nur Szenario und Tests) |
| #1359 | Bedingung wieder `ClubSeasonEnd or SeasonEnd` | 2 rot (DeutschlandWuerfe); fremd: 9 rot (RngTwin, JugendTeams, Mode4) |
| #1362 0x7AD | alter Ausdruck `CurrentDay < DayOf(0, 0)` | 2 rot (RoundTrip TAG05/TAG06) |
| Schritt (c) | `AnnounceContractEnds(day, manager)` ohne `eventDay` | 1 rot (VerlaufFile84Zuege) |
| WM-K.-o.-Zusatzwurf | `WorldCupExtraRoll` → false | 1 rot |
| 0x059B8 Satznummer / Pool | `recordOrder` aus bzw. `BidderPlayerStrength` immer Spielerstärke | 3 bzw. 1 rot |
| Werbebewertung Aufstiegsrunde | ohne `!g.IsFinished` | 1 rot; fremd: 6 rot (RngTwin ×4, Spielberechnung aktiv, Mode4) |
| D294 Restlaufzeit | Aufruf `AgeMessagesAfterMenus` in `ProcessDay` entfernt | 4 rot |
| D294 Sätze | `WriteMessageSlots` übersprungen | 3 rot (Export TAG02–TAG04) |
| Saattests | alte Saat mit neuem Code: `A1050…FourSeason` 4, `DebCup.MultiSeasonProbe` 2 | je rot (Begründung im Kommentar trifft zu) |

**Saattests und Machbarkeit:** Die geänderten Saaten nennen die Ursache und die geprüften Alternativen. Eine Vorbedingung
mit Meldung haben unter anderem `WorldCupTests` ×2, `WorldOnlySquadFinanceTests` (kein Stadionschaden), `PlayerFactoryTests`
(Bieter mit Kader), `SeasonEndEventsAccountTests`, `DebCupTests`, `TeamwertAufstellungTests` und `SlotPoolValues…`.
`MarketCycleTests` misst jetzt am Tag des Gebots und hat einen Abbruchzähler (1000).

**Mehrsaisonprobe:** `RngTwinProbeTests`, `GameModeTests.Mode4…`, `A1050Kaderlauf…FourSeasonChanges`, `DebCupTests.MultiSeasonProbe`,
`JugendTeamsTests`, `WorldCupTests` (je ≥ 4 Saisonwechsel, passiv/aktiv) laufen im Lauf mit Originaldaten grün.

**Akzeptierte `[APPROX]`:**

- Genau eine Paarung je WM-K.-o.-Termin würfelt (`MatchEngine.WorldCupFastPath.cs`). Das ist aus dem Mitschnitt geschlossen
  (Nr 3128/3129, 3531/3532, 4660/4661); `VerlaufFile84Zuege` deckt es ab.
- Für Wertung und Marke gilt der DEB-Weg (`Cups.Tiebreak.cs`); Zeile 3 0x31017 ist nicht gelesen.
- Markt-Platz 0 nimmt die Spielerstärke (`Transfer.cs`), weil der Pooleintrag 0 nicht geführt wird.
- D294 wird einmal beim Export geordnet (`GameState.MessageResidue.cs`); die Bytes hinter dem Text bleiben vom Import.

Der Schalter ist `[REMAKE]` (AsyncLocal, kein Spielstandsfeld). R33-E4 = B ist als `[ABWEICHUNG]` an `CurrentParticipation`
umgesetzt; der Bericht nennt die ausgenommenen Felder +0x173, C313 und C15B.

**Erwartet offen, bestätigt:**

- #1379: Tag 1 ab Nr 5966 Saisonschleife; der Regressionstest endet bewusst bei rand-Zug 2.790, Tag 1 hat noch 1015 Felder.
- #1380: Tag 4, 2 Felder.
- #1381: Tag 5, 60 Felder.
- #1382: Tag 6, rand und lrandom ≠ Original.
- #1360: kein Fix hier.
- #1366: als `[ABWEICHUNG]` umgesetzt, siehe oben.

**Annahmen (nicht geprüft):** keine neue Lesart von em.exe durch Skript über die Bytes nachgebildet. Die Fundstellen
(0x553BB/0x55743, 0x348E2, 0x54EF7–0x54F94, 0x4B127, 0x0735D) sind über die Mitschnitt- und Spielstandsvergleiche oben belegt,
nicht über die Disassembly.
