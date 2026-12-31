# Zweigabdeckung 0x3F000–0x577FF

Spur `zweige-3` (#1276), Stand `main` c7fe2fb, 31.12.2026. Alle Adressen sind Dateioffsets in `em.exe`. Verfahren und Klassen wie in
[zweigabdeckung.md](zweigabdeckung.md). Die Zuordnung je Zweig steht in
[zweigabdeckung.csv](zweigabdeckung.csv). Nur Liste und Doku; am Code ist nichts geändert.

## Ergebnis

| Bereich | Funktionen | Zweige (Soll) | zugeordnet (Ist) | umgesetzt | ohne Wirkung | bewusst anders | fehlt | offen |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| 0x3F000–0x577FF | 61 | 981 | 981 | 712 | 144 | 24 | 101 | 0 |

Die Zweige der Klasse „fehlt“ (heute 104) ergeben 24 Funde: einen P1, neun P2, vierzehn P3. „Bewusst anders“ sind nur die Handbuchfrage (Kopierschutz) und der
versteckte Dauerlauf (DGROUP 0x1DB).

**Wie sicher ist das?** Eine Zuordnung durch einen Bearbeiter, keine zweite, blinde Zuordnung. Beide Seiten wurden gelesen. „umgesetzt“ heißt
gelesen und verglichen, nicht ausgeführt. In der ersten Liste kam eine zweite Zuordnung bei 35 von 40 Zweigen zur selben Klasse; einzelne
unentdeckte Unterschiede sind auch hier zu erwarten.

Spalte „Beleg“: **nachgebildet** = die Bytes der Funktion im Emulator (`tools/reverse-engineering/abweichungen/emu16.py`) ausgeführt, Zeichen-, Maus- und
Dateiaufrufe durch Attrappen ersetzt; **nachgestellt** = Wirkung im Remake mit einem Wegwerftest gezeigt; **gelesen** = nur gelesen. Die Skripte sind nicht eingecheckt.
Vor jeder Umsetzung gilt `AGENTS.md` 2.6 (erst reproduzieren).

Nach dem Erstreview standen drei Zweige von „umgesetzt“ auf „fehlt“ (Z3-24, 0x484D4 in Z3-14); die neun Zweige von Z3-06, Z3-11, Z3-16, Z3-17, Z3-18 und Z3-24 sind inzwischen erledigt (`funde-live`, Nachbildung `r36_funde_live.py`); die Zähltabellen (Ergebnis, je Funktion) zeigen den Stand davor, die Fundtabellen und die CSV den heutigen.

Umgesetzt durch `funde-mannschaft`: Z3-01, Z3-02 (nicht bei „AUTOM.“), Z3-03, Z3-20, Z3-14 (Taktik), Z3-09 (Spalte ART in beiden Aufstellungen) und der Zeilenklick der
Aufstellungen; Nachbildung `r36_funde_mannschaft.py`. Die Spalte „Remake“ beschreibt den Stand davor.

## P1 – Werte falsch

| Nr. | Zweige | Original | Remake | Wann | Beleg |
|---|---|---|---|---|---|
| Z3-01 | 0x48CA6 | Steht nach einem Klick auf ein Modusfeld der geänderte Modus auf 1 (Einsatz oder Angriff „SEMI“, Linienwechsel „Spiel nur mit 2 Reihen“), werden die gezeigten Vereinsfelder 0x26–0x2B und 0x35–0x3A zu den eigenen Werten des Blocks (DGROUP 0xCAE9, 0xCB01). „SEMI“ beginnt also mit den Werten der Automatik; frühere eigene Werte sind überschrieben. | `TacticsScreen.cs:ClickField` und `Squad.Tactics.cs:ShownEffort` übernehmen nichts: „SEMI“ zeigt 0 0 0 0 0 0, und beim Verlassen wird der Einsatz des Vereins 0. Damit geht die Mannschaft **ohne Einsatz ins Spiel**, wenn der Manager die Werte nicht selbst einträgt. | erster Wechsel auf „SEMI“, sonst jeder Wechsel | nachgebildet und nachgestellt |

## P2 – Wirkung im Spiel oder fehlende Bedienung

| Nr. | Zweige | Original | Remake | Wann | Beleg |
|---|---|---|---|---|---|
| Z3-02 | 0x4855B | Der Reiter lädt die eigenen Werte seines Blocks in die Vereinsfelder, auch bei „AUTOM.“ Beim Verlassen zählt der gezeigte Block. | `TacticsScreen.cs:Handle` lädt bei „AUTOM.“ nichts; beim Verlassen zählt immer Block 1 (`Squad.Tactics.cs:OnTacticsLeft`). Wirkt über die Spielvorbereitung (0x368B1). | Reiter angeklickt, dann verlassen | nachgebildet und nachgestellt |
| Z3-03 | 0x48B20 0x48B55 0x48B6E 0x48B8A 0x48BA9 0x48BBC 0x48D4D 0x48D53 | Ein gehaltener Zahlenpfeil zählt weiter, mit kürzer werdenden Pausen (15, 12, 9, 6, 3, 3 …). | `TacticsScreen.cs:ClickField`: ein Schritt je Klick. | jede Eingabe von Werten | nachgebildet |
| Z3-04 | 0x5014B 0x50152 0x50158 0x5016D 0x50179 0x5018A | Ligatabelle: Linksklick auf eine Zeile (x < 160, 66 < y < 160) öffnet das Vereinsfenster mit der Seite der Ansicht (Heim, Auswärts, Gesamt). | `TableScreen.cs:Update` kennt keinen Zeilenklick. | jederzeit | nachgebildet |
| Z3-05 | 0x4DEE4 0x4DEEA 0x4DEF0 0x4DEF9 0x4DF02 0x4DF5F 0x4F119 | Das Vereinsfenster hat die Seiten Heim, Auswärts und Gesamt (Tore je Spiel, Serien, Rekorde). Aus den Paarungen öffnet es links von x 141 Heim, sonst Auswärts. | `ClubInfoWindow.cs` zeigt immer Gesamt. | jedes Fenster aus den Paarungen | Aufrufwerte nachgebildet, Seiten gelesen |
| Z3-06 | 0x53DD6 | Penaltyschießen mit Darstellung 0 und Tempo unter 70: Der Reporter meldet jeden Schuss („Penalty:“, Verein, „TOR!“ oder „Vergeben“, Schütze) und zieht je Schuss 3 Zufallszahlen, 4 bei Schüssen der Mannschaft eines Managers (beim Gegner 3). | **Umgesetzt** (`funde-live`, #1590): `MatchEngine.Shootout.cs:ReportShot` zieht im Spielkern, `LiveMatchScreen.LiveShootoutShots` zeigt die Meldung. Vorher: `LiveShootoutShots` macht nur die Pause und zieht nicht; die Ereignisse 5 und 6 in `LiveReporter.cs` werden nie benutzt. **Die Zufallsfolge weicht danach ab.** | jedes live verfolgte Penaltyschießen ohne Torszenen | nachgebildet (Tempo 70: 0 Züge), Remake gelesen |
| Z3-07 | 0x400EE 0x400F3 0x400F8 0x400FE 0x40107 | Verträge: Rechtsklick auf den Namen (34 < x < 96) öffnet die Spielerdaten. | **Umgesetzt** (`funde-vertrag-markt`, #1591). Vorher verließ `ContractsScreen.cs:Update` den Bildschirm. | jederzeit | nachgebildet und nachgestellt |
| Z3-08 | 0x41FB6 0x41FC2 0x41FC9 0x41FD3 0x41FDA 0x41FE1 0x41FEF | Verträge: Die Zeile steht in Farbe 0x10 (hört auf), 0x11 (gesperrt) oder 7 (bietet Verlängerung an). 0x10 gilt auch in der Transferliste. | **Umgesetzt** (`funde-vertrag-markt`, #1591). Vorher immer die Farbe der Rolle: Der Manager sieht weder Sperre noch Angebot. | Verträge ab dem ersten Angebot | nachgebildet |
| Z3-09 | 0x41F61 0x41F68 0x41F79 0x41FF9 0x42000 0x4200A 0x4205C 0x46073 0x4608D 0x460E6 0x46105 | Transferliste: Strich in 0x10 links neben Verletzten; Spieler mit unaufgefordertem Angebot in 0x16; ART bei Ausgeliehenen in 0x13 (alle Listen); eigener Spieler mit offenem Gebot in 0; Artbuchstabe in 0x10 (Nationalspieler) oder 0x16 (Spieler eines Managers). | **Umgesetzt** (`funde-vertrag-markt`, #1591) in „Verträge“ und Transferliste; die Spalte ART der beiden Aufstellungen setzt `funde-mannschaft` (#1589) um. Vorher fehlten die Farben und der Strich. | Transferliste | nachgebildet |
| Z3-24 | 0x4F1C5 0x4F1E7 | Am Ende der im Spielablauf gezeigten Ligapaarungen (Modus 2) ruft das Original 0x952C mit Schalter 1 für jeden Manager und schreibt den Managerwert (DGROUP 0x974B) aus der Aufstellung dieses Augenblicks neu. Er zählt für Verletzungen (0x38B8F, 0x38C46; Abbruch bei 100) und Strafen (0x35890, Satz des nächsten Managers). | **Umgesetzt** (`funde-live`, #1590): `MatchEngine.OnLeaguePairingsShown` am Drittelende. Vorher: `TurnManagerRegister.ManagerValue` und `LiveTeam.ManagerValue` halten den Wert für den Tag fest. **Die Zufallsfolge kann danach abweichen.** | nach jeder gezeigten Drittelseite der Liga, wenn sich die Aufstellung geändert hat | Review `docs/reviews/2026-12-31-zweige-3.md` P3-1: Aufruf nachgebildet, Wirkung gelesen; verwandt A1126 |

## P3 – Darstellung, Klickflächen, sehr selten

| Nr. | Zweige | Original | Remake | Beleg |
|---|---|---|---|---|
| Z3-10 | 0x44825 0x44833 0x44848 0x44850 0x44856 0x4485E 0x44903 0x4491B 0x44944 | Tabellenkurve: Bei Überschneidung weicht je nach Lage die eigene oder die fremde Platzzahl aus, bei Platz unter 5 nach unten, sonst nach oben. Die Zahl steht 2 Pixel hinter der Kurve; ab Platz 10 nach Saisonende 1 Pixel und 1 Pixel höher. | `RankCurve.cs:Draw` verschiebt immer die fremde Zahl; Abstand 1. | nachgebildet |
| Z3-11 | 0x5279D | Verletzung mit Darstellung 0: Oben in der Zusammenfassung steht der Vereinsname. | **Umgesetzt** (`funde-live`, #1590). Vorher: „Verletzt:“ (`LiveReporter.cs:HeaderText`) | nachgebildet und nachgestellt |
| Z3-12 | 0x4B72B 0x4B82B 0x4B834 0x4B83D 0x4B846 0x4B8D0 0x4B8D6 0x4B8E5 0x4B8F4 | Nachrichten: Datum in Farbe 0x11, wenn weiter unten noch eine Nachricht folgt; Pfeile x 301–319, y 209–219 und 220–229; gedrücktes Bild beim Halten. | **Umgesetzt** (`funde-bedienung`): `NewsBarArrows`, Datumsfarbe in `Draw`. Vorher: `NewsBar.cs`: feste Datumsfarbe; Pfeile x 300–312, y 206–216 und 219–229; kein gedrücktes Bild. | nachgebildet (`abgleich/r36_bedienung.py`); rotes Datum auch im Video (`karriere_01739`) |
| Z3-13 | 0x4BF73 0x4BF78 0x4BF82 0x4BF8A 0x4BF95 0x4BFBB 0x4BFC5 0x4BFCD 0x4BFD8 | Ein Knopf wirkt beim Loslassen auf dem Knopf; Herausziehen bricht ab. | **Umgesetzt** (`funde-knoepfe`, #1609): `ButtonField`, für alle angemeldeten Knöpfe; der Knopf „Gruppe 1/2“ der WM-Tabelle wirkt auch im Original beim Drücken (0x2F6AC nimmt ihn heraus, 0x2FA2D prüft selbst). Vorher: Er wirkte beim Drücken (`Screen.cs:Clicked`), auf allen Bildschirmen. | nachgebildet |
| Z3-14 | 0x484D4 0x400B2 0x400B8 0x484B2 0x484B9 0x484FC 0x48515 0x48528 0x4853C 0x4877A 0x487AF 0x501BB 0x51A69 | Verträge und Taktik: Ein Linksklick verlässt nur und immer bei y < 14. Taktik: Knopf „Aufstellung“ x ab 246 bis zum Rand, y ab 225 (Remake: x 246 bis 317, y ab 224); Reiterfläche 24 × 15, Pfeilflächen unten ein Pixel tiefer. Tabelle und Stärken: Nur der Rechtsklick verlässt. | **Verträge umgesetzt** (`funde-vertrag-markt`, #1591). Vorher: Verträge verlassen auch rechts und unter der Liste, Taktik gar nicht; Reiterfläche 21 × 12; Tabelle und Stärken verlassen auch beim Linksklick neben das Fenster. | Verlassen von Verträge, Taktik und Tabelle nachgebildet, die ersten beiden nachgestellt; Rest gelesen |
| Z3-15 | 0x4FD18 0x4FD20 | Das Tendenzgesicht vergleicht auch in den Ansichten Heim und Auswärts mit dem Platz der **Gesamttabelle** vom Vortag. | Vergleich mit dem Platz derselben Ansicht (`TableScreen.cs:Draw`). | nachgebildet: gleiche Gesamtplätze, umgekehrte Heimtabelle, Gesichter wechseln |
| Z3-16 | 0x537B7 0x53962 | Live-Bildschirm: Gegner im Europapokal (Nummer ab 64) zeigen kb\143. | **Umgesetzt** (`funde-live`, #1590). Vorher: Die Stelle bleibt leer (`LiveMatchScreen.cs:DrawBuild`). | gelesen, fehlendes Bild nachgestellt |
| Z3-17 | 0x5405F 0x54067 | Die Wiederholung einer Torszene mit „r“ oder „w“ wählt die Szene neu und zieht dabei aus dem Spielzufall. | **Bewusst anders** (`[ABWEICHUNG]`, #1590). Dieselbe Szene ohne Zug; als `[APPROX]` in `GoalSceneCall` bekannt. **Zufallsfolge weicht ab.** | nachgebildet: je Wiederholung ein neuer Ablauf mit eigener Szenenwahl |
| Z3-18 | 0x53D85 | Ohne einen einzigen Eingesetzten endet die Torszene vor Szenenwahl und Reporter. | **Umgesetzt** (`funde-live`, #1590): `OriginalMinutes.GoalScene`. Vorher: Die Szene wird trotzdem gezogen. Praktisch nie. | nachgebildet: kein Ablauf |
| Z3-19 | 0x5122A | Stärken: Auch die Werte des Bundestrainers werden beim Öffnen neu gerechnet. | Zeigt die gespeicherten Werte (`StatisticsStrength.cs:Compute`). | gelesen |
| Z3-20 | 0x48EC1 0x48EDC | Beim Verlassen der Taktik werden Zuschläge auf 100 − Grundwert gekürzt; betrifft nur „hoher Rückstand“. | Keine Kürzung. | nachgebildet: 60 und 60 ergibt 40. Im Spiel ohne Folge: Das Remake begrenzt Grund und Zuschlag schon vorher auf 100; sichtbar nur beim nächsten Öffnen. |
| Z3-21 | 0x422A2 | „VERL.“ in Farbe 0x10. | **Umgesetzt** (`funde-vertrag-markt`, #1591) in den Verträgen. Vorher Farbe der Zeile. In der Aufstellung ist das Teil 4 der Spur `aufstellung-reste`; hier zusätzlich die Verträge. | nachgebildet |
| Z3-22 | 0x43537 | Endet das Infofile genau mit einem Seitenende („#“ oder 27. Zeile), folgt keine leere Seite. | **Umgesetzt** (`funde-bedienung`): `Layout` zählt ein Seitenende am Dateiende nicht als neue Seite. Vorher: `InfoFileScreen.cs:Layout` hängt eine an. Mit dem Infofile des Originals ohne Wirkung. | nachgebildet |
| Z3-23 | 0x41C0C 0x41C83 | Markierungslinien in Farbe 0x10 von x 7 bis 236 (Aufstellung), 258 (Verträge), 158 (Transferliste). | **Umgesetzt** (`funde-vertrag-markt`, #1591). Vorher Farbe 17, von x 6 bis 232, 259, 163. | nachgebildet |

## Belege in Zahlen

| Nr. | Original (Emulator) | Remake (Wegwerftest) |
|---|---|---|
| Z3-01 | Automatik zeigt 40/20/20/15/20/0; nach dem Klick auf „SEMI“ dieselben Zahlen, eigene Werte überschrieben | nach einem Spieltag „AUTOM.“ 60/0/25/20/30/0, Einsatz 60; „SEMI“ 0/0/0/0/0/0; nach dem Verlassen Einsatz **0** |
| Z3-02 | „AUTOM.“ und Klick auf einen Reiter: Einsatz nach dem Verlassen 0 statt 55 oder 80; „SEMI“ mit Reiter 2: 70 + 9 = 79 | Reiter 2 zeigt weiter 60/0/25/20/30/0, Einsatz 80 |
| Z3-03 | zwölf Abfragen mit gehaltener Taste: 10 wird 22 | – |
| Z3-06 | 3 bzw. 4 Züge je Schuss, bei Tempo 70 keiner | – |
| Z3-17 | Tasten „“, „r“, „rr“, „rrrr“: 1, 2, 3, 3 Abläufe bei einer Schützenwahl | – |

Zu Z3-06: `torszene_dauer.py` (Teil H) ersetzt 0x5353C durch eine Attrappe; ohne den dort gesetzten Heimverein (DGROUP 0xA88D) meldet der Reporter nichts.
Deshalb fielen die Züge dort nicht auf.

## Zweifelsfälle (Eigenheit oder Fehler des Originals?)

Der Nutzer entscheidet; bis dahin gilt „wie im Original“ (`AGENTS.md` 2.9).

| Nr. | Frage | Einschätzung |
|---|---|---|
| Z3-01a | „SEMI“ beginnt mit den Werten der Automatik und überschreibt frühere eigene Werte. | Eigenheit: ein brauchbarer Startwert. |
| Z3-01b | Auch „Spiel nur mit 2 Reihen“ überschreibt die eigenen Werte für Einsatz und Angriff, obwohl der Linienwechsel damit nichts zu tun hat. | wohl Fehler; der Manager verliert Eingaben. |
| Z3-02 | Ein Klick auf einen Reiter setzt bei „AUTOM.“ den Einsatz bis zur nächsten Berechnung auf die eigenen Werte, meist 0. | wohl Fehler. |
| Z3-11 | Vereinsname statt „Verletzt:“. | unklar. |
| Z3-15 | Heim- und Auswärtsansicht vergleichen mit dem Gesamtplatz. | wohl Fehler, nur Anzeige. |
| Z3-20 | Zuschlag gekürzt, statt die Summe zu begrenzen. | Eigenheit. |

**Entscheidungen des Nutzers (31.12.2026):** Z3-01b, Z3-02 (bei „AUTOM.“) und Z3-15 sind Fehler des Originals und werden nicht nachgebaut (`[ABWEICHUNG]`). Z3-17: weiter dieselbe Szene ohne Zug. Z3-01a, Z3-11 und Z3-20
sind Eigenheiten und werden wie im Original umgesetzt. Z3-02 wirkt im Spiel bis zum Spielende (`docs/reviews/2026-12-31-zweige-3.md`).

**Umgesetzt** (Spur `funde-tabellen`, #1592): Z3-04, Z3-05 (dazu DEB-Pokal und Play-offs: links Heim, rechts Auswärts, 0x33ACB), Z3-10, Z3-14 (Tabelle, Stärken), Z3-15 (Marke), Z3-19.
Nachbildung: `tools/reverse-engineering/abweichungen/r36_tabellen.py`.
**Berichtigung zu Z3-04:** Eine Grenze bei x 160 gibt es nicht; beide Vergleiche (0x42 und 0xA0) gelten der Maus-y. Der Klick wirkt auf der ganzen Breite des Fensters.

## Beifang ohne eigenen Zweig

- Verträge und Aufstellung: Der Zeilenklick (`RowAt`) rundet um ein Pixel anders. y 34 trifft im Original Zeile 0, im Remake Zeile 1; die Hinweiszeile rechnet richtig. In den Verträgen umgesetzt (#1591).
- Verträge, Spalte STATUS (0x422AC): Bei einem gesunden, nicht eingesetzten Spieler bleibt sie im Original leer; das Remake zeigte „RESERVE“. Umgesetzt (#1591),
  nachgebildet und am Bild `file40_11` verglichen (FILE41, Liste ohne abweichende Pixel).
- „n.Spieltag“ über der Tabellenkurve steht im Original mittig zwischen x 6 und 110 (Mitte 58), im Remake bei 55.
- Überholte Kommentare: `StatisticsStrength.cs` (`[APPROX]`: 0x952C läuft beim Öffnen), `TacticsScreen.cs` (`[APPROX]` Pfeilrichtung: oben ist der vorige Modus),
  `Squad.Tactics.cs` (A180 und `[APPROX]` zu „SEMI“, siehe Z3-01), `RankCurve.cs` (`[APPROX]`, siehe Z3-10), `LeaguePairingsScreen.cs` (die Seite hängt an x > 140, nicht an y),
  `ClubScheduleWindow` (Minute 90 kommt nie vor), `InfoFileScreen.cs` (leere Seite, siehe Z3-22).

## Je Funktion

| Funktion | Bildschirm oder Aufgabe | Zweige | umgesetzt | ohne Wirkung | bewusst anders | fehlt | Funde |
|---|---|---:|---:|---:|---:|---:|---|
| 0x3FFE0 | Verträge (Bedienung) | 13 | 6 | 0 | 0 | 7 | Z3-07, Z3-14 |
| 0x41683 | Hinweiszeile zum Spieler | 30 | 24 | 4 | 0 | 2 | Z3-23 |
| 0x41DA9 | Stärke eines Spielers | 1 | 1 | 0 | 0 | 0 | – |
| 0x41DCD | Spielerliste (Aufstellung, Verträge, Transfer) | 41 | 17 | 9 | 0 | 15 | Z3-08, Z3-09, Z3-21 |
| 0x43150 | Mauszeiger laden | 2 | 0 | 2 | 0 | 0 | – |
| 0x431CB | Titelmusik laden | 5 | 0 | 5 | 0 | 0 | – |
| 0x432C4 | Titelmusik freigeben | 1 | 0 | 1 | 0 | 0 | – |
| 0x432EC | Infofile | 17 | 13 | 3 | 0 | 1 | Z3-22 |
| 0x43596 | Infofile, Zeichen übersetzen | 2 | 2 | 0 | 0 | 0 | – |
| 0x435CD | Grafikmodus starten | 5 | 0 | 5 | 0 | 0 | – |
| 0x43C38 | erhabener Kasten | 1 | 1 | 0 | 0 | 0 | – |
| 0x43E21 | Infoleiste, Begegnungen | 25 | 22 | 3 | 0 | 0 | – |
| 0x445E0 | Tabellenkurve | 34 | 25 | 0 | 0 | 9 | Z3-10 |
| 0x45AA7 | Menükachel | 7 | 6 | 1 | 0 | 0 | – |
| 0x45C33 | Frage beim Beenden | 2 | 1 | 1 | 0 | 0 | – |
| 0x45CD0 | Verein im Europapokal | 4 | 2 | 2 | 0 | 0 | – |
| 0x45D46 | Hintergrundbild | 2 | 0 | 2 | 0 | 0 | – |
| 0x46000 | Transferliste, Marktseite | 6 | 2 | 0 | 0 | 4 | Z3-09 |
| 0x463CC | Transferkonto | 11 | 10 | 1 | 0 | 0 | – |
| 0x47BCD | Taktik, Modusfeld | 2 | 1 | 1 | 0 | 0 | – |
| 0x47CA0 | Taktik, Werte des Modus | 2 | 1 | 1 | 0 | 0 | – |
| 0x47CEE | Taktik, Zeichnen | 15 | 10 | 5 | 0 | 0 | – |
| 0x47F2B | Taktik, Bedienung | 74 | 55 | 1 | 0 | 18 | Z3-01, Z3-02, Z3-03, Z3-14 |
| 0x48E62 | Taktik, Verlassen | 15 | 11 | 2 | 0 | 2 | Z3-20 |
| 0x490DE | Angebot, Titel | 1 | 1 | 0 | 0 | 0 | – |
| 0x491F9 | Angebot, Fenster | 11 | 8 | 3 | 0 | 0 | – |
| 0x4991D | Verein nimmt Gebot an | 11 | 11 | 0 | 0 | 0 | – |
| 0x49A3B | Spieler nimmt Vertrag an | 33 | 33 | 0 | 0 | 0 | – |
| 0x4B5F4 | Nachrichtenleiste | 23 | 12 | 0 | 2 | 9 | Z3-12 |
| 0x4B9CD | Nachrichten blättern | 7 | 7 | 0 | 0 | 0 | – |
| 0x4BA58 | Pfeilpaar | 31 | 31 | 0 | 0 | 0 | – |
| 0x4BEBD | Knöpfe abfragen | 16 | 6 | 1 | 0 | 9 | Z3-13 |
| 0x4BFF2 | Knopf zeichnen | 6 | 6 | 0 | 0 | 0 | – |
| 0x4C196 | Knopf anmelden | 5 | 0 | 5 | 0 | 0 | – |
| 0x4C246 | Meldungsfenster | 26 | 24 | 1 | 1 | 0 | – |
| 0x4CD46 | Handbuchfrage | 16 | 0 | 0 | 16 | 0 | – |
| 0x4D385 | Vereinsfenster | 87 | 67 | 14 | 0 | 6 | Z3-05 |
| 0x4E5D5 | Vereinsfenster, Rekord | 7 | 7 | 0 | 0 | 0 | – |
| 0x4E8A3 | Paarungen der Liga | 41 | 32 | 7 | 1 | 1 | Z3-05 |
| 0x4F1F1 | Platztext | 3 | 3 | 0 | 0 | 0 | – |
| 0x4F78D | Ligatabelle | 55 | 39 | 6 | 1 | 9 | Z3-04, Z3-14, Z3-15 |
| 0x51206 | Stärken | 36 | 32 | 2 | 0 | 2 | Z3-14, Z3-19 |
| 0x51AAF | Form und Tendenz | 9 | 9 | 0 | 0 | 0 | – |
| 0x51E90 | Live, Uhr | 2 | 2 | 0 | 0 | 0 | – |
| 0x51F3D | Schlussbild | 1 | 0 | 1 | 0 | 0 | – |
| 0x51FEA | Live, Anzeigereihen | 11 | 4 | 7 | 0 | 0 | – |
| 0x5224E | Reporter, Mund | 7 | 7 | 0 | 0 | 0 | – |
| 0x522EC | Reporter, Zwinkern | 1 | 1 | 0 | 0 | 0 | – |
| 0x52382 | Reporter, Mundbewegung | 2 | 2 | 0 | 0 | 0 | – |
| 0x52430 | Reporter, Sprechen | 4 | 4 | 0 | 0 | 0 | – |
| 0x52520 | Reporter, Meldungen | 35 | 32 | 2 | 0 | 1 | Z3-11 |
| 0x52BD6 | Live, Tafel | 22 | 22 | 0 | 0 | 0 | – |
| 0x53234 | Live, Ziffer | 1 | 1 | 0 | 0 | 0 | – |
| 0x53307 | Live, Balken senkrecht | 5 | 5 | 0 | 0 | 0 | – |
| 0x533D0 | Live, Balken waagerecht | 4 | 4 | 0 | 0 | 0 | – |
| 0x53453 | Live, Lampe | 1 | 1 | 0 | 0 | 0 | – |
| 0x5353C | Live, Aufbau | 35 | 22 | 11 | 0 | 2 | Z3-16 |
| 0x53BF9 | Torszene, Farben | 2 | 2 | 0 | 0 | 0 | – |
| 0x53C57 | Torszene, Ablauf | 50 | 32 | 11 | 3 | 4 | Z3-06, Z3-17, Z3-18 |
| 0x567C8 | Torszene, Abspieler | 55 | 31 | 24 | 0 | 0 | – |
| 0x56EDD | Torszene, Kopf | 2 | 2 | 0 | 0 | 0 | – |
| **Summe** | | 981 | 712 | 144 | 24 | 101 | |
