# Review PR #1116 – pruefung-karte (Runde 28, Welle 2)

**Reviewer:** Claude Code (Opus 5.5), geplanter Lauf, ohne Implementierungskontext · **Base:** `d77b520` · **Head:** `ea77657`
(`git rev-parse HEAD` = Head, `git status --porcelain` leer).

## 1. Merge-Empfehlung

**Nein** für `ea77657`. Grund: P2-1 – #1108 engt `FirstSeasonPlaceList` auf `Season == FirstSeason` ein; damit verliert
`WorldOnlyStartTable` importierte Stände ab der zweiten Saison (Import füllt `History` nicht). Beim Original-Stand FILE93
(Modus 1, Saison 1994) springt der Managerverein in der Oberliga-Abschlusstabelle von Platz 11 auf Platz 1. Damit entfällt am
Saisonende A671 (Konto 400.000 DM). Das steht nicht in #1108 und widerspricht dem eigenen Kommentar. Alles andere ist geprüft
und trägt: Generatorlauf, Abweichungsliste, #1081, #1106, Rückschaltproben, Mutationen #1111. Nach dem Fix von P2-1 reicht eine
Delta-Prüfung der Leitstelle (nur P2/P3).

## 2. Befunde

**P2-1 `WorldOnlyStartTable` gilt nicht mehr für importierte Stände ab der zweiten Saison (Verhaltensänderung außerhalb #1108)**
[`SeasonFlow.Oberliga.cs:146`](https://github.com/kaaasi/eishockey-manager-redone/blob/ea77657/src/EishockeyManager.Core/SeasonFlow.Oberliga.cs#L146)
`if (Season != FirstSeason || History.Any(…)) return null;` gilt jetzt auch für `WorldOnlyStartTable` (Z. 137). Vorher lautete die
Bedingung `!WorldOnly || History.Any(…)`. Der Kommentar Z. 134 sagt weiter: „Importe ab der zweiten Saison ohne Rückblick
gelten wie die erste.“ `OriginalImport` setzt `Season` aus dem Stand (Z. 243) und füllt `History` nicht. Für jeden importierten
Modus-1-Stand ab Saison 2 fällt `FinalTables()` deshalb auf `LeagueTable.Compute` zurück. Ohne Spiele ergibt das die
Vereinsreihenfolge, der Managerverein (Index klein) steht auf Platz 1.
Beleg (temporäre Probe in Kopie des Heads, `EM_REQUIRE_GAMEDATA=1`, Import wie `WeltkugelSatz0KontoTests.Import`, Saat 1):

| Stand | Platzliste 0x5CCB Oberliga (Original) | `d77b520` | `ea77657` |
|---|---|---|---|
| FILE92 (1993) | …, 33, 35, **1** (Pl. 12) | **1** auf Pl. 11, Liste | **1** auf Pl. 11, Liste |
| FILE93 (1994, `History` leer) | …, 33, 39, **1** (Pl. 12) | **1** auf Pl. 11, Liste | `WorldOnlyStartTable` = `null`, **1** auf **Pl. 1** |

Synthetisch dazu: neues Spiel im Modus 1 (Saat 3), dann `game.Season = FirstSeason + 1`. `WorldOnlyStartTable(Oberliga)`
ist an der Base nicht `null`, am Head `null` (Probe am Head rot, an der Base grün). Folge: Beim Weiterspielen von FILE93 bis zum
Saisonende erkennt der Saisonwechsel den Managerverein nicht als Letzten oder Vorletzten (`record.LeftOberliga`). Das Konto
wird dann nicht auf 400.000 DM gesetzt (A671, `SeasonFlow.cs` ~Z. 466). Kein Test deckt das ab, weil
`FourSeasonChanges_WorldOnly` mit `NewGame` und damit mit `History` arbeitet.
**Fix (Vorschlag):** Die Grenze „erste Saison“ nur in `LeagueTable.StartOrder` ziehen, z. B.
`game.Season == GameState.FirstSeason && game.FirstSeasonPlaceList(…)`. `FirstSeasonPlaceList` bzw. `WorldOnlyStartTable`
behalten die alte Bedingung (nur `History`). Regressionstest: FILE93 importieren, Managerverein in `FinalTables()[Oberliga]` auf
Platz 11 oder 12.

**P3-1 A1037: Beschreibung „Wirkt nur bei vollem Gleichstand“ stimmt im Modus 1 nicht**
`docs/analyse/restliste-v1-klassen.csv` Z. 865. Im Modus 1 entscheidet die abgeleitete Liste immer über die Oberliga-Prüfung
und damit über das Konto von Satz 0 (A671). Das sagt der Kommentar selbst, `SeasonFlow.Oberliga.cs` Z. 126–128: „im Modus 1
also immer“. Klasse K bleibt vertretbar, weil abgeleitete und gepatchte Liste nur 11 und 12 tauschen (FILE92). Der Text sollte
den Modus 1 aber nennen. Beleg: Textvergleich, kein Test.

**Bestätigt offen (wie erwartet):**
- #1100 (Torhüterprämie) ist als P3 für Runde 29 vermerkt (`restliste-v1.md`, „Vorschlag Umfang der Abschlussprüfung“).
- D „offen nach v1.0“ (R28-D3 = B): Die acht IDs im Abschnitt (A095, A128, A131, A132, A625, A629, A630, A706) stimmen genau mit
  den acht D-Zeilen des Generatorlaufs überein.
- #1106 verschiebt den Zufallsverlauf im Modus 1: neuer Abdruck `WorldOnlyReference`, gleiche Verteilung. Die Werte von Satz 0
  sind jetzt gleich denen von Modus 3 mit gleicher Saat (`WeltkugelStartwerteStromTests`).

**Ohne Befund geprüft:**
- **#1106:** `NewGame.cs` und `Squad.Setup.cs` ändern nur, was das Issue verlangt. Die Ausnahme für den Modus 1 entfällt, der
  `[APPROX]`-Zweig ist gestrichen.
- **#1108, erste Saison:** `StartOrder` greift nur ohne Vorsaison. Für Modus 0 ohne Tausch ist die Liste gleich der alten
  Ordnung (Vereinsreihenfolge mit Bundesliga-Tausch 1/3).
- **Kommentaränderungen** (`OriginalImport.cs`, `OriginalExport.Squads.cs` R1095-01, `MatchEngine.*`): nur Kommentare, kein
  Code.
- **Fremder Test `FourSeasonChanges_WorldOnly`:** Begründung steht im Test, die Rückschaltprobe ist rot (siehe 3).
- **A1036–A1043:** Klassen K/E passen zu Wortlaut und Herkunft. Einzige Ausnahme ist der Text von A1037 (P3-1).

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` (alle drei Läufe, Erstreview), Head `ea77657`, SDK 10.0.402, Originaldaten aus `kaaasi/eishockey-manager-referenz`:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4210 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 2906 | 0 | 695 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2907 | 1303 | 0 |

Gegenbeispiele und Proben, jeweils in einer Kopie des Heads (`git worktree`):
- **`markerliste.py` ohne `--write`:** Rückgabe 0. V 0, D 8, E 275, K 199, X 4, unklassifiziert 0. Zählung 192 Dateien und
  486 Zeilen, gleich `grep -rc '\[APPROX\]' src/ | awk …`. Die Ausgabe ist gleich dem generierten Block in `restliste-v1.md`
  (`diff` leer).
- **`markerliste.py --abweichungen`:** gleich `docs/analyse/abweichungen-v1-stand-r28.md` (`cmp` identisch).
- **#1081:** Ohne `d.Save("02_saisonende_karriere_03555")` ist
  `ScenarioSmokeTests.Scenario_RunsAndWritesImages("transfer-vertrag-kauf-saisonende")` rot (erwartet 2, ist 1).
- **Rückschaltprobe `src/` von `d77b520` mit den neuen Tests:**
  - `FourSeasonChanges_WorldOnly`: rot.
  - `WeltkugelStartwerteStromTests`: 3 von 3 rot.
  - `StartOrdnungErsteSaisonTests`: 3 von 4 rot (Saat 3 grün).
- **Mutationen #1111:**

  | Test | Mutation | Ergebnis |
  |---|---|---|
  | `Verteidiger_InsTor_SechsterPlatzBelegt_KeinPlatz` | Abweisung `_sixthSkater is not null` (`Squad.Lineup.InMatch.cs` Z. 177) entfernt | rot (Assigned statt NoRoom) |
  | `Zelle5_TorzelleBelegt_OeffnetNicht` | A678-Abfrage `ShowsInGoal` in `Squad.Lineup.Grid.cs` Z. 172 entfernt | rot |
  | `ImPokalspiel_ZaehltSofort_UndSpieltMit` | `CountPlacedInMatch` auskommentiert | rot (0 statt 1) |
  | `Synthetic_DoubleSlotInBothGroups_SameClub…` | Mutation „`m.Club` ohne Abbildung“ | rot ([16, 34] statt [15, 34]) |

  Die Mutation von `TryOpenSixthSkater` in `Squad.Lineup.InMatch.cs` Z. 193 (Rechtsklickweg) lässt den Zelle-5-Test grün. Das ist
  richtig, denn der Test geht über den Linksklick.
- **P2-1:** Proben `ReviewProbeTests` (synthetisch) und `ReviewProbe2Tests` (FILE92/FILE93) an Base und Head, siehe Tabelle oben.
  Danach gelöscht.

**Akzeptierte `[APPROX]`:** A1037 (Paare abgeleitet; Tausch innerhalb der Liga unsichtbar) mit Text-Nachtrag P3-1. A1036 und
A1038–A1043 wie eingeordnet. **Annahmen:** Die Wirkung von P2-1 auf das Konto ist abgeleitet aus `record.LeftOberliga` und dem
Platz in `FinalTables`. Bis zum Saisonende 1994 nicht durchgespielt.
