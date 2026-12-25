# P8 – Muster für die Gruppenspuren (Ergebnis `p8-kern`)

Grundlage: [p8-session.md](p8-session.md), Entscheidung R33-E1 (F1 B, F2 D, F3 B, F4 A, F5 A). Diese Seite beschreibt, was
`p8-kern` bereitstellt und wie eine Gruppenspur (`p8-team`, `p8-wettbewerbe`, `p8-live`, `p8-rest`) einen Bildschirm umstellt.

## Was der Kern bereitstellt

- `GameSession` (`src/EishockeyManager.Core/GameSession*.cs`): `Continue()`, `ContinueLive(driver)`, `StartLive(onHalt)`,
  `Do(action)`/`Do<T>(func)` mit Rückfallpunkt (`SaveGame.Save` vorher, `SaveGame.Load` nur bei Ausnahme oder Abbruch);
  `Replace`, `End`; Zähler `Version`, `Replacements`, `Rollbacks`, `Commits`; `CurrentLive` (zuletzt gestarteter Live-Tag).
- `GameView` (Lesesicht, folgt Ersetzen und Rücksprung) und `GameActions` (Aktionen über die Session), beide in
  `GameSession.Access.cs`. Ohne Session: `default(GameView)` bzw. `default(GameActions)`.
- **Aktionskatalog** (R34-D3 = A, `p5-module.md` F8): je Modul eine Struktur an `GameActions` in einer Datei des Modulordners, z. B.
  `actions.Transfers.Offer(player)` (`Transfer/TransferActions.cs`), `actions.Squads.ClearLineup()` (`Kader/SquadActions.cs`). Eine
  Methode ist genau ein `Session.Do`. Verweise auf Spieler, Vereine und Angebote löst sie im laufenden Spielstand auf
  (`TransferReferences`), die Oberfläche reicht sie einfach durch.
- **Schreibrechte** (`p5-sperre`): Ändernde Methoden, Setter und `Do` sind `internal`; Sammlungen gibt der Kern nur lesend heraus und
  schreibt selbst über `Writable<Name>` (`[StateName]` hält den Feldnamen im Spielstand). `Manager` und `Club` ändert nur der Teil
  im Ordner des besitzenden Moduls (`Set<Name>`, `AddMoneyThirds` …). Das prüfen `SperreTests` und `ModulzugriffeTests` (dort auch die
  Obergrenze der Zugriffe je Modulpaar).
- `ScreenHost.Session`, `ScreenHost.View`, `ScreenHost.Actions`; `ScreenHost.Start(game)` (neu, laden, importieren: legt die
  Session an bzw. ersetzt ihren Stand), `ScreenHost.EndGame()` (Spielende). `ScreenHost.Game` gibt es nicht mehr; Werkzeuge und
  Tests lesen über `View` bzw. `ScreenDriver.Game`.
- `Screen`: nur die Signaturen `Update(InputState, GameActions)` und `Draw(Surface, GameView)`; der Host übergibt
  `Host.Actions`/`Host.View`. Ein Bildschirm, der einen anderen einbettet, reicht beide weiter.
- Live: `LiveSession.Start(GameActions)` (Tag der Session des Hosts); `LiveSession.Run` gibt `LiveRun` mit
  `BeginIntervention`/`EndIntervention` für Eingriffe als Teil der Transaktion des Tags.

## Einen Bildschirm umstellen (Muster `Manager/YouthScreen.cs`, `Team/TrainingScreen.cs`)

1. `override Update(InputState input)` → `override Update(InputState input, GameActions actions)`, `override Draw(Surface s)` →
   `override Draw(Surface s, GameView view)`. Nur die neuen Signaturen überschreiben.
2. Jede Änderung am Spielstand in `Update` über eine Aktion des Katalogs, nicht über ein Lambda. Fehlt sie: Methode in der
   Katalogdatei des Moduls, dessen Kernmethode sie ruft, dazu ein Test mit `[CatalogAction]` (`KatalogAbdeckungTests` vergleicht die Zahlen).
   Mehrteilige Aktionen in **einer** Methode (alles oder nichts, Muster `SquadActions.LeaveTactics` mit Test auf Rücksprung). Texte,
   Bildschirmlage und Prüfungen vor der Eingabe bleiben in der Oberfläche.
3. Häufige Eingaben (Überstreichen, gehaltene Taste) nur bei tatsächlicher Änderung als Aktion: jede Aktion kostet ein
   `SaveGame.Save` (30–50 ms).
4. `Draw` liest nur über `view.Game`. Keine Verweise in den Spielstand über Frames halten (`Club`, `Player`, Trainingsplan):
   nach einem Rücksprung ist `view.Game` ein neues Objekt. Je Aufruf auflösen oder an `view.Version` neu auflösen.
5. `GameActions` und `GameSession` nie in einem Feld ablegen (auch nicht in Lambdas, die in Feldern landen) – das prüft
   `tests/EishockeyManager.UI.Tests/Architektur/SignaturBerichtTests.cs` als Fehler.
6. `Enter` und Konstruktoren ändern nichts (AGENTS.md §4); Ausnahmen sind nur die dort genannten Ereignisse.
   Der Aufbau des Hauptmenüs ruft `GameSession.OnMainMenu` (`MainMenuScreen.BuildMenu`), ein Ereignis ohne Rückfallpunkt: Es folgt
   auf keine Eingabe, und ein Rückfallpunkt je Aufbau scheitert an Testaufbauten mit Spielern ohne ID (Szenario `transfer-vertrag`).
7. Testaufbauten, die über die Session laufen, müssen speicherbar sein (`SaveGame.Save`): Spieler mit ID, keine doppelten IDs.

## Eingriffe am Live-Halt (`p8-live`, P3-1 aus `reviews/2026-12-21-p8-kern.md`)

Während ein Live-Tag an einem Halt wartet, läuft die Transaktion des Tags (F5 A). Aktionen der Oberfläche in dieser Zeit – auch die
der Bildschirme eines Eingriffs (Aufstellung, Taktik „im Spiel“) – bekommen **keinen eigenen Rückfallpunkt**: Wirft eine, bliebe
ihr Teilzustand stehen, und der Tag wartete weiter am Halt (`GameSession.InTransaction`), sodass jede spätere Aktion ohne
Rückfallpunkt in ihm liefe. Deshalb:

1. Jeden Eingriff am Halt als **eine** Aktion ausführen: `LiveIntervention.Act(run, actions, matches => matches.SetEffort(…))` mit den
   Aktionen aus `actions.Matches` (`Spiel/MatchActions.cs`: Einsatz, Angriff, Reihe, Lampe „Schnelldurchlauf“, Spieloptionen vor und nach
   der Leertaste, Rückstellen am Ende des Tags), `LiveIntervention.Act(run, () => run.BeginIntervention(…))` bzw. `run.EndIntervention()` für Beginn und Ende des Eingriffs über Kopf/Logo.
2. Wirft der Eingriff, bricht `Act` den Tag über `LiveRun.Abort` ab (Session auf dem Stand vor dem Tag, `Game` ein neues Objekt)
   und wirft weiter. Beleg: `LiveSessionUmbauTests.FehlerImEingriff_BrichtDenTagAb`.
3. `LiveTeam` (Spielkader einer laufenden Paarung) steht nicht im Spielstandformat; er lebt nur in der Rechnung des Tags.
   Änderungen daran gehören trotzdem zur Transaktion des Tags (ein Abbruch rechnet den Tag vom Rückfallpunkt neu) und laufen
   darum als Aktion wie oben.
4. Das Ende eines Eingriffs gehört in `Update`, nicht in `Enter`: Der Rahmen `LiveInterventionFrame` umschließt Aufstellung und
   Taktik „im Spiel“ und beendet den Eingriff in der Eingabe, in der sie zum Live-Bildschirm zurückkehren. So zeigt schon das
   erste Bild danach den übernommenen Spielkader (Original: erst übernehmen, dann neu aufbauen). Tests finden den
   Eingriffsbildschirm über `LiveIntervention.Current(host)`. Verweise in den Spielstand
   darf der Live-Bildschirm über die Bilder eines Tags halten: Im Erfolgsfall bleibt `Game` dasselbe Objekt, ein Rücksprung
   beendet den Tag.

Wirft eine Aktion eines Eingriffsbildschirms selbst (Aufstellung, Taktik) ohne `Act`, bricht der Host den Tag ab:
`ScreenHost.Update` und `ScreenHost.Draw` fangen jede Ausnahme des Bildschirms, rufen `LiveRun.Abort` für einen wartenden Tag
(`GameSession.CurrentLive`) und werfen weiter (Beleg: `HostAbbruchTests`).

Außerhalb des Live-Tags kann ein Bildschirm nach einem Rücksprung offen bleiben. In Aktionen löst der Katalog Verweise auf. Hält der
Bildschirm sie über mehrere Bilder und liest daraus (Fenster, Abfragen), löst er sie selbst neu auf: beim Zugriff über die ID (`ContractsScreen.Resolve`) oder beim Wechsel von
`GameView.Version` (`TransferScreen`, `TransferReferences`). „Dasselbe Spiel“ vergleicht `ScreenHost.GameKey`, nicht das Objekt
`GameState`. Jedes Feld mit einem Verweis in den Spielkern steht mit Begründung in `RuecksprungVerweiseTests.KnownFields`.

## Geteilte Bausteine

Endgültige Regel: Bausteine, die in `Draw` lesen, bekommen den Spielstand bzw. `GameView` als Parameter (`MenuLamps.Red`,
`NewsBar.Draw`/`Shown`, `InfoBarWindows.Draw`, `PlayerDataContext.Create` lesen nur und behalten `GameState`); Bausteine, die
ändern, bekommen `GameActions` und rufen den Katalog. Kein Baustein holt sich den Spielstand über `ScreenHost`: `TeamUi.OwnClub(GameView)`
ist die einzige Signatur. `InfoBarWindows.Update(InputState, GameActions)` schaltet die Markierung zum Zusehen als Aktion.
`NewsBar.Update(ScreenHost, …)` behält den Host zum Öffnen des Posteingangs.

## Architekturtest

`SignaturBerichtTests` prüft als Fehler: alte Signaturen und `ScreenHost.Game` fehlen; kein Typ der Oberfläche hält
`GameActions`/`GameSession` in einem Feld; `Draw`, `Enter` und Konstruktoren der Bildschirme rufen keine Aktion der Session
direkt auf (IL-Leser `IlCalls`, ohne Lambdas und Hilfsmethoden).
