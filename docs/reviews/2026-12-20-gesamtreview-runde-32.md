# Gesamtreview Runde 32

## 1. Merge-Empfehlung

**Ja** für `d966f143cc45a183a10c28f682ab0e0154e63a6c` gegen `89b6f4d0d9c84ebf2aad44b88bb4a3d10881021a`.
Der neu ausgeführte FILE52-Verlauf erfüllt R32-D4. Die HOK-Rundreise erhält die entschlüsselten Spielblöcke, und der
Prüflauf mit Originaldaten ist grün. Die belegten Restbefunde betreffen die Herkunftsangabe im Auswerter, ungenutzte
Namensreste im HOK-Kopf und Kommentarmarken. Im geprüften Umfang kein P0–P2.

Unabhängige Sitzung (ChatGPT), keine Mitarbeit an den Änderungen. `git rev-parse HEAD` ergab den oben genannten Head,
`git status --porcelain` war vor und nach den Prüfungen leer. Referenz-Worktree
`256e4a980ec0a948099f96359ffdeef61ae4c869`, `gamedata` und `EM_SAVEGAMES` aus diesem Stand.

## 2. Befunde

- **P3 – Ungültiger Rücksprung kann als Aufrufstelle erscheinen.** `realign` erkennt den fehlenden `call far`, lässt aber
  bei erfolgloser Korrektur den ursprünglich abgebildeten Wert stehen. Die TSV meldet dadurch eine Scheinstelle bei
  Rückgabe 0. Das betrifft die Diagnose der Original-Aufrufstelle. Die acht Pflichtmitschnitte hatten nach Korrektur
  je 0 nicht abgebildete und 0 unbekannte Stellen. Ein Bytevergleich bestätigt passende Far-Call-Ziele an allen 215.531 ausgegebenen Zugstellen. [Auswerter](https://github.com/kaaasi/eishockey-manager-redone/blob/d966f143cc45a183a10c28f682ab0e0154e63a6c/tools/dosbox/mitschnitt-auswerten.py#L249-L287)
- **P3 – HOK-Klartextkopf verliert Namensreste bei drei Ständen.** `FILE92`, `FILE92A` und `FILE93` liefern je ein Feld
  im strikten Diff (`+0x25–0x37`, Vereinsname hinter dem Nullbyte). Der lesbare Name, die Spielblöcke und die
  Prüfsummengültigkeit bleiben erhalten. Die Rundreise-Tests vergleichen den Namensinhalt bis zum Nullbyte.
  Beleg unten. [Kopfschreiber](https://github.com/kaaasi/eishockey-manager-redone/blob/d966f143cc45a183a10c28f682ab0e0154e63a6c/src/EishockeyManager.Formats/OriginalSaveWriter.cs#L89-L110) · [Testvergleich](https://github.com/kaaasi/eishockey-manager-redone/blob/d966f143cc45a183a10c28f682ab0e0154e63a6c/tests/EishockeyManager.Core.Tests/OriginalExportRoundTripTests.cs#L360-L368)
- **P3 – Zwei neue `[REMAKE]`-Marken fassen ungeklärte oder abweichende Originaltreue mit ein.** `StartSeason`
  markiert auch den HOK-Rückfall nach dem 29. April als `[REMAKE]`, der dazugehörige Mischpfad trägt `[APPROX]`.
  Beim Autosave steht „Original unbekannt“ zum Schreibfehler im `[REMAKE]`-Absatz; derselbe Absatz enthält die
  abweichende Managerwahl nach Entlassung. Beleg `rg -n 'Fehlt die Mischung|Mischung ohne Vormischung|Abbildung \[REMAKE\]|Original unbekannt' src`.
  [WM-Saisonstart](https://github.com/kaaasi/eishockey-manager-redone/blob/d966f143cc45a183a10c28f682ab0e0154e63a6c/src/EishockeyManager.Core/CupsWorld.cs#L120-L135) · [Mischpfad](https://github.com/kaaasi/eishockey-manager-redone/blob/d966f143cc45a183a10c28f682ab0e0154e63a6c/src/EishockeyManager.Core/CupsWorld.cs#L240) · [Autosave](https://github.com/kaaasi/eishockey-manager-redone/blob/d966f143cc45a183a10c28f682ab0e0154e63a6c/src/EishockeyManager.UI/Screens/SaveLoad/AutoSave.cs#L19-L24)
- **P3 – Testlücke bei der zweiten HOK-Rundreise.** `rg -n 'KnownLoss|0xE6' tests/EishockeyManager.Core.Tests/OriginalExportRoundTripTests.cs`
  zeigt die pauschale Ausnahme für `965B+0xE6` beim Vergleich Export → HOK-Import → Export. Die gezielten
  Importtests und die separate Schema-73-Probe unten waren grün.
  [Ausnahme und Aufrufer](https://github.com/kaaasi/eishockey-manager-redone/blob/d966f143cc45a183a10c28f682ab0e0154e63a6c/tests/EishockeyManager.Core.Tests/OriginalExportRoundTripTests.cs#L493-L524)

## 3. Ausgeführte Prüfungen

`NuGetAudit=false UseSharedCompilation=false DOTNET_PROCESSOR_COUNT=2 tools/pruefen.sh --schnell`, SDK 10.0.402,
Paketcache und lokaler VSTest-Socket. Release-Build und Kommentarprüfung bestanden.

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4911 | 0 | 0 |

- **FILE52, Modus einzeln:** je Tag `EM_VERLAUF_HOK=FILE52.HOK` bzw. `TAG(k−1).HOK`,
  `EM_VERLAUF_UHR=1993-09-10T08:00:10 EM_VERLAUF_SRAND=2 EM_VERLAUF_NACHZIEHEN=0`.
  `emtool screens gamedata <ziel> verlauf-tag` → `emtool hok export <ziel>/verlauf-tag/tag.ems <export> --gamedata gamedata`
  → `emtool hok diff TAGnn.HOK <export>`. Die neun SHA-256-Werte stimmen mit `verlauf.txt` überein.
  Tag 1–8 jeweils **0 Felder** und Rückgabe 0.
  `python3 tools/dosbox/zuege-abgleich.py mitschnitt/tagNN/zuege-original.tsv.gz <ziel>/verlauf-tag/zuege.txt` ergab
  achtmal gleiche Grenzen und Ergebnisse je Strom. Auch die direkt verglichene gemischte Folge stimmte.
  Als Kette mit eigenem HOK-Export des Vortags wieder 0 Felder und gleiche Folgen je Strom an allen acht Tagen.
- **Rohmitschnitte:** `gzip -dc mitschnitt.tsv.gz > roh.tsv`, dann `python3 tools/dosbox/mitschnitt-auswerten.py gamedata/em.exe roh.tsv
  --von-rand <geladen.rand> --von-lrandom <geladen.lrandom> --bis-rand <tag.rand> --zuege neu.tsv` mit `zustand.txt` des jeweiligen Tags.
  Acht TSV bytegleich zur Ablage, beide Stromzustände an beiden Abschnittsgrenzen aus den TSV-Zeilen verifiziert.
  Die Korrektur liest EXE und Originalrohspur und hat keinen Zugriff auf Remake-Protokolle. Sie prüft die Zustandskette getrennt
  von den Argumenten. Tag 3 Nr. 25994 (`0x358C2`) leitet Ort und `(0,12)` aus 647 gleich zugeordneten Vorgängern ab.
  Tag 7 Nr. 20439 (`0x08944`) hat 79 solche Vorgänger und `(0,60)` im Stapel. Die beiden Stellen sind rekonstruiert.
- **Beleg zum ungültigen Rücksprung:** im Head ausführen. Die Probe meldet `0x0BFD0` als Stelle, 0 ohne Abbildung
  und Rückgabe 0, obwohl am berechneten Offset kein passender Far-Call steht.

  ```bash
  python3 - <<'PY' > /tmp/r32-stapel.tsv
  from pathlib import Path
  b = Path("gamedata/em.exe").read_bytes()
  f = 0xBFD5
  print("# Ladesegment 07CF")
  print("1", "1", "lrandom", "07CF:A1D5", "0000 0000 003C 0000", "00000001", "1494551",
        b[f-48:f].hex(), b[f:f+16].hex(), sep="\t")
  PY
  python3 tools/dosbox/mitschnitt-auswerten.py gamedata/em.exe /tmp/r32-stapel.tsv --zuege /tmp/r32-stapel-aus.tsv
  ```

- **Rundreise:** 91 Originalstände im Hauptordner, FILE52 TAG01–08 und WM-TAG01, ohne `EXPORT*.HOK`, `KAPUTT.HOK`
  und Remake-Verlaufsarchive. Der zweite FILE52-Originalsatz `lauf-b` ist per `cmp` identisch mit TAG01–08.
  Direkte Probe mit Saat 424242: `ImportOriginal(..., resumeTurn: false)` → `OriginalExport.Export` und zusätzlich
  `SaveGame.Load(SaveGame.Save(game))` → Export. `HokDiff.Compare` ohne Toleranz ergibt 97 feldgleiche Stände,
  3 mit je einem Kopf-Feld, 100 ohne Diff zwischen direktem und EMS-Export. Die drei Kopfdifferenzen sind auch mit
  `emtool hok import <original> <ems> --gamedata gamedata --seed 424242`, `emtool hok export <ems> <export> --gamedata gamedata`
  und `emtool hok diff <original> <export>` reproduziert (Rückgabe 1). Ein Szenario-EMS enthält Schema 73.
  Bei alleiniger Änderung des JSON-Schemafelds auf 72 weist `emtool hok export` das Laden mit Versionsmeldung ab.
- **Wettbewerbs- und Ladeproben:** `ImportOriginal`, `Continue()` bis zum ersten passenden `MatchesStep`, Saaten 1 und 42.
  FILE36 erreicht DEB-Pokal und FILE13 Play-offs samt Aufstieg. FILE18 erreicht WM-Tag 1. Spiele/Minuten/Gegentore beim
  Torhüter `(0,0,0) → (1,0,0)` in beiden Läufen, passend zu WM-HOK und Aufstellungsbild `tag01_aufstellung_01.png`.
  Nach der Pokalrunde und einem EMS-Reload schreibt der Export bei FILE36 `965B+0xE6` weiter als 3 (ausgeschieden),
  bei A706N und FILE75 für beide Manager 1 → 2 (weiter), zusätzlich mit Saat 4711.
  `objdump -D -b binary -m i8086 -M intel` über em.exe stützt die Zweige
  `0x54E65–0x54E76` (Listenwechsel 0…M+2), `0x44E37–0x44E46` (Gehaltsfaktor 85…115),
  `0x34D85–0x34D8D` (Pokalrunde plus eins) und `0x30F58–0x30F6A` (WM mit Ligamaske 0).
  `LadenZuegeTests` bestätigte die Menü-Zustände, den Faktor am Europapokaltag und den einzelnen Manager am Zug.
  `ImportOriginal` stellt beide Ströme nach dem Nachspielen wieder her und durchläuft danach den Menüeintritt oder den
  Markierungstag mit Finanzabschluss. Mehrsaisonproben mit Kader/Geld und Autosave über fünf Saisons liefen im Standardlauf.
- **Entscheidungen:** D1/D2 und E1 anhand der DOSBox-Rohspur und der Schreiberberichte für Tage 1–8 geprüft; D3/E2 Inventurprobe aus
  `docs/analyse/approx-inventur.md` ergibt 518/518 gleiche Fundstellen. D4/D5 wie oben. E3 separate HOK-Zählerspur
  (#1324), E4 Ausschluss der Remake-Exporte. E5 am Head in `docs/arbeitspakete.md` und bei `git grep -n R32-E5` ohne Fund.
  E6 = C aus #1326, DOSBox-Beleg in #1334, Umsetzung in #1336.
- **Akzeptierte `[APPROX]` und erwartete Reste:** Annahmen beim Menühalt an 0x08/0x40 und bei Vereinswechsel während der
  importierten Pokalsaison bleiben dokumentiert. #1331 (Ladezüge), #1335 (DOSBox-Start aus Claude-Sitzung) und #1337
  (gesammelte P3) stehen offen. Das 4:5 mit zehn Torereignissen bei Saat 58 ist als bestehender Sonderfall der
  Verlängerung reproduziert und in `docs/analyse/spiel-zuege.md` beschrieben.
- **Grenzen:** Für Play-offs und WM gab es keinen zweiten vollständigen Zugmitschnitt. Die Zusatzproben prüfen
  Zweige und Datenübergänge. Ein DOSBox-Neulauf auf Windows und der zweite Verlauf über den Saisonwechsel bleiben
  ausstehend. Der zweite Verlauf ist für Runde 33 vorgesehen.
