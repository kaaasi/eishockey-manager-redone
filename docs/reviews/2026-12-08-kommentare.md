# Review PR #1199 (Kommentare ohne Prozesshistorie) – Head b0e7eba

Base `8efaced`, Head `b0e7eba8f94b271df4cc9ba0664545a277ce5605` (`git rev-parse HEAD` ok, `git status --porcelain` leer).
Prüfer: Claude (frische Sitzung, geplanter Lauf, keine Mitarbeit am PR). Originaldaten: Referenz-Repo erreichbar, Lauf 1 mit Daten.

## 1. Merge-Empfehlung: **nein** für diesen Head

Der Umbau ist maschinell reine Kommentararbeit und die Läufe sind grün. Das Ziel „Prozesshistorie raus, Fachinhalt
bleibt, saubere Sätze“ ist aber nicht erreicht: die Kommentare enthalten noch viel Prozesshistorie, es gibt viele
abgehackte Sätze und eine zerstörte Marker-ID. Die neue Prüfung `kommentarpruefung.py` erkennt die häufigsten Reste nicht. Alles
behebbar (P2), kein Laufzeitrisiko.

## 2. Befunde

**Bestätigt – Nur Kommentare geändert.** `/tmp`-Skript: je geänderter `.cs` (760 Dateien) Kommentare
(`//`, `///`, `/* */`) entfernt, Zeichenketten (normal, `@`, `$`, Raw, Zeichen) beachtet, Leerraum entfernt, gegen Base
verglichen: `760 cs-Dateien, abweichend: 0`. Übrige Änderungen: `AGENTS.md`, `docs/arbeitspakete.md`, `tools/*` (2 `.sh`, 1 neues `.py`).

**P2-2 – Zerstörte Marker-ID.** [`TacticsScreen.cs:196`](../../blob/b0e7eba8f94b271df4cc9ba0664545a277ce5605/src/EishockeyManager.UI/Screens/Team/TacticsScreen.cs#L196):
Base `(A373, Review #643 R14RD1-01)` → Head `(A373RD1-01)`. Das Entfernen von „, Review #643 R14“ hat A373 mit einem Rest zu
einer nicht existierenden ID verschmolzen. Beleg: `git diff -U0 8efaced HEAD -- <datei> | grep A373`.
Folge: Marker-Suche nach A373 liefert zwar noch den Treffer, die ID ist aber falsch geschrieben. Gleiche Fehlerklasse prüfen mit
`git grep -nE '[A-Z][0-9]{3}[A-Z]+[0-9]+-[0-9]+' HEAD -- src tests`.

**P2-3 – Automatisch gekürzte, grammatisch abgebrochene Sätze** (aus 34 Stichproben-Paaren mindestens 9, in Summe
Hunderte; Beleg `git diff -U0 8efaced HEAD -- src tests` und Zufallsstichprobe, `random.seed(7)`):
- [`MatchEngine.LiveDriver.cs:105`](../../blob/b0e7eba8f94b271df4cc9ba0664545a277ce5605/src/EishockeyManager.Core/MatchEngine.LiveDriver.cs#L105): „(Entscheidung Leitstelle 25.11.2026 zu). [ORIGINAL] …“ – „zu“ hängt, und die Entscheidung ist weiter Prozessverweis.
- `///); die Strafe bekommt der Spieler aus 0x378C5` (Zeile beginnt mit „///)“), „/// (G4): je Buchung höchstens …“ (verwaiste ID-Klammer, Geld-Spur).
- [`HokRundreiseMarkierungstagTests.cs:238`](../../blob/b0e7eba8f94b271df4cc9ba0664545a277ce5605/tests/EishockeyManager.Core.Tests/HokRundreiseMarkierungstagTests.cs#L238): „Mehrsaisonprobe zu Versatz 2 von FILE84 …“ (Nummer weg, Satz sinnlos).
- [`GameModeTests.cs:435`](../../blob/b0e7eba8f94b271df4cc9ba0664545a277ce5605/tests/EishockeyManager.Core.Tests/GameModeTests.cs#L435) und `JugendTeamsTests.cs:230/361`: „Nachprüfung neu – Sommerpause …“ (das Wort „Nachprüfung“ ohne Bezug übrig).
- `(unabhängige Nachprüfung)` in `FinanceMonthly.cs`, `FinancePremiums.cs`, `FinanceStadium.cs` (6 Stellen): klammerloser Rest ohne Aussage.
- `SquadLossLoanReturnTests.cs:57`: „(aufraeumen-migration): Aufbau wie die entfallene Schema-22-Fixture“ (Spurname bleibt, Klammer ohne Kopf).
- `CoachSquadValuesTests.cs:6`: „/// Teil 1: Kader und Werte des Bundestrainers …“ (Satz beginnt mit „Teil 1:“).
- Messhistorie: „Gegenprobe: Takt nach dem Halt (Stand) → …“ (leere Klammer-Aussage nach Wegfall von „#678“).
Erwartet offen laut Übergabe: Messhistorie „Rebase auf main 9d9ae39“ (Treffer: 100 Zeilen in Tests; nur bestätigt). Die oben
genannten Sätze sind davon **nicht** gedeckt, da sie Folgefehler des Streichens sind.

**P2-4 – Prozesshistorie bleibt in großer Zahl** (Regel §2 Nr. 8 und Titel des PR nicht eingehalten). Zählung der Kommentarzeilen
in `src/`+`tests/`, Base → Head (`git grep -nE '(//|///).*<Muster>' <rev> -- src tests | wc -l`):

| Muster | Base | Head |
|---|---:|---:|
| `Teil [0-9]+` | 1365 | 284 |
| Spurnamen `(ui|kader|geld|abgleich|wettbewerbe|zusehen|…)-xyz` | 1003 | 348 |
| Prüf-IDs `R[0-9]+[A-Z]+[0-9]*-[0-9]+` (z. B. `R14NT4-01`) | 366 | 60 |
| `Rebase auf` | 124 | 100 |
| `Nachprüfung` / `Leitstelle` / `Entscheidung Leitstelle` | 43 / 68 / 13 | 31 / 19 / 6 |

Beispiele: `CupsNational.WorldCupLoop.cs:15/21/109`, `DayCounter.cs:4`, `GameState.Integration.cs:59` (`R14NT4-0x`);
`NewGame.cs` „// ui-rest Teil 4: Faktor des ersten Managerzugs“; `NewsBar.cs`, `FriendliesScreen.cs` („ui-meldungen“, „ui-rest“);
`HokCompareClasses.cs` („(pruefung-karte)“, „(wettbewerbe-regeln)“); `GameState.cs` „// Integration R12 (ui-meldungen)“.
`ScreenConnectionsTests.cs:7`: „Anschlüsse aus den Spur-PRs“.

**P2-5 – `tools/kommentarpruefung.py` greift zu kurz (Regel 8 wird nicht durchgesetzt).** Probe in Wegwerfordner
(`python3 -I tools/kommentarpruefung.py k`, Rückgabe **0**) mit diesen Kommentaren: `// Teil 4 (U8): x`, `// (ui-rest) y`,
`// R14NT4-01 z`, `// Entscheidung Leitstelle L1`, `// (unabhängige Nachprüfung)`, `// Runde 27 (aufraeumen-migration): q`.
Keiner wird gemeldet. Der Selbsttest deckt nur vier Muster (`Spur kader-rest`, `seit Runde 27`, `Review #1182`, `#1234`) ab; ein
Prozessverweis ohne das Wort „Spur“, ohne `#nnn` oder ohne „seit/bis/vor/ab Runde“ rutscht durch. Muster ergänzen: Prüf-IDs
`R\d*[A-Z]+\d*-\d+`, Spurnamen (Liste der Spuren aus `docs/arbeitspakete.md`/Archiv), `Teil \d`, `Entscheidung Leitstelle`,
`Nachprüfung`, `Rebase auf`, `Runde \d+ \(`, Entscheidungs-IDs `[A-Z]\d{1,2} = [A-C]`. Gegenseite: Spielrunden („Runde 1/3“, 21 Treffer
im Head, alle Wettbewerbs- oder Tabellenrunden) und Adressen (`Runde 0x5CF3`) bleiben unbeanstandet – kein Fehlalarm gefunden.
Auf dem Head meldet die Prüfung 0 Treffer (kein Fehlalarm, aber auch kein Schutz, siehe oben).

**P3 – Verlorene Fachinhalte (gering).** Marker-IDs: A-Nummern in geänderten Zeilen 1124 → 1122, `[APPROX]` 51 → 49,
`[ORIGINAL]`/`0x`-Adressen/„Datei“/„em.exe“ unverändert (522/2550/925/164). Verloren: `Squad.Training.cs` (A184, ganzer Satz
„Bis Runde 11 war das 150 − Energie (A184)“, reine Historie, vertretbar); `SquadLossLoanReturnTests.cs` (`[APPROX]`,
`AddUnseatedSquadPlayers`-Ersatzweg, Historie, vertretbar); `WorldCupLoopAllModesTests.cs` (`[APPROX]` der alten Erwartung,
umformuliert zu „Erwartet: …“, sachlich ok). Kein Fund, der Fachwissen verliert; die zwei A-IDs gehören in Historie.

## 3. Ausgeführte Prüfungen

- `tools/pruefen-selbsttest.sh`: ohne `FEHLER`, letzte Zeile „ok: Kommentarprüfung: Repo sauber“.
- `tools/pruefen.sh` (alle drei Läufe, SDK 10.0.402, Head b0e7eba): Build Release ohne Warnungen, Kommentarprüfung ok.

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4304 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 2956 | 0 | 720 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2957 | 1347 | 0 |

- Nur-Kommentare: siehe P2-1 (0 von 760 abweichend). Stichprobe: 34 zufällige Änderungspaare (3581 Paare gesamt) plus
  Musterzählungen über alle 8384 geänderten Zeilen in `src/`, `tests/`.
- `[APPROX]`: keine neuen, zwei Kommentare mit `[APPROX]`-Erwartung entfernt (P3). Nichts akzeptiert, nichts geändert.

**Nachbesserung vor Merge:** P2-2 (A373 herstellen), P2-3 (abgebrochene Sätze neu formulieren, Stichprobe: alle Zeilen, die mit
`(`, `)` oder `Teil N:` beginnen), P2-4 (Reste mit erweiterter Prüfung entfernen), P2-5 (Muster + Selbsttest-Fälle ergänzen).
