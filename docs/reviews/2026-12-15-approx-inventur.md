# Review PR #1310 – Spur `approx-inventur` (Inventur aller `[APPROX]`)

Reviewer: Claude Sonnet 5.5 (frische Sitzung, geplanter Lauf, unbeaufsichtigt). Base `1b268ed8a09d71ced10e1834ec4cf807da8f004f`,
Head `769a081537c7be929c8cdbac310e8696491910bf` (`git rev-parse HEAD` = Head, `git status --porcelain` leer).
Ich habe nicht an dem PR mitgearbeitet.

## 1. Merge-Empfehlung

**Ja** für genau diesen Head – reiner Doku-PR, kein P0–P2. Die Zeilenzahl stimmt, die Stichprobe trägt die Liste als
Planungsgrundlage. Die P3-Befunde (Art-Urteil bei einzelnen Zeilen) lassen sich beim ersten Nutzen der Liste nachziehen und
blockieren nicht. Kein Build und kein `tools/pruefen.sh`: Der Diff enthält nur Doku (siehe 3), Testnachweis nach
`zusammenarbeit.md` §6 Nr. 4 entfällt, die Empfehlung beruht auf Lesen und den Skriptproben unten.

## 2. Befunde

Alle P3 (Urteilsspalten, kein Fehler in der Abnahmegröße). Belege sind Skriptproben auf dem Head; Links auf den Head.

**P3-1 – `art = Zugfolge` bei 8 von 32 Zeilen ohne Zufallszug.** Das Urteil „Zugfolge → Haltepunkt `rand`/`lrandom`“ passt dort
nicht; richtig wären Ablauf, Speicherfeld oder Formel/Wert. Proben: Kommentar ±3 Zeilen der Marke auf `random|zufall|würfel|zieh|zug`
durchsucht (10 Treffer ohne Begriff; 2 davon, nr 201 und 226, ziehen beim Lesen doch: Namen aus zufälligen Spielern, Ziehungsbereich
`SeasonChangeExchange`). Echte Fehlzuordnungen nach Lesen:
nr 5 ([CupsNational.GameState.cs:91](../../blob/769a081537c7be929c8cdbac310e8696491910bf/src/EishockeyManager.Core/CupsNational.GameState.cs#L91): leerer WM-Kader schreibt nichts),
nr 19 ([CupsNational.WorldCupLoop.cs:166](../../blob/769a081537c7be929c8cdbac310e8696491910bf/src/EishockeyManager.Core/CupsNational.WorldCupLoop.cs#L166): Strafen ohne Spieler),
nr 63 ([GameState.SeasonEndTurn.cs:21](../../blob/769a081537c7be929c8cdbac310e8696491910bf/src/EishockeyManager.Core/GameState.SeasonEndTurn.cs#L21): entlassene Manager),
nr 106 ([MatchEngine.Statistics.cs:42](../../blob/769a081537c7be929c8cdbac310e8696491910bf/src/EishockeyManager.Core/MatchEngine.Statistics.cs#L42): Reihenfolge im Pool),
nr 118 ([NewGame.cs:304](../../blob/769a081537c7be929c8cdbac310e8696491910bf/src/EishockeyManager.Core/NewGame.cs#L304): Platztausch nur Bundesliga),
nr 220/222 ([SeasonFlow.Oberliga.cs:40](../../blob/769a081537c7be929c8cdbac310e8696491910bf/src/EishockeyManager.Core/SeasonFlow.Oberliga.cs#L40), [:129](../../blob/769a081537c7be929c8cdbac310e8696491910bf/src/EishockeyManager.Core/SeasonFlow.Oberliga.cs#L129): Paare werden abgeleitet),
nr 285 ([Transfer.PoolDistribution.cs:45](../../blob/769a081537c7be929c8cdbac310e8696491910bf/src/EishockeyManager.Core/Transfer.PoolDistribution.cs#L45): R nicht unter 0, Formel).
Folge: Zugfolge ist eher 24 als 32; in „Reihenfolge“ Punkt 1 („24 + 32 Zeilen“) zählen die 4 Zugfolge-Zeilen der Spiel-Engine
doppelt (liegen in beiden Zahlen). Die Prüfbarkeit `ja` bleibt, nur das Werkzeug (Haltepunkt auf Funktion statt `rand`) ändert sich.

**P3-2 – Aufwandsregel nicht durchgehalten (`art = Bildschirm`, `aufwand = L`).** Die Regel sagt: Remake-eigen `S`, Bildschirm ohne
Funktion `L`. nr 484 ([SmallButton.cs:5](../../blob/769a081537c7be929c8cdbac310e8696491910bf/src/EishockeyManager.UI/SmallButton.cs#L5): „für Remake-Erweiterungen ohne Vorbild“) und nr 346
([MusicPolicy.cs:19](../../blob/769a081537c7be929c8cdbac310e8696491910bf/src/EishockeyManager.Audio/MusicPolicy.cs#L19): „hier gilt die Vorgabe des Nutzers“) sind nach den eigenen Definitionen Remake-eigen (→ `S`).
Probe: Python-Probe: `aufwand=='L' and pruefbar=='nein'` → nr 346, 409, 484. nr 409 ([FinanceBookScreen.cs:10](../../blob/769a081537c7be929c8cdbac310e8696491910bf/src/EishockeyManager.UI/Screens/Manager/FinanceBookScreen.cs#L10)) ist
Bildschirm („in keinem Video zu sehen“) und bleibt `L`. Remake-eigen wäre 134, Bildschirm 96 (Tabelle in der md ändert sich entsprechend).

**P3-3 – `zuordnung = Marke` nicht überall wörtlich.** Definition: Adresse im selben Abschnitt des Kommentars. Probe: Zeilen
mit `Marke` und Funktion, aber ohne `0x…`-Adresse in ±5 Zeilen: nr 1, 96, 106, 236, 359, 444. Bei nr 359
([CompetitionCode.cs:20](../../blob/769a081537c7be929c8cdbac310e8696491910bf/src/EishockeyManager.UI/Screens/Competitions/CompetitionCode.cs#L20)) stehen 0x44E32/0x30390 in anderen `<item>`s desselben Kommentarblocks – die
Funktionen 0x44E22/0x30365 sind richtig, die Herkunft wäre `Block`. Die Zahl 312 ist damit nicht ganz reproduzierbar (Generator nicht im Repo).

**P3-4 – Zwei `pruefbar = ja` fraglich (Verdacht).** nr 214 ([Season.cs:112](../../blob/769a081537c7be929c8cdbac310e8696491910bf/src/EishockeyManager.Core/Season.cs#L112)): Kommentar sagt selbst „Nicht erreichbar: Stände mit Ladeversatz …“.
nr 333 ([OriginalSaveWriter.cs:74](../../blob/769a081537c7be929c8cdbac310e8696491910bf/src/EishockeyManager.Formats/OriginalSaveWriter.cs#L74)): Original schreibt „nicht initialisierten Stapel“ – nichts Festes zum Vergleichen. Eher Bewusst/nein.

**P3-5 – Mechanische Auszüge.** nr 138 hat `stelle = is` ([OriginalExport.Managers.cs:127](../../blob/769a081537c7be929c8cdbac310e8696491910bf/src/EishockeyManager.Core/OriginalExport.Managers.cs#L127), Muster `is` statt Member);
nr 399 `grund` beginnt mitten im Satz („70 Hz des VGA-Modus auf 60 Bilder/s).“). Die md nennt `grund` einen Auszug; nur kosmetisch.

## 3. Ausgeführte Prüfungen und akzeptierte Annahmen

| Prüfung | Befehl / Weg | Ergebnis |
|---|---|---|
| Abnahmeskript der PR-Beschreibung (am Head, `src` gleich Base) | `python3 - <<PY …` (Wortlaut der PR) | `484 484 gleich` |
| Diff-Umfang | `git diff --stat 1b268ed 769a081`; Compare-API | 3 Dateien (`docs/analyse/approx-inventur.csv`/`.md`, `docs/arbeitspakete.md` 1 Zeile), keine Änderung in `src/**`, `tests/**`, `.github/**`; 2 Commits voraus, 0 zurück |
| CI entfällt | `.github/workflows/build.yml` Z. 8, 11: `paths-ignore: ['docs/**', '**/*.md']`; Check-Runs am Head: keine | bestätigt |
| Marke steht an `datei:zeile` | je CSV-Zeile die Quellzeile gelesen | 484/484 |
| Spaltensummen gegen md | Zählung der CSV nach `art`, `pruefbar`, `aufwand`, `zuordnung`, `bereich_remake` | alle Zahlen der Tabellen stimmen (228 ja; 72/151/5; 312/31/98/23/20; Bereichszeilen; 195 Dateien; 149 = 132 + 17) |
| Aufwandsregeln | CSV-Prüfung: ja + Umfeld/Datei → alle `M` (56); Remake-eigen/Bewusst → alle `S`; keine Funktion + ja → `L` (5) | halten, Ausnahmen siehe P3-2 |
| Stichprobe | 53 Zeilen: je Bereich ≥ 2 (zufällig, Startwert 7) plus 12 aus `Umfeld`/`Datei`/`—`; Quelle ±3 Zeilen gelesen | s. u. |
| Kein Code, keine Originaldaten | `git diff … \| grep -c "gamedata\|\.vga"` | 0 |

**Stichprobe (53 Zeilen, mehr als die geforderten 30):** Datei/Zeile 53/53 richtig. `art`/`pruefbar`/`aufwand` überzeugend bei
44, fraglich bei 9 (u. a. nr 5, 214, 333, 484, siehe P3-1 bis P3-4; nr 346 fiel erst im Volllauf auf). Die 16 Zeilen mit `Umfeld`/`Datei`:
plausibel nr 121, 122, 123, 130, 132, 146, 180, 185, 288 (0x07C7E steht in derselben Datei), 280, 282; ohne Disassembly nicht
beurteilbar: nr 191, 195 (Funktion „Kaderplatz“ für Computerkader-Gehalt/Talentalter) – die md nennt sie zu Recht „Hinweis,
kein Beleg“. Funktionen bei `Marke` stimmen in allen geprüften Fällen (u. a. nr 359, 27, 66, 259, 417).

**Gruppierung und Reihenfolge:** schlüssig und mit dem Plan vereinbar. Bezug zu R32-D3 = B (nur Liste, Umstellung nur, wo
ohnehin ein Vergleichstest entsteht), `spiel-zuege`/`hok-felder-3` in Runde 32 (Punkte 1 und 4), P8 in Runde 33 (Punkt 3),
Zweigabdeckung #1276 in Runde 35 (Punkt 2 und „Bezug #1276“). Einzige Unschärfe: Doppelzählung in Punkt 1 (P3-1).

**Originaltreue-Behauptungen:** keine ohne Beleg. Die md nennt Art/Prüfbarkeit/Aufwand ausdrücklich „Urteil, kein Beleg“ und
die Körnung der Funktionskarte als Grenze (460/484 nach der ersten Funktion; ich zähle 458 mit allen Funktionen „umgesetzt“,
2 weitere mit „genähert“ an zweiter Stelle – gleiche Aussage). Der Status in `docs/arbeitspakete.md` („228 per Mitschnitt/
Haltepunkt prüfbar“) ist als Einschätzung formuliert; die Zahl hängt an den P3-Urteilen und kann sich um einige Zeilen ändern.

**Erwartet offen (nur bestätigt):**
- Nutzerentscheidung eigene Marke (z. B. `[REMAKE]`) für Remake-eigen/Bewusst (Vorschlag 6): offen, steht so in der md und in der PR-Beschreibung.
- Generator nicht im Repo (Dateigrenze „kein Code“): bestätigt; deshalb ist nur die Zeilenzahl, nicht der Inhalt der Urteilsspalten reproduzierbar (P3-3).

**Akzeptierte `[APPROX]`:** keine neuen, `src/**` unverändert.
**Annahmen (nicht geprüft):** die Funktionsadressen der Spalte `funktion` (Funktionskarte nicht neu erzeugt, nur Plausibilität am
Kommentar); `tools/pruefen.sh` nicht ausgeführt (Doku-PR).
