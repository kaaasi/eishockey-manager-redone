# Review PR #1228 – Spur `d-reste-umsetzung` (Erstreview)

Base `10fcf66` · Head `af29b5e82597537fda20316149fde7557c1cfa9f` · Reviewer: Claude Code (Sonnet 5.5, frische Sitzung, keine Mitarbeit am PR)
Checkout verifiziert: `git rev-parse HEAD` = Head, `git status --porcelain` leer; SDK 10.0.402; Originaldaten aus Referenz-Repo geladen.

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Keine P0–P2-Befunde. Alle fünf Teile sind umgesetzt, drei Läufe grün, die Plan-Abweichung
(Grün für Guthaben) ist durch em.exe belegt. Offen bleiben nur die angekündigten `[APPROX]`/fremde Datei (siehe 3).

## 2. Befunde

Keine P0–P2. Kein Befund mit Beleg.

- **P3 (Verdacht, nur Lesen):** Kommentar `FinanceScreen.cs` Z. 627–628 behauptet „ohne Schatten“. Das habe ich nicht gegen Disassembly
  oder Bild geprüft (Text wird weiter über `TextCentered` ohne Schattenparameter gezeichnet, also konsistent mit dem Rest der Datei).
- **P3 (Hinweis):** `StrengthScreen` (#1217) und `FinanceScreen` (#1218) habe ich nicht als Bildschirmfoto gegen
  `dreste_f80_*` / `dreste_f08_finanzen.png` verglichen; belegt sind sie über die neuen Tests und (Teil 4) die Disassembly.

### Prüfpunkte aus der Anfrage

1. **Abnahme der Spur**
   - **#1215 Einsortieren/Rundreise/Mehrsaison:** `ListedReturnFullSquadTests` (7 Tests) grün. Gegenprobe: in `Transfer.Listed.cs`
     `Count > SquadSlots` → `Count > MaxSquad` ⇒ 4 von 7 rot (`SquadOf30_SecondReturner_PushesLastPlayerOut`,
     `FourSeasonChanges_FullSquadWithListedPlayer(active: True)`, `FullSquad_…_LastSlotMovesToPlace30`,
     `SeasonChange_A706B_MatchesOriginalSquadOrder`); Änderung zurückgenommen. HOK-Rundreise `RoundTrip_A706BN_KeepsSquadOf30` und
     Import A706BN (30 Plätze, SOLBACH auf Index 29; A706N nur 29) laufen mit Originaldaten. Mehrsaisonprobe: 4 Saisonwechsel,
     passiv und aktiv, erreicht im aktiven Fall tatsächlich 30 (`Assert.Equal(active, reached30)`).
   - **A625:** Marker `[ORIGINAL]`, `SuspendedGames = 0` im Import; Begründung (Laufzeitmarke, alle Stände 0) nachvollziehbar, nicht
     einzeln gegen die 97 Stände erneut geprüft.
   - **#1216:** Rechtsklick auf Kopf/Logo statt Namensfeld; `bildschirme.md` angepasst; `SetupRemoveManagerTests` grün.
   - **#1217/#1218:** `StrengthNationalCoachTests`, `FinanceLoanColorTests` grün.
   - **Bildschirmfoto:** `emtool screens gamedata <ziel> kader30` gegen `original/spielstaende/bilder/dreste_a706b_aufstellung30.png`:
     30 Zeilen, Nummern, Farben, Stärken, Status und „Eingesetzt: 22“ stimmen; einziger Unterschied ist die Zeilenfolge
     (SOLBACH im Remake als 4. Zeile unter den Torhütern, im Original ganz unten) = erwartet offen.
2. **Teil 4 (Plan-Abweichung):** **bestätigt.** `ndisasm -b16` ab Datei 0x57E1A: Farbe = `0x1E − 14·[Wert<0] − 18·[Wert>0]`
   (0x57E1A–0x57E36 und 0x57E4A–0x57E65, `imul 0x0E` / `imul 0x12`), also 30 / 16 / 12. Entspricht
   `FinanceScreen.SummaryValueColor` (Z. 789: `>0 → 12`, `<0 → 16`, sonst `SummaryLabelColor`). Beide Werte (Betrag, Monatszins) je Kasten
   werden so gefärbt. Kein P2.
3. **Laden/Speichern:** Wegwerf-Probe (nicht committet): `HokCompare.Import(A706BN)` → `SaveGame.Save` → `Load` → `Save` gibt
   identische Zeichenkette, Kader bleibt 30, danach 10× `Continue()` ohne Fehler, Kader weiter 30. Das JSON-Schema hat keine
   29er-Grenze; `OriginalExport.Squads` und `Squad.SlotValues` kappen erst bei 30. Zeit läuft in `ReturnListedPlayers` nur aus dem
   Saisonhaken in `Continue()`; `kader30` und die Bildschirme ändern keinen Zustand.

## 3. Ausgeführte Prüfungen, akzeptierte `[APPROX]`

`tools/pruefen.sh` (alle drei Läufe, Commit `af29b5e`, SDK 10.0.402, Ergebnis „bestanden“):

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4336 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 2972 | 0 | 732 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2973 | 1363 | 0 |

Zusätzlich: Gegenprobe Mutation (oben), Wegwerf-Probe Save/Load (oben), Bildschirmfoto `kader30` (Vergleich per Augenschein und
Pixeldifferenz; 26 % Pixel weichen ab, im Wesentlichen durch die verschobene Zeilenfolge), `ndisasm` für Teil 4.

**Akzeptiert (nur bestätigt, nicht neu hergeleitet):**
- `[APPROX]` A706-Überlauf: 30. Platz schon belegt → Remake macht den Verdrängten vertragslos (Original überschreibt; im Original
  nicht geprüft). Im Code als `[APPROX]` mit Begründung markiert.
- Aufstellungsliste nach Spielerart sortiert statt nach Kaderplatz (fremde Datei `LineupScreen`), sichtbar im Bildschirmfoto.

**Annahmen/nicht geprüft:** A625-Aussage „alle 97 Stände“; #1217-Gelb und #1218-Grün nicht als Bild gegen die Referenz verglichen.
