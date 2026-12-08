# Nachprüfung PR #1199 (Kommentare ohne Prozesshistorie) – Head c0e0633

Nachprüfung des Reviews `docs/reviews/2026-12-08-kommentare.md` (Head b0e7eba). Base `76ee04b`, Head
`c0e06339d164e37e4cdd9308c5e156f0a052dae2` (`git rev-parse HEAD` ok, `git status --porcelain` leer).
Prüfer: Claude (frische Sitzung, geplanter Lauf, keine Mitarbeit am PR). Originaldaten: Referenz-Repo erreichbar, Lauf mit Daten.

## 1. Merge-Empfehlung: **ja** für diesen Head

P2-2 bis P2-5 sind behoben, der Code ist token-gleich zur Base, `pruefen.sh --schnell` ist grün. Es bleiben P3-Reste
(einzelne abgehackte Sätze, wenige Spurnamen/„Teil Nb“), die keine Laufzeitwirkung haben und als Folgearbeit genügen.

## 2. Befunde

**Bestätigt – nur Kommentare geändert.** Skript im Wegwerfordner: je geänderter `.cs`-Datei Kommentare (`//`, `///`, `/* */`)
und Leerraum entfernt, Zeichenketten (normal, `@`, Raw, Zeichen) geschont, verglichen: gegen Base `76ee04b` 762 Dateien,
abweichend **0**; gegen `8efaced` ebenfalls 762 / **0**. Übrige Änderungen: `AGENTS.md`, `docs/arbeitspakete.md`,
`tools/kommentarpruefung.py`, `tools/pruefen.sh`, `tools/pruefen-selbsttest.sh`.

**P2-2 behoben.** [`TacticsScreen.cs:196`](../../blob/c0e06339d164e37e4cdd9308c5e156f0a052dae2/src/EishockeyManager.UI/Screens/Team/TacticsScreen.cs#L196)
lautet „DOSBox-Sitzung 2 (A373)“. `git grep -nE '[A-Z][0-9]{3}[A-Z]+[0-9]+-[0-9]+' HEAD -- src tests`: 0 Treffer.

**P2-4 behoben (Zählung Kommentarzeilen `src`+`tests`, Base 8efaced → Head):**

| Muster | Base | Head |
|---|---:|---:|
| `Teil [0-9]+` | 1365 | 12 |
| Spurnamen in Klammern | 1003 | 5 |
| Prüf-IDs `R[0-9]+[A-Z]+[0-9]*-[0-9]+` | 366 | 0 |
| `Rebase auf` | 124 | 0 |
| `Nachprüfung` / `Leitstelle` / `Entscheidung Leitstelle` | 43 / 68 / 13 | 0 / 0 / 0 |
| `Review #n`, `#nnn`, `Runde n (`, `Spur `, `Fixlauf` | – | 0 |

Reste: (a) 12× „Teil …“, davon sechs „Teil 4a–d“ in `OriginalImport*.cs`/`OriginalExport.ManagerAreas.cs` (Gliederung des Imports,
vertretbar) und sechs Spurreste: `Zusehen.cs:32` „Teil 1b: Spielplan des Gegners“, `AutoLineupAfterMatchTests.cs:6` „Teil 2b“,
`LiveSeitenUiTests.cs:112` „Teil 3b“, `OriginalExportRoundTripTests.cs:473` „Teil 4c [APPROX]“, `OriginalImport.cs:483` „Teil 4b“,
`Zusehen.cs:7` „Teil 1b“; (b) 5× `(kaderplatz-werte)` (`MatchGate.cs:94`, `OriginalImport.cs:598/606`, `OriginalExportRoundTripTests.cs:158`) und
`OriginalSaveGame.cs:157` „(spielstand-original.md)“ (Dateiname, ok). Die Prüfregex `\bTeil [0-9]+\b` erfasst „4c“ nicht (P3).
Spielrunden und Adressen bleiben unbeanstandet (`Runde 1/3`, `Runde 0x5CF3`).

**P2-5 behoben.** `python3 -I tools/kommentarpruefung.py <Ordner>` mit je einem Kommentar pro Fall in Wegwerfordnern:
`// Teil 4 (U8): x`, `// (ui-rest) y`, `// R14NT4-01 z`, `// Entscheidung Leitstelle L1`, `// (unabhängige Nachprüfung)`,
`// Runde 27 (aufraeumen-migration): q` → alle sechs Rückgabe **1** mit Trefferzeile. Gegenfälle `// Runde 1/3 der Gruppe`,
`// Runde 0x5CF3 Adresse` → Rückgabe 0. Auf dem Head Rückgabe 0 (kein Fehlalarm); neu u. a. `Review`, Commit-Kennungen, Daten
`TT.MM.2026`, Entscheidungs-IDs.

**P2-3 weitgehend behoben, P3 bleibt – abgehackte oder umformulierte Sätze.** Stichprobe: 30 zufällige geänderte Hunks
(`random.seed(11)`, `git diff -U0 76ee04b HEAD -- src tests`, 3356 Hunks mit Zeilenzugang), Core, UI, Tests. 26 ohne Mangel (ganze Sätze;
em.exe-Adressen, A-IDs, `[ORIGINAL]` erhalten). Mängel:
- [`MatchEngineInjuryKindTests.cs:7`](../../blob/c0e06339d164e37e4cdd9308c5e156f0a052dae2/tests/EishockeyManager.Core.Tests/MatchEngineInjuryKindTests.cs#L7): Satz beginnt mit „(A368/A369) [ORIGINAL] Datei …“ (Rest von „Integration … (Anschluss aus …“). Gleiche Klasse: `FinanceTalent.cs:124`, `GameState.Integration.cs:139`, `MatchEngine.LiveStep.cs:207`, `MatchEngine.Minutes.cs:617` (Zeile beginnt mit „(A…“; 23 Zeilen mit „// (…“ am Anfang).
- `RechtsklickImSpielTests.cs:11`: „/// (erster Abschnitt). Vorher (rot): …“ – Klammer ohne Kopf.
- `JugendTeamsTests.cs`: „Regression das Ligabyte der Jugend …“ (Doppelpunkt fehlt); `ClubMatchFieldsImportExportTests.cs:90`: „(ohne rot: der Import nahm …“ (Bezug weg).
- `SpectatorTests.cs`: „Teil „Zuschauer“: …“ bleibt, Teil verweist auf die Spur.
Hochgerechnet etwa 4 von 30 (grob 10 %) mit sprachlichem Rest; mit `git grep -nE '^\s*///? \(' HEAD -- src tests` auffindbar.

**Frei umformulierte Stellen (Prüfauftrag):** keine erfundene Originalaussage gefunden, aber neu formulierte Sachaussagen:
- `SpielberechnungAnschlussTests.cs:145/358`, `JugendTeamsTests.cs` (Sollwert-Abschnitt): „Abdruck ist kein Originalsollwert, sondern ein
  interner Abdruck …“ – im Base-Text nicht wörtlich vorhanden, sachlich folgerichtig (kein Originalwert, `[APPROX]`-frei), aber neue Aussage; die
  Ursachenliste der gestrichenen Einzelhistorie ist erhalten (Adressen 0x2EF1B, 0x4F527, 0x494EF, 0x3731F … vollständig übernommen).
- `SpectatorTests.cs`: „Geprüft wird die Rechnung aus Nachfrage, Faktoren und Gastronomie-Einnahme“ ersetzt „Gegen 5f8e02a rot (dort Nachfrage × Faktoren …)“ – neue Beschreibung, deckt sich mit dem Testinhalt (P3).
- `LivePenaltyScreen.cs:74`: „(wie im Hauptmenü)“ statt „wie B11 = A, Nutzer 24.11.2026“ – stimmt (`MainMenuScreen.cs:190` hat dieselbe `[APPROX]`-Escape-Regel), nur ohne B11-Verweis.
- `FinanceMonthlyTests.cs`, `DebCupDrawFlowTests.cs`, `RngTwinProbeTests.cs`, `SpielberechnungAnschlussTests.cs`: große Streichungen sind Historie (Vergleichsläufe gegen Commits, Integration Runde n); Fachinhalt
  (em.exe-Adressen, Seed, Richtung der Prüfung) erhalten. `LiveSpectatorTests.cs`: Begründung neu formuliert („Zuschauerzahl muss im Live-Heimspiel schon stehen“), `[ORIGINAL] 0x544C0` erhalten.

**Erwartet offen (bestätigt):** Kennungen `U15-a/b/c`, `S-K6-a/c` stehen nicht mehr in `src`/`tests`, aber in den Analyse-Dokumenten
(`docs/analyse/inventur.md`, `restliste-v1*.md`, `docs/archiv/analyse/re-runde-13.md` u. a.) als Anker – bleiben dort.

## 3. Ausgeführte Prüfungen

- `tools/pruefen-selbsttest.sh`: ohne `FEHLER`, letzte Zeile „ok: Kommentarprüfung: Repo sauber“.
- `tools/pruefen.sh --schnell` (SDK 10.0.402, Head c0e0633): Build Release ohne Warnungen, Kommentarprüfung ok, Ergebnis bestanden.

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4304 | 0 | 0 |

- Lauf ohne Daten übernimmt die CI (Nachprüfung: `--schnell`). Keine `[APPROX]` neu; keine akzeptiert, nichts geändert.
- Nachbesserung (optional, Folge-PR): Zeilen mit „(A…“ am Anfang und die sechs Teil-Nb/Spurnamen-Reste bereinigen; Regex `Teil [0-9]+[a-d]?` ergänzen.
