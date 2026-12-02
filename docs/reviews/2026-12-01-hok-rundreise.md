# Review PR #1141 – Spur hok-rundreise (HOK-Export am Markierungstag, #1128, #1145)

Reviewer: Claude Code (Opus 5.5), geplanter Lauf, eigene Sitzung ohne Implementierungskontext · Base `76f0407` · Head
[`61a392d`](https://github.com/kaaasi/eishockey-manager-redone/tree/61a392de8e065d8da9fb87e60b1b786c70bafe38) (Checkout
verifiziert: `git rev-parse HEAD` = Head, `git status --porcelain` leer) · Erstreview, alle drei Läufe.

## 1. Merge-Empfehlung

**Nein** für `61a392d`. #1128 ist behoben (Rundreise FILE44/FILE84A gelingt, FILE18/FILE92 Fixpunkt), #1145 trifft Datum beim
Laden und Saisonende-Tag. Die Pflichtprobe des Nutzers (Besonders prüfen 1) zeigt aber zwei Abweichungen im Fenster „Saisonende“:
den Wochentag (P2-1, durch Versatz 2 neu) und das Konto nach dem Import von EXPORT84 (P2-2, vorbestehendes `[APPROX]` in der
Ladeeigenheit, Datei im Dateigrenzen-Umfang der Spur, Fix klein und belegt). Beides am besten im Fixlauf dieser Spur.

## 2. Befunde

### P2-1: Saisonende nach Import mit Versatz 2 zeigt „Dienstag, 1. Mai 1994“, Original „Montag, 1. Mai 1994“
[`Season.cs:112`](https://github.com/kaaasi/eishockey-manager-redone/blob/61a392de8e065d8da9fb87e60b1b786c70bafe38/src/EishockeyManager.Core/Season.cs#L112)
korrigiert den Wochentag nur für `day == SeasonEnd`; `DateText` übergibt `Day + LoadCounterOffset`. Der Kommentar dort (#703,
R701-04) sagt selbst: „Gilt der Versatz einmal für weitere Stände, den Wochentag aus GameState.Counter bilden wie Datei 0x43B2E“ –
das ist mit Versatz 2 jetzt der Fall. Das Original setzt am Saisonende den Zähler auf 233 (Datei 0x26F55, Wochentag Montag) und
lässt das Datum stehen: `file85_02` (FILE84), `export44_2`, `export84_2` zeigen alle „Montag, 1. Mai 1994“. Die Infoleiste des
Fensters zeichnet `game.DateText`
([`MainMenuScreen.cs:339`](https://github.com/kaaasi/eishockey-manager-redone/blob/61a392de8e065d8da9fb87e60b1b786c70bafe38/src/EishockeyManager.UI/Screens/MainMenuScreen.cs#L339)).
Der neue Test `SeasonEnd_AfterImport_File84FirstOfMay_File44ThirtiethOfApril` prüft nur Monat/Tag
([Zeile 151](https://github.com/kaaasi/eishockey-manager-redone/blob/61a392de8e065d8da9fb87e60b1b786c70bafe38/tests/EishockeyManager.Core.Tests/HokRundreiseMarkierungstagTests.cs#L151)).
**Beleg:** Probe (unten, `Continue()` bis `SeasonPhase.SeasonOver`, dann `game.DateText`):

| Stand | Remake `DateText` | Original |
|---|---|---|
| FILE84, FILE84B, EXPORT44, EXPORT84 | Dienstag, 1. Mai 1994 | Montag, 1. Mai 1994 (`file85_02`, `export44_2`, `export84_2`) |
| FILE44 (Versatz 1) | Montag, 30. April 1994 | Montag, 30. April 1994 (`file46_2`) – richtig |

Vorschlag: Regressionstest auf den ganzen `DateText` am Saisonende (FILE44, FILE84, EXPORT44), Wochentag am Saisonende aus Zähler
233 statt aus dem Kalendertag.

### P2-2: Pflichtprobe EXPORT84 – Konto am Saisonende 208 DM zu hoch (−1.554.709 statt −1.554.918 DM)
[`GameState.LoadQuirk.cs:51–53`](https://github.com/kaaasi/eishockey-manager-redone/blob/61a392de8e065d8da9fb87e60b1b786c70bafe38/src/EishockeyManager.Core/GameState.LoadQuirk.cs#L51)
lässt `0x952C(m, 0)` beim Laden aus („[APPROX] … schon im HOK enthalten“). Für FILE84A (gepatcht `tausch=2:3`) und damit für
EXPORT84 stimmt das nicht: KÖLNER EC steht auf Satz 3, die Vereinsfelder 0x18–0x1B dort tragen noch die Werte des getauschten
Vereins (`31 33 4F 35`, Summe 232). Das Original schreibt sie beim Laden neu – FILE84B (FILE84A im Original geladen und gesichert)
hat auf Satz 3 `3B 33 42 33` (Summe 227, = KÖLNER EC). Die Grundeinnahmen des April-Abschlusses (0x3E657) lesen genau diese
Felder. **Beleg** (Probe unten, Seed 1993, Kontoanzeige am Saisonende = Konto − Prämie):

| Stand | Teamwertsumme nach Import | Grundeinnahme April | Konto „Saisonende“ Remake | Original |
|---|---:|---:|---:|---:|
| EXPORT84 | 232 | 9.666 | −1.554.709 | −1.554.918 (`export84_2`) |
| FILE84 / FILE84B | 227 | 9.458 | −1.554.917 | −1.554.918 (`file85_02`) |
| EXPORT44 | 227 | 9.458 | 17.523.876 | 17.523.875 (`export44_2`) |

Gegenprobe: `WriteLineupTeamValues(Verein von Manager 0)` per Reflexion direkt nach dem Import → EXPORT84 9.458 DM, Saisonende
−1.554.917 DM (wie FILE84; die 1 DM ist die bekannte Drittel-Rundung). Alle anderen Buchungen (Gehälter, Unterhalt, Zinsen) sind
zwischen EXPORT84 und FILE84 gleich. Vorbestehend (FILE84A-Import an der Base ebenso 232), aber Teil der Pflichtprobe
„Remake = Original (… Konto …)“. Vorschlag: 0x952C je Manager in `ReopenMarkerDayAfterLoad` nachbilden (Neuaufstellung 0x426BC nur
mit „automatisch aufstellen“), Test EXPORT84/FILE84A → Grundeinnahme 9.458 bzw. Konto −1.554.917.

### P3-1: Testlücke – Sprung des Finanztags ohne Abschluss ist ungetestet
Mutation: Zeile
[`GameState.LoadQuirk.cs:59`](https://github.com/kaaasi/eishockey-manager-redone/blob/61a392de8e065d8da9fb87e60b1b786c70bafe38/src/EishockeyManager.Core/GameState.LoadQuirk.cs#L59)
(`FinanceDay = Math.Max(…)`) entfernt → `HokRundreise*` und `OriginalExportRoundTrip*` 75/75 grün, aber EMS nach Import von FILE84
und EXPORT44 anders als ohne Mutation (`cmp`: DIFF; Konto beim Laden gleich). Kein Test belegt „nur ein Tagesabschluss beim
Laden“ (Börse/Werbung/Zufall). Vorschlag: Vergleich des Stands nach Import von FILE84 mit einem Abschluss (z. B. Kurse, Zufallsstand).

### Probe (temporär, nicht committet; `tests/EishockeyManager.Core.Tests/ZzReviewProbe.cs`)
```csharp
var save = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));
var game = GameState.ImportOriginal(save, ClubDatabase.Parse(OriginalExportTests.RawDatabase()), 1993);
// Teamwertsumme/Grundeinnahme: FinanceRules.TeamValueSum(game, club), game.MonthlyBaseIncome(game.Managers[0])
while (game.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver)
{ if (game.NationalTurn && game.NationalCoach!.Squad.Count == 0) game.AutoNominate(); game.Continue(); }
var r = game.History[^1].Managers[0];   // Ausgabe: game.DateText, game.Managers[0].Money - r.Premium, r.Rank, r.Premium
```
Ausgabe (Auszug): EXPORT44 „Montag, 16. April 1994“ 18.027.183 → „Dienstag, 1. Mai 1994“ 17.523.876, Platz 10, Prämie 100.000;
EXPORT84 „Montag, 16. April 1994“ −1.000.000 → „Dienstag, 1. Mai 1994“ −1.554.709, Platz 12, Prämie 0.

## 3. Ausgeführte Prüfungen

**Gegenbeispiele**
- P2-1 aus `2026-12-01-abschluss-laden-speichern.md` (#1128), `emtool hok import → export → import`, Seed 1993: FILE44, FILE84A,
  FILE18, FILE92 jeweils Exit 0. FILE44 15.04. → 16.04. → 17.04. → 18.04. (Konto 18.027.183 gleich), FILE84A ebenso (−1.000.000).
  Export von FILE44/FILE84A byte-gleich mit `EXPORT44.HOK`/`EXPORT84.HOK` des Referenz-Repos (SHA-256 `bfb85f5d…`, `96eb6f21…`).
  **Behoben.**
- #1145: FILE84 → Laden „Montag, 16. April 1994“, Versatz 2, Saisonende 1. Mai (Tag/Monat wie `file85_02`, Wochentag siehe P2-1);
  FILE44 bleibt „Montag, 30. April 1994“. **Behoben bis auf P2-1.**

**Besonders prüfen**
1. Pflichtprobe EXPORT44/EXPORT84: Laden „Montag, 16. April 1994“ und Konto 18.027.183 / −1.000.000 DM = `export44_1`/`export84_1`;
   Saisonende 1. Mai, Platz 10/12, Prämie 100.000/keine = `export44_2`/`export84_2`. Abweichend: Wochentag (P2-1), Konto
   EXPORT84 (P2-2); EXPORT44 17.523.876 statt …875 (bekannte 1 DM, auch FILE44/`file46_2`).
2. Versatz ≥ 3: Für Versatz 0/1/2 unverändert – `MarkerDayLoadOffset` liefert für 0 und 1 dieselben Fälle wie `SavedOnMarkerDay`
   an der Base (Index ≠ 216 mit Abstand ≥ 2 weiter 0, Abstand 1 außerhalb des 13. April weiter Ausnahme), `FinanceTarget` und
   Export für Versatz 0 identisch (`day + 0`, Index `DayCounter.Of(d)`); Versatz ≥ 3 greift nur bei Index 216 und Zähler < 233.
3. Rundreise-Fixpunkt: FILE18 und FILE92 – Exporte 1–3 byte-gleich (SHA-256 `ad2db5d8…` bzw. `df46f231…`); FILE44/FILE84A zählen
   wie das Original je Laden weiter (kein Fixpunkt, so im PR beschrieben und durch `export44_1` belegt).

**Mutationen** (temporäre Kopie, `HokRundreise*|OriginalExportRoundTrip*`):

| Mutation | Ergebnis |
|---|---|
| Export-Index `− LoadCounterOffset` statt `− Math.Min(…, 1)` | rot (2) |
| `MarkerDayLoadOffset` auf 2 gedeckelt (kein Versatz ≥ 3) | rot (2) |
| `OriginalImport.Day` ohne Abzug des Versatzes | rot (8) |
| Finanztag-Sprung `LoadQuirk.cs:59` entfernt | grün → P3-1 |

**`tools/pruefen.sh`** (alle drei Läufe, Head `61a392d`, SDK 10.0.402, Originaldaten aus dem Referenz-Repo):

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4227 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 2907 | 0 | 702 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2908 | 1319 | 0 |

CI auf `61a392d`: `build` success.

**Erwartet offen (bestätigt):** #1100, #1120, #1121, #1127, #1134 offen (andere Spuren).

**Akzeptierte `[APPROX]`:** Versatz ≥ 3 ohne Originalstand (`OriginalImport.MarkerDayLoadOffset`), begrenzt auf Zähler < 233.
**Nicht akzeptiert:** Auslassen von 0x952C beim Laden (`LoadQuirk.cs:51`), widerlegt durch FILE84B und `export84_2` (P2-2).
**Annahmen:** Wochentag aus Zähler 233 am Saisonende nach Kommentar `Season.cs` (Datei 0x26F55, 0x43B2E), nicht selbst
nachdisassembliert; Beleg sind die drei Originalbilder.
