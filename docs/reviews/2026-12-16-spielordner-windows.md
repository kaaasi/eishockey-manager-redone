# Review PR #1328 – Spielordner-Meldung unter Windows (#1189, #1288)

Geprüft: Head `d03be4cb8f3c80d1631e48f8cc911fcc5f650f21`, Base `4394ed791d7d8d095a69dd0fd11fce1a36353bf8`
(`git rev-parse HEAD` = Head, `git status --porcelain` leer; Linux, SDK 10.0.402, Originaldaten aus dem Referenz-Repo).
Reviewer: Claude Code, frische Sitzung ohne Mitarbeit am PR.

## 1. Merge-Empfehlung

**Ja** für genau diesen Head, unter dem Vorbehalt der offenen Handprobe des Nutzers unter Windows (erwartet offen, nur bestätigt).
Der plattformunabhängige Teil (`GameFolderNotice`, Abbruch per Token, Layout) ist belegt; Windows-Teile
(`WindowsFolderDialog.cs`, `FolderPicker.cs`) sind nur gelesen, nicht ausgeführt (kein Testprojekt, Linux).
Merge-Stand: `git merge-tree --write-tree HEAD origin/main` (`ce7beed`, `hok-tore` gemergt) ergibt einen Baum ohne Konflikt;
der PR berührt keine der 38 seitdem auf `main` geänderten Dateien.

## 2. Befunde

Kein P0–P2.

- **P3 (Verdacht, nur Codelesen) – Abbruch kann den Fensterthread kurz blockieren.**
  [`WindowsFolderDialog.cs`](../../src/EishockeyManager.Desktop/WindowsFolderDialog.cs) registriert `CloseWindows` per
  `cancel.Register`. `CancellationTokenSource.Cancel()` führt Rückrufe synchron auf dem aufrufenden Thread aus; das ist hier der
  Spielthread (`GameFolderNotice.Update` bei Esc/„Beenden“, `Dispose` beim Fensterschließen). `CloseWindows` wartet bis zu
  100 × 50 ms auf das Ende des Dialogthreads. Normalfall: Dialog schließt in wenigen ms. Schlimmster Fall: Dialog reagiert nicht auf
  `WM_CLOSE` (z. B. offene Rückfrage) → bis zu 5 s Stillstand beim Beenden. Kein Absturz, kein verwaister Thread (Hintergrundthread).
  Kein Beleg möglich ohne Windows; Vorschlag: Aufruf im Rückruf auf einen Thread-Pool-Thread verlagern. Nicht blockierend.
- **P3 (Nit) – `throw error` in `Show`** setzt den Stapel der Ausnahme zurück (`throw error is COMException ? error : …`).
  Nur Diagnose, Verhalten gleich.
- **P3 (Nit) – Test `LongProblemAndError_StayAboveButtons`** prüft nur die Warnfarbe (Index 4) gegen y < 188, nicht die
  Textfarbe der gekürzten Problemmeldung. Die Kürzung in `Paragraphs()` rechnet aber mit derselben Höhe; kein Gegenbeispiel gefunden.

Zu den Prüfpunkten:

1. **#1288 Abbruch/Threads:** Esc, „Beenden“ → `ExitRequested` + `_cancel.Cancel()`; Fensterschließen → `DesktopGame.Dispose(bool)` →
   `_notice?.Dispose()`; Ersetzen/Wahl → `_notice.Dispose()` vor `TryBegin`. Dialogthread ist `IsBackground`, STA gesetzt, Abbruch vor
   Start wird im Thread geprüft; `WM_CLOSE` wiederholt, falls das Fenster noch fehlt. Ausnahmen werden im Dialogthread gefangen und
   in `Pick` (IO/InvalidOperation/Win32/COMException) zu `null`. Linux: `zenity`/`kdialog` per `Process.Kill(entireProcessTree)` beendet,
   `TryRun` startet bei gesetztem Token nicht mehr. Das Rückgabeverhalten bei Abbruch ist `null` wie zuvor. **Unverändert für Linux** bis
   auf den Token; **macOS-Zweig (`osascript`) entfällt** (PR-Text: keine Zielplattform; `docs/analyse/openem-uebernahme.md` N2 stützt das;
   CI baut weiter `osx-arm64`, dort läuft der Knopf dann ins Leere, Ablegen per Ziehen bleibt). Akzeptiert.
2. **#1189 COM-Interop:** GUIDs (`FileOpenDialog` DC1C5A9C…, `IFileOpenDialog` D57C7288…, `IShellItem` 43826D1E…), Vtable-Reihenfolge bis
   `GetResult`, Optionswerte (`FOS_PICKFOLDERS` 0x20, `FORCEFILESYSTEM` 0x40, `PATHMUSTEXIST` 0x800, `NOCHANGEDIR` 0x8),
   `SIGDN_FILESYSPATH` 0x80058000 und `HRESULT_FROM_WIN32(ERROR_CANCELLED)` 0x800704C7 stimmen mit den Windows-Headern überein
   (aus dem Gedächtnis verglichen, nicht gegen ein SDK). `FreeCoTaskMem` für den Namen, `ReleaseComObject` für `item` und `dialog` in
   `finally`. Nur über `OperatingSystem.IsWindows()` erreichbar (`[SupportedOSPlatform]`, Build ohne CA1416 mit Warnungen = Fehler).
   Abbruch/kein Ordner → `null` wie vorher. Nicht ausgeführt (Windows).
3. **`GameFolderNotice.cs` / AGENTS.md §4:** ändert nur Layout (`Paragraphs()`, `Ellipsis`), Abbruch und `IDisposable`; kein
   `GameState`, kein Zufall, keine Zeit, kein `Assets`. Keine Verletzung.
4. **Base veraltet:** siehe oben, konfliktfrei. Rebase vor Merge empfohlen (AGENTS.md §6), nicht erforderlich für die Aussage.

## 3. Ausgeführte Prüfungen

| Befehl | Ergebnis |
|---|---|
| `dotnet test tests/EishockeyManager.UI.Tests --filter "FullyQualifiedName~SpielordnerMeldungTests"` (Gegenbeispiele, inkl. langer Pfad, Knöpfe frei) | 14 bestanden, 0 fehlgeschlagen |
| Gegenprobe: `_cancel.Cancel()` in `Update` (Esc) und `Dispose` auskommentiert, gleicher Filter | `EscapeWhilePicking_CancelsPicker` und `DisposeWhilePicking_CancelsPicker` rot („Wahl nicht abgebrochen“), 12 grün; danach `git checkout`, Baum sauber |
| `tools/pruefen.sh` (Erstreview, alle drei Läufe, inkl. Build Release mit Warnungen = Fehler und Kommentarprüfung) | Ergebnis: bestanden |

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4886 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3060 | 0 | 840 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3061 | 1825 | 0 |

Hinweis: PR meldet unter Windows 4885 bestanden / 1 übersprungen; hier Linux, 4886 / 0 (der Schreibrechte-Test läuft unter Linux).

**Nicht geprüft / offen (bestätigt):** Handprobe unter Windows (Start ohne Spielordner → „Ordner wählen“ → „Beenden“/Fenster schließen;
Ordner wirklich wählen); Desktop hat kein Testprojekt; Dialog-Verhalten und COM-Aufrufe nur gelesen. Keine Windows-Probe-Zahlen des PR
(Zeiten, verwaiste Prozesse) nachgemessen.

**Akzeptierte `[APPROX]`:** `FolderPicker`/`WindowsFolderDialog` als Remake-Erweiterung ohne Original (Klassenkommentar), Dialog ohne
Besitzerfenster (SDL liefert kein HWND). Annahmen: GUIDs/Konstanten wie oben nur gelesen.
