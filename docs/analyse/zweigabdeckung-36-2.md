# Zweigabdeckung 0x2A000–0x3EFFF

Spur `zweige-2` (#1276), Stand `main` c7fe2fb0, 31.12.2026. Alle Adressen sind Dateioffsets in `em.exe`. Verfahren und Klassen wie in
[zweigabdeckung.md](zweigabdeckung.md), die Zuordnung je Zweig steht in [zweigabdeckung.csv](zweigabdeckung.csv).

## Ergebnis

**Soll 914 Zweige in 35 Funktionen, zugeordnet 914:** umgesetzt 816, ohne Wirkung 18, bewusst anders 19, fehlt 61.

| Funktion | Inhalt | Zweige | umgesetzt | ohne Wirkung | bewusst anders | fehlt | Funde |
|---|---|---:|---:|---:|---:|---:|---|
| 0x2A1E0 | Fair-Play-Tabelle | 10 | 10 | 0 | 0 | 0 | |
| 0x2A6A2, 0x2A9AD | Werbung: Logos, Angebotsfeld | 33 | 33 | 0 | 0 | 0 | |
| 0x2B0C0 | Werbung | 126 | 120 | 3 | 1 | 2 | Z2-01, Z2-14 |
| 0x2C099, 0x2C1EE | Statistik „Verein“ (Verlauf) | 38 | 29 | 1 | 0 | 8 | Z2-02, Z2-03, Z2-04 |
| 0x2CBC5, 0x2CC26, 0x2CD1C | Einstellungen | 39 | 32 | 6 | 1 | 0 | |
| 0x2D57A, 0x2D5AE, 0x2E2CA | Statistik „Totale“ | 85 | 81 | 3 | 0 | 1 | Z2-04 |
| 0x2E356 | Statistik „Früher“ (Ewige Tabelle) | 47 | 32 | 1 | 0 | 14 | Z2-04, Z2-05 |
| 0x2ECA0 | Tore je Spiel | 15 | 15 | 0 | 0 | 0 | |
| 0x2F530, 0x2F5B6 | WM-Gruppentabelle | 15 | 14 | 0 | 1 | 0 | |
| 0x2FB31, 0x2FC2F | WM-Paarungen | 43 | 31 | 0 | 10 | 2 | Z2-08 |
| 0x31CD5 | Europapokal und Aufstiegsrunde | 64 | 53 | 0 | 1 | 10 | Z2-04, Z2-06 |
| 0x32E23, 0x34FF9 | DEB-Pokalspiele, Play-off-Spiele, WM-Endrunde | 128 | 119 | 3 | 1 | 5 | Z2-07, Z2-08 |
| 0x350B6, 0x35CBE, 0x35D5D | Meisterfoto, Penaltybild, Banner | 4 | 3 | 0 | 1 | 0 | Z2-15 |
| 0x39BBD, 0x3A24B | Jugendteams | 56 | 46 | 1 | 0 | 9 | Z2-04, Z2-09, Z2-14 |
| 0x3ADE1 | WM-Statistik | 22 | 22 | 0 | 0 | 0 | |
| 0x3B4C6, 0x3B700, 0x3B8F7 | WM-Vorbereitung | 85 | 83 | 0 | 2 | 0 | Z2-11 |
| 0x3C37C | WM-Kader | 24 | 23 | 0 | 1 | 0 | |
| 0x3D45F, 0x3D7F8, 0x3E52B, 0x3EB30 | Stadion | 80 | 70 | 0 | 0 | 10 | Z2-10, Z2-12, Z2-13, Z2-14 |

**Wie sicher ist das?** Beide Seiten wurden Zweig für Zweig gelesen. Bei „Beleg: beide“ wurden die Bytes der Funktion mit `emu16.py` ausgeführt
(Maus und Ereignisse vorgegeben, Zeichenaufrufe mitgeschrieben) und das Remake mit einem Wegwerftest nachgestellt; „Original“ = nur das Original ausgeführt,
Remake gelesen. „umgesetzt“ heißt: dieselbe Entscheidung gelesen, nicht im Lauf verglichen. Bei Zeichenschleifen, die im Original nur Teile neu malen, zählt das gleiche Bild.

Nach dem Erstreview stehen fünf Zweige von „umgesetzt“ auf „fehlt“ (Z2-16, Z2-17); die Tabellen dieses Berichts zeigen den Stand davor, die CSV den heutigen.

## Funde

P2 = Wirkung im Spiel oder Bedienung führt in die Irre, P3 = Anzeige und Kleinigkeiten. P0 und P1 gab es nicht.

| Nr. | Stufe | Zweige | Original | Remake | Wann | Beleg |
|---|---|---|---|---|---|---|
| Z2-02 | P2 | 0x2C78E 0x2C794 0x2C7A1 0x2C7AC 0x2C7B2 | Verlauf des Vereins: Pfeil oben zeigt die **spätere**, Pfeil unten die **frühere** Saison. Der Bildschirm beginnt bei der letzten Saison. Gehaltene Taste blättert weiter. | `HistoryScreen.Update`: genau umgekehrt, je Klick ein Schritt. | ab der zweiten Saison | beide |
| Z2-04 | P2 | 0x2C742 0x2CBBA 0x2E2AF 0x2EC83 0x32A73 0x3A861 | Verlauf, Totale, Ewige Tabelle, Europapokal und Jugend schließen **nur mit der rechten Taste**; ein Linksklick ins Leere bleibt ohne Wirkung. | **Jugend umgesetzt** (`funde-verein`, #1593). Vorher: Ein Linksklick schließt den Bildschirm (Totale überall; Europapokal und Verlauf neben den Knöpfen; Ewige Tabelle und Jugend neben den Fenstern). WM-Tabelle, WM-Statistik, DEB-Pokal, Play-off und Aufstieg machen es schon richtig. | jeder Fehlklick | beide (Europapokal, Verlauf, Totale, Früher), Jugend: Original gelesen, Remake nachgestellt; nachgebildet (`abweichungen/r36_funde_verein.py`) |
| Z2-06 | P2 | 0x329A6 0x329C5 0x329DA 0x329E8 0x32A05 0x32A1A 0x32A2F 0x32A4B 0x32A53 | Klick auf einen Verein der Paarungen oder der Tabelle öffnet das Vereinsfenster, auch beim **Europapokal**. | Nur bei der Aufstiegsrunde (`PromotionRoundScreen.ClubAt`, gleiche Lage). `EuropeanCupScreen.Update` schließt stattdessen. | Europapokal, Menü und Spielablauf | beide |
| Z2-08 | P2 | 0x3024C 0x30334; Endrunde: 0x33B0A 0x33B38 | WM-Seiten nach dem Drittel: Klick auf eine Flagge bzw. ein Land öffnet das Gegnerfenster, zu geht die Seite nur mit der rechten Taste. | **Umgesetzt** (`funde-live`, #1590; `r36_funde_live.py`, Abschnitt 6). Vorher: `CupPairingsScreen.Update` und `WorldCupKnockoutScreen.Update` schließen im Spielablauf bei jedem Klick. DEB-Pokal und Play-off sind richtig. | WM-Tage mit eingeschalteten Seiten | beide |
| Z2-13 | P2 | 0x3E080 | Stadion, Stufe gewählt: Die rechte Taste bricht nur die Auswahl ab. Bis dahin wirken nur die Pfeile und das Feld der Stufe; andere Klicks und das Überfahren bleiben ohne Folge. | **Umgesetzt** (`funde-verein`, #1593). Vorher: `StadiumScreen.Update`: Die rechte Taste verlässt den Bildschirm oder schaltet die Tabelle um, ein Klick auf einen anderen Bereich wählt neu, Eintrittspfeile wirken weiter. | jeder Ausbau, den man abbricht | beide |
| Z2-01 | P3 | 0x2B150 0x2B18B | Werbung: Mit der Überdachung HALLE hängt ein Videowürfel über den Zuschauern (kb\24, 24 × 30 nach (152 \| 87)), mit MEGAFROST steht ein Schriftzug auf dem Eis (56 × 10, Quelle x 24, nach (136 \| 145)). | **Umgesetzt** (`funde-verein`, #1593). Vorher: `AdvertisingScreen.Draw` zeichnet beides nie. | jedes Stadion mit Höchststufe | gelesen, Bilder aus kb\24 angesehen; Codesuche nach Grafik 24 ohne Treffer; nachgebildet (`abweichungen/r36_funde_verein.py`) |
| Z2-03 | P3 | 0x2C9A7 | Verlauf: Für Saisons vor dem Einstieg eines Managers steht „...spielten Sie noch gar nicht mit !“ und in allen drei Grafiken ein voller gelber Balken. | `StatisticsModule.ManagerHistory` führt diese Jahre nicht, der Verlauf beginnt mit dem Einstieg. Der Text fehlt im Code. | nur später hinzugekommene Manager | Original |
| Z2-05 | P3 | 0x2EB1F 0x2EB2A 0x2EB5F 0x2EB67 0x2EB6C 0x2EB71 0x2EB7A 0x2EB88 0x2EB8D 0x2EBA1 0x2EBA7 0x2EBDA 0x2EC58 | Ewige Tabelle: Die Liste rollt, solange die Taste gedrückt ist, je Zeile in drei Schritten zu 2 Pixeln. Dasselbe bewirkt Drücken bei y 58–67 (vorwärts) und y 118–128 (zurück), bei jedem x. | `EternalTableScreen.Update`: ein Sprung um eine Zeile je Klick, nur auf den Pfeilen. | immer | Original |
| Z2-09 | P3 | 0x3A33B 0x3A373 0x3A565 0x3A56B 0x3A5CE 0x3A629 0x3A62B 0x3A631 | Jugend, Ligatafel: Unter den ersten drei roten Linien (x 56–242) läuft eine helle (Farbe 9, x 58–242). Achsen aus drei Linien (Farben 29, 5, 29; x 53–55, y 126–128), dazu Teilstriche bei x 56/57, y 54 bis 124, jede zweite Zeile. | **Umgesetzt** (`funde-verein`, #1593). Vorher: `YouthScreen.Draw`: heller Strich in Farbe 59 **über** allen vier Linien, Achse einfarbig (50), Fuß eine Linie, keine Teilstriche. | immer | Original |
| Z2-11 | P3 | ohne eigenen Zweig: 0x3C2A3 → 0x3C2C5 | WM-Vorbereitung: „Sie haben nicht / genug Geld !“ ist wie „Nicht mehr als / 8 Freundschaftsspiele“ eine Kurzmeldung, die von selbst verschwindet; das Land bleibt danach gewählt (0x3C2CD). | **Umgesetzt** (`funde-verein`, #1593). Vorher: Meldungsfenster mit Knopf; das `[APPROX]` „kein eigener Aufruf 0x0C0B8“ ist widerlegt. | Konto zu klein | gelesen; nachgebildet (`abweichungen/r36_funde_verein.py`) |
| Z2-12 | P3 | ohne eigenen Zweig (Umfeld 0x3DC5D) | Stadion: Anzeigetafel und Sitzkomfort haben im Bild keine Fläche. Listenzeilen: y 173 + 7 n, x bis 184. | **Umgesetzt** (`funde-verein`, #1593). Vorher: `StadiumScreen.Hotspots` hat zwei erfundene Flächen (erreichbar ist nur die Zeile y 56, der Rest liegt unter der Halle). `FeatureRow`: y 172 + 7 n, x bis 189. | kaum spürbar | gelesen, Remake nachgestellt; nachgebildet (`abweichungen/r36_funde_verein.py`) |
| Z2-14 | P3 | ohne eigenen Zweig | Farben: Stadion „Konto“ samt Betrag 11, Beschriftung 30, Rahmen der Stufe 2; Jugend, Förderung 1; Werbung, Firmen-Info: Titel 7, Text 1, je mit Schatten 5. | **Umgesetzt** (`funde-verein`, #1593). Vorher: Aus dem Video geschätzt: Stadion 252 (auch „Konto“, sichtbar anders) und 240; Jugend 212; Firmen-Info 254 und 208 ohne Schatten. | immer | Stadion und Jugend: Original; Firmen-Info gelesen; nachgebildet (`abweichungen/r36_funde_verein.py`) |
| Z2-15 | P3 | ohne eigenen Zweig: Aufruf 0x0B908 in 0x350B6 | Das Meisterfoto bleibt stehen, bis eine Maustaste gedrückt wird. | **Umgesetzt** (`funde-verein`, #1593). Vorher: `SeasonEndTrophyScreen` schließt nach 150 Bildern (2,5 s) von selbst. | jeder Titel | Original gelesen, Remake nachgestellt; nachgebildet (`abweichungen/r36_funde_verein.py`) |
| Z2-16 | P3 | 0x3E091 0x3E098 | Stadion, Feld der Stufe: Rahmen (213 \| 208) bis (315 \| 218), Klick bei 212 < x < 316. | **Umgesetzt** (`funde-verein`, #1593). Vorher: `StadiumScreen.LevelBox`: x 212 bis 314, Rahmen und Klick ein Pixel zu weit links. | immer | Review `docs/reviews/2026-12-31-zweige-2.md` P3-1: beide |
| Z2-17 | P3 | 0x2E193 0x2E195 0x2E19A | Totale: Der Kontobalken beginnt bei −2.450.000 Drittel-DM. | `ClubStatisticsScreen.AccountBar`: −2.449.488. | höchstens ein Pixel, schmaler Bereich je Stufe | ebenda P3-2: beide |

## Zweifelsfälle („Eigenheit oder Fehler?“, Entscheidung Nutzer)

| Nr. | Zweige | Original | Remake | Vorschlag |
|---|---|---|---|---|
| Z2-10 | 0x3E11F 0x3E124 0x3E12A 0x3E229 0x3E22E 0x3E233 0x3E5B0 0x3E5B2 0x3E5B7 | **Stadionausbau mit negativem Konto:** Die Kontoprüfung vergleicht ohne Vorzeichen. Mit 1.000 DM ist das Kino (520.000 DM) gesperrt, mit −50.000 DM erscheinen die Kosten als bezahlbar, die Baufirma macht ein Angebot, und „Ja“ zieht ab. Wer im Minus ist, kann also unbegrenzt auf Kredit bauen. | **Marken gesetzt** (`funde-verein`, #1593): `FinanceModule.QuoteConstruction`, `StadiumScreen.Step` und `CostColor` als `[ABWEICHUNG]`; lehnt weiter ab. | Fehler des Originals: so lassen, `[ABWEICHUNG]` ergänzen. |
| Z2-07 | 0x337C3 0x337C9 0x337D0 0x337D8 0x337DE | **DEB-Pokalspiele nach dem Endspiel:** Das dritte Endspiel wird nicht mehr angezeigt, nur die ersten beiden Ergebnisse (ab x 197). Einzig bei Tageszähler 218 stehen alle drei da; diesen Stand gibt es im Menü nach heutigem Wissen nur nach dem Laden (`GameState.LoadQuirk`). | Alle drei Spiele, ab x 187. | Fehler des Originals (Daten nicht gezeigt): so lassen, `[ABWEICHUNG]` ergänzen. |

Beleg: beide am em.exe nachgebildet. Z2-10: 0x3D7F8 mit drei Kontoständen, Klick auf das Kino und auf das Stufenfeld; die Züge random(14, 18), random(0, 10), random(0, 2) und
die Frage 0x4C246 kommen bei 2.000.000 und bei −50.000 DM, bei 1.000 DM nicht. Im Remake mit −50.000 DM keine Frage. Z2-07: 0x34B76 mit dem dritten Endspiel (3:1), danach
0x32E23 mit Zähler 211, 217, 218, 219 und 232: nur bei 218 drei Ergebnisse.

**Entscheidung des Nutzers (31.12.2026):** Z2-07 und Z2-10 sind Fehler des Originals und werden nicht nachgebaut (`[ABWEICHUNG]`).

**Umgesetzt** (Spur `funde-tabellen`, #1592): Z2-02, Z2-03, Z2-04 (ohne Jugend), Z2-05, Z2-06, Z2-07 (Marke), Z2-17. Nachbildung: `tools/reverse-engineering/abweichungen/r36_tabellen.py`.
**Berichtigung zu Z2-03:** Den vollen gelben Balken zeigt nur die Liga. Das Original setzt beim Einstieg nur das Ligabyte auf 0xFF (0x29913–0x29938), die Pokalbytes bleiben 0
und ergeben keinen Balken; die Aussage oben stammt aus einem Aufbau mit 0xFF in allen Bytes.

## Widerlegte oder erledigte `[APPROX]`

- `ClubStatisticsScreen`: „kein Aufruf von 0x38:0x118, kehrt nach dem Zeichnen zurück“ ist falsch; 0x2E29B–0x2E2AF wartet auf die rechte Taste (Z2-04). Ebenso der Satz „Kein Warten“ in
  `docs/reverse-engineering.md` zu 0x2D5AE.
- `YouthScreen`: „Abbruchbedingung nicht gelesen“ – nur die rechte Taste, 0x3A861 (Z2-04).
- `EternalTableScreen`: „Schrittweite nicht gelesen“ – eine Zeile je Schritt, in drei Teilen (Z2-05).
- `FriendliesScreen`: Kurzmeldung (Z2-11). `StadiumScreen`: Flächen für Anzeigetafel und Sitzkomfort gibt es nicht (Z2-12).

## Nachstellen

Alle Nachbildungen laufen mit `tools/reverse-engineering/abweichungen/emu16.py` nach dem Muster von `b28_historie_balken.py`: Funktion aufrufen, 0x0C068 durch eine Liste von
Ereignissen ersetzen (DGROUP 0x5A16 = 1 links, 2 losgelassen, 3 rechts; Maus über den Zeiger DGROUP 0xC147, y dann x), die Zeichenaufrufe 0x0B6A5, 0x0B651, 0x0B620, 0x0B7B5 und 0x139C9
mitschreiben. Vorbereitung je Fund: Z2-02/Z2-03 DGROUP 0x3BD = 3 und Verlauf ab 0x965B + 0x18 (erste Saison 0xFF); Z2-06 0x31CD5(2, 0, 0, 3, 0, 0x20, 0) mit Klicks auf (60 | 54) und (60 | 140);
Z2-08 0x2FC2F(0, 20, 0) und 0x32E23(3, 60) mit DGROUP 0x7AE = 5; Z2-10 Konto 0x97EA in Drittel-DM.

## Grenzen

- Farben, Lagen und Texte ohne eigenen Zweig wurden nur verglichen, wo sie beim Lesen auffielen. Ein Bildvergleich je Bildschirm ersetzt diese Liste nicht.
- Der Dauerlauf (DGROUP 0x1DB, fünf Zweige hier) ist „bewusst anders“ eingeordnet, weil er nach Z-38 entfällt und bei `MainMenuScreen.Update` als `[ABWEICHUNG]` steht.
