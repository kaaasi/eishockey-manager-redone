# Review PR #1097 – Spur live-rechtsklick (A678)

Erstreview, Claude Opus 5.5 (geplanter Lauf, frische Sitzung ohne Implementierungskontext). Base `df0a38f`, Head `b04c36d`
(`git rev-parse HEAD` = `b04c36d5d6d9973101ef0b8ef12821c201ce337f`, `git status --porcelain` leer).

## 1. Merge-Empfehlung

**Ja** für genau `b04c36d`. Beide Nachbildungen (#1086) laufen und decken sich mit den neuen Tests; die Spielrechnung mit
Feldspieler in der Torzelle und Torhüter in der Abwehr stimmt mit `a899_spiel.py` überein, auch Ende-zu-Ende über
`ClickPlayerInMatch` → `LiveLineup.Apply` (Probe unten). Der Linksklick-Weg ist unverändert. Der einzige rote Test im Lauf mit
Originaldaten ist `LoadQuirkTests.OnlyMarkerDaySaves_GetTheOffset` (#1105, unabhängig von dieser Spur); auf `main` + PR grün.
Offen sind nur P3 (Testlücken).

## 2. Befunde

**P3-1 Testlücke: Verteidiger ins Tor bei belegtem sechstem Platz.**
[`Squad.Lineup.InMatch.cs` Z. 177](https://github.com/kaaasi/eishockey-manager-redone/blob/b04c36d5d6d9973101ef0b8ef12821c201ce337f/src/EishockeyManager.Core/Squad.Lineup.InMatch.cs#L177):
Mutation „Abfrage `if (_sixthSkater is not null) return NoRoom;` entfernt“ → `dotnet test tests/EishockeyManager.Core.Tests
--filter FullyQualifiedName~Rechtsklick` bleibt grün (41/41). Ohne die Abfrage überschreibt der Rechtsklick den sechsten
Feldspieler still. Das Verhalten (das erwartete `[APPROX]` „Kein Platz mehr !“) stimmt, nur fehlt der Regressionstest.

**P3-2 Testlücke: Zelle 5 öffnet nicht bei belegter Torzelle.**
[`Squad.Lineup.Grid.cs` Z. 173](https://github.com/kaaasi/eishockey-manager-redone/blob/b04c36d5d6d9973101ef0b8ef12821c201ce337f/src/EishockeyManager.Core/Squad.Lineup.Grid.cs#L173):
Mutation „`return false` entfernt“ → `RechtsklickImSpielGitterTests` 5/5 grün, die Core-Tests ebenso. Der Fall „Reihe 1 mit
Lücke, Verteidiger in der Torzelle, danach Linksklick in Reihe 1“ prüft das.

**P3-3 Testlücke: Zählung beim Klick.**
[`Squad.Lineup.InMatch.cs` Z. 114](https://github.com/kaaasi/eishockey-manager-redone/blob/b04c36d5d6d9973101ef0b8ef12821c201ce337f/src/EishockeyManager.Core/Squad.Lineup.InMatch.cs#L114):
Mutation „`CountPlacedInMatch` in `Club.PlaceInMatchRight` entfernt“ → alle Rechtsklick-Tests grün, auch
`ImPokalspiel_ZaehltSofort_UndSpieltMit` und `File89_MayrPerRechtsklickInsTor_…`. Grund: Beide prüfen erst nach
`LiveLineup.Apply`, das selbst nachzählt (`MatchEngine.LiveLineup.cs` Z. 43). „Sofort“ (Datei 0x415B7) ist damit nicht von
„beim nächsten Übernehmen“ unterschieden. Fix: `CupGames` direkt nach dem Klick prüfen, vor `Apply`.

**Beobachtung außerhalb der Spur (kein Befund dieses PRs):** Im Bildvergleich `live-rechtsklick` gegen `file90_3` steht die
Beschriftung „TW“ im Remake rund 2 px tiefer (Original y ≈ 200, Remake y ≈ 202). Die Ziffer „4“ in der Torzelle liegt etwa
1 px weiter links. Die Ziffer gehört zum erwarteten Knopfnummern-Versatz. Beides liegt im Bestandscode und ist schon in
`01_kader_waehrend_spiel` gegen `file90_1` sichtbar.

## 3. Ausgeführte Prüfungen

**Gegenbeispiele #1086**

- `python3 tools/reverse-engineering/abgleich/a899_tor.py ~/referenz/original/gamedata/em.exe`: im Spiel rechts Verteidiger
  Tor leer → Reihe 4 Zelle 4; mit Torhüter im Tor → „Kein Platz mehr !“; Stürmer → nichts; Torhüter → Abwehr Reihe 0
  Zelle 3; links überall „Der darf da nicht rein !“.
- `a899_spiel.py`: Teil 1 (Plätze, +0x15) und Teil 2/3 (Neuzählung, 0x977F) für alle sechs Kader. Jede Zeile der Ausgabe
  entspricht einem `InlineData` von `RechtsklickSpielrechnungTests` (gegengelesen). „vier-abwehr“: d 4, Abwehr T 0, Sturm
  T 70 – entspricht dem Sonderfall 0x9B42 in
  [`MatchEngine.Managed.cs` Z. 263](https://github.com/kaaasi/eishockey-manager-redone/blob/b04c36d5d6d9973101ef0b8ef12821c201ce337f/src/EishockeyManager.Core/MatchEngine.Managed.cs#L263).
- `RechtsklickImSpielTests` grün: FILE89 → MAYR Pokal 0 → 1, +0x15 0 → 1; Verteidiger → Torzelle, Torhüter → Abwehr
  Reihe 1, Stürmer → `Unchanged` ohne Meldung; `LinkeTaste_WeiterArtPruefung` grün.
- Bildvergleich: `dotnet run --project src/EishockeyManager.Tools -- screens gamedata <ziel> live-rechtsklick` gegen
  `file90_1`/`file90_3`. Die Torzelle zeigt „4“ wie im Original. Pixeldifferenz im Gitter je 126 px, in beiden Bildern gleich
  (Bestand). Weitere Unterschiede: Energie-Spalte (anderer Spielverlauf), Mauszeiger, Markierungsbalken der Liste. Alles
  Bestand, keine Spaltenverschiebung durch den PR.

**Eigene Proben** (temporäre Testdatei, nicht committet)

- Ende-zu-Ende „feld-im-tor“: Pokalspiel nach `NewGame.Create(…, 5)`, Tor geleert, Reihe 1 voll; Verteidiger rechts in die
  Torhüterreihe → `SixthSkater`. Nach `LiveLineup.Apply` + `RecountSkaters`: `SkatersPerPart = [3, 3]`, `GoaliePulled = true`.
  Das entspricht der Neuzählung von `a899_spiel.py` „feld-im-tor“ (g 0, d 3, f 3, Bit 3 = 1). Grün.
- Lücke (`[APPROX]` aus `LineupGrid`, Z. 210): Reihe 1 mit Lücke, Verteidiger rechts ins Tor, ein zweiter Verteidiger links in
  Reihe 1 → `NoRoom`. Im Original wäre Zelle 4 frei. Bestätigt wie dokumentiert und akzeptiert (selten, angezeigt leer).

**Mutationen** (je einzeln, danach `git checkout`)

| Mutation | Ergebnis |
|---|---|
| M1 Sonderfall vier Verteidiger (`MatchEngine.Managed.cs`) aus | rot (1) |
| M2 Club rechts → `WrongRole` | rot (12) |
| M3 Stürmer in Torreihe nicht `Ignored` | rot (2) |
| M4 `IsFreeCell` ohne Torzellen-Sperre | rot (UI 1) |
| M5 `TryOpenSixthSkater` ohne Torzellen-Sperre | **grün** → P3-2 |
| M6 Nationalteam rechts → `WrongRole` | rot (1) |
| M7 ohne `_sixthSkater`-Abfrage | **grün** → P3-1 |
| M8 Zelle 5 ohne `_goalkeeper`-Abfrage | rot (1) |
| M9 ohne `CountPlacedInMatch` (Club rechts) | **grün** → P3-3 |

**`tools/pruefen.sh` (alle drei Läufe) auf `b04c36d`, SDK 10.0.402**

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4157 | 1 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 2875 | 0 | 685 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2876 | 1282 | 0 |

- Der Fehlschlag ist `LoadQuirkTests.OnlyMarkerDaySaves_GetTheOffset`: FILE84A ist neu im Referenz-Repo (#1105).
- Auf `main` (`c4b1a70`, mit #1107) + PR (lokaler Merge ohne Konflikt):
  `EM_REQUIRE_GAMEDATA=1 dotnet test tests/EishockeyManager.Core.Tests --filter "LoadQuirk|Rechtsklick"` → 48/48.
  UI-Rechtsklick-Tests → 5/5.
- CI auf dem Head: `build` success.
- Mehrsaisonprobe: `Mehrsaison_TorhueterAufAbwehrplatz_BleibtWiderspruchsfrei` (passiv/aktiv, 4 Saisonwechsel, Sichern und
  Laden) grün. Sie hat Abbruchzähler (`guard < 1000`).

**Akzeptierte `[APPROX]`** (erwartet offen, bestätigt)

- Verteidiger ins Tor bei belegter Abwehr Reihe 1 und belegtem sechstem Platz → „Kein Platz mehr !“. Im Original führt das
  zu vier Verteidigern (0x9B42); der Code dafür ist trotzdem nachgebildet und getestet.
- Nationalteam ohne Gitteranzeige (`grid: null` in `CupsNational.Lineup.InMatch.cs`).
- Knopfnummern-Versatz (siehe Beobachtung).
- Dazu die Lücken-Anzeige aus `LineupGrid` (Probe oben).

**Annahmen:** Die Lesarten in `a899_*.py` wurden nicht einzeln gegen die Disassembly nachgeprüft. Geprüft wurde nur, dass die
Skripte laufen und die Tests ihre Ausgabe abbilden.
