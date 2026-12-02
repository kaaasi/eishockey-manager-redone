# Erstreview PR #1142 – Spur `saisonende` (Runde 29)

Geprüft: Head `9a6e2d5` (Base `572a395`), Checkout mit `git rev-parse HEAD` = Head, `git status --porcelain` leer. Reviewer:
Claude Opus 5.5, geplanter Lauf, ohne Implementierungskontext.

## 1. Merge-Empfehlung

**Nein** für `9a6e2d5` – wegen P2-1: Der Import liest jetzt Gegentore und Spiele der freien Poolplätze (+0x1B/+0x1C), der HOK-Export
schreibt sie weiter als 0, die Minuten (+0x1F) aber mit. Nach einer HOK-Rundreise stehen alle Pool-Torhüter mit 0 Gegentoren in
der Rangliste, die Reihenfolge und damit die Prämie „bester Torhüter“ hängen nur noch an der Poolreihenfolge; ein exportierter
Stand zeigt auch im Original 0 Gegentore. Vor dem PR war die Rundreise in sich stimmig (alles 0). Die Lücke steht als Restlücke
im PR, ist aber eine neue Abweichung; Behebung liegt in `OriginalExport.Squads.cs` (fremd) → Entscheidung der Leitstelle
(Dateigrenze erweitern oder Nutzer stellt zurück). Sonst ist die Umsetzung schlüssig: Alle fünf Gegenbeispiele sind behoben,
em.exe-Lesart von 0x25E30/0x5028/0x4DB6 nachvollzogen, alle Mutationen der neuen Tests rot, `main` + PR grün.

## 2. Befunde

**P2-1 · HOK-Rundreise verliert Gegentore/Spiele der Poolplätze, behält Minuten.** Import
[`OriginalImport.Market.cs` Z. 125/223–240](https://github.com/kaaasi/eishockey-manager-redone/blob/9a6e2d58aa6a0f786809510a3d11a82ab30aa9ef/src/EishockeyManager.Core/OriginalImport.Market.cs#L223)
liest +0x1B/+0x1C/+0x1F; Export
[`OriginalExport.Squads.cs` Z. 16–17, 170](https://github.com/kaaasi/eishockey-manager-redone/blob/9a6e2d58aa6a0f786809510a3d11a82ab30aa9ef/src/EishockeyManager.Core/OriginalExport.Squads.cs#L16)
schreibt nur +0x1F. Die Regel „+0x1B–0x1C ungedeutet“ in `OriginalExportRoundTripTests` (Z. 125) verdeckt die Abweichung.
Beleg (Probe-Test im Testprojekt, nicht eingecheckt; `EM_REQUIRE_GAMEDATA=1`):

```csharp
var raw = File.ReadAllBytes(TransferOriginalTests.OriginalSave("FILE84.HOK"));
var game = OriginalImport.TryImport(raw, ClubDatabase.Load(TestGameData.Load()), 1993).Game!;
var again = OriginalImport.TryImport(OriginalExport.Export(game, raw), ClubDatabase.Load(TestGameData.Load()), 1993).Game!;
// Torhüter der Rangliste 2. Liga (PlayerStatistics.Ranking(…, League.ZweiteLiga, …)) vergleichen
```

Ergebnis: Import `DIETZSCH/ES WEIßWASSER 103 GA 2640 min 42 Sp | DE RAAF/ESC FRANKFURT 221 GA 2640 min 38 Sp`; nach Export+Import
`DE RAAF/ESC FRANKFURT 0 GA 2640 min 0 Sp | DIETZSCH/ES WEIßWASSER 0 GA 2640 min 0 Sp` (Platz 1 gewechselt). Die Prämie von
Weißwasser bleibt hier zufällig 200.000 DM (am Saisonende wieder DIETZSCH vorn, beide 0 GA). Vorschlag: Export +0x1B (Tore bzw.
Gegentore) und +0x1C (Spiele) der Poolplätze ohne Managerkader wie `ApplyPoolStatistics` zurückschreiben, Regel Z. 125 auf
Managerkader begrenzen, Rundreise-Test um die Rangliste ergänzen.

**P3-1 · Tore/Spiel und Nebenschlüssel der Managerspieler mischen Ligatore mit allen Spielen.** `PlayerRankingEntry.Goals` nimmt
für Managerkader die Ligatore (Datei 0x25E6E), `GoalsPerGameHundredths(e)` und der Gleichstand teilen bzw. vergleichen aber
`Player.Games` (Liga + Pokal + Europa) –
[`StatisticsPlayers.cs` Z. 188](https://github.com/kaaasi/eishockey-manager-redone/blob/9a6e2d58aa6a0f786809510a3d11a82ab30aa9ef/src/EishockeyManager.Core/StatisticsPlayers.cs#L188).
Das Original liest Pool +0x1C (Datei 0x26744/0x2674B, Gleichstand 0x260DB); Pool +0x1C der Managerspieler = Ligaspiele: Skript
über alle `FILE*.HOK` (Kaderplatz-Satz 0–3, Poolindex +0x0F, nur Spieler mit Pokal-/Europaspielen) → 257× gleich +0x06, 0× gleich
+0x06…+0x08, 16× anders (FILE77). Probe: Managerspieler `Games 10, CupGames 4, Goals 6, CupGoals 3` → Remake `Tore 3, Spiele 10,
Tore/Spiel 30`, Original 3/6 = `50` (Test rot). Der PR nennt nur den Nebenschlüssel; die Anzeige ist neu inkonsistent (vorher alle
Tore / alle Spiele). Vorschlag: Spiele der Managerspieler ohne `CupGames`/`EuropeGames`.

**Kein Befund (geprüft):**
- **#1100 em.exe:** 0x25E30 kopiert je Manager nur Kaderplatz +0x03 nach Pool +0x1B (Datei 0x25E6E–0x25EE2), sortiert Pool 1–199
  (0x25EF4–0x25F12), Torhüterquote bei Minuten > 0x18F (0x25FC7); 0x5028 überspringt Managervereine (+0x16 ≠ 0, Datei 0x5054),
  ruft 0x4DB6 nur bei 0xD0C2 = 7, zählt Spiele nur bei Toren > 0 (Datei 0x507A vor 0x50D5) – deckt sich mit `CreditSkaters`/
  `CreditGoalies`. Freie Poolspieler liegen in FILE84 in keinem Datenbankkader (Probe: 0 doppelt), also keine Doppelgutschrift.
  Reset: Mehrsaisonprobe prüft alle Poolwerte 0 nach jedem Wechsel; Prämien aller Manager folgen der Rangliste (Test über 4
  Wechsel, aktiv/passiv).
- **`[APPROX]` „Datenbankkader zusätzlich nach dem Poolpass“** akzeptiert: Ranglisten/Prämien lesen nur den Pool; die
  zusätzlichen Würfe ändern nur den Zufallsverlauf (vom PR offengelegt).
- **`MatchEngine.Live.cs` außerhalb der Grenzen:** 17 Zeilen (`Credit`, `ResetMatchCounters`), für „Statistikwerte freier
  Poolplätze im Spielbetrieb“ (E1 = C) unvermeidlich, im PR begründet; Managerpfad unverändert (`Players.Count == 0` nur verschoben).
- **Fremde Tests (R15-E2 = C/R21-D2 = A):** je Test Begründung im Kommentar; Rückschaltprobe nachgestellt: `MatchEngine.Live.cs`
  von `a5ac581` → `RngTwinProbeTests.FourSeasonChanges*` ×6 und `GameModeTests.Mode4_ReferenceValues_Unchanged` rot (7/7).
- **Erwartet offen:** #1120, #1121, #1130, #1149, #1150 offen; A198-Text (`abgleich-a667.md` Z. 160 ff.) und Kopfkommentar
  `OriginalImport.Finance.cs` Z. 101 („Betrag 0 gilt als gelöscht“ `[APPROX]`) unverändert → `pruefung-karte`.

## 3. Ausgeführte Prüfungen

SDK 10.0.402, Originaldaten aus `kaaasi/eishockey-manager-referenz` `fbe6a34`.

| Lauf (`tools/pruefen.sh`, Head `9a6e2d5`) | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4235 | 1 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 2926 | 0 | 701 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2927 | 1309 | 0 |

Der eine rote Test `LoadQuirkTests.OnlyMarkerDaySaves_GetTheOffset` liegt an neueren Referenzdaten (FILE77, Referenz-PR #47) und
ist auf `main` schon angepasst (#1153); vom PR unberührt.

**`main` (`d18f1ca`) + PR, lokal gemergt (`10a211f`, ohne Konflikt, nicht gepusht), `tools/pruefen.sh --schnell`:**

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4261 | 0 | 0 |

Kein Integrationsbefund: Ladeversatz 2 für FILE84 und Saisonende „1. Mai“ (#1141) ändern DIETZSCH/200.000 DM nicht.

**Gegenbeispiele (alle behoben):**
- #1127 (P2-1 `abschluss-tag-saison`): Probe aus dem Review → `Bad Nauheim, Soll/Ist: 1 1`, Assertion grün.
- #1134 (P2-1 `abschluss-kader-transfer`): Konsolenprobe aus dem Review → ohne/mit Fenster je `Platz=23 identisch=True Alter=43
  Ruhestand=False Besitzer=Taken/0`.
- #1146: `a1146_angebot_betrag0.py` (Betrag 0 zählt als kein Angebot); `MultiSeason_SecondRoundTrip_IsIdentical` grün.
- #1144: `SaisonendeStartordnungTests` grün (zusammen mit #1146/#1134/#1100-Tests 19/19).
- #1100: `a1100_bester_torhueter.py` → Original Kennung Weißwasser 1 (DIETZSCH −234, DE RAAF −502); Remake BestGoalie + TopScorer,
  200.000 DM, DIETZSCH 2640 min/103.

**Mutationen (temporär, je rot):** `ApplyPoolStatistics` entfernt → `SaisonendeBesterTorhueterTests` 2/3 rot; `RankingGoals` immer
alle Tore → `Ranking_OnlyPoolPlayers_ManagerSquadWithLeagueGoals` rot; Poolpass `CreditSkaters(pool, …)` entfernt bzw. Pool aus
`ResetMatchCounters` entfernt → `FourSeasonChanges_ActiveAndPassive_RankingFromPool_CountersReset` rot. Abbruchzähler im FILE84-Lauf
(2000 Schritte) und in der Mehrsaisonprobe (20.000) vorhanden. CI auf `9a6e2d5`: `build` success.

**Akzeptierte `[APPROX]`:** Datenbankkader der Computervereine zusätzlich nach dem Poolpass; Ranglisten ohne Pool wie bisher;
Reihenfolge Kaderlauf/Poolschleife (`ResolveRenewalsWithoutScreen`). **Annahmen (nicht geprüft):** Bildschirmfoto der Rangliste
(nur PR-Angabe, kein eigener Pixelvergleich); Pool +0x1F der Managerspieler (Vorlagen) unverändert aus dem Remake.
