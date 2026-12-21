# Review PR #1373 – `p8-wettbewerbe` (Runde 33, P8 Welle 3: Wettbewerbe und Statistik über die Session)

Erstreview, Claude Code (Opus 5.5), frische Sitzung ohne Implementierungskontext, geplanter Lauf 21.12.2026.
Base `ba4b999b436d735637248667e5c26a59190a4d1a` (= aktueller `main`), Head `14083808b06bc112fe6af610615662c7cfe4a806`
(Checkout: `git rev-parse HEAD` = Head, `git status --porcelain` leer). Referenz-Repo erreichbar (`git ls-remote … HEAD` =
`85f0356`), Originaldaten aus `original/`. Mutationen nur in einer temporären Arbeitskopie (`git worktree`).

## 1. Merge-Empfehlung

**Nein** für Head `1408380`, nur wegen P2-1. Der Umbau selbst ändert kein Verhalten: Die 14 Abläufe der Gruppe liefern auf
`main` und Head dieselben 70 Bilder bytegleich. `--schnell` ist grün mit denselben Zahlen wie im PR, einschließlich Abdrücken
und FILE52. Alle schreibenden Stellen der Inventur laufen über `actions.Do`. Die feste Abnahme der Spur verlangt aber „jede
umgestellte Aktion mit Test über die Session, mehrteilige mit Rücksprung bei Fehler“ (`docs/arbeitspakete.md`, Spur
`p8-team`, übernommen von `p8-wettbewerbe`). Das erfüllt nur ein Teil der Aktionen. Der Fix ist klein, nur Tests; ein
Fixlauf mit `--schnell` genügt.

Bestätigt offen (wie erwartet):
- `InfoBarWindows.Update` ruft weiter `Nation.Update(input, game) | Club.Update(input, game)`
  ([InfoBarWindows.cs:42](../../blob/14083808b06bc112fe6af610615662c7cfe4a806/src/EishockeyManager.UI/Screens/InfoBarWindows.cs#L42)).
  Dafür bleibt der markierte Übergangsweg `Update(InputState, GameState?)` in `TeamInfoWindow`/`ClubInfoWindow`; er schaltet
  die Markierung ohne Session um. Gehört zu `p8-abschluss`.
- `NationalLineupScreen.Tactics` baut `TacticsScreen` (`p8-team`) mit `host.Game!.NationalCoach!` und `AutoLineupSwitch`
  ([NationalLineupScreen.cs:171–176](../../blob/14083808b06bc112fe6af610615662c7cfe4a806/src/EishockeyManager.UI/Screens/Competitions/NationalLineupScreen.cs#L171)).
  Die Inventurzeilen 167/168/170 (`SetAutoLineup`, `CloseTactics`, `OnNationalTacticsLeft`) laufen damit noch direkt. Sie
  hängen an `p8-team`.
- Die Sperre (Fehler statt Bericht) kommt erst in `p8-abschluss`. Der Bericht zeigt „Bildschirme: 51, neue Signatur: 25,
  alte Signatur: 26“, keiner davon aus `Screens/Competitions`, `Screens/Statistics` oder `TableScreen`.

## 2. Befunde

**P2-1 – Abnahme „jede umgestellte Aktion mit Test über die Session“ nur teilweise erfüllt.**
`WettbewerbeSessionTests` prüft nur WM-Kader „auto“ und Freundschaftsspiel. Ungeprüft über die Session sind die sechs
Aufrufe in `NationalLineupScreen`
([L104](../../blob/14083808b06bc112fe6af610615662c7cfe4a806/src/EishockeyManager.UI/Screens/Competitions/NationalLineupScreen.cs#L104),
[L132](../../blob/14083808b06bc112fe6af610615662c7cfe4a806/src/EishockeyManager.UI/Screens/Competitions/NationalLineupScreen.cs#L132),
[L155](../../blob/14083808b06bc112fe6af610615662c7cfe4a806/src/EishockeyManager.UI/Screens/Competitions/NationalLineupScreen.cs#L155),
[L159](../../blob/14083808b06bc112fe6af610615662c7cfe4a806/src/EishockeyManager.UI/Screens/Competitions/NationalLineupScreen.cs#L159),
[L186](../../blob/14083808b06bc112fe6af610615662c7cfe4a806/src/EishockeyManager.UI/Screens/Competitions/NationalLineupScreen.cs#L186)),
`ToggleNomination` (NationalSquadScreen.cs:77), die Markierung zum Zusehen
([TeamInfoWindow.cs:121](../../blob/14083808b06bc112fe6af610615662c7cfe4a806/src/EishockeyManager.UI/Screens/Competitions/TeamInfoWindow.cs#L121))
und die Auslosung live
([DebCupDrawLive.cs:134](../../blob/14083808b06bc112fe6af610615662c7cfe4a806/src/EishockeyManager.UI/Screens/Competitions/DebCupDrawLive.cs#L134)).
Ein Rücksprungtest für die mehrteilige Aktion Freundschaftsspiel (`PlayFriendly` + Code 0xD in einem `Do`) fehlt ebenfalls.
- Beleg A: Mutation in temporärer Kopie: alle sechs `actions.Do` in `NationalLineupScreen` durch direkte Aufrufe ersetzt
  (`ClearFormation`, `ClickPlayer[InMatch]`, `SwitchOffAutoLineup`, `ClearSlot[InMatch]`, `OnNationalLineupLeft`).
  `EM_REQUIRE_GAMEDATA=1 dotnet test tests/EishockeyManager.UI.Tests --filter "…National|…Wettbewerbe|…Session|…Architektur|…B31|…FeldspielerSechs|…LineupPenalty|…Bildschirme"`
  → `Passed: 84, Failed: 0`.
- Beleg B: Mutation `DebCupDrawLive.cs:134` → `actions.View.Game.OnDebCupDrawLive(count)` und `TeamInfoWindow.cs:121` →
  `game.ToggleWatch(game.Clubs[club])`; Filter `…Zusehen|…Watch|…DebCup|…Tagesmerker|…SpielkernQuellen|…Session|…OriginalDialogCallers|…NoSpaceKey|…EuropeanCupPage`
  → `Passed: 86, Failed: 0`.
- Fix: `WettbewerbeSessionTests` um je einen Commit-Zähler-Schritt für Nationalaufstellung (Leeren „C“, Spielerklick, Platz
  leeren, Verlassen), Einzelnominierung, Markierung und Auslosung live erweitern. Dazu kommt ein Rücksprungtest für das
  Freundschaftsspiel: Ausnahme in der Aktion → `Rollbacks` + 1, Spielstand gleich dem Stand davor. Das Verhalten selbst ist
  korrekt, siehe Abschnitt 3.

**P3-1 – Zeichenwege lesen weiter `Host.Game` statt `view`.** `p8-muster.md` Nr. 4 verlangt: „`Draw` liest nur über
`view.Game`“. Aus `Draw` heraus lesen aber weiter `Host.Game`:
[CupPairingsScreen.cs:189](../../blob/14083808b06bc112fe6af610615662c7cfe4a806/src/EishockeyManager.UI/Screens/Competitions/CupPairingsScreen.cs#L189) (`DrawScreen`),
[LeaguePairingsScreen.cs:244](../../blob/14083808b06bc112fe6af610615662c7cfe4a806/src/EishockeyManager.UI/Screens/Competitions/LeaguePairingsScreen.cs#L244),
[EuropeanCupScreen.cs:216](../../blob/14083808b06bc112fe6af610615662c7cfe4a806/src/EishockeyManager.UI/Screens/Competitions/EuropeanCupScreen.cs#L216),
[StrengthScreen.cs:68](../../blob/14083808b06bc112fe6af610615662c7cfe4a806/src/EishockeyManager.UI/Screens/Statistics/StrengthScreen.cs#L68)
sowie die lesenden Eigenschaften (`Overview`, `Group`, `Rankings` …; im PR als Restlücke genannt). Das ändert kein Verhalten,
denn `Host.Game` folgt der Session. Beleg: `grep -rn "Host\.Game\|host\.Game" src/EishockeyManager.UI/Screens/{Competitions,Statistics} src/EishockeyManager.UI/Screens/TableScreen.cs`
liefert 47 Treffer. Wenn `p8-abschluss` `ScreenHost.Game` entfernt, muss es diese Dateien der Gruppe anfassen. Empfehlung:
im Fixlauf mitnehmen oder als Bedarf für `p8-abschluss` in den Status der Spur schreiben.

**P3-2 – Lambdas in `NationalLineupScreen` ignorieren den Spielstand der Aktion.** `actions.Do(_ => coach.…)` nutzt den
vorher aus `actions.View` gelesenen `NationalCoach` statt `game.NationalCoach`. Das ist heute gleichwertig: Dasselbe Objekt
wird im selben Frame aufgelöst, und `Do` arbeitet ohne Ausnahme auf demselben Spielstand. Es widerspricht aber der Absicht
von Muster Nr. 2 (nur Werte vorab, keine Verweise in den Spielstand). Mit `game.NationalCoach!` wäre es robust gegen spätere
Änderungen an `Do`. Nur Verdacht/Stil, kein Fehlerfall gefunden.

## 3. Ausgeführte Prüfungen

- **Gegenbeispiel `WettbewerbeSessionTests` per Rückschaltprobe:** `NationalSquadScreen.cs` und `FriendliesScreen.cs` auf
  `ba4b999` zurückgesetzt → rot, `Assert.Equal() Failure: Expected: 1, Actual: 0` (WM-Kader). Nur `FriendliesScreen.cs`
  zurückgesetzt → rot, `Expected: 2, Actual: 1` (WettbewerbeSessionTests.cs:60). Auf Head grün.
- **Bytegleich mit `main`** (`dotnet run --project src/EishockeyManager.Tools -- screens gamedata <ziel> <ablauf>` in je einer
  Arbeitskopie von Base und Head, dann `diff -rq`): `cup-paarungen`, `paarungen-liga`, `pixel-paarungen`, `nationalteam`,
  `nationalteam-2`, `nationalteam-taktik`, `statistik`, `statistiken`, `statistiken-verein`, `wm-statistik`,
  `tabelle-original`, `tabelle-saison2`, `tabellen`, `tabellen-pokale`. 70 Bilder auf beiden Seiten, 0 Unterschiede, kein
  Ablauf scheitert.
- **Inventur `p8-session.csv`** (Competitions, Statistics, TableScreen) gegen den Diff: `OnDebCupDrawLive`, `PlayFriendly`
  (+ `FriendlyPlayed` im selben `Do`), `NationalLineupScreen` 102/130/131/152/157/159/179, `AutoNominate`,
  `ToggleNomination`, `ToggleWatch` laufen über `actions.Do`. Die Zeilen 167/168/170 laufen über `Tactics` und sind offen
  (siehe oben). Die Statistics-Zeilen (`Finance`, `MonthlyIncome` …) sind nach F4 A reine Getter aus `p8-kern`; `HighscoreRules`
  ist laut Inventur ein Fehlalarm.
- **`OnDebCupDrawLive`:** Der Aufruf bleibt Ereignis des Kerns, nur im Zweig „Aber klar“ von `Update`. Konstruktor, `Create`
  und `Draw` ziehen nicht, der Diff berührt dort nur das Lesen über `view`.
- **Live:** `NationalLineupScreen` mit `InMatch` ruft `actions.Do` während des Live-Tags. `GameSession.Do` führt das bei
  `_depth > 1` geschachtelt ohne eigenen Rückfallpunkt aus (GameSession.cs:95–105). Das entspricht dem bisherigen direkten
  Aufruf; `NationalCoachLiveInterventionScreenTests` ist grün.
- **Dateigrenzen:** Der Diff berührt nur `Screens/Competitions/**`, `Screens/Statistics/**`, `TableScreen.cs`, einen neuen
  Test und den eigenen Statusabschnitt in `docs/arbeitspakete.md`. Gemeinsame und geteilte Bausteine (`InfoBarWindows`,
  `TeamUi`, `Screen.cs` …) sind unverändert.
- **Architektur:** `SignaturBerichtTests` grün; keine Datei der Gruppe mit alter Signatur.
- **`tools/pruefen.sh --schnell`** auf Head (SDK 10.0.402, Build Release mit Warnungen als Fehler, Kommentarprüfung):

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4950 | 0 | 0 |

  Das ist dieselbe Zahl wie im PR. Abdrücke, FILE52 Tag 1–8 und der Rauchtest der Abläufe sind Teil dieses Laufs. Die Läufe
  ohne Daten sind nach der Vorgabe für P8-Gruppenspuren nicht ausgeführt (`--schnell`); die CI übernimmt sie.
- **`[APPROX]`:** keine neuen. Die Marken `[REMAKE]` an den Übergangswegen der Info-Fenster sind akzeptiert.
- **Annahmen (nicht geprüft):** Verhalten unter Last (`SaveGame.Save` je Spielerklick in der Nationalaufstellung, 30–50 ms
  laut Muster) nicht gemessen.
