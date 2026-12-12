# Review PR #1266 – Spur `zufall-kern` (Erstreview)

Geprüft: Base `9fcf9e809884ac7e645655cc9c67f1fd7129f2e2`, Head `20eb7dea7cdbb5337fd2b22f4b0c00f61c1baba9` (`git rev-parse HEAD`
= Head, `git status --porcelain` leer). Reviewer: Claude Code, geplanter Lauf, nicht an der Spur beteiligt.

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Alle drei Läufe von `tools/pruefen.sh` grün; die Generatoren stimmen für vier Uhrzeiten Zug für
Zug mit `zufall.py` überein, `zufall.py` selbst stimmt mit em.exe im Interpreter überein (0 Abweichungen). Ladepfad, Spielstart
(k + 370 + 608 lrandom) und Sichern/Laden über drei Saisonwechsel sind nachgerechnet. Die Stichproben der Zugstellen in
`MatchEngine*` stimmen mit em.exe (ndisasm) überein. Die Befunde sind P3 und blockieren nicht.

## 2. Befunde

**P3-1 Übergangsschnittstelle schneidet Grenzen über 16 Bit stumm ab.**
[`Rng.Original.cs:177`](https://github.com/kaaasi/eishockey-manager-redone/blob/20eb7dea7cdbb5337fd2b22f4b0c00f61c1baba9/src/EishockeyManager.Core/Rng.Original.cs#L177):
`OriginalStreamRandom.Next(min, max)` gibt die Grenzen an `random(lo, hi)` (16 Bit) weiter. `Next(1_000_000)` wird so zu
`random(0, 16959)`, ohne Fehler. `NextInt64` (Z. 190) wirft in diesem Fall dagegen `NotSupportedException`. Da alle übrigen
Zugstellen bis `zufall-regeln` über `GameState.Random` laufen, wäre ein Wurf (oder `Debug.Assert`) für Grenzen außerhalb von
`short` die sichere Wahl.
Beleg: Probe mit Protokoll in `Next(int, int)` (Grenze außerhalb `short` oder Spanne > 32.768 → Zeile in Datei), voller Lauf
`EM_REQUIRE_GAMEDATA=1 dotnet test tests/EishockeyManager.Core.Tests` (3.193 bestanden). Treffer gibt es nur in
`NextSeasonSlotOrderTests.cs:84` (`game.Random.Next(1_000_000)`, 8×), keinen aus `src/`. Am Head ist das also kein Fehler,
sondern eine fehlende Schutzprüfung für die Ablösung.

**P3-2 Saatwechsel statt korrigierter Prüfregel in `SpielberechnungAnschlussTests`.**
[`SpielberechnungAnschlussTests.cs:322`](https://github.com/kaaasi/eishockey-manager-redone/blob/20eb7dea7cdbb5337fd2b22f4b0c00f61c1baba9/tests/EishockeyManager.Core.Tests/SpielberechnungAnschlussTests.cs#L322)/[`:339`](https://github.com/kaaasi/eishockey-manager-redone/blob/20eb7dea7cdbb5337fd2b22f4b0c00f61c1baba9/tests/EishockeyManager.Core.Tests/SpielberechnungAnschlussTests.cs#L339):
Rückschaltprobe mit Saat 5 → beide Fälle rot an Z. 339, Saison 1995: Vorlagen 5.117 gegen Spielertore 5.106 (passiv) bzw.
5.116/5.105 (aktiv). Ursache ist kein Fehler im Spielkern: Länderspiele zählen das Tor am Spieler des Nationalkaders, die Vorlage
aber am Poolspieler (`MatchEngine.National.cs:242–244`, Datei 0x5424E/0x542F4). Damit ist „Vorlagen ≤ Tore“ über `AllPlayers` keine
Invariante. Die PR-Begründung („knapp über“) trifft zu. Besser wäre, die Plausibilitätsprüfung zu lockern oder auf Vereinsspiele
zu beschränken, statt die Saat zu wechseln. Kann in `zufall-regeln` folgen.

**P3-3 Strafminuten-Spanne bindet an der 8-%-Klausel** (erwartet offen, nur bestätigt).
[`LeaguePenaltyMinutesTests.cs:136`](https://github.com/kaaasi/eishockey-manager-redone/blob/20eb7dea7cdbb5337fd2b22f4b0c00f61c1baba9/tests/EishockeyManager.Core.Tests/Match/LeaguePenaltyMinutesTests.cs#L136):
Lauf am Head: Remake 1.310–1.407, Mittel 1.351,3, σ 29,2; Original 1.447. Der Abstand 95,7 liegt über 3σ (87,6) und nur unter
8 % (115,8). Der Test besteht also allein wegen der 8-%-Grenze; das Original liegt 3,3σ über dem Remake. Anteil der
5-Minuten-Strafen 798/6.160 = 13,0 %. Vertretbar als Platzhalter, weil der Befund an `zufall-regeln` übergeben ist. Dort sollte
die Spanne wieder enger werden.

Keine P0–P2.

## 3. Ausgeführte Prüfungen

**`tools/pruefen.sh` (alle drei Läufe, Head `20eb7de`, SDK 10.0.402):**

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4505 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3036 | 0 | 773 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3037 | 1468 | 0 |

**Gegenbeispiele erneut ausgeführt:**
- **Generatoren:** Eigenes Programm gegen `Core` und Python-Skript mit `zufall.py`, je Uhrzeit 1993-09-10 08:00:00,
  1994-04-03 02:30:15, 2026-12-11 17:45:13 und zusätzlich 2026-07-01 12:00:00 (Sommerzeit). Verglichen werden `time(0)`, 1.000 ×
  `rand()` nach `srand`, Startpfad (k, Sitzungskennung, Zustände, Satzfolge, Länderzüge) sowie 1.000 × `random(lo, hi)` mit
  vertauschten und großen Grenzen und 1.000 × `lrandom` mit Spannen bis 5.000 (Überlauf). Ausgabe byte-gleich (`cmp`).
  `zufall.py … pruefen --anzahl 300` gegen den Interpreter: 23.974 Vergleiche, 0 Abweichungen. Die Probe mit 1.000 Zügen brach
  nach 10 min ab (Interpreter zu langsam), deshalb 300.
- **Ladepfad:** Der Zustand nach dem Startpfad gleicht `after_second_seed` (srand(t₂), Aufwärmen, 370 lrandom); `assert` im Skript.
- **Spielstart A560:** `Draws.Record()` um `NewGame.Create` mit Originaldatenbank, drei Uhrzeiten. lrandom gesamt = k + 370 + 608
  (k = 119/270/249). Der Endzustand gleicht `zufall.py` mit 608 weiteren Zügen (2.099.479 / 3.460.631 / 3.030.039).
- **Sichern/Laden:** Eigenes Programm, synthetische Datenbank und Originaldatenbank, drei Saisonwechsel, alle 5 Schritte. Speichern
  zieht nicht, Zustand nach `Load` gleich, Original und Kopie laufen 15 Schritte weiter mit byte-gleichem Spielstand, die nächsten
  50 rand-/lrandom-Züge sind gleich. 39 bzw. 36 Proben, 0 Abweichungen.
- **HOK-Export:** `emtool hok export --neu Probe 5 … --spieltage 3 --ems … --uhr 1994-04-03T02:30:15` zweimal ergibt HOK und EMS
  byte-gleich. Mit `…:16` weicht das Ergebnis ab. Saat 765.354.615 = `Clock.time` aus `zufall.py`, srand 25.207 = untere 16 Bit.
  HOK-Import A706 deckt `OriginalStartpfadTests` ab (grün im Lauf mit Daten).
- **`SpielkernQuellenTests` mit Rückschaltprobe:** Ein Feld `new System.Random(1)` in `MatchEngine.Original.cs` macht den Test rot
  (`MatchEngine.Original.cs:31`). `LRandomCycle` gibt es in `src/` und `tests/` nicht mehr (`grep` leer).
- **Mutationen (Filter Zufall-/Spielkern-Tests, je einzeln):** Chancenzug 0xA39D auf rand → `OriginalSpielkernTests.Ligaspieltag_ZiehtAusDenOriginalStroemen`
  rot. Aufwärmen 0x37A8C abgeschaltet → `…AufwaermenEinmalJeDrittelFuerAllePaarungen` rot. 5-Minuten-Zug 0x35921 auf rand →
  `LRandomChainTests.Strafminuten_FuenfMinutenWieImZyklus` rot.
- **Zugkarte gegen em.exe (ndisasm), Stichprobe:**
  - lrandom: 0x8944 `lrandom(0, Einsatz[0x26])`, dann +75 und /40 = `Drain`; 0xA58B `lrandom(550, 850)` = `weak`; 0x35921
    `lrandom(0, 15)` = 5-Minuten-Strafe.
  - rand (`call 0x38:0x847`): 0x36899 `random(0, 1)` = `BetterOf`; 0x37FBF `random(0, 1)` Seitentausch; 0x379D5 `random(0, 10)` > 3
    in `MatchEngine.Managed.cs:653`.
  - Aufwärmen: 0x37A8C `cmp [bp+0xc], 60; jnc` vor `call 0xC0:0x57` = `periodStart < 60`.
- **Fremde Tests:** Die Begründungszeilen je Datei sind vorhanden (Diff gelesen). Rückschaltprobe der Saat in
  `SpielberechnungAnschlussTests` siehe P3-2. Die 3σ/8-%-Spanne ist bei P3-3 gemessen. Die Finanztests in Drittel-DM sind strenger
  (exakt) als vorher.
- **Gemeinsame Dateien:** `GameState.cs` ändert eine Eigenschaft, `OriginalExport.cs` zwei Zeilen, `Cups.GameState.cs` die
  WM-Mischung und entfernt `StartMixSeed`, `SetupScreen.cs` eine Zeile. Keine Finanz-, Vertrags- oder Transferdatei in `src/`,
  nur Tests. `docs/arbeitspakete.md` ändert nur den eigenen Abschnitt.
- **Regel 2.8:** Die Kommentarprüfung in `pruefen.sh` ist grün.
- **Mehrsaisonprobe:** `RngTwinProbeTests` und `SpielberechnungAnschlussTests` mit vier Saisonwechseln, passiv und aktiv, sind grün;
  dazu die eigene Sichern/Laden-Probe oben.

**Akzeptierte `[APPROX]` und erwartet offen (bestätigt):**
- t₃ = t₂ für `srand` Nr. 3 (`NewGame.cs`) und Lader 0x2EF1B mit t₁ = t₂ ohne Handbuchfrage.
- Übrige Zugstellen ziehen über `GameState.Random` (rand); die Ablösung folgt in `zufall-regeln`.
- Zwinkern und Reporter haben eine eigene Quelle: 0x37C8C `lrandom(0, 4)` liegt im Original im gemeinsamen Strom (N6, Zugkarte).
- Offen bleiben WM-Gruppe 31:0 (#1268), Liga-Strafminuten 1.351 gegen 1.447 (P3-3) und die zwei rand-Züge nach dem Laden bei
  Ereignisbyte ∉ {0, 0xFF} (#1260).

**Annahmen (nicht geprüft):** Der UI-Testlauf hatte keine Bereichsprotokollierung (P3-1 nur Core). Der Abgleich gegen die
festgehaltene Ausgabe in `OriginalZufallTests` lief nur über den Lauf, nicht über eine Mutation.
