# Nachprüfung PR #1313 (hok-felder-3): Review `2026-12-16-hok-felder-3.md`

- **Base:** `0e8f17740caa5f12664e8bc4534bb46713512c8b` (= `main`) · **Head:** `b040542832c5a60b231682a936477be99832b125`
- **Bisher geprüft:** `c23096f34bc3871cd6d8919e1175b076e37bc20b`; Delta `c23096f..b040542` = Rebase auf `0e8f177` + Commit `b040542`.
- **Reviewer:** Claude Opus 5.5, geplanter Lauf ohne Implementierungskontext, Checkout nachgewiesen (`git rev-parse HEAD` = Head,
  `git status --porcelain` leer).

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. R1313-01 (P1) ist behoben: 965B +0xE6 hängt nicht mehr vom Zufall des Nachspielens ab, Runden nach
dem Import zählen weiter. Da der Head jetzt auf `main` (`0e8f177`, enthält `spiel-zuege`) liegt, ist der frühere Merge-Konflikt im
Head selbst geprüft: `--schnell` mit Originaldaten 4883/0/0. R1313-02–04 sind in PR, Feldkarte und `SaveGameTests` erledigt.

## 2. Befunde

Keine neuen Befunde.

- **R1313-01 (P1) – behoben.** [`GameState.DebCupReached.cs` Z. 42–49](https://github.com/kaaasi/eishockey-manager-redone/blob/b040542832c5a60b231682a936477be99832b125/src/EishockeyManager.Core/GameState.DebCupReached.cs#L42-L49):
  `kept + max(0, round − atImport)`, `atImport` je Manager nach `ApplyCups` ([`OriginalImport.cs` Z. 460](https://github.com/kaaasi/eishockey-manager-redone/blob/b040542832c5a60b231682a936477be99832b125/src/EishockeyManager.Core/OriginalImport.cs#L460)).
  Beleg 1: `OriginalStand_ExportMatchesOriginal_ExceptAllowedFields` (99 Fälle) und `HokMarkierungstagTests` grün im Lauf mit
  Originaldaten. Beleg 2: `DebCupReached_DoesNotDependOnReplay(A706)` prüft +0xE6 aller Manager bei vier Startwerten, Manager 1 = 1
  (grün). Neuer `[APPROX]` (Vereinswechsel in der Importsaison) ist begründet und im PR genannt.
- **R1313-02 (P3) – erledigt:** Feldkarte `spielstand-original.md` (Regeln der Rundreise) und PR nennen Klartextkopf hinter dem
  letzten Manager und 0xB4–0xB9 als nicht gleich/nicht verglichen; „bytegleich“ auf die Blöcke eingeschränkt.
- **R1313-03 (P3) – erledigt:** PR-Beschreibung nennt beide Verhaltensänderungen (Kaderplatz +0x06, `ExchangeOberliga`).
- **R1313-04 (P3) – erledigt:** [`SaveGameTests.cs` Z. 98–108](https://github.com/kaaasi/eishockey-manager-redone/blob/b040542832c5a60b231682a936477be99832b125/tests/EishockeyManager.Core.Tests/SaveGameTests.cs#L98-L108)
  listet die Felder aus Fortsetzung 3 und `_debCupRoundAtImport`; Fingerabdruck `CA74A6AF8AB41FDA` passt (Test grün). Schema 72
  bleibt die nächste freie Nummer (`main` 71).

## 3. Ausgeführte Prüfungen

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`), `tools/pruefen.sh --schnell` | 4883 | 0 | 0 |

SDK 10.0.402; Build mit Warnungen als Fehler und Kommentarprüfung grün. CI auf dem Head: `build` success.

**Rebase (`git range-diff 18d4a1d..c23096f 0e8f177..116477a`):** 30 von 32 Commits gleich; `0eb7519` (`FinanceSponsors.cs`) und
`09e83a3` (`MatchEngine.Live.cs`) unterscheiden sich nur im Kontext aus `main` (`spiel-zuege`), die eigenen Zeilen sind gleich.

**Gegenproben (je Mutation in `GameState.DebCupReached.cs`, danach zurückgesetzt;
`dotnet test tests/EishockeyManager.Core.Tests --filter HokMarkierungstagTests.DebCupReached`):**
- Alte Regel `Math.Max(round, kept)` → `DebCupReached_DoesNotDependOnReplay` rot für alle 7 Stände (A706/A706B/FILE77 Manager 1:
  erwartet 1, Export 2; FILE44/84/84A/84B Manager 0: erwartet 3, Export 4) und `DebCupReached_KeepsImportedRound(FILE44)` rot.
  Damit ist Beleg 2 aus dem Erstreview (A706 Manager 1) im Test abgedeckt.
- Runden nach dem Import nicht gezählt (`return kept`) → `DebCupReached_CountsRoundsAfterImport` rot für A706N m 0/1 und FILE75
  m 0/1 (erwartet 2, Export 1); FILE36 bleibt grün (Verein scheidet aus, `advanced = 0`, Negativfall). Besonders-prüfen-Punkt 1
  erfüllt: Runden nach dem Import zählen weiter, der Test erkennt das Fehlen.

**Besonders geprüft:**
1. Runden nach dem Import: siehe Gegenprobe 2; `RunUntil` mit Abbruch über `Assert.True`, kein Endlosfall.
2. R1313-02–04: PR-Beschreibung (Abschnitt Befunde, Restlücken), Feldkarte und `SaveGameTests` gelesen, siehe Teil 2.

**Akzeptierte `[APPROX]`:** Vereinswechsel in der Importsaison (Runden des neuen Vereins über der Importrunde des alten); übrige wie
im Erstreview.
**Annahmen (nicht geprüft):** Speichern/Laden von `_debCupRoundAtImport` nur über den Fingerabdruck (feldbasierte Sicherung) belegt,
keine eigene `.ems`-Probe mit Pokalrunde nach dem Laden; kein Lauf ohne Daten (übernimmt die CI, grün).
