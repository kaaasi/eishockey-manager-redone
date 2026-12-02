# Auswertung DOSBox-Aufnahme `runde-22` Sitzung 2 (Spur `abgleich-dosbox-22c`, Runde 29, R29-E3 = C)

Grundlage: FILE76A, FILE77, FILE78, Bilder `file77_*`, `file78_*`, Videos `videos/r22s2_live_stufe1.avi`/`r22s2_live_stufe2.avi`
und README-Abschnitt „Runde 22, Sitzung 2“ im Referenz-Repo (kaaasi/eishockey-manager-referenz#47). Zum Vergleich die übrigen
Saisonwechsel-Paare FILE13/14, FILE16A/17, FILE22/23, FILE44/46, FILE84/85, FILE92/93. Keine Bilder in diesem Repo.

**Skripte** (`tools/reverse-engineering/abgleich/`, Ausgaben nur Zahlen): `r22s2_kader.py` (Kader beider Manager und Liste
FILE76A/77/78, belegte Plätze, Leihe, Verträge, leere Plätze mit Inhalt), `r22s2_pool.py` (Pool vor/nach dem Saisonwechsel; mit
`--rule` die Talentregel über alle Paare und Byte 18/19 der Datenbankspieler). Aufruf `python3 -I <skript>` (Docstring),
Standardpfade `~/referenz/original/…`. **Remake:** `tests/EishockeyManager.Core.Tests/AbgleichDosbox22cTests.cs` (FILE77 importieren,
bis Saisonende spielen, Saisonwechsel mit allen Verlängerungen wie der Nutzer). Disassembly mit
`tools/reverse-engineering/disasm.py` (Dateiadressen).

## Ergebnis je ID

| ID | Befund | Klasse (Vorschlag) | Teil 2 |
|---|---|---|---|
| A629 | Leihende zwischen Managern wie im Original: LOTH zurück zu EV LANDSHUT hinter den letzten Stürmer, Leihlaufzeit heruntergezählt, Verhandlung 1 Jahr, 8.174 DM | X (bisher D) | Marker `Player.Contract.cs` auf `[ORIGINAL]` mit Beleg |
| A128 | Original: keine Computerkader; die „neuen“ Spieler des Saisonwechsels sind die umbenannten freien Poolplätze, Talent danach immer 0 (N1). Talente 6–9 der Remake-Computerkader erreichen Pool und Markt nicht | E (bisher D) | Klassentext; N1 umsetzen |
| A131 | Original: Werte am Poolplatz bleiben (Drift ±3, 30–99; Neuanlage nur bei Laufbahnende); Talentwerte der Computerkader ohne Gegenstück und ohne Wirkung auf Pool/Markt | E (bisher D) | Klassentext |
| A132 | Original: Namen der freien Plätze aus der Datenbank (0x5ACA0, im Remake `TransferMarket.Rename`); zusammengesetzte Talentnamen nur in Remake-Computerkadern | E (bisher D) | Klassentext |
| A630 | Original: Alter am Poolplatz + 1 (199 von 199), keine Verjüngung beim Umbenennen; Alter 17–19 nur in Remake-Computerkadern | E (bisher D) | Klassentext |
| A706 | Fall nicht eingetreten (Augsburg beim Wechsel 27 + BURKHARD = 28); „Schon 29 Mann im Team.“ bei 28 + gelistet bestätigt die Zählung 0x3CCEB; Lesart für den vollen Kader und Weg zur Aufnahme unten | D (Vermerk) | – |
| A450, S01 | Video Stufe 1: beide Managerpaarungen ab der 1. Minute in den Reihen | X (Bestätigung) | – |
| A472, S02 | Video Stufe 2: Eisfeld über den ganzen Spieltag, Wechsel zwischen den Managerpaarungen, danach Hauptmenü | X (Bestätigung) | – |
| S05 | Video Stufe 1: Reporterbild und Minutenzähler sichtbar, Reihenfolge der Meldungen nicht ausgewertet; Leertaste nicht bedient | unverändert (keine neue Aussage) | – |
| N1 (neu) | Umbenennen 0x5ACA0 kopiert 0x14 Byte des Datenbanksatzes: Pool +0x12 (Talent) = 0, auch bei gleichem Namen; Remake behält das Talent | **V** | roter Test, `Transfer.Pool.cs` |
| N2 (neu) | Import liest den 30. Kaderplatz (Index 29) von FILE77/78 Satz 0 (`+0x0A` = 1, Poolindex 0) als namenlosen Torhüter; er wird am Saisonende verlängert | **V** | roter Test, `OriginalImport.cs` |

Ohne Abweichung geprüft (Remake gleich FILE78): Rückkehr BURKHARD von der Liste (Satz 1 Platz 14 zwischen Abwehr und Sturm, Laufzeit
2 → 1, Liste 6 → 5), Gehälter nach den Verhandlungen (R.KRUEGER 2.599, CURTH 11.040, A.SCHNEIDER 5.828, ZEMLICKA 2.898, LOTH 8.174 DM),
Poolbesitzer (22 + 28 vergeben, 5 Markt, 144 frei), Listenpreis = `+0x2C` (BURKHARD 300.000 DM; Angabe Nutzer „Preis vom Programm
bestimmt“, im Remake `TransferMarket.Offer`). Datum: FILE77 liegt wie FILE44 auf dem Markierungstag (Zähler 217, Index 216 =
14.04.1994); der Import nimmt ihn an (`OriginalImport.SavedOnMarkerDay`). Abhängigkeit von `hok-rundreise` (#1141): nur für einen
Export/Reimport von FILE77 (Schreiber am Markierungstag), nicht für diesen Vergleich.

## Original FILE77 → FILE78

`python3 -I tools/reverse-engineering/abgleich/r22s2_kader.py` (Auszug; Platz:Poolindex/Besitzer/Art/Laufzeit/Leihe/Gehalt):

```
== FILE77: Tageszähler 217
  Satz 0: 21 belegt (letzter Platz 20);
    leer mit Inhalt, Platz 29: +0A=1
  Satz 1: 28 belegt (letzter Platz 27); 10:91/1/AB/V1/L00/2700 | 12:95/1/AB/V1/L00/9200 | 25:100/0/ST/V1/L8C/7622 | 26:121/1/ST/V1/L00/6300 | 27:131/1/ST/V1/L00/2700
  Satz 4: 6 belegt (letzter Platz 5); 0:35/1/AB/V2/L00/7400
== FILE78: Tageszähler 1
  Satz 0: 22 belegt (letzter Platz 21); 21:100/0/ST/V1/L00/8174
    leer mit Inhalt, Platz 29: +0A=1
  Satz 1: 28 belegt (letzter Platz 27); 10:91/1/AB/V1/L00/2599 | 12:95/1/AB/V1/L00/11040 | 14:35/1/AB/V1/L00/7400 | 26:121/1/ST/V1/L00/5828 | 27:131/1/ST/V1/L00/2898
  Satz 4: 5 belegt (letzter Platz 4);
```

`python3 -I tools/reverse-engineering/abgleich/r22s2_pool.py --rule`:

```
FILE77: Tageszähler 217, Besitzer 0: 22, 1: 28, 4: 5, 6: 144
FILE78: Tageszähler 1, Besitzer 0: 22, 1: 28, 4: 5, 6: 144
Besitzer vorher -> nachher, umbenannt: 0->0 nein: 22, 1->1 nein: 28, 4->4 nein: 5, 6->6 nein: 2, 6->6 ja: 142
Talent freier Plätze nachher (vorher 0?, nachher): False/0: 112, True/0: 32
Altersänderung: +1: 199
Änderung +0x15/+0x16: auf 30 angehoben: 11, -1: 52, -2: 48, -3: 57, 0: 64, 1: 67, 2: 48, 3: 51; Werte < 30 nachher: 0
Verein +0x1D freier Plätze nachher: 0…63
FILE13 -> FILE14: umbenannt 169, davon Talent 0 nachher 169 (vorher ≠ 0: 134)
FILE16A -> FILE17: umbenannt 170, davon Talent 0 nachher 170 (vorher ≠ 0: 135)
FILE22 -> FILE23: umbenannt 166, davon Talent 0 nachher 166 (vorher ≠ 0: 136)
FILE44 -> FILE46: umbenannt 166, davon Talent 0 nachher 166 (vorher ≠ 0: 138)
FILE84 -> FILE85: umbenannt 142, davon Talent 0 nachher 142 (vorher ≠ 0: 116)
FILE77 -> FILE78: umbenannt 142, davon Talent 0 nachher 142 (vorher ≠ 0: 111)
FILE92 -> FILE93: umbenannt 171, davon Talent 0 nachher 171 (vorher ≠ 0: 133)
Datenbank kb\23 Spieler: Byte 18 0: 1321; Byte 19 0: 1198, 1: 123
```

Die beiden nicht umbenannten freien Plätze (66, 185) haben denselben Namen gezogen; Talent danach ebenfalls 0, Verein neu.

## A629 – Leihende zwischen Managern

- **Original:** LOTH (Pool 100, Besitzer 0 = Spieler1/EV LANDSHUT) steht in FILE77 bei AUGSBURGER EV (Satz 1 Platz 25, `+0x0C` =
  0x8C = Vereinssatz 12 + 0x80, Laufzeit 1, 7.622 DM). In FILE78 steht er in Satz 0 auf Platz 21 – hinter dem letzten Stürmer
  (ABSTREITER, Platz 20) –, `+0x0C` = 0, Besitzer 0, Laufzeit 1, Gehalt 8.174 DM. Bilder `file78_09/10`: Vertragsverhandlung bei
  EV LANDSHUT „LOTH, 25 Jahre alt, Vertragsdauer 1 Jahr, Gehalt/Monat 8.174 DM“ und „bleibt Ihnen auch die nächste Saison
  erhalten“; `file78_21`: Kader Spieler1 mit LOTH in Zeile 22. Das ist der Weg Datei 0x27547–0x27665: Besitzer < 4 → Kaderplatz beim
  Besitzer (0x42CB1, Einsortieren nach Art), Kopie des Leihplatzes (0x48:0x2BD4, Datei 0x275D2, Laufzeit schon heruntergezählt
  0x27500), `+0x0C` = 0 (0x2764B); danach Verhandlung beim Verleiher (Laufzeit 0). Der Stammvertrag vor der Leihe (2 J.,
  7.100 DM, FILE76) spielt keine Rolle.
- **Remake:** `AbgleichDosbox22cTests.A629_LoanBetweenManagers_ReturnsToLender_LikeFile78` – LOTH bei EV LANDSHUT hinter ABSTREITER,
  nicht mehr geliehen, Alter 25, Laufzeit 1, 8.174 DM nach der Verhandlung, Poolplatz 100 vergeben. Seit N2 (Teil 2) auch auf
  Platz 21 (vorher 22: davor stand der leere Platz 30 des Imports).
- **Klasse X** (bisher D). Teil 2: Marker `Player.Contract.cs` („Leihe zwischen Managern ist an keinem Spielstand belegt“) auf
  `[ORIGINAL]` mit Beleg „FILE77 → FILE78 (abgleich-dosbox-22c), file78_09/10“.

## A128, A131, A132, A630 – Talente der Computervereine und Pool am Saisonwechsel

- **Original:** Computervereine haben keine Kaderplätze; neue Spieler entstehen am Saisonwechsel nur im Pool. FILE77 → FILE78: alle
  144 freien Plätze (Besitzer 6) bekommen neue Namen und Vereine aus der Datenbank (0x5ACA0 über 0x56467/0x56470; 142 mit anderem
  Namen, 2 mit demselben), Alter + 1 an allen 199 Plätzen (0x274A7), Grundstärken ±3 bzw. auf 30 angehoben (Drift Datei 0x054D9,
  30–99), **Talent 0** an allen freien Plätzen (N1). Laufbahnende mit Neuanlage (0x2787A) kam in diesem Paar nicht vor (kein Alter
  sprang zurück). Vergebene Plätze (Besitzer 0, 1, 4) behalten Name und Talent.
- **Remake:** Die Poolregeln (Umbenennen, Alter, Drift, Neuanlage) stehen schon in `Transfer.Pool.cs` bzw.
  `Transfer.PoolDistribution.cs` und `PlayerFactory.CreateRenewal`. Die Talente der Computerkader (`RefillComputerSquads`,
  `PlayerFactory.CreateTalent`/`ApplyTalentValues`/`TalentName`) sind ein Remake-Konstrukt (Computerkader bleiben, Entscheidung
  Nutzer 01.11.2026); ihre Werte erreichen Pool und Markt nicht: der Tausch beim Umbenennen (`TransferMarket.Exchange`) tauscht
  Alter, Talent und Stärken mit, der Poolplatz behält seine Werte (#731); Spielstärke der Computervereine aus den Teamwerten
  (`MatchEngine.ClubFieldValues`). Wirkung nur in Anzeige und Statistik der Computerkader.
- **Klasse E** für A128, A131, A132, A630 (Datenmodell des Remakes, ohne Gegenstück im Original und ohne Wirkung auf die vom Original
  geführten Spieler). Die einzige belegte Abweichung im Pool ist N1.

## N1 (neu) – Talent eines umbenannten Poolplatzes

- **Original:** 0x5ACA0 holt den Namen mit 0x5AA34 in einen Puffer von 0x14 Byte (Datei 0x5AE29–0x5AE40) und kopiert ihn mit
  0x14 Byte an den Poolplatz (Datei 0x5AED6–0x5AEFC, danach `+0x1D` = Verein Datei 0x5AF12). Der Datenbanksatz eines Spielers hat
  20 Byte (19 Name, 1 Ausländerkennung); Byte 18 ist bei allen 1.321 Datenbankspielern 0. Also: Pool `+0x12` (Talent) = 0 und
  `+0x13` = Ausländerkennung nach jedem Umbenennen. Beleg: alle umbenannten Plätze aller sieben Saisonwechsel-Paare haben Talent
  0 (zusammen 1.126 Plätze, davon 903 vorher ≠ 0); beim Spielstart trifft es die Nationalspieler (Aufruf Datei 0x2A0B5 nur Art 0):
  FILE01, FILE09, FILE12, FILE75 Plätze 179–199 alle Talent 0, die Ligaplätze nicht.
- **Remake:** `TransferMarket.Rename(GameState, PoolSlot, string)` übernimmt `Talent = old.Talent`, `Exchange` tauscht das Talent.
  Probe (FILE77, Saisonwechsel wie oben): 144 freie Plätze umbenannt, Talent danach 0 bei 32, 1–9 bei 112.
- **Wirkung:** Ein später vom Markt gekaufter oder geliehener Spieler (Listenwechsel zieht aus den freien Plätzen) entwickelt sich
  im Remake mit dem alten Talent 0–9, im Original mit 0.
- **Vorschlag V** (Aufwand S): beim Umbenennen Talent = 0 (auch beim Tausch für den neuen Poolspieler und beim gleichen Namen);
  Marker `[ORIGINAL]` mit Fundstelle. Roter Test: FILE77 → Saisonwechsel → alle freien Plätze Talent 0; neues Spiel →
  Nationalplätze Talent 0. Ob die Ausländerkennung `+0x13` im Remake mitwandert, prüft Teil 2 am Export.

## N2 (neu) – 30. Kaderplatz im Import

- **Original:** Der Kadersatz ist 0x618 Byte = 30 × 0x34 groß, belegt werden nur 29 Plätze (Grenze 0x1D von 0x42CB1, Datei
  0x42D6E–0x42DA1 sucht über `+0x0F` ≠ 0). FILE77 und FILE78 haben in Satz 0 auf Platz 29 nur `+0x0A` = 1 (Poolindex 0); kein
  anderer Stand hat dort Inhalt. Der Dump zählt 21 Poolspieler, der Kader im Bild `file78_21` 22 Zeilen (mit LOTH).
- **Remake:** `OriginalImport.ApplySquad` liest `SquadSlotsPerManager` = 30 Plätze und überspringt nur ganz leere; Platz 29 wird ein
  namenloser Torhüter (Rolle aus Pool 0, Laufzeit 0). Folgen in der Probe: EV LANDSHUT 22 statt 21 Spieler vor dem Wechsel
  (`OwnedPlayers` 23 statt 22, „Schon 29 Mann“ einen Spieler früher), am Saisonende eine Verhandlung für ihn (1.314 DM), danach 23
  statt 22 Spieler; LOTH steht deshalb auf Platz 22.
- **Vorschlag V** (Aufwand S): Import nur Plätze 0–28 mit Poolindex ≠ 0 (wie 0x42CB1); Marker `[ORIGINAL]`. Roter Test: FILE77
  importieren → EV LANDSHUT 21 Spieler, kein Spieler ohne Namen; nach dem Saisonwechsel 22, LOTH Platz 21. Datei
  `OriginalImport.cs` gehört in Runde 29 auch zu `hok-rundreise` (#1141) – Teil 2 nach deren Merge oder abgestimmt.

## A706 – Rückkehr eines gelisteten Spielers in einen vollen Kader

- **Aufnahme:** Der Fall trat nicht ein. Beim Wechsel hatte AUGSBURGER EV ohne LOTH 27 Spieler, mit BURKHARD 28 (FILE78 Satz 1
  28 belegt). Die Reihenfolge Rückgabe LOTH / Rückkehr BURKHARD folgt der Poolschleife (Platz 35 vor 100), wirkt hier nicht.
- **Belegt nebenbei:** „Schon 29 Mann im Team.“ bei 28 im Kader und BURKHARD auf der Liste (`file77_04`, Angabe Nutzer): Die
  Kaufgrenze zählt eigene Spieler auf der Liste mit (0x3CCEB, Datei 0x42D1E–0x42D44); im Remake ebenso
  (`TransferMarket.IsSquadFull`, `OwnedPlayers`: Augsburg vor dem Wechsel 29).
- **Lesart em.exe (nicht nachgebildet):** Die Rückgabe 0x27578–0x27594 ruft 0x42CB1 mit Grenze 0x1D und prüft das Ergebnis nicht.
  Für einen Spieler des eigenen Vereins (Pool `+0x1D` = Managerverein) entfällt die Besitzprüfung (Datei 0x42D07–0x42D1C); das
  Einsortieren verschiebt mit memmove (0x1D − Platz) · 0x34 Byte (ab Datei 0x42DCD), bei 29 belegten Plätzen rutscht der letzte in
  den 30. Platz des Satzes, den die Schleifen über 29 Plätze nicht lesen. Das Remake gibt den Rückkehrer stattdessen frei
  (`Transfer.Listed.cs`).
- **Weg zur Aufnahme:** Kader 28 + ein eigener Spieler auf der Liste, dann Talentsuche (0x06D7F setzt Pool `+0x1D` = Managerverein
  vor 0x42CB1, Datei 0x06EA4/0x06EA8 → keine Besitzprüfung) bis 29 im Kader, Liste bis zum Saisonwechsel halten; FILE vor und nach
  dem Wechsel, Kader und Liste danach.
- **Klasse D** bleibt (Vermerk: Aufnahme Sitzung 2 ohne den Fall, Weg oben). Kein Code in Teil 2.

## A450, A472, S01, S02, S05 – Live-Spieltag (Videos)

Bilder je Sekunde mit `ffmpeg -vf fps=1`, nur angesehen (kein Pixelvergleich):

- `r22s2_live_stufe1.avi` (6:42, Torszenen Stufe 1): ab Sekunde 12 Live-Bildschirm mit beiden Managerpaarungen (ESC FRANKFURT – EV
  LANDSHUT, AUGSBURGER EV – EV LANDSBERG), Uhr 0:00, beide Reihen von Minute 1 an (A450/S01); Torszenen als einzelne Szenen, danach
  zurück zum Live-Bildschirm; Reporterbild sichtbar, die Reihenfolge der Meldungen (S05) ist nicht ausgewertet. Kein Penaltyschießen.
- `r22s2_live_stufe2.avi` (3:46, Stufe 2, Pinguin mit rotem Punkt): Eisfeld über den ganzen Spieltag, Wechsel zwischen den beiden
  Managerpaarungen, Schluss mit dem Hauptmenü (A472/S02); Meldung „Neuer Spielmodus …“ im Bild `r22s2_optionen_stufe2_meldung`.
- **Klasse X** bleibt für A450 und A472; die Videos bestätigen den Ablauf aus Runde 26 (`live-spieltag.md` §6, `torszene-dauer.md`).

## Teil 2 und 3 (umgesetzt, Fortsetzung 1)

- **N1** (`Transfer.Pool.cs`, Umbenennen 0x5ACA0): jeder freie Platz, den die Schleife bearbeitet, bekommt Talent 0 – vor dem
  Tausch mit einem Computerkader (der neue Poolspieler bekommt den Platzwert 0, der bisherige behält im Kader das Talent des
  Kaderplatzes) und auch, wenn das Remake den Namen behält ([APPROX] Spieler mit Laufbahn, Nominierte). Marktplätze (Besitzer 4)
  werden nicht umbenannt und behalten ihr Talent – im Original ebenso: FILE77 → FILE78 Plätze 70, 73, 80, 86, 143 Besitzer 4 → 4,
  Talent unverändert (86: 9); ebenso FILE22 → 23, FILE44 → 46, FILE84 → 85, FILE92 → 93. Tests
  `N1_SeasonChange_FreeSlotsHaveTalentZero_LikeFile78` (144 freie Plätze Talent 0, Platz 86 Talent 9) und
  `N1_NewGame_NationalSlotsHaveTalentZero` (Plätze 179–199 Talent 0).
- **N2** (`OriginalImport.ApplySquad`): Managersatz nur Plätze 0–28 (`TransferMarket.MaxSquad`) mit `+0x0F` ≠ 0. Test
  `N2_Import_ReadsOnly29SquadSlots_LikeFile77` (EV LANDSHUT 21 Spieler, `OwnedPlayers` 22, nach dem Wechsel 22, kein namenloser
  Spieler); A629-Test jetzt mit Platz 21.
- **Ausländerkennung `+0x13`:** Das Remake schreibt Pool `+0x13` im Export nicht (0) und setzt beim Umbenennen ohne Tausch
  `IsForeigner = false` (Name aus `PoolDatabaseName` ohne Kennung); wirkt nur auf die Kandidatenliste des Bundestrainers für
  Poolspieler (`CupsNational.GameState.cs`). Ob das Original `+0x13` dort liest, ist nicht belegt – Restlücke, kein Code in dieser
  Spur (andere Dateien).
- **Fremde Tests (R15-E2 = C):** `PlayoffSemifinalTests.OccupiedSlots` liest wie N2 nur Plätze 0–28 mit Poolindex (FILE77 sonst 22
  statt 21); `MarketPoolTests.OriginalDatabase_FourChanges_NamesUniqueAndIdsDistinct` erkennt umbenannte Plätze an Talent 0 statt
  am gleichen Talent (sonst leere Menge, Probe wirkungslos); interne Abdrücke neu: `RngTwinProbeTests` (2 von 6),
  `SpielberechnungAnschlussTests` (passiv), `GameModeTests.Mode4Reference` (Konto im letzten Abschnitt). Rückschaltprobe: `src/` von
  `d55158c` + neue Tests → alle rot (11 Fälle).
- **Teil 3:** `MultiSeason_FourChanges_PoolTalentAndSquadSlots` (passiv/aktiv, 4 Saisonwechsel ab FILE77): nach jedem Wechsel freie
  Plätze Talent 0, kein namenloser Spieler, Kader ≤ 29, Spieler-IDs eindeutig, Export ins Original + Reimport mit gleichen Kadern;
  aktiv je Saison ein Kauf aus einem umbenannten Platz mit Talent 0.
- Unverändert: `OriginalSaveGame.Squad` (Formats, Rohleser) zählt weiter alle 30 Plätze mit Inhalt.
