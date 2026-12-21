# Review PR #1386 – `p8-abschluss` (Runde 33, P8 Welle 4: Sperre, `ScreenHost.Game` entfernt)

Erstreview, Claude Code (Opus 5.6), frische Sitzung ohne Implementierungskontext, geplanter Lauf 21.12.2026.
Base `bfbfbfffc04dfe89d5760e3b8ee4bafa7b6a8796`, Head `189ab29aa4be0ccd9e1b30f97c011d7cee6c6a06`
(Checkout: `git rev-parse HEAD` = Head, `git status --porcelain` leer). Referenz-Repo erreichbar (`git ls-remote … HEAD` =
`85f0356`), Originaldaten aus `original/`. Mutationen und Proben nur in getrennten Arbeitskopien (`git worktree`).
`main` steht inzwischen auf `2fe040d` (#1387, nur `docs/**`); `git merge-tree` mit dem Head ergibt keinen Konflikt.

## 1. Merge-Empfehlung

**Ja** für Head `189ab29`. Kein P0–P2. Der Umbau ändert kein Verhalten: Verlauf FILE52, Abdrücke und Bildschirmfotos sind auf Base
und Head gleich. Der neu gesetzte Sollwert der Live-Probe ist durch eine Regel aus `verlauf-saison-fix` erklärt, nicht durch P8
(Rückschaltung dieser einen Regel auf dem Head ergibt wieder den alten Wert). Offen sind zwei Lücken der Architekturtests (P3).

## 2. Befunde

**P3-1 – `SperreTests` sieht öffentliche Felder und `required`-Setter nicht.**
[`SperreTests.cs:31`](../../blob/189ab29aa4be0ccd9e1b30f97c011d7cee6c6a06/tests/EishockeyManager.UI.Tests/Architektur/SperreTests.cs#L31)
prüft nur Eigenschaften und nimmt alle `required`-Mitglieder pauschal aus. Eine Reflexionsprobe über die gebaute
`EishockeyManager.Core.dll` zeigt neben den 9 Feldern der Liste und `GameSetup`/`ManagerSetup` noch fünf öffentliche
`required`-Setter: `Manager.ClubIndex`, `TransferListing.Price`, `PoolSlot.Player`, `PoolSlot.Club`, `TalentSearch.TicksLeft`.
Dazu kommen zwei öffentliche statische Testzähler (`OriginalMinutes.FastCupCalls`, `MinuteLoopCalls`). Belege:

| Probe (Arbeitskopie des Heads) | Ergebnis |
|---|---|
| `public int OpenProbeField;` in `GameState`, `--filter "FullyQualifiedName~SperreTests"` | grün (2/2), Feld unbemerkt |
| `view.Game.ActiveManager.ClubIndex = …;` in `TrainingScreen.Draw`, `--filter "…SignaturBerichtTests\|…SperreTests"` | baut, grün (8/8) |
| Vergleich: `view.Game.FinanceDay = 3;` an derselben Stelle | Build scheitert (CS0200), Sperre wirkt |

Der PR nennt die `required`-Mitglieder als Ausnahme; die UI schreibt heute keines davon. C# lässt für `required` in öffentlichen
Typen keinen `internal`-Setter zu. Vorschlag: die fünf namentlich in die Liste aufnehmen und `GetFields` mitprüfen; Rest mit P5.

**P3-2 – `KeinFeldMitAktionenOderSession` übersieht `GameActions?`.**
[`SignaturBerichtTests.cs:103`](../../blob/189ab29aa4be0ccd9e1b30f97c011d7cee6c6a06/tests/EishockeyManager.UI.Tests/Architektur/SignaturBerichtTests.cs#L103)
vergleicht den Feldtyp genau. Probe: `private GameActions? _held = null;` in `TrainingScreen`,
`--filter "FullyQualifiedName~SignaturBerichtTests"` → grün (6/6). `GameActions` ist eine Struktur, der Nullable-Typ also ein anderer.
Vorschlag: `Nullable.GetUnderlyingType(f.FieldType) ?? f.FieldType`. Im heutigen Code gibt es kein solches Feld.

**Erwartet offen (bestätigt):** Mutierende Methoden und `IReadOnlyList` folgen mit P5 (R33-E5 = D). `MainMenuScreen.cs:122` ruft
`GameState.OnMainMenu` direkt auf (`p8-muster.md` Nr. 6). #1350 ist offen und im Import jetzt als `[APPROX]` markiert. Die Reste aus
#1361 stehen im PR.

**Besonders geprüft, ohne Befund:**
- *Sollwert der Live-Probe* (`LiveSpieltagMitEingriff_AbdruckUnveraendert`): siehe Tabelle in Teil 3. Auslöser ist die Satzfolge in
  `UnsolicitedOfferRules.Bidder` (`recordOrder`, Mitschnitt FILE84), also eine belegte Regel des Originals.
- *Abbruch am Host:* `LiveRun.Abort` wirkt nur an einem Halt (`Day` gesetzt). Hat `LiveIntervention.Act` schon abgebrochen oder der
  Spielkern selbst geworfen, ist `Completed` wahr und der Host bricht nicht doppelt ab. Die ursprüngliche Ausnahme kommt unverändert an.
- *Öffentliche Setter:* 189 auf Base, 21 auf dem Head (9 der Liste, 12 `GameSetup`/`ManagerSetup`). Alle neun schreibt die UI in
  `actions.Do` (Taktik, Training, Aufstellung, Stadion, Spieloptionen).
- *`InternalsVisibleTo`:* `Core.Tests` (schon vorher), `UI.Tests`, `emtool`. Weder UI noch Desktop oder Viewer.
- *Kern sonst unverändert:* Ohne die `internal`-Änderungen bleiben im Diff von `src/EishockeyManager.Core` nur `CurrentLive`,
  `LiveRun.Session` (`internal`), `HasStocks` samt Prüfung beim Laden, das Entfernen von `GameView.Of` und Kommentare.
- *Speichern/Laden:* Schema bleibt 74, kein neues Feld im Spielstand, `tag.ems` auf Base und Head bytegleich.
- *Laden ohne Börse:* `NewGame.Create` und `InitializeManagerSystems` (Import) legen die Börse immer an, auch schon in `a6d59927`,
  dem Commit, der Schema 74 eingeführt hat (Import dort über den Zugriff `_ = Stocks`). Ein dort aus FILE52 importierter und
  gesicherter Stand lädt auf dem Head (`emtool hok export`, „Prüfsummen gültig“). Ältere Schemata lehnt das Laden ohnehin ab.
- *Zählweise in `p8-session.md`:* aus der CSV nachgezählt, 63 Aktions-Ziele und 100 Kern-Aufrufe (ohne `Tools`/`Testing`).

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` (alle drei Läufe, Head `189ab29`, SDK 10.0.402, Ergebnis: bestanden):

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 5058 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3150 | 0 | 883 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3151 | 1907 | 0 |

Rückschaltproben und Gegenproben (`EM_REQUIRE_GAMEDATA=1 dotnet test tests/<Projekt> -c Release --filter "FullyQualifiedName~<Klasse>"`):

| Mutation | Klasse | Ergebnis |
|---|---|---|
| `run.Abort()` in `ScreenHost.Update` entfernt | `HostAbbruchTests` | rot (`run.Aborted` falsch) |
| Prüfung `HasStocks` im Reader entfernt | `AbfragenOhneAnlegenTests` | rot (`Laden_OhneBoerse_Beschaedigt`) |
| `m.Day` statt `m.DateDay` in `InboxScreen` | `PosteingangDatumTests` | rot bei Wurf 3, grün bei Wurf 0 |
| Setter `GameState.FinanceDay` wieder öffentlich | `SperreTests` | rot |
| `InternalsVisibleTo` für `EishockeyManager.UI` | `SperreTests` | rot |
| `Host.Actions.Do(…)` in `TrainingScreen.Draw` | `SignaturBerichtTests` | rot |
| IL-Leser liefert keine Aufrufe | `SignaturBerichtTests` | rot (Gegenprobe `IlLeser_FindetAktionInUpdate`) |
| IL-Leser mit falscher Operandenlänge | `SignaturBerichtTests` | rot |
| keine: „Abbruch mitten im Tageswechsel lässt den Spielstand unverändert“ | `SessionRueckfallTests` | grün (6/6) |
| `Restore(…)` in `GameSession.Do` entfernt | `SessionRueckfallTests` | rot, darunter beide Abbruchtests |
| WM-Zusatzwurf für jede Paarung | `TieShootoutScoreTests` | rot (Test ohne Tautologie) |

Sollwert der Live-Probe (Test des jeweiligen Stands, `--filter "…LiveSpieltagMitEingriff_AbdruckUnveraendert"`):

| Stand | Ergebnis |
|---|---|
| `aed4655` (Merge p8-live) und `6f82d2a^1` | grün mit `79A13EB3A701C775` |
| `6f82d2a` (Merge verlauf-saison-fix) | rot |
| Base `bfbfbff` | rot, Ist `623349D4D244AE28` = neuer Sollwert |
| Head | grün mit `623349D4D244AE28` |
| Head, nur `recordOrder` in `UnsolicitedOfferRules.Bidder` abgeschaltet | Ist `79A13EB3A701C775` = alter Sollwert |

Feste Abnahme „Spurgruppe P8“:
- **Abdrücke:** `RngTwinProbeTests` und Mehrsaisonproben im Lauf mit Originaldaten grün. Neu gesetzt ist nur der Wert oben.
- **Verlauf FILE52 Tag 1–8:** Nachbau von `tools/dosbox/verlauf-remake.ps1` (Modus einzeln, srand +2 s, nachgezogen 0): je Tag
  0 Abweichungen und Rundreise 0; `tag.ems` und `zuege.txt` auf Base und Head an allen Tagen gleich (SHA-256).
- **Bildschirmfotos:** alle 85 Abläufe außer `verlauf-tag` je auf Base und Head fehlerfrei. Von 416 Bildern sind 403 bytegleich
  (der PR zählt mit `verlauf-tag` 419/406). Die 13 übrigen weichen nur in der Uhrzeitzeile ab y = 188 ab, `speichern-original/03_infofeld`
  zusätzlich in der Pfadzeile. Zwei Läufe der Base unterscheiden sich in genau denselben 13 Dateien.
- **CI:** `build` auf dem Head grün.

Akzeptierte `[APPROX]`: Datumszeile beim Import der Nachrichten (`OriginalImport.Messages.cs`, #1350); das Verhalten bestand schon
vorher, neu ist nur die Marke. Annahme: Der Desktop fängt Ausnahmen aus `ScreenHost.Update` nicht ab (`DesktopGame.cs:139`, nur
gelesen), der Rücksprung am Host zählt dort also erst für künftige Aufrufer.
