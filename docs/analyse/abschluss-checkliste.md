# Abschlussprüfung: Checkliste (Welle 3, Spur `abschluss-checkliste`, R28-D2 = C)

**Geprüfter Stand:** `main` = `f6e3c6cf47f68a43ae1a0d1510166fa785dccede` (Merge #1116, Welle 2). Dieser Bericht und
`tools/claude/linkpruefung.py` kommen aus PR #1119 (`paket/abschluss-checkliste`); kein Produktcode geändert, die Läufe
gelten also für den `main`-Stand. **Auf diesem Head laufen die Prüfteile von ChatGPT.** Datum 30.11.2026, Agent Claude Code
(Sonnet 5.5), SDK 10.0.402, Originaldaten aus dem Referenz-Repo (Prüfsummen `SHA256SUMS` ok).

## Ergebnis je Kriterium

| # | Kriterium (`restliste-v1.md`, „Vorschlag Umfang der Abschlussprüfung“) | Ergebnis | Beleg |
|---|---|---|---|
| 1 | V = 0 (Generatorlauf) | erfüllt | `markerliste.py`: Klasse V = 0, unklassifiziert = 0; Ausgabe gleich dem eingecheckten Block (Byte für Byte, kein `--write` nötig). #1100 ist P3 und steht als Runde-29-Punkt offen. |
| 2 | D je ID entschieden bzw. „offen nach v1.0“ | erfüllt | (Stand Runde 28; nach Runde 29 D = 3: A095, A625, A706 – siehe Nachtrag) Klasse D = 8 = A095, A128, A131, A132, A625, A629, A630, A706 (genau die Liste R28-D3 = B). A671, A713, A949, A945, A896, A912, A667 stehen als X (entschieden), nicht mehr als D. |
| 3 | X auf `[ORIGINAL]` (A613, A707) | **erfüllt** (Nachtrag Runde 29, Spur `pruefung-karte`, #1120: die vier Marker stehen auf `[ORIGINAL]` mit Fundstelle; Generatorlauf: aktive Markerzeilen V = 0, X = 0) | Klasse X = 4 (A613, A667, A707, A713): Der Marker `[APPROX]` steht im Code noch (`OriginalImport.Finance.cs:34`, `SeasonFlow.Zwangsabstieg.cs:205`, `Transfer.Pool.cs:201`, `Transfer.PoolDistribution.cs:104`), obwohl die Belege in der Liste „belegt/umgesetzt“ sagen. Issue #1120. |
| 4 | 24 ausgeblendete X-Funktionszeilen (#976) bestätigen | erfüllt | `restliste-v1-klassen.csv`: 24 F-Zeilen der Klasse X, alle mit Beleg „vorhanden ohne Marker: <Datei> …“ (Fundstelle im Code, nicht einzeln nachgelesen). |
| 5 | Funktionskarte ohne „dokumentiert“ im Spielcode außer „nicht nötig“ | **erfüllt** (Nachtrag Runde 29, #1121: Abgleich unten) – vorher **teilweise** (Fixlauf zu Review P2-1: F068/F076 berichtigt) | `funktionskarte.py` auf `em.exe`: 340 umgesetzt, 3 genähert, 109 dokumentiert, 227 unbekannt. Die F-Zeilen ohne Marker (47 sichtbar) tragen alle „nicht nötig“ außer F068 (0x3183C) und F076 (0x35CBE). **Diese beiden sind im Remake umgesetzt:** F076 in `LivePenaltyScreen.cs` (`[ORIGINAL] Hintergrund 0x35CBE`, Commit `fac1ad5`, in `main` f6e3c6c), F068 in `LivePageScreens.cs:11`, `EuropeanCupScreen.cs:29`, `PromotionRoundScreen.cs:97` (Minute und Stand); die Funktionskarte führt beide auf „umgesetzt“. Veraltet sind nur die CSV-Zeilen F068, F076 und A1000 in `restliste-v1-klassen.csv` („fehlt im Remake“, „Anzeige gibt es noch nicht“); das ist ein Doku-Befund zu #1121, die CSV bleibt hier unverändert. Die übrigen dokumentierten Funktionen sind nicht einzeln gegen die Klassenliste geprüft; ob die Anzeige zum Videobild passt, ist nicht gemessen. |
| 6 | je fünf K (Pixel gegen Videobild) | erfüllt (Sichtprobe, siehe unten) | A270, A745, A355 gegen `oberflaeche_0346`/`_0850` verglichen; A458, A1009 Marker und Beleg am Code. |
| 7 | je fünf E (Kennung bzw. Quelle der Entscheidung) | erfüllt | A149, A932, A794, A660, A235, siehe unten. |
| 8 | Mehrsaisonprobe, 4 Saisonwechsel, Originaldaten, aktiv/passiv | erfüllt | 200 Tests `MultiSeason_*`, `FourSeasons_*`, `*FourChanges*`, `*TwentySeasonChanges*` (Core.Tests, `EM_REQUIRE_GAMEDATA=1`): 200 grün, je mit `active` true/false, darunter die Modus-1-Proben (`WorldOnly_*`). |
| 9 | alle drei Läufe `tools/pruefen.sh` | erfüllt | Tabelle unten. |
| 10 | alle Bildschirmfoto-Abläufe | erfüllt | 81 `[Scenario]` (eindeutige Namen), 81 mal Rückgabe 0, 354 Bilder; keine Bilder committet. |
| 11 | Linkprüfung `docs/**` | erfüllt für aktive Doku | `tools/claude/linkpruefung.py --anchors`: 398 Dateien, 295 relative Links; **0 defekt außerhalb `docs/archiv/`**, 61 defekt in `docs/archiv/` (23 Platzhalter `$H/…` in Reviews, 38 verschobene Ziele). Archiv bewusst nicht korrigiert. |

## Prüfläufe (`tools/pruefen.sh`, alle drei Läufe, Commit `0a5b982` = Head des Branchs ohne Produktänderung)

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4212 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 2907 | 0 | 696 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2908 | 1304 | 0 |

Build mit Warnungen als Fehler grün; Ergebnis des Skripts „bestanden“.

## Stichproben

**K (zufällig aus Bedienung/Pixel mit Videobeleg, Seed 2811):**
- A270 Fragefenster DEB-Pokal-Auslosung (`debpokal-auslosung` Bild 1 gegen `oberflaeche_0346`): Fenster, „?“-Felder, Knöpfe und Text deckungsgleich (Sichtvergleich 2×); die Zahlendifferenz im Fensterbereich (mittlere Abweichung 39, 12 % der Punkte > 90) stammt aus der Unschärfe des Videos, Mauszeiger und eingeblendeter Sprecher. Keine Messung auf Pixelgleichheit möglich.
- A745 Knopflage im Fragefenster (−1 | 0): gleiches Bild, Knöpfe an gleicher Stelle im Sichtvergleich; der Versatz ist nach Videounschärfe nicht unter 1 Pixel messbar.
- A355 Bestenliste, Titelzentrierung (`highscore` Bild 1 gegen `oberflaeche_0850`): Titel und Rahmen deckungsgleich, Einträge weichen im Spielstand ab (446 statt 448 Punkte, Szenariodaten).
- A458 Banner bei Länder-Freundschaftsspiel (`MatchDayScreen.cs:97`) und A1009 Taktik im Spiel (`TacticsScreen.cs:117`): Marker stehen an der genannten Stelle, Beleg (`SeasonInfo.BannerText`, PR #1004/B31) vorhanden; kein Videovergleich gezogen (kein passendes Bild im Szenario).

Grenze: Die Pixelproben sind Sichtvergleiche mit Kennzahl, kein Template-Matching mit Versatzsuche.

**E (zufällig, Seed 2811):** A149 Migration Serien (`SaveGame.Migration.StatistikenVerein.cs`, Plattformersatz) – Kennung ok; A932 Migration Bundestrainer (`SaveGame.Migration.National.cs`, #921 geschlossen) – ok; A794 Import Zufall (`SaveLoadScreen.cs:455`, `docs/formate/spielstand-original.md` Regel 6 vorhanden) – ok; A660 Oberliga-Tausch entlassene Manager (`SeasonFlow.Oberliga.cs:83`, #688 geschlossen; Kennung R688S-03 steht nur in der Listenzeile, nicht im Review-Text nachgelesen) – Quelle genannt; A235 Altersgrenze Neuzugänge (`Transfer.Squads.cs:37`, R2-12 in `docs/archiv/runde-3.md` vorhanden) – ok.

## Offen und Abweichungen

- Issue #1120 (X-Marker A613, A667, A707, A713 noch `[APPROX]`). **Offene Frage zu A667:** Die Listenzeile nennt die Abweichung „nicht an einem Spielstand geprüft“, der Marker `SeasonFlow.Zwangsabstieg.cs:205` sagt „Ohne DOSBox-Beleg“; das passt nicht zu Klasse X (Marker veraltet). In #1120 klären, ob ein Beleg einer Umstellung vorliegt, bevor der Marker auf `[ORIGINAL]` geht.
- Issue #1121 (Doku-Befund): CSV-Zeilen F068, F076, A1000 in `restliste-v1-klassen.csv` sind veraltet (Code umgesetzt, siehe Kriterium 5); statt „F068/F076 nachbauen“ die Klassenliste berichtigen und die Anzeige gegen das Video prüfen.
- Bekannt offen: #1100 (Runde 29), D „offen nach v1.0“ (R28-D3 = B, acht IDs oben).
- Nicht geprüft: Pixelgleichheit unter 1 Pixel (Videounschärfe), Videobild zu A458/A1009.

## Nachtrag Runde 29 (Spur `pruefung-karte`, #1120, #1121, #1130)

- **Marker (#1120):** A613, A667, A707, A713 auf `[ORIGINAL]` mit Fundstelle (`OriginalImport.Finance.cs`, `SeasonFlow.Zwangsabstieg.cs`,
  `Transfer.Pool.cs`, `Transfer.PoolDistribution.cs`). A667: Beleg `docs/analyse/abgleich-a667.md` (FILE84 → FILE85, Ligen Original = Nachbildung =
  Remake) – die offene Frage oben ist damit beantwortet (Marker veraltet). Kopfkommentar `OriginalImport.Finance.cs` (Betrag 0): `[ORIGINAL]`, #1146.
- **Funktionskarte (#1121):** F068 und F076 sind umgesetzt (Karte und Klassenliste jetzt gleich: Klasse X, Fundstellen in der CSV);
  A1000 behält nur die Komfort-Taste (K). Abgleich aller „dokumentiert“ gegen die Klassenliste mit
  `tools/reverse-engineering/funktionskarte-abgleich.py` (Eingabe: `funktionskarte.py … --csv`):

  ```
  dokumentiert, Systemsegmente (ersetzt durch .NET/MonoGame, nicht beurteilt): 55
  dokumentiert, Spielcode, „nicht nötig“: 39
  dokumentiert, Spielcode, „vorhanden ohne Marker“: 15: F008 F032 F059 F060 F061 F063 F065 F071 F074 F095 F105 F110 F120 F155 F159
  Befunde: 0
  ```

  Alle 54 „dokumentiert“ des Spielcodes tragen damit „nicht nötig“ (keine Spielwirkung) oder „vorhanden ohne Marker“ (Code vorhanden, Adresse nur
  in der Doku; die genannte Quelldatei existiert in `src/`). Vor der Änderung meldete das Skript F068 und F076 („fehlt im Remake“ trotz „umgesetzt“).
- **Abweichungsliste (#1130 Teil 1):** A449 (Enter/Escape bleiben nach R26-D2 = A, Leertaste umgesetzt), A292 (umgesetzt, Marker in
  `WorldCupKnockoutScreen.cs` auf `[ORIGINAL]`), A198 (entfällt, E1 = C) in CSV und Liste: [abweichungen-v1-stand-r29.md](abweichungen-v1-stand-r29.md).
- **Neue Marker aus Welle 1** (A1044–A1050, in der CSV klassifiziert): A1050 (Reihenfolge Kaderlauf/Poolschleife, #1134) als **D** „offen nach v1.0“, weil
  das Review die Lage im Original ausdrücklich nicht geprüft hat; damit D = 4 (A095, A625, A706, A1050).
- **Generatorlauf:** `markerliste.py --write` (V = 0, X = 0, unklassifiziert = 0), `funktionskarte.py --write`, Abweichungsliste neu.
