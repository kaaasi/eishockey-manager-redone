# Review PR #1212 (Windows-Tests) – Head dcaf94c, Base 519133f

Prüfer: Claude (frische Sitzung, keine Mitarbeit am PR). Stand: `git rev-parse HEAD` = Head-SHA, `git status --porcelain` leer.

## 1. Merge-Empfehlung

**Ja** für `dcaf94c` – unter Linux. Windows-Lauf nur beim Nutzer (wie erwartet offen, nur bestätigt, nicht geprüft).

## 2. Befunde

- **P3-1 (Hinweis, kein Blocker): `SavedFile_UsesLineFeedOnEveryPlatform` ist unter Linux nie rot.**
  [SaveGame.Writer.cs:31](../../src/EishockeyManager.Core/SaveGame.Writer.cs) – die Zeile `NewLine = "\n"` entfernt, Test unter Linux:
  `dotnet test tests/EishockeyManager.Core.Tests --filter SavedFile_UsesLineFeed` → `Passed: 1` (Linux-Standard ist schon „\n“).
  Der Test belegt das Verhalten nur unter Windows; das ist nach Regel 6 („roter Test vorher“) hier prinzipbedingt nicht
  nachstellbar. Kein Verhaltenswechsel unter Linux; Spielstände bleiben byte-gleich (Rundreise in `SaveGameTests`, 64/64 grün).
  Die Windows-Tabelle im PR muss diesen Test als einzigen Nachweis tragen.
- **P3-2 (Hinweis): `CompensationMessage_SameInEveryCulture` ist nur für Kulturen mit anderem Tausendertrenner rot.**
  Alte Formatierung (`{Compensation:N0}` + `Replace`) in Kopie wiederhergestellt, `LANG=de_DE.UTF-8`, ICU an:
  rot für `fr-FR` und `de-CH`, grün für `de-DE` und `en-US` (2 von 4 Fällen rot). Reicht als Gegenprobe; Kern der Änderung
  ist `FormatMoney` (de-DE fest), Ausgabe für 1.234.567 und negative Beträge gleich der alten Form.

Keine P0–P2.

## 3. Ausgeführte Prüfungen

Linux, SDK 10.0.402 (`setup-workspace.sh`), Originaldaten aus `kaaasi/eishockey-manager-referenz` (`original/`) geladen.

| Prüfung | Ergebnis |
|---|---|
| `tools/pruefen.sh` (alle drei Läufe), Standardkultur (Invariant) | bestanden |
| – Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4309 / 0 / 0 |
| – Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 2961 / 0 / 720 |
| – Pflichtlauf ohne Daten (scheitert wie gewollt) | 2962 / 1347 / 0 |
| `LANG=de_DE.UTF-8 DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=0 tools/pruefen.sh --schnell` | bestanden, 4309 / 0 / 0 (Ausgabe von `dotnet test` war nachweislich deutsch, „Bestanden!“, „Fehler:“) |
| `tools/pruefen-selbsttest.sh` | 0 `FEHLER`, inkl. „deutsche Umgebung: Ergebnisse gelesen“ |

Gegenproben:
- `export DOTNET_CLI_UI_LANGUAGE=en VSLANG=1033` aus `pruefen.sh` entfernt → Selbsttest meldet 32 `FEHLER` (deckt die deutsche Ausgabe ab).
- Mutationen siehe P3-1 und P3-2 (Arbeitskopie danach zurückgesetzt).

Zu den Prüfpunkten:
1. Spielcode: nur zwei Zeilen; `FormatMoney` liefert das alte Ergebnis, `NewLine` ändert unter Linux nichts. Rundreise grün.
2. Tests: Kultur wird festgelegt (`KulturTests`, `RngTwinProbeTests` mit `InvariantCulture`; Aussage des Zwillingstests unverändert, Hash-Eingabe nur bei Dezimalkomma-Kulturen anders). `SpielordnerTests` ermitteln die Groß-/Kleinschreibung des Dateisystems (`_caseSensitive`) und prüfen zusätzlich die Existenz – prüft die Eigenschaft, setzt sie nicht voraus. Auf Linux (case-sensitiv) bleibt die strenge Prüfung.
3. `pruefen.sh`: Sprache erzwungen, Python-Fallback `py -3`; Selbsttest-Double erzeugt deutsche Ausgabe, wenn die Variable fehlt.

Nicht prüfbar: Windows (CRLF, case-insensitives Dateisystem, `py -3`), macOS. `[APPROX]`: keine neuen.
