# Review: PR #1346 `laden-zuege-2` (Runde 33) – Erstreview

- PR: #1346 · Base `35681f6106f2f8baeb6f4d05345a7d462d8033fb` · Head `3264c9dbce0ddfbb164334dee5693582c8eed591`
- Reviewer: Claude Code (Opus 5.5), geplanter Lauf, unbeaufsichtigt; nicht an der Umsetzung beteiligt (andere Sitzung).
- Stand: vollständiger Checkout, `git rev-parse HEAD` = Head, `git status --porcelain` leer; Originaldaten aus
  `kaaasi/eishockey-manager-referenz` (HEAD `84e59252`).

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Alle drei Teile sind per Rückschaltprobe einzeln rot→grün belegt, die Mitschnitte des Originals
stimmen mit den Sollwerten der neuen Tests überein, die Reihenfolge Menüs → 0x553A2 → Ernennung → Würfe → WM-Schleife ist am
Disassembly nachgelesen, alle drei Läufe von `tools/pruefen.sh` sind grün, der Verlauf FILE52 Tag 1–8 bleibt bei 0 Feldern. Die
zehn angepassten fremden Tests sind je Test begründet und verhalten sich in beiden Richtungen der Rückschaltprobe wie im PR
angegeben; keiner trägt einen bloß neu eingetragenen Originalsollwert (R21-D2 = A). Offen bleiben nur Hinweise (P3).

## 2. Befunde

Keine P0–P2.

- **P3-1 Testlücke (Verdacht, ohne Beleg):** Der Weg „Laden am Markierungstag mit Ernennung“ ist ungetestet.
  [`GameState.LoadQuirk.cs:88`](https://github.com/kaaasi/eishockey-manager-redone/blob/3264c9dbce0ddfbb164334dee5693582c8eed591/src/EishockeyManager.Core/GameState.LoadQuirk.cs#L88)
  ruft `OnNationalMarkerDay` am Tag 216 auch dann, wenn ein Manager unter den ersten fünf steht. FILE84 und FILE44 würfeln aber
  (Nr 751–756 bzw. +6 Züge), ernennen also nicht. Ob danach am selben Tag Schritt (a) der Schleife (Datei 0x55587 → 0x555A3, Menü
  des neuen Bundestrainers mit Faktor) wie im Original läuft, belegt kein Test. Ein Mitschnitt dazu fehlt. Kein Merge-Hindernis;
  Vorschlag: Issue oder Vermerk bei #1359.
- **P3-2 Kommentarstil (Hinweis):** Die Saatkommentare der angepassten Tests beschreiben den Vorzustand („Saat 7 statt 4“,
  „Rückschaltprobe: ohne den Wurf alter Wert“), z. B.
  [`WeltkugelSatz0KontoTests.cs:30`](https://github.com/kaaasi/eishockey-manager-redone/blob/3264c9dbce0ddfbb164334dee5693582c8eed591/tests/EishockeyManager.Core.Tests/Season/WeltkugelSatz0KontoTests.cs#L30).
  `tools/kommentarpruefung.py` lässt das durch. Es liegt aber nahe an AGENTS.md §2 Nr. 8 (keine Prozesshistorie). Nicht ändern
  ohne Entscheidung der Leitstelle, da R15-E2 = C eine Begründung im Test verlangt.
- **P3-3 nicht nachgeprüft:** Die Saatsuchen der PR-Tabelle („unter 1–12 nur 4 und 8“ usw.) habe ich nicht wiederholt. Geprüft
  ist nur: alte Saat + neuer Code rot, neue Saat + alter Code grün (Probe P1/P2 unten).

**Erwartet offen, bestätigt:**

- **#1359:** offen. Das Remake würfelt am 29. April weiter
  ([`GameState.Integration.cs:82`](https://github.com/kaaasi/eishockey-manager-redone/blob/3264c9dbce0ddfbb164334dee5693582c8eed591/src/EishockeyManager.Core/GameState.Integration.cs#L82):
  `day is SeasonCalendar.ClubSeasonEnd or SeasonCalendar.SeasonEnd`).
- **#1360:** offen. `EM_VERLAUF_HOK=…/file80-weltkugel/TAG10.HOK emtool screens gamedata … verlauf-tag` am Head ergibt
  „Samstag, 14. April 1995 → Montag, 16. April 1995“. Das Original bleibt beim 14.04.1995.
- **#1355:** offen. Der FILE84-Test setzt rand vor Nr 750 auf den gemessenen Stand (0x8B8C5DB3) und vergleicht nur bis vor den
  ersten Tagesabschluss. Das ist im Test offen benannt.

## 3. Ausgeführte Prüfungen

**`tools/pruefen.sh` (alle drei Läufe, Head `3264c9d`, SDK 10.0.402):** Ergebnis bestanden.

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4917 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3062 | 0 | 860 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3063 | 1854 | 0 |

**Rückschaltproben** (eigener Worktree am Head, `dotnet test tests/EishockeyManager.Core.Tests -c Release` mit
`EM_REQUIRE_GAMEDATA=1`, Filter auf die 37 Fälle der neuen und angepassten Tests):

| Probe | rot | Ergebnis |
|---|---:|---|
| P1 `src/` auf Base, Tests vom Head | 10 | 5 neue Tests (Weltkugel ×4, Markierungstag), Teil 1: `Mode4_NationalCoachTurn_DrawsContractFactor`, `GameModeTests.Mode4_ReferenceValues_Unchanged`, `RngTwinProbeTests` Saat 11 ×2, `JugendTeams…(false)`. Saatwahl grün: A1050 (4), SlotPool (2), Stadium, Weltkugel (7), ManagerClub (10), PoolMeans (5) |
| P2 `src/` vom Head, die 9 angepassten Testdateien auf Base | 10 | jede Anpassung nötig: GameMode, RngTwin ×2, Jugend (passiv), A1050 (3), SlotPool (passiv), Stadium (passiv), Weltkugel (4), ManagerClub (9), PoolMeans (passiv) |
| P3a nur `CupsNationalMode.cs` auf Base | 5 | genau die Teil-1-Tests; Teil 2/3 grün |
| P3b nur `OriginalImport.cs` auf Base | 4 | genau `NurWeltkugel_Laden_OhneWuerfeDeutschlands` ×4 |
| P3c nur Aufruf `OnReopenedMarkerDayManager` entfernt | 1 | genau `Markierungstag_Laden_WuerfeDeutschlandsVorDenWmSpielen`; ManagerClub (10) und PoolMeans (5) grün |

Das ist die Gegenprobe je neuem Test: jeder Teil macht genau seine Tests rot.

**Mitschnitte gegen die Tests** (Referenz-Repo `original/spielstaende/verlauf/`):

- `file84/mitschnitt/tag01/zuege-original.tsv.gz`: Nr 750 `rand(85,115)` an 0x44E3F, Zustand vorher 0x8B8C5DB3. Nr 751–756
  `rand` 84–94/79–89/45–55 an 0x554FD/0x5552A/0x55557. Ab Nr 757 `lrandom` der WM-Spiele mit Zustand 3204375. Das passt zum
  Restore-Wert und zum Vergleichsbereich 750–897 im Test.
- `file80-weltkugel/laden/{file80,file81,tag06,tag07}`: `zustand.txt` jeweils rand 0x1C85A748, lrandom 3204375. Im `rand`-Strom
  stehen nur Nr 2 (0x25B06), 628/629 (0x437D5) und 630 (0x44E3F, Faktor). Keine Würfe an 0x554FD–0x55557. Das entspricht
  `RandAfter(4)` im Test.

**Disassembly** (`ndisasm -b 16 -o 0x55330`, em.exe):

- 0x55332–0x553A0: Menüschleife mit Menü `call 0x110:0x66` (0x55350).
- 0x553A2: `inc word [0xa969]`.
- 0x55400–0x554CA: Ernennung, `mov [0x9eda],al` an 0x55485.
- 0x554CF: `cmp byte [0x9eda],0xfd`; ohne Bundestrainer folgen die Würfe 0x554FD/0x5552A/0x55557 (Schleife bis 0x5556D), sonst
  Sprung nach 0x55570.
- 0x55570: WM-Schleife; Schritt (a) mit Bundestrainer ruft das Menü an 0x555A3.

Die Reihenfolge Menüs → Ernennung/Würfe → WM-Spiele am Markierungstag stimmt mit dem Fix überein. Zufallszüge im Block
0x553A9–0x553FF würden im FILE84-Test auffallen (148 Züge gleich).

**Verlauf FILE52 Tag 1–8** (Bash-Nachbau von `tools/dosbox/verlauf-remake.ps1`, Modus `einzeln`, `emtool` aus dem Head): je
Tag `hok diff` rc 0, 0 Felder, Rundreise 0.

**Akzeptierte `[APPROX]`:** keine neuen.

**Annahmen (nicht geprüft):**

- Die Saatsuchen 1–12/1–16 aus der PR-Tabelle.
- Der Stapelbeleg der Stadium-Anpassung (zwei Schäden in `RunSummerDay`). Plausibel, weil alter Code + neuer Test grün und neuer
  Code + alter Test rot (nur passiv) sind.
