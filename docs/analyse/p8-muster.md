# P8 – Muster für die Gruppenspuren (Ergebnis `p8-kern`)

Grundlage: [p8-session.md](p8-session.md), Entscheidung R33-E1 (F1 B, F2 D, F3 B, F4 A, F5 A). Diese Seite beschreibt, was
`p8-kern` bereitstellt und wie eine Gruppenspur (`p8-team`, `p8-wettbewerbe`, `p8-live`, `p8-rest`) einen Bildschirm umstellt.

## Was der Kern bereitstellt

- `GameSession` (`src/EishockeyManager.Core/GameSession*.cs`): `Continue()`, `ContinueLive(driver)`, `StartLive(onHalt)`,
  `Do(action)`/`Do<T>(func)` mit Rückfallpunkt (`SaveGame.Save` vorher, `SaveGame.Load` nur bei Ausnahme oder Abbruch);
  `Replace`, `End`; Zähler `Version`, `Replacements`, `Rollbacks`, `Commits`.
- `GameView` (Lesesicht, folgt Ersetzen und Rücksprung) und `GameActions` (Aktionen über die Session), beide in
  `GameSession.Access.cs`. `GameView.Of(game)` ist nur Übergangsweg und Testaufbau.
- `ScreenHost.Session`; `ScreenHost.Game` bleibt bis `p8-abschluss` daneben (Lesen folgt der Session, Setzen ersetzt deren Stand
  bzw. legt sie an, `null` beendet das Spiel). `ScreenHost.View`, `ScreenHost.Actions`.
- `Screen`: neue Signaturen `Update(InputState, GameActions)` und `Draw(Surface, GameView)`. Übergangsweg: Der Host ruft weiter
  `Update(InputState)`/`Draw(Surface)`; deren Grundfassung ruft die neuen mit `Host.Actions`/`Host.View`.
- Live: `LiveSession.Start(GameActions)` (Tag der Session des Hosts); `LiveSession.Run` gibt `LiveRun` mit
  `BeginIntervention`/`EndIntervention` für Eingriffe als Teil der Transaktion des Tags.

## Einen Bildschirm umstellen (Muster `Manager/YouthScreen.cs`, `Team/TrainingScreen.cs`)

1. `override Update(InputState input)` → `override Update(InputState input, GameActions actions)`, `override Draw(Surface s)` →
   `override Draw(Surface s, GameView view)`. Nur die neuen Signaturen überschreiben.
2. Jede Änderung am Spielstand in `Update` als `actions.Do(game => …)`; Werte, die die Aktion braucht, vorher in lokale Variablen
   (keine Schleifenvariablen fangen). Mehrteilige Aktionen in **einem** `Do` (alles oder nichts).
3. Häufige Eingaben (Überstreichen, gehaltene Taste) nur bei tatsächlicher Änderung als Aktion: jede Aktion kostet ein
   `SaveGame.Save` (30–50 ms).
4. `Draw` liest nur über `view.Game`. Keine Verweise in den Spielstand über Frames halten (`Club`, `Player`, Trainingsplan):
   nach einem Rücksprung ist `view.Game` ein neues Objekt. Je Aufruf auflösen oder an `view.Version` neu auflösen.
5. `GameActions` und `GameSession` nie in einem Feld ablegen (auch nicht in Lambdas, die in Feldern landen) – das prüft
   `tests/EishockeyManager.UI.Tests/Architektur/SignaturBerichtTests.cs` als Fehler.
6. `Enter` und Konstruktoren ändern nichts (AGENTS.md §4); Ausnahmen sind nur die dort genannten Ereignisse.
   `GameState.OnMainMenu` (`MainMenuScreen.BuildMenu`) läuft vorerst noch direkt: Als Aktion der Session sichert es bei jedem
   Aufbau des Hauptmenüs einen Rückfallpunkt, und das scheitert an Testaufbauten mit Spielern ohne ID (Szenario
   `transfer-vertrag`: „Spielstand nicht speicherbar: SCHMEISSER hat die ungültige ID 0“). Die Umstellung folgt, sobald
   Szenarien und Tests einen Werkzeugzugang zur ID-Vergabe haben (`InternalsVisibleTo` laut F2 D).
7. Testaufbauten, die über die Session laufen, müssen speicherbar sein (`SaveGame.Save`): Spieler mit ID, keine doppelten IDs.

## Geteilte Bausteine

Endgültige Regel: Bausteine, die in `Draw` lesen, bekommen den Spielstand bzw. `GameView` als Parameter (`MenuLamps.Red`,
`NewsBar.Draw`/`Shown`, `InfoBarWindows.Draw`, `PlayerDataContext.Create` lesen nur und behalten `GameState`); Bausteine, die
ändern, bekommen `GameActions` oder liefern die Änderung als Delegat an den Bildschirm (`AutoLineupSwitch.Set` läuft im
aufrufenden Bildschirm über `actions.Do`). Kein Baustein holt sich den Spielstand über `ScreenHost`: `TeamUi.OwnClub(GameView)`
ist die endgültige Signatur, `TeamUi.OwnClub(ScreenHost)` nur Übergangsweg. `NewsBar.Update(ScreenHost, …)` behält den Host
zum Öffnen des Posteingangs.

## Bericht

`SignaturBerichtTests.Bericht_BildschirmeMitAlterSignatur` listet in der Testausgabe die Bildschirme, die noch die alten
Signaturen überschreiben (Arbeitsliste der Gruppenspuren; Stand nach `p8-kern`: 51 Bildschirme, 3 umgestellt –
`YouthScreen`, `TrainingScreen`, `MainMenuScreen`). `p8-abschluss` macht daraus einen Fehler und entfernt die Übergangswege.
