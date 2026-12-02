# Archiv: Runde 29 – Befunde der Abschlussprüfung, Testversion 0.9 (01.12.–02.12.2026)

Aus `docs/arbeitspakete.md` ausgelagert am 02.12.2026. Inhalt unverändert bis auf Überschrift, „Ergebnis“, „Abschluss“ und
„Entscheidungen während der Runde“, ohne „Zurückgestellt“ und „Vormerkungen“ (bleiben in `arbeitspakete.md`). Die Statuszeilen
der Spuren geben den Stand vor dem jeweiligen Merge wieder. Nur bei Bedarf lesen. Relative Links beziehen sich auf `docs/`.

**Ergebnis:** Plan #1139 (Plan-Review #1140 Ja), Nachtrag #1151 (#1152 Nein, Nachprüfung #1157 Ja). Gemergt: `einzelfixe` (#1143,
Erstreview #1147), `hok-rundreise` (#1141, #1153 Nein, Fixlauf #1154–#1156, Delta-Prüfung; Pflichtprobe EXPORT44/EXPORT84 bestanden,
Referenz-PR #45/#46), `saisonende` (#1142, Fortsetzungen 1–2, #1159 Nein, Fixlauf #1160/#1161, Delta-Prüfung), `abgleich-dosbox-22c`
(#1158, #1162 Ja), `pruefung-karte` (#1165, #1167 Ja), A1050 (`fix/a1050-kaderlauf` #1166, #1173 Nein, Fixlauf #1175, Delta-Prüfung),
`release-v1` (#1168, #1174 Ja, Fixlauf P3, Delta-Prüfung), Version 0.9 (#1177, #1178 Ja). DOSBox-Aufnahme `runde-22` Sitzung 2
(Referenz-PR #47) aufgenommen und ausgewertet.

**Abschluss (02.12.2026):** Alle Befunde der Abschlussprüfung behoben (#1127, #1128, #1129, #1134, #1135, #1120, #1100, #1121, #1130,
#1136) samt Folgebefunden (#1144–#1146, #1149, #1150, #1154–#1156, #1160, #1161, #1163, #1164, #1175). Restliste V = 0, X = 0;
D = 3 (A095, A625, A706; offen nach v1.0, Sitzung 3 bzw. Aufnahme ohne Leihspieler). Nutzerprobe des Windows-Pakets: läuft, aber
diverse Fehler → **Testversion 0.9 als Vorabversion veröffentlicht** (Release-Workflow, Tag `v0.9`) statt v1.0; Fehler werden
gesammelt (Label `nutzer-befund`, Sammel-Issue „0.9: Befunde aus der Nutzerprobe“), Fixrunde Runde 30, danach v1.0. Offen: P3
#1176 (Restverdacht Rangliste/Jugend); `restliste-v1.md`-Block nach A1050 nicht neu erzeugt (nächster Generatorlauf).

**Entscheidungen während der Runde:** Nutzer 01.12.2026: R29-D1 = A, R29-D2 = A, R29-D3 = A, R29-D4 = D, Go; E1 = C (#1100 vor v1.0
über den Spielerpool), E2 = A (#1145 Ladeversatz 2), R29-E3 = C (Sitzung 2 vor v1.0 auswerten und umsetzen); Sitzung 3 nach v1.0
verschoben; selbständig über Nacht, „wie im Original“. Nutzer 02.12.2026: R29-E4 = B (A1050 vor v1.0 klären und umsetzen),
R29-E5 = A (v1.0 noch mit Originaldateien, Unabhängigkeit danach, #1169); nach v1.0 vorgemerkt: V1.50-Fixes (#1170), Android
(#1171), Native AOT zuletzt (#1172), Tooltips (#1148); Version 0.9 statt 1.0. Leitstelle: Export 15.04./218/216 wie FILE84B;
EXPORT44/EXPORT84 als 8.3-Namen; #1146/#1144 in `saisonende`; #1160 Export der Poolwerte; N1/N2 als V bestätigt; Versatz ≥ 3 als
`[APPROX]` akzeptiert.

## Aktuelle Runde (archiviert): Runde 29 – Befunde der Abschlussprüfung, dann v1.0 (Plan 01.12.2026, Go 01.12.2026)

Runde 28 abgeschlossen am 01.12.2026: [archiv/runde-28.md](archiv/runde-28.md). Stand: Restliste V = 0, Abweichungsliste
[analyse/abweichungen-v1-stand-r28.md](analyse/abweichungen-v1-stand-r28.md), Abschlussprüfung durchgeführt
([analyse/abschluss-checkliste.md](analyse/abschluss-checkliste.md), Prüfteile `reviews/2026-12-01-abschluss-*.md`).
**Auftrag Runde 29:** Befunde der Abschlussprüfung beheben – P2 #1127, #1128, #1129, #1134, #1135, #1120; P3 #1100, #1121, #1130,
#1136 – danach v1.0 (Nachprüfung der Fixes nach `prozess/zusammenarbeit.md` §5, kein neues Vollreview). **Modellwahl (Nutzer
17.11.2026):** je Lauf möglichst wenig Tokens für ein brauchbares Ergebnis – Haiku, Sonnet, Opus; Fable nur in Ausnahmefällen.
**Läufe melden ihr Ende** per Push-Benachrichtigung (Nutzer 22.11.2026, `prozess/anhang.md` F). **ChatGPT-Reviews:** Eingang meldet
der Nutzer, die Leitstelle schaut nicht selbst nach (Nutzer 01.12.2026).

**Entscheidungen Nutzer 01.12.2026** (Optionen im Plan-PR #1139): R29-D1 = A (Zuschnitt nach Bereich, drei Wellen), R29-D2 = A
(#1128: Schreiber korrigieren, Merge nach Pflichtprobe in DOSBox, Rückfall C), R29-D3 = A (Erstreviews als Nachprüfung, dann
`release-v1`), R29-D4 = D (`einzelfixe` Sonnet 5.5, Erstreview Opus 5.5). **Nachtrag Nutzer 01.12.2026:** E1 = C (#1100 vor v1.0, Fortsetzung 2 von `saisonende`), E2 = A (#1145 in
`hok-rundreise`), R29-E3 = C (Spur `abgleich-dosbox-22c`). **Go Nutzer 01.12.2026** (alle Spuren samt Folgeläufen;
Start nach Merge des Plans). **Base:** `main` beim Start der Spur (Plan `714caa3`).

**Regeln der Runde:**

- Base = aktueller `main` beim Start, ein Branch `paket/<spur>`, ein PR, Teile als Commits, höchstens drei Fortsetzungen; keine
  geplanten Aufgaben aus Läufen (R15-E4); fremde Tests nach R15-E2 = C; erwartete Werte fremder Tests je Testdatei begründen
  (R21-D2 = A).
- Je Befund: Probe aus dem Review nachstellen, roter Regressionstest zuerst (die im Issue genannte Testlücke schließen), dann Fix,
  `Fixes #<nr>`. Code-Spuren: Erstreview mit allen drei Läufen von `tools/pruefen.sh`, Fixläufe `--schnell`. Wer Saisonwechsel,
  Kader oder Geld berührt: Mehrsaisonprobe über 4 Saisonwechsel (passiv/aktiv).
- Belege nach `zusammenarbeit.md` §5 Punkt 7. Neue Befunde ohne P0/P1 als P3-Issue an `pruefung-karte`; ein neuer P0/P1 oder
  eine neue Abweichung mit Verhaltensänderung wird dem Nutzer vorgelegt, bevor sie umgesetzt wird.
- Kein `markerliste.py --write` außer in `pruefung-karte` (ein Generatorlauf).
- Keine neuen Funktionen; nur die Befunde der Abschlussprüfung und der Release-Weg (R29-D3).

**Folge (R29-D1 = A):** Welle 1 `saisonende`, `hok-rundreise`, `einzelfixe` parallel (Dateien disjunkt); Welle 1b `abgleich-dosbox-22c`
(R29-E3 = C; Teil 1 parallel, Teil 2 nach Merge von `saisonende`); Welle 2 `pruefung-karte`
nach Merge aller Welle-1-Spuren und von `abgleich-dosbox-22c` (Generatorlauf, Marker, Doku); Welle 3 `release-v1` (R29-D3 = A) auf dem Endstand. Integration in
der Reihenfolge der Fertigstellung (`prozess/anhang.md` F).

| Spur | Welle | Inhalt | Modell (R29-D4 = D) | Grund |
|---|---|---|---|---|
| `saisonende` | 1 | #1127, #1134, #1100 | Opus 5.5 | Saisonwechsel, Pool, em.exe (#1100) |
| `hok-rundreise` | 1 | #1128 (R29-D2 = A) | Opus 5.5 | HOK-Format, Tageszähler |
| `einzelfixe` | 1 | #1135, #1129, #1136, #1130 Teil 2 | Sonnet 5.5 | kleine, lokale Fixes mit Probe aus dem Review |
| `pruefung-karte` | 2 | #1120, #1121, #1130 Teil 1, Generatorlauf | Sonnet 5.5 | mechanisch |
| `abgleich-dosbox-22c` | 1b | Auswertung Sitzung 2 (FILE76A–FILE78, Videos), Umsetzung der Abweichungen (R29-E3 = C) | Opus 5.5 | Spielstandvergleich, Pool, Saisonwechsel |
| `release-v1` | 3 | Release-Workflow, Version 1.0, Tag `v1.0` | Sonnet 5.5 | Workflow und Doku |

Erstreviews: Opus 5.5 für `saisonende`, `hok-rundreise`, `einzelfixe`, `abgleich-dosbox-22c` (Spielkern in #1135); Sonnet 5.5 für `pruefung-karte`,
`release-v1`. Fixläufe im Modell der Spur. Plan-Review Sonnet 5.5.

### Spur `saisonende` – Saisonwechsel FILE84 → FILE85 und Pool (Welle 1)

- **Befunde:** #1127 (P2, Startordnung 2. Liga nach doppeltem Zwangsabstieg), #1134 (P2, Neuanlage Poolplatz eine Saison zu früh,
  A945-Übergang), #1100 (P3, Prämie „bester Torhüter“, Klasse offen).
- **Teile:** 1. #1127: `LeagueTable.SuccessorOrder` (`Season.cs`) – Platz je Paar aus dem Stand vor der Gruppe, nicht aus dem
  Zwischenstand; A667-Abgleich vergleicht Reihenfolgen statt sortierter Namen. 2. #1134: Reihenfolge `CancelRenewal` und Prüfung
  verlorener Plätze wie im Original (em.exe-Gegenprobe im Review: Alter 43, Besitzer 0), Test für den Übergang in derselben
  Saison. 3. #1100: Schlüssel „bester Torhüter“ aus em.exe (Mindestminuten 0x25F64 ff., Liga beim Aufruf Datei 0x5576E vor oder
  nach dem Tausch) per Nachbildung klären; weicht das Remake ab, im selben Ablauf umsetzen (Prämie 200.000 DM wie `file85_03`),
  sonst Klasse mit Beleg und Issue schließen. **Nachtrag (Nutzer 01.12.2026, E1 = C, Fortsetzung 2):** Ranglisten und
  Einzelprämien über die Poolplätze wie em.exe (nur Spielerpool, 199 Plätze; Quote ab > 399 Minuten), Statistikwerte freier
  Poolplätze im Import und im Spielbetrieb; A198 entfällt. 4. (Leitstelle, Fortsetzung 1) #1146 (Werbeangebot Betrag 0, em.exe
  0x3FB47) und #1144 (`SuccessorSlots` wie #1127).
- **Dateien:** `src/EishockeyManager.Core/` `Season.cs`, `SeasonFlow.Zwangsabstieg.cs` (nur Code, Marker A667 bleibt für
  `pruefung-karte`), `Player.Contract.cs`, `Transfer.SeasonEnd.cs`, `Transfer.Pool.cs` (nur Ablauf, Marker A707/A713 bleiben),
  `StatisticsPlayers.cs`, `StatisticsClub.cs`, `SeasonFlow.FairPlay.cs` und `FinancePremiums.cs` (Aufruf der Prämie, #1100); Tests
  dazu; Skripte unter `tools/reverse-engineering/abgleich/`;
  `docs/analyse/abgleich-a667.md` (Nachtrag). Erweitert (Leitstelle): `OriginalImport.Finance.cs` (nur Betragsfilter, #1146),
  `FinanceSponsors.cs`, `SeasonFlow.LeagueSlots.cs` (#1144); für E1 = C Ranglisten-Bildschirm(e) unter
  `src/EishockeyManager.UI/Screens/Statistics/` und der Import der Statistikwerte freier Poolplätze (minimal, `OriginalImport*`);
  Fixlauf #1160: `OriginalExport.Squads.cs` und `OriginalExportRoundTripTests`.
- **Abnahme:** rote Tests aus den Proben von #1123 und #1133; Import FILE84 → Saisonwechsel → Ligen, Startordnung und Ereignisse
  gegen FILE85 (`file85_01`, `file85_03`); Mehrsaisonprobe; #1100 mit Nachbildung und Ausgabe; E1 = C: FILE84 → FILE85 bester
  Torhüter DIETZSCH (ES WEIßWASSER), Prämie 200.000 DM wie `file85_03`, Bildschirmfoto der Rangliste.
- **Status:** PR #1142, fertig – Review. Teil 1 #1127 fertig (A667-Abgleich vergleicht Startordnung). Teil 2 #1134 fertig: 10
  Referenzwerte fremder Tests nach R15-E2 = C angepasst (Rückschaltprobe src/ von 59a454c → rot); dazu #1146 (kein Angebot mit
  Betrag 0 wie em.exe 0x3FB47/Datei 0x2B96A, `a1146_angebot_betrag0.py`) und #1144 (Satzfolge `SuccessorSlots` wie #1127) nach
  Entscheidung Leitstelle (PR-Kommentar). Teil 3 #1100 umgesetzt (Fortsetzung 2, E1 = C): Ranglisten und Einzelprämien über den
  Pool wie em.exe 0x25E30, Poolwerte im Import und nach dem Spieltag (0x5028/0x4DB6); FILE84 → `file85_03` 200.000 DM. Erstreview
  #1159 Nein (P2-1 #1160, P3-1 #1161) → Fixlauf: Export schreibt Pool +0x1B/+0x1C der Plätze ohne Managerkader zurück,
  Ranglisten zählen im Managerkader nur Ligaspiele; Delta-Prüfung Leitstelle.

### Spur `hok-rundreise` – HOK-Export am Markierungstag (Welle 1)

- **Befunde:** #1128 (P2): Import → Export → Import scheitert bei FILE44/FILE84A („Tagesindex 217 … vor Zähler 218“); #1145 (P2,
  Nutzer E2 = A): Import eines nach dem Laden gesicherten Markierungstag-Stands (15.04., 218/216) mit Ladeversatz 2 wie das Original.
- **Teile (R29-D2 = A):** 1. Schreiber (`OriginalExport.cs` Z. 266) schreibt Zähler und Tagesindex wie das Original am
  Markierungstag (217/216 wie FILE44, FILE84A; `OriginalImport.cs` Z. 90 f., Ablehnung Z. 102); Rundreisetest um FILE44 (ohne vorzeitige Rückkehr)
  und FILE84A ergänzen. 2. Exportierte Stände `FILE44-out.HOK`, `FILE84A-out.HOK` per PR ins Referenz-Repo
  (`original/spielstaende/export-r29/`, Leitstelle) für die **Pflichtprobe des Nutzers** in DOSBox (laden, Datum und Konto wie
  das Original, einen Tag weiter). Merge erst nach der Probe (wie R15-D5). Abweichung (Leitstelle, wie Original FILE84B): Export schreibt 15.04./218/216;
  Ablage als `EXPORT44.HOK`/`EXPORT84.HOK` (8.3-Namen), Probe bestanden (Referenz-PR #45/#46). 3. #1145: Ladeversatz 2 (Fortsetzung 1).
- **Dateien:** `src/EishockeyManager.Core/OriginalExport.cs`, `OriginalImport.cs` (Markierungstag), `GameState.LoadQuirk.cs` (#1145);
  Rundreisetests
  in `tests/EishockeyManager.Core.Tests/`.
- **Abnahme:** Probe aus #1125 für FILE44, FILE84A, FILE18, FILE92 mit Rückgabe 0 und bytegleicher EMS nach zweitem Import;
  Pflichtprobe des Nutzers im PR vermerkt; #1145: FILE84 → Saisonende „Montag, 1. Mai 1994“ (`file85_02`), FILE44 30. April.
- **Status:** Teil 1 fertig, PR #1141 (Draft): Export nach dem Laden wie das Original 15.04./218/216 (FILE84B) statt 217/216 (Leitstelle bestätigt). Teil 2 abgelegt (Referenz-PR #45, `EXPORT44.HOK`, `EXPORT84.HOK`). Teil 3 fertig (#1145, Nutzer E2 = A): Import von FILE84/FILE84B mit Ladeversatz 2 (16.04., Saisonende 1. Mai). Pflichtprobe bestanden. Fixlauf nach Erstreview #1153: P2-1 #1154 (Wochentag Saisonende aus Zähler 233), P2-2 #1155 (0x952C je Manager beim Laden), P3-1 #1156 (Test ein Tagesabschluss) behoben; wartet auf Delta-Prüfung der Leitstelle.

### Spur `einzelfixe` – Anzeige, Sichern, Buchung (Welle 1)

- **Befunde:** #1135 (P2, WM-Endrunde zeigt Auswärtssieger als Verlierer), #1129 (P2, Sicherndialog ohne Schreibrecht), #1136
  (P3, Aktiengewinn an `GameState.Book` vorbei), #1130 Teil 2 (P3, Saisonende-Zwischenüberschriften Farbe 7 statt 30).
- **Teile:** 1. #1135: Tore zur umsortierten Paarung zuordnen (Kern liefert Heim/Gast je Platz bzw. Übersicht liest aus dem
  Spiel), auch auf den Live-Seiten späterer Runden; Probe aus #1132 als Test. 2. #1129: `Directory.CreateDirectory` in die
  Übersetzung in `IOException` aufnehmen, Meldung im Spiel statt Absturz (Wortlaut wie andere Schreibfehler des Dialogs).
  3. #1136: Ergebnis über `GameState.Book` (Kategorie wie bisher), Beträge unverändert
  (`Stocks_SellWithFeeAndWholePercentRemainder`). 4. #1130 Teil 2: Farbe 30 in `SeasonEndScreen.cs` Z. 88/105, Bildvergleich mit
  `file85_01`.
- **Dateien:** `src/EishockeyManager.Core/CupsWorld.cs`, `FinanceStocks.cs`; `src/EishockeyManager.UI/Screens/Competitions/`
  `WorldCupKnockoutScreen.cs`, `Screens/Live/LivePageScreens.cs` (WM-Live-Seite, #1135), `Screens/SaveLoad/SaveFiles.cs`, `SaveLoadScreen.cs`,
  `Screens/SeasonEndScreen.cs`; Tests dazu.
- **Abnahme:** rote Tests aus den Proben von #1132, #1125, #1131; Bildschirmfoto WM-Endrunde und Saisonende; Mehrsaisonprobe
  entfällt (keine Regeländerung), Finanztest für #1136.
- **Status:** fertig, PR #1143 (Draft aufgehoben, Nachprüfung durch Leitstelle); Teile 1–4 umgesetzt, `--schnell` 4218/0/0.

### Spur `pruefung-karte` – Marker, Funktionskarte, Doku (Welle 2)

- **Befunde:** #1120 (P2, X-Marker A613, A667, A707, A713 noch `[APPROX]`), #1121 (P3, F068/F076 sind umgesetzt, Karte noch
  „dokumentiert“), #1130 Teil 1 (P3, A449/A292 in der Abweichungsliste veraltet); dazu neue P3 aus Welle 1: #1149
  (#1129-Test Skip statt `return`), #1150 (Saisonende 1-Pixel-Versatz), Kopfkommentar `OriginalImport.Finance.cs` Z. 101 (Betrag 0,
  #1146 belegt), A198 entfällt (E1 = C) in Abweichungsliste und CSV.
- **Teile:** 1. Marker auf `[ORIGINAL]` mit Fundstelle (`OriginalImport.Finance.cs:34`, `SeasonFlow.Zwangsabstieg.cs:205`,
  `Transfer.Pool.cs:201`, `Transfer.PoolDistribution.cs:104`). 2. Funktionskarte (`tools/reverse-engineering/funktionskarte.py`, Aussagen in
  `analyse/abschluss-checkliste.md`, `restliste-v1-klassen.csv`, `restliste-v1.md`): F068/F076 auf „umgesetzt“ mit Fundstelle; die
  übrigen „dokumentiert“ gegen die Klassenliste abgleichen (Skript, Ausgabe im Bericht). 3. Abweichungsliste A449/A292 und CSV
  nachziehen. 4. `markerliste.py --write`, Abweichungsliste und Restliste neu erzeugen; Kriterien der Checkliste erneut (V = 0,
  X = 0).
- **Dateien:** Kommentare in den vier Dateien, `docs/analyse/` (Abweichungsliste samt CSV, Restliste, Checkliste),
  Markerlisten; `tools/reverse-engineering/` nur Generatoren.
- **Abnahme:** X = 0, Funktionskarte ohne „dokumentiert“ außer „nicht nötig“, Linkprüfung; `--schnell`.
- **Status:** fertig, PR #1165 (Draft aufgehoben, Review durch Leitstelle); Teile 1–4 und P3 #1149, #1150, #1163, #1164 umgesetzt;
  `--schnell` 4275/0/0. Generatorlauf: V = 0, X = 0, D = 4 (neu A1050), Abweichungsliste
  [analyse/abweichungen-v1-stand-r29.md](analyse/abweichungen-v1-stand-r29.md) (Verweis in der Kopfzeile der Runde: Leitstelle).

### Spur `abgleich-dosbox-22c` – Auswertung DOSBox-Aufnahme `runde-22` Sitzung 2 (Welle 1b, R29-E3 = C)

- **Entscheidung Nutzer 01.12.2026:** R29-E3 = C – Sitzung 2 (aufgenommen 01.12.2026, Referenz-PR #47) noch in Runde 29 auswerten und
  belegte Abweichungen vor v1.0 wie im Original umsetzen. Sitzung 3 (A095, A625) nach v1.0.
- **Befunde:** A629 (Leihende zwischen Managern), A128, A131, A132, A630 (Talente/Pool der Computervereine am Saisonwechsel), A706
  (Rückkehr gelisteter Spieler bei 29 im Kader; laut Aufnahme vermutlich nicht eingetreten), Live-Spieltag S01, S02, S05, A450, A472
  (Videos `videos/r22s2_live_stufe1/2.avi`, nur Bestätigung). Material: `original/spielstaende/` FILE76A, FILE77, FILE78, Bilder
  `file77_*`, `file78_*`, README-Abschnitt „Runde 22, Sitzung 2“ (Angaben des Nutzers, u. a. „Schon 29 Mann im Team.“, Transferpreis
  vom Programm bestimmt).
- **Teile:** 1. Bericht `docs/analyse/abgleich-dosbox-22c.md`: FILE77 → FILE78 im Original gegen Remake (Import FILE77, Saisonwechsel
  bis zum Stand von FILE78; Pool, Kader, Leihe, Transferliste, Verträge) und Nachbildung (Skripte über em.exe bzw. Bytevergleich mit
  Ausgabe); Klasse je ID mit Beleg (X/K/E, oder V). 2. Jede belegte Abweichung (V) wie im Original umsetzen, roter Test zuerst, erst
  **nach Merge von `saisonende`** (gleiche Dateien: Pool, Saisonende); A706 nur, wenn die Aufnahme den Fall belegt, sonst D mit
  Vermerk. 3. Mehrsaisonprobe, `--schnell`.
- **Dateien:** Teil 1: `docs/analyse/abgleich-dosbox-22c.md`, Skripte unter `tools/reverse-engineering/abgleich/`, Tests in einer
  neuen Datei `tests/EishockeyManager.Core.Tests/`, `docs/analyse/restliste-v1-klassen.csv` nur Zeilen der genannten IDs. Teil 2:
  die für die V nötigen Dateien in `src/EishockeyManager.Core/` (Transfer/Pool/Saisonende, Leihe), im PR je Datei begründet;
  keine UI-Dateien ohne Rückfrage bei der Leitstelle (Label `spur-wartet`).
- **Abnahme:** Skript mit Ausgabe (Original/Remake je ID), Bildbelege, rote Tests der V, Mehrsaisonprobe; Marker auf `[ORIGINAL]`
  bzw. Klasse mit Beleg.
- **Hinweis:** Teil 1 prüft zuerst Datum/Zähler von FILE77 (14.04., Markierungstag, Versatz 1 wie FILE44) und nennt eine
  Abhängigkeit von `hok-rundreise` (#1141, Ladeversatz). Die Referenz-README nennt noch „Auswertung nach v1.0“; es gilt R29-E3 = C.
- **Status:** Teile 1–3 fertig, PR #1158 (Review): A629 X (Marker `[ORIGINAL]`), A128/A131/A132/A630 E, A706 D mit Vermerk,
  A450/A472 bestätigt; N1 (Pooltalent beim Umbenennen = 0, `Transfer.Pool.cs`) und N2 (Import nur 29 Kaderplätze mit Poolindex,
  `OriginalImport.cs`) wie im Original umgesetzt (Leitstelle: V bestätigt), Mehrsaisonprobe ab FILE77.

### Spur `release-v1` – v1.0 (Welle 3, R29-D3 = A)

- **Ziel:** v1.0 auf dem Endstand nach Welle 2.
- **Teile:** 1. Workflow `.github/workflows/release.yml` (`workflow_dispatch` und Tag `v*`): Release-Build und Tests ohne
  Originaldaten, Pakete Windows x64 und Linux x64 (self-contained, **ohne** Originaldateien), Release mit Hinweis, woher die
  Originaldateien kommen. 2. Version 1.0 (`Directory.Build.props`), `CHANGELOG.md` (kurz, Verweis auf Archiv und
  Abweichungsliste), README-Abschnitt „Installation“. 3. Nach Merge: Leitstelle startet den Workflow (`gh workflow run release.yml`)
  bzw. setzt den Tag per Workflow; Nutzer prüft das Paket einmal unter Windows.
- **Dateien:** `.github/workflows/release.yml`, `Directory.Build.props`, `CHANGELOG.md`, `README.md` (Abschnitt Installation).
- **Abnahme:** Workflowlauf auf dem Branch per `workflow_dispatch` grün, Paket ohne Originaldateien (Inhaltsliste im PR), alle drei
  Läufe von `tools/pruefen.sh` (Änderung an `.github/`).
- **Status:** Teile 1–2 fertig, PR #1168 (Review): Workflow `release.yml` (Probelauf auf dem Branch grün, Pakete win-x64/linux-x64
  ohne Originaldateien, 210 Dateien je Paket), Version 1.0, `CHANGELOG.md`, README „Installation“. Teil 3 (Workflow auf `main`
  mit `-f release=veroeffentlichen`, Tag `v1.0`; Windows-Prüfung) bei der Leitstelle nach Merge von #1166.
