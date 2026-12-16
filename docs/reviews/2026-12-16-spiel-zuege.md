# Review PR #1314 – Spur `spiel-zuege` (Ereignistag zugexakt, #1291–#1293)

Reviewer: Claude Opus 5.5 (frische Sitzung, geplanter Lauf, unbeaufsichtigt; Erstreview). Base `18d4a1d6feba5d5fdf783bc567956ee4a054169d`
(Merge-Base mit `main` per `gh api`, = `main`), Head `9fc9462d877d97d3a3f2f38f61b4de42b39ed892` (`git rev-parse HEAD` = Head,
`git status --porcelain` leer). Ich habe nicht an dem PR mitgearbeitet. Referenz-Repo lesbar (`git ls-remote` → `ab8bf29b`).

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Kein P0–P2. Alle drei Läufe von `tools/pruefen.sh` grün wie im PR; der Abgleich gegen die Mitschnitte
FILE52 Tag 1–8 ist nachgestellt (rand und lrandom samt Ergebnissen gleich, alle acht Tage). Die Zugfolge ist nicht nur an FILE52
angepasst: Stichproben je Bereich in em.exe bestätigen die genannten Fundstellen (Teil 3 unten), und jede der 17 Quelländerungen
wird von mindestens einem Test gehalten (Rückmutation rot). Zwei P3 (ein Randfall der Verlängerung, eine vorbestehende, im Bericht
nicht genannte HOK-Abweichung) blockieren nicht.

## 2. Befunde

**P3-1 – Beide Tore in derselben Verlängerungsminute: Stand ohne Heimtor, Ereignis und Schützenzähler mit.**
[MatchEngine.Minutes.cs:546](../../blob/9fc9462d877d97d3a3f2f38f61b4de42b39ed892/src/EishockeyManager.Core/MatchEngine.Minutes.cs#L546)
setzt nur `HomeGoals` zurück; das Heimtor bleibt in `report.Events` (und bei Managerpaarungen in `Scorer.MatchGoals`, Z. 633), das
`CreditPlayers` später gutschreibt. Die Regel selbst (nur das Gasttor, `[bp-0x4]` = 2 → Heim + 0, Gast + 1) ist in em.exe belegt
(Datei 0x38382/0x383DB/0x383EB–0x38402, nachgelesen). Probe (temporärer Test im Worktree am Head, Aufbau wie
`PokalterminZuegeTests.Verlaengerung_ErstesTorEntscheidet`, Saaten 1–400): `OriginalMinutes.Play(T(), T(), new MatchRules(KnockOut: true),
OriginalRandom.FromSeed(58))` → **Stand 4:5, Tor-Ereignisse 5:5**. Ob das Original den Heimschützen über 0x541D9 schon in 0xA484
zählt, ist offen (Verdacht); jedenfalls sollte das Remake das Ereignis entweder entfernen oder als `[APPROX]` begründen, damit
Ticker, Torschützenliste und Stand nicht auseinanderlaufen. Selten (1 von 400 Saaten), kein Einfluss auf die Zugfolge.

**P3-2 – Vereinssätze 52–63, Felder +0x1C–0x1E (Form Abwehr/Sturm, erstes Energiebyte) weichen an Tag 1–3 und 5–8 ab; vorbestehend,
im Bericht nicht genannt.** `emtool hok diff` Remake-Tag gegen `TAGnn.HOK` (Ablauf wie Teil 3) zeigt je Tag 19–22 Zeilen
`far:9657 Vereinssätze, Verein 52 … 63 +0x1C–0x1D Teamwerte / +0x1E`; die Rundreise (`EM_VERLAUF_OHNE_TAG=1`) zeigt sie nicht. Die
Werte sind die Würfe `random(45, 55)` der Wanderung 0x9D1B, nur anderen Vereinen zugeordnet (z. B. Tag 1: Remake Verein 53 =
Original Verein 54, Remake 54 = Original 55) → Reihenfolge der Plätze ohne Liga in
[MatchEngine.TeamValues.cs:180](../../blob/9fc9462d877d97d3a3f2f38f61b4de42b39ed892/src/EishockeyManager.Core/MatchEngine.TeamValues.cs#L180)
(`ClubRecordOrder`). An Base `18d4a1d` Tag 1 dieselben Zeilen mit denselben Werten (lrandom dort schon gleich) – nicht durch
diesen PR. Wanderung liegt außerhalb der Dateigrenzen; aber
[analyse/spiel-zuege.md:54](../../blob/9fc9462d877d97d3a3f2f38f61b4de42b39ed892/docs/analyse/spiel-zuege.md#L54) („Offene
Abweichungen: Keine“) und Teil 3 sollten sie als offen führen (Issue, Zuständigkeit Leitstelle).

**Erwartet offen – bestätigt** (Diff Tag 1–8 abzüglich Rundreise): Kaderplätze Satz 4 Spiele/Tore (+0x06/+0x1C, +0x03/+0x22) an allen
Tagen; Satz 1 Platz 18/24 Tore und Pool 0 +0x1B (00 → 02) ab Tag 3 (ab Ausgangsstand TAG03 auch in der Rundreise); Verein 7 +0x32–0x33 an Tag 5
(`04 09 → 05 00`); WM-Torhüterminuten unverändert in jedem Spiel
([MatchEngine.National.cs:234](../../blob/9fc9462d877d97d3a3f2f38f61b4de42b39ed892/src/EishockeyManager.Core/MatchEngine.National.cs#L234));
#1315 offen. Werbeangebote C313 Tag 2–8 wie angekündigt (`hok-felder-3`). Spielerpool sonst nur +0x13/Namensreste wie in der Rundreise
→ Pool-Zähler Spiele/Tore/Vorlagen/Torhüterminuten Tag 1–8 gleich.

**Zu „Besonders prüfen“:**
- (2) Fremde Sollwerte: Für die geprüften Fälle ist der Grund nachvollziehbar. `SpectatorGateTests` 60 statt 40 Schritte: Schleife
  bleibt durch `homeGames < 3` und 60 begrenzt, Probe unverändert. `SeasonEndStatusTests.ClubOnly…`: Spielerwerte 99 als Vorbedingung
  wie im Modus-4-Test, Aussage (Modus/Eintrag am Saisonende) unberührt. `SeasonChangeMoneyDeviationTests.File16A` gleicht nur noch
  ohne eigene Prämie aus – schwächer, aber begründet (Saaten mit 100.000 DM liegen im Bereich). `HokSpielendeFelderTests` prüft die
  Zahl statt jedes Spielers (Neuaufstellung nach Verletzung außerhalb des Spiels) – vertretbar. Keine `Skip`, keine entfernten
  `[Fact]`; die drei neuen `Optional`-Felder in `OriginalPairsTests` (LANG Sportinvalide bei Saat 3/77) sind als Zufall markiert.
- (3) Mehrsaisonprobe: `RngTwinProbeTests` (`SeasonChanges = 4`, passiv/aktiv) und `SpielberechnungAnschlussTests` (4 Saisonwechsel,
  Modus 4, Originaldaten) laufen mit neuen Abdrücken grün.
- (4) Hängeschutz: Die Verlängerung bleibt auf Minute 61–70 begrenzt (`DecidedInOvertime` überspringt nur); der neue Suchtest
  `Verlaengerung_ErstesTorEntscheidet` hat Abbruch bei Saat 400 und `Assert.True(found > 0)`.
- (5) Dateigrenzen: nur `MatchEngine*`, Zugstellen Spieltag/Takt/Tagesabschluss (`MatchGate`, `FinanceStadium`, `FinanceSponsor*`,
  `GameState.Manager/DailyRun`, `Transfer.Squads`, `Squad.Training`), `Rng.Draws.cs`, eigene Doku, eigener Abschnitt in
  `arbeitspakete.md`. Keine gemeinsamen Dateien. `AdvanceStocks` jetzt nur in `DayClose` des letzten Managers – beide Aufrufer
  (Hauptweg/WM-Schleife, Sommerpause) rufen `DayClose` für alle Manager, also weiter einmal je Kalendertag.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` (alle drei Läufe) am Head, SDK 10.0.402 aus Release `claude-werkzeuge`, Originaldaten aus dem Referenz-Repo:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4609 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3055 | 0 | 788 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3056 | 1553 | 0 |

CI am Head: `build` success.

**Gegenbeispiele:** je Tag k = 1…8 `EM_VERLAUF_HOK=FILE52.HOK` bzw. `TAG(k−1).HOK`, `EM_VERLAUF_UHR=1993-09-10T08:00:10`,
`emtool screens gamedata <ziel> verlauf-tag`, dann `tools/dosbox/zuege-abgleich.py <mitschnitt>/tag0k/zuege-original.tsv.gz
<ziel>/verlauf-tag/zuege.txt` → alle acht: „erste Abweichung der Folge: keine; Ergebnisse alle gleich“ für rand (1706, 2571, 1951,
1588, 1303, 1922, 1868, 1458 Züge) und lrandom (25791 … 25985). Base Tag 1 zum Vergleich: rand erste Abweichung Zug 713 (0x4F564).
HOK: `emtool hok export` + `hok diff` gegen `TAGnn.HOK`, Rundreise mit `EM_VERLAUF_OHNE_TAG=1` gegen den Vortag (Ergebnisse oben).
`zugkarte-spalte.py <mitschnitt> --pruefen` → „Spalte stimmt“.

**Fundstellen in em.exe** (`tools/reverse-engineering/disasm.py`, Bytes gelesen, je Bereich):
- Spiel: 0x35691 Datei 0x356C6–0x35806 (Platz 0 behält Nummer, Satz von Platz 0 zurück, Platz 1 rückt nach) ✓; Pokalzeilen
  0x383DF (`[bp+0xc]` = Abschnittsanfang > 59) → 0x36AAA, Sprung 0x38206 bei Heimbyte 0x5A vor Verletzung 0x38B8F (0x38304) ✓;
  0x874D nur Datei 0x37F8B/0x37F95 (Ligateil), Pokalteil ruft nur 0x87F7 ✓; 0x052CF einziger Aufruf Datei 0x385E0 ✓; 0x84D7(1)
  Schleife über 0x96 Vereine und alle Managerkader (+0x1B + 0x14) ✓.
- Spieltag: 0x3F408 Wurf je Bereich ohne Stufenprüfung, Schleife bis 9 ✓; 0x54B81 `random(0, 4·(30 − r) + 15)`, Bit 0 bei +0xF1 ✓.
- Takt: Training Datei 0x065BD–0x065CF `si = −3 + ([+0x0E] − 30) / 3` ✓ (+0x0E = `TrendScore` laut Import); Verletzung Datei
  0x0743A `[0x828 + [0xA969]]` ✓.
- Tagesabschluss: 0x3ED01 ruft 0x3ED20 (Baufirmen) vor 0x3ED4A → 0x5784A (Börse) ✓.

**Rückmutationen** (temporärer Worktree am Head, Filter auf die neuen und geänderten Testklassen, 104 Tests; Basis grün), jede rot:
Strafbank alt (2 rot), Verlängerung läuft weiter (1), beide Tore einer Minute zählen (1), Poolstatistik auch im Pokal (4), Torhüterminuten
in jedem Wettbewerb (5), Grundbonus aus dem Alter (1), keine Erholung entschiedener Paarungen (4), Termin ohne Paarung läuft durch
(1), Börse nach allen Managern (1), ohne `random(12, 12)` (2), Arten in Enum-Folge (1), Zuschlag nach `day` statt Vortag (3),
Zuschauerwurf nur Stufe > 0 (1), ohne Wurf 0x54B81 (1), Statistik vor Tabelle (2), Schützengewicht mit allen Toren (2),
Datenbankkader aus gemeinsamem Strom (2).

**Akzeptierte `[APPROX]`:** Datenbankkader aus eigener Quelle je Verein/Tag ohne Protokoll (`Draws.Pause`; kein Gegenstück im
Original); Bandenwurf der übrigen Arten nicht in Feld +4; Fernsehplätze 5–9 ohne Würfel verworfen; Bit 0 von Managerfeld +0xF1 nicht
abgelegt (Leser nicht gefunden). **Annahmen** (nicht geprüft): Zuordnung `[0x828 + T]` = Vortag nur über den Mitschnitt belegt
(Grenzen aller acht Tage gleich); Vollständigkeit der Disassembly-Lesart außerhalb der Stichproben.
