# Review PR #1185 – Spur `spielordner` (P6)

Reviewer: Claude Code (Sonnet 5.5), frische Sitzung, geplanter Lauf, unbeaufsichtigt. Keine Mitarbeit am PR.
Geprüft: Base `3bb277945c656a9c05687b32472616bca78d3fa7`, Head `a97f7fd90076da254827535dcd0c53ac76f40f27`
(`git rev-parse HEAD` = Head, `git status --porcelain` leer; SDK 10.0.402; Originaldaten aus dem Referenz-Repo, `original/gamedata`).

## 1. Merge-Empfehlung

**Nein** für diesen Head (`review-nein`): ein offenes P2 (Befund 1, nach `zusammenarbeit.md` §6 Nr. 5 vor Merge zu beheben). Die Korrektur
ist eine Zeile plus Test; danach reicht Delta-Prüfung der Leitstelle (nur P2/P3). Teil 1 (Schreibweise, Suchreihenfolge, gemerkter Pfad) und
die Startlogik ohne Daten sind sonst abnahmefähig.

## 2. Befunde

**P2-1 – `FolderPicker` probiert `kdialog` nie, wenn `zenity` fehlt**
[`FolderPicker.cs` Zeilen 22–23](https://github.com/kaaasi/eishockey-manager-redone/blob/a97f7fd90076da254827535dcd0c53ac76f40f27/src/EishockeyManager.Desktop/FolderPicker.cs#L22-L23):
`Run("zenity", …) ?? Run("kdialog", …)`. Fehlt `zenity`, wirft `Process.Start` eine `Win32Exception`; die fängt der äußere `try` in `Pick()`
und liefert null – der `??`-Zweig wird nie erreicht. Linux-Nutzer mit KDE ohne `zenity` bekommen so keine Ordnerwahl (Ziehen bleibt).
Beleg (Probe, Reflection auf den Release-Build, Stand Head; Hilfsprojekt außerhalb des Repos):
- Nur Attrappe `kdialog` im `PATH` (gibt `/tmp/fake/gewaehlt` aus, kein `zenity`): `Pick() = null`.
- Kontrolle, gleiche Attrappe zusätzlich als `zenity`: `Pick() = /tmp/fake/gewaehlt`.
Fix: je Programm eigenes `try/catch` (oder `Run` fängt `Win32Exception` selbst und gibt null zurück). Test ist wegen `internal` + Prozessstart
nur mit kleinem Testdouble möglich; Probe oben genügt als Rot→Grün-Beleg.

**P3-1 – gemerkter Pfad wird vor dem Aufbau der Oberfläche geschrieben** (Verdacht, kein roter Test)
[`GameFolderNotice.cs` Zeile 86](https://github.com/kaaasi/eishockey-manager-redone/blob/a97f7fd90076da254827535dcd0c53ac76f40f27/src/EishockeyManager.UI/Screens/GameFolderNotice.cs#L86)
merkt den Ordner nach `kb`- und `em.exe`-Prüfung, aber vor `DesktopGame.TryBegin`. Ist `em.exe` unlesbar/abgeschnitten, bleibt ein Pfad
gemerkt, mit dem der Start wieder in der Meldung landet (kein Absturz, Nutzer kann neu wählen). Nur Schönheitsfehler; Prüfung „gültig“ ist
(`kb` + `em.exe` vorhanden) erfüllt.

**P3-2 – Ordnerwahl blockiert den Fensterthread** (Verdacht)
`Run` ruft `ReadToEnd`/`WaitForExit` im `Update`; während des Dialogs reagiert das Spielfenster nicht (unter Windows evtl. „keine Antwort“).
Nicht prüfbar in der Sitzung; für eine Wahl beim Erststart vertretbar.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` (alle drei Läufe, Erstreview), Ergebnis „bestanden“, Commit = Head:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4304 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 2956 | 0 | 720 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2957 | 1347 | 0 |

Weitere Proben:
- **Abnahme Spur (`arbeitspakete.md`):** großgeschriebene Kopie synthetisch: `SpielordnerTests.UppercaseDosCopyIsFound` grün. Gegenprobe
  (Mutation in `GameFolderSearch.Resolve`: nur `Path.Combine`, ohne Schreibweisensuche): `UppercaseDosCopyIsFound` und
  `RememberedPathIsUsedLastAndRoundTrips` rot (2 von 11 `SpielordnerTests` fehlgeschlagen), Mutation zurückgenommen.
  Ohne Daten Meldung statt Ende: `WithoutGameDataStartGivesNoticeAndKeepsRunning` grün (9/9 `SpielordnerMeldungTests`); `Program.cs` →
  `TryLocate` null → `DesktopGame(null, problem)` zeigt die Meldung, keine Rückgabe 1. Bildschirmfoto der Meldung
  (`EM_SCREENSHOT_DIR`, nicht eingecheckt) angesehen: Titel, Text, Knopf „Beenden“, Zeile zur Variablen `EM_GAMEDATA` lesbar; letzte Zeile endet
  knapp am Rahmen (Nit).
- **Dateigrenzen:** `InfoFileScreen.cs`, `GoalSceneCall.cs`, `GoalScenePlayer.cs`, `Tools/Program.cs`, `Assets.cs`: je eine Zeile
  (`Path.Combine(…)` → `game.FilePath`/`GoalScenePath`), begründet in der PR-Beschreibung; `grep` nach weiteren `Path.Combine(…RootDirectory…)`/
  `GraphicsDirectory` in `src` findet keine übersehene Stelle (Szenarien nutzen `RootDirectory` nur für Spielstandordner).
  Keine gemeinsamen Dateien geändert, keine Originaldateien im Diff.
- **`FolderPicker` ohne ungeprüfte Eingaben:** Argumente über `ArgumentList`, Titel ist eine Konstante, kein Shell-Start; nur Befund P2-1.
- **Gemerkter Pfad:** gelesen nur über `FindGameFolder` (prüft `kb`), geschrieben nur nach `kb`- und `em.exe`-Prüfung
  (`WrongFolderGivesHintAndKeepsNotice` belegt: falscher Ordner → nichts gemerkt).

**Erwartet offen (nur bestätigt, nicht geprüft):** echtes Fenster, `FolderPicker` unter Windows (PowerShell) und macOS, `Window.FileDrop` –
Probe unter Windows durch den Nutzer nach dem Review. Dabei zusätzlich: liefert PowerShell den Pfad ohne BOM (Zeichen U+FEFF würde
`FindGameFolder` scheitern lassen) – nur Vermutung.

**Akzeptierte `[APPROX]`:** Suchpfad, Meldung, Ordnerwahl, `EmergencyFont` (Remake-Erweiterungen ohne Original, an den Stellen
markiert und begründet). Annahme (nicht geprüft): Lizenz der aus DejaVu Sans Mono gerasterten Schrift ist frei, wie im PR behauptet.
Mehrsaisonprobe: nicht nötig (kein Kader, Geld, Saisonwechsel berührt).
