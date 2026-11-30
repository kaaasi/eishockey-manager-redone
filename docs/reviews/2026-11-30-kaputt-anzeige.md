# Review PR #1104 – Spur kaputt-anzeige (A599, A786)

**Reviewer:** Claude Sonnet 5.5 (frische Sitzung, geplanter Lauf, keine Mitarbeit am PR) · **Base:** `df0a38f` · **Head:** `2b0626c76d58129d34bdc03f81c38f8b1ce836e8`
(`git rev-parse HEAD` = Head, `git status --porcelain` leer; SDK 10.0.402 über `tools/claude/setup-workspace.sh`, Originaldaten aus dem Referenz-Repo).

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Die Anzeige ist gegen beide Videobilder pixelgleich, die Tests schlagen auf dem alten Bildschirm rot an,
Dateigrenzen und Architekturregeln sind eingehalten. Der einzige rote Test mit Originaldaten ist der bekannte fremde Fehlschlag (#1105).

## 2. Befunde

Kein P0–P2.

- **P3-1 (Verdacht, kein Beleg nötig): Test-Name zu weit.** `MogelguruScreenTests.KeyOrClick_ReturnsToBackScreen` prüft nur den Klick
  (`d.Click(160, 120)`), keine Taste; die Tastenrückkehr deckt kein Test ab (`Update` verzweigt auf `input.Keys.Count > 0`).
  Beleg: `tests/EishockeyManager.UI.Tests/MogelguruScreenTests.cs` (Test 3). Tastenfall nachziehen oder Namen kürzen.
- **P3-2 (Hinweis): Rückschaltprobe ist ohne Zusatz nicht übersetzbar.** Der alte Bildschirm kennt `BlinkFrames` nicht; die Probe
  braucht dafür eine Konstante (siehe unten). Kein Mangel des PR, nur beim Nachstellen beachten.
- **P3-3 (Doku): A599-Text** (CSV, Bericht) spricht von „Meldung“ – im Code gibt es nur den Bildschirm, keine eigene Meldung.
  Der Ablauf (Laden-Dialog → Bildschirm → Dialog) ist durch `HokImportAccessTests.ChecksumError_ShowsMogelguru_AndKeepsRunningGame` belegt.

## 3. Ausgeführte Prüfungen

### Gegenbeispiele

- **A599 (Laden von `KAPUTT.HOK`):** `HokImportAccessTests.ChecksumError_ShowsMogelguru_AndKeepsRunningGame` (Laden-Dialog, `kaputt`
  tippen, Enter → `MogelguruScreen`, Stand unverändert, Klick → `SaveLoadScreen`) bestanden im Lauf mit Originaldaten.
- **Bildvergleich:** `dotnet run -c Release --project src/EishockeyManager.Tools -- screens gamedata <ziel> mogelguru`, dann Pixelvergleich
  (Python/numpy, exakter RGB-Vergleich; die Referenzbilder im Referenz-Repo liegen schon auf 320 × 240 zugeschnitten vor):

  | Ablauf-Bild | Referenz | abweichende Pixel | davon außerhalb Zeilen 197–207 / Spalten 181–191 |
  |---|---|---:|---:|
  | `01_roter_rand` | `kaputt_2_mogelguru_roter_rand.png` | 57 | 0 |
  | `02_ohne_rand` | `kaputt_1_mogelguru_ohne_rand.png` | 57 | 0 |

  Die 57 Pixel liegen in einem 11 × 11-Feld (Mauszeiger), in beiden Bildern dasselbe. Der Rest ist identisch. Das bestätigt die PR-Angabe
  „0 abweichende Pixel“ (Zeiger ausgenommen) – ein exakter Vergleich, kein unscharfes Matching, weil die Bilder schon deckungsgleich sind.

### Rückschaltprobe `MogelguruScreenTests`

Alter `MogelguruScreen.cs` (aus `df0a38f`) mit einer ergänzten `public const int BlinkFrames = 20;` (nur damit die neuen Tests übersetzen),
neue Tests unverändert: `dotnet test tests/EishockeyManager.UI.Tests -c Release --filter "FullyQualifiedName~MogelguruScreenTests"` →
**2 rot** (`FirstPhase_DrawsRedFrame_LikeReferenceImage`, `Frame_BlinksEverySixBiosTicks`), 1 grün (`KeyOrClick_ReturnsToBackScreen`, Verhalten unverändert –
erwartet). Das stimmt mit der PR-Angabe „2 von 3 rot“ überein. Probe danach zurückgenommen (`git checkout -- src`).

### `tools/pruefen.sh` (alle drei Läufe, Erstreview)

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4114 | 1 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 2835 | 0 | 682 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2836 | 1279 | 0 |

Einziger Fehlschlag mit Daten: `EishockeyManager.Core.Tests.LoadQuirkTests.OnlyMarkerDaySaves_GetTheOffset` – **erwartet offen, bestätigt:**
#1105 (offen, „auch auf main“, Ursache Referenz-PR #44 / FILE84A), Fix #1107 (offen). Er liegt nicht im Diff dieses PR. Das Gesamtergebnis
„NICHT bestanden“ des Skripts geht allein darauf zurück.

### Dateigrenzen und Regeln

- Geändert: `MogelguruScreen.cs`, neue `MogelguruAblauf.cs`, `MogelguruScreenTests.cs`, `abgleich-dosbox-22b.md`, `arbeitspakete.md` (nur Status der eigenen
  Spur), CSV: `git diff --numstat` = `1 1`, nur Zeile A599. Keine gemeinsamen Dateien, keine Originaldaten oder Bilder im Diff.
- **AGENTS.md §4 (kein Zustand durch Öffnen):** `MogelguruScreen` berührt weder `GameState` noch `Host.Game`; nur ein privater Bildzähler
  (`_frame`) im Bildschirm selbst. Der Test belegt im Ablauf den unveränderten Stand (`Saved(...)` vor/nach).
- Einzelmuster geprüft: Rahmen aus drei `Outline`-Rechtecken (Farbe Red ↔ Black alle 20 Bilder), Schriften/Mitte/Ö-Byte wie im Kommentar; Pixelgleichheit
  belegt das alles zusammen.

### Akzeptierte `[APPROX]`

- Rückkehr zum Laden-Dialog statt Endlosschleife (A599 = C, N2 = B): im Code und in der CSV als `[APPROX]` geführt – akzeptiert.
- Umrechnung 6 BIOS-Takte → 20 Bilder (60 Bilder/s, 19,8 gerundet): reine Rundung des belegten Takts; durch das Blinktest-Verhalten (alle 20 Bilder) gedeckt, kein offener Punkt.

### Annahmen (nicht geprüft)

- Die Kennung 0x12 = Palettenindex der Farbe „Red“ wurde nicht im Disassembly nachgelesen, sondern über die Pixelgleichheit mit den Bildern bestätigt.
- Zeitverhalten des Blinkens wurde nur in Bildzählern, nicht gegen eine Videoaufnahme geprüft (das Original hängt, kein Zeitvergleich über Rahmenwechsel in den
  zwei Standbildern möglich).
