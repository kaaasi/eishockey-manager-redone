# Wettbewerbe (Paket `wettbewerbe`)

Quellen: Disassembly von `em.exe` (Dateioffsets, DGROUP = Datei 0x16DD0), Videos „Die Oberfläche von EM“ (3:30–3:55,
13:08–13:20) und „MEISTER werden in 75 Minuten“ (Infoleisten 12:42–21:48).

Alle Pokalwettbewerbe melden sich über `ISeasonCompetition` in `SeasonModule.Competitions` an
(`Core/Wettbewerbe/Cups.GameState.cs`, aufgerufen aus `GameState.InitializeManagerSystems`). Seit Runde 21 (Spur `zufallsstrom`, Teil 4,
N3 = B) ziehen Auslosungen und Pokalspiele aus dem gemeinsamen Strom `GameState.Random` (vorher eigene Quelle `CupRandom`):
Europapokal 0x341AB(1, 0) beim Spielstart nach dem Poolaufbau (Datei 0x298B1), zum Saisonwechsel Datei 0x565FF; DEB-Pokal
0x341AB(0, 0) beim Spielstart zwischen 0x057E3 und 0x494EF (Datei 0x43A8C), zum Saisonwechsel Datei 0x56609. Die Auslosungen
prüfen den Spielmodus nicht – ohne angemeldeten Wettbewerb zieht das Remake dieselben Würfe in ein verworfenes Objekt.
`[APPROX]` Länderreihenfolge der WM: beim Spielstart aus dem Zustand des Stroms abgeleitet (0x35EDD läuft vor der
Spielvorbereitung, Datei 0x43A17). `[ORIGINAL]` Zum Saisonwechsel am 29. April (Datei 0x5644E, 40 Würfe aus dem Strom, auch
ohne WM; Spur national Teil 2, A825), übernommen beim Saisonstart der WM (`WorldCup.NextOrder`).
Heimspiele gehen über die gemeinsame Spielabrechnung `SettleHomeMatch` (genau einmal je ausgetragenem Spiel).

## DEB-Pokal (`Core/Wettbewerbe/CupsDeb.cs`, `Core/Wettbewerbe/Cups.cs`)

| Regel | Beleg |
|---|---|
| 32 Vereine, Runden mit 32, 16, 8, 4, 2 Vereinen | DGROUP 0x3B1 = `32 16 8 4 2 1` |
| 15 Termine = 5 Runden × 3 (22.9. … 7.4.) | Kalender DGROUP 0x829 |
| Auslosung: zuerst die Vereine aller Manager auf zufällige Plätze 0–31, dann jeden freien Platz mit einem zufälligen Ligaverein (Datenbank 0–35, DGROUP 0x7CB = 35), ohne Doppelte | Datei 0x341AB |
| Paarung = Plätze 2k (links) und 2k+1 (rechts) | 0x33E5E (Anzeige), 0x44D75 (Gegnersuche) |
| Heimrecht: Steht rechts ein Oberligist gegen einen höherklassigen Verein oder ein Zweitligist gegen einen Bundesligisten, tauschen beide die Plätze (nach der Anzeige) | 0x347EF, Spielklasse 0x34FD5 (1 / 2 / 4) |
| Bis zu drei Spiele, wer zuerst zwei gewinnt; drittes Spiel nur bei 1:1 (Markierung 100) | 0x34B76 |
| Nach jedem Spiel tauschen die Vereine die Plätze: Spiele 1 und 3 beim linken, Spiel 2 beim rechten Verein | 0x34B76 (Tausch bei Spiel 0 und 1); Video 1994: 22.9. Heim, 24.9. Auswärts gegen SB Rosenheim |
| Nach dem dritten Termin: Sieger auf Platz 2k, nächste Runde = Sieger der Reihe nach, dann 20 zufällige Vertauschungen | 0x3489D, 0x3494B |
| Pokalsieger nach dem dritten Endspieltermin (Titel „DEB Pokalsieger“, Meisterfoto – im Video 1995: ESV Kaufbeuren nach dem Deutschen Meister) | 0x34ED0, Karriere 17:37 |
| Rundennamen „Erste Runde“, „Achtelfinale“, „Viertelfinale“, „Halbfinale“, „Endspiel“ | DGROUP 0x2576 |
| `[ORIGINAL]` Unentschieden: Endstand mit Marke + 30 wie im Original – schneller Weg ein Wurf random(0, 2) je Seite mit zwei Marken, stehender Gleichstand für den Heimverein (0x32B9D, 0x3775D, 0x34C76; #925 (b), Spur re-reste Teil 2); die ersten beiden gerechneten Paarungen eines Termins mit offener Paarung dahinter würfeln auch ungleich bis ungleich mit einer Marke (RR-01, `MatchEngine.DebCupExtraRoll`), Minutenweg Verlängerung und Penaltyschießen (Gleichstand + Treffer 2 … 5); Marken 0/1/2 in `CupTie.Marks`, ein bzw. zwei Punkte in der Übersicht (`CupMatch`, Spur wettbewerbe-spiel Teil 1) | 0x376F0–0x377A3, 0x39770–0x397B3, 0x38402, 0x338AB |

### Bildschirm „DEB-Pokal Auslosung“ (`UI/Screens/Competitions/DebCupDrawScreen.cs`)

| Element | Wert | Beleg |
|---|---|---|
| Fenster | 13 × 12 Rahmenteile ab (3 \| 3) = Rect(3, 3, 312, 228) | 0x902:0x335 mit Flag 2 |
| Titel | Bold, zentriert zwischen x = 0 und 321, Grundlinie 26, Farbe 7, Schatten 1 | 0x33C24 |
| Plätze | x = 37 / 164 (DGROUP 0x4DD0), y = 128 − (n/2 · 11)/2 + 11 · Zeile, Streifen kb\25 (120 × 10) | 0x33C92 |
| Namen | Mini, zentriert im Streifen (x 2 … 119), Grundlinie +7, Schatten schwarz, „(1)“–„(3)“ | 0x33E5E |
| Farben | Spielklasse 1/2/3 = 9/10/11 (DGROUP 0x4E17), Manager-Verein 24 | 0x33F22 |
| Hinweis | „TASTE DRÜCKEN“ zentriert zwischen 90 und 237, Grundlinie 221, erst nach der letzten Kugel | 0x34160 |

Textaufruf 0x902:0x885 = (Ziel, Text, x1, x2, Grundlinie, Farbe, Schattenfarbe); Grundlinie = unterste Zeile der
Großbuchstaben (`CompetitionWidgets.Top`).

Pixelvergleich (`emtool screens gamedata ~/work/screens wettbewerbe`, Bild `02_debpokal_video_3_55` mit der Ziehung
aus dem Video gegen `oberflaeche_0355`, eigenes Bild um (−0,25 | +0,5) verschoben und weichgezeichnet, Person und
Mauszeiger ausgeblendet): mittlere Abweichung 8,5 Grauwerte, 3,7 % der Pixel über 40 – nur Kanten der Schrift.
Leere Ziehung (`03_debpokal_leer`) gegen `oberflaeche_0345` ohne Dialog: 9,4 / 2,2 %.

### Live-Auslosung im Spielablauf (`UI/Screens/Competitions/DebCupDrawLive.cs`, Spur `debpokal-auslosung`)

| Regel | Beleg |
|---|---|
| Die Anzeige 0x33B83 gehört zur Auslosung selbst und läuft vor dem Ziehen: erste Runde 0x341AB beim Spielstart (Aufruf 0x43A8C; Video 3:40 direkt nach „Los jetzt!“) und beim Saisonwechsel (0x56609, zwischen WM-Gruppen 0x5644E und Bestenliste 0x56647); Runden 2–5 in 0x3489D nach dem dritten Termin der vorigen Runde (Aufruf 0x34F64) | Datei 0x341AB/0x3420A, 0x3489D/0x348D1 |
| Keine Anzeige ohne DEB-Pokal (Modus „nur Weltkugel“ DGROUP 0xD0B9 = 1, DEB-Pokal aus DGROUP 0x227 = 0) | 0x33BAB |
| Fenster mit leeren Streifen für alle Plätze, dann Frage „An Alle:“ – „Sind Ihre Nerven stark genug, / um die DEB-Pokal-Auslosung / live zu verfolgen ?“, Knöpfe „Aber klar“ / „Kein Gedanke“ | 0x33D67 (Texte DGROUP 0x12F1, 0x12F5, 0x1329, 0x132D, 0x1331); Video 3:40–3:46 |
| „Kein Gedanke“: Fenster zu, keine Übersicht; „Aber klar“: Plätze in zufälliger Reihenfolge einzeln aufdecken, „TASTE DRÜCKEN“, danach „DEB-Pokalspiele“ | 0x33DB1, 0x340C7 (0x34141, 0x34188 → 0x32E23); 0x34521, 0x349E3; Video 3:50–4:00 |
| Weniger als vier Plätze (Endspiel): kein Fenster, keine Frage, nur die Übersicht | 0x33BC3 → 0x33E54 |
| Im Durchlauf ohne Halt (DGROUP 0x1DB) entfällt die Frage – gibt es im Remake nicht | 0x33D60 |
| Aufdeckreihenfolge aus dem gemeinsamen Strom: je Platz `random(0, n − 1)`, bis ein verdeckter Platz kommt. Die Paarungen sind mit und ohne Anzeige gleich, die Züge danach nicht. `[APPROX]` Zeitpunkt: im Original direkt nach dem Ziehen, hier mit „Aber klar“ (`CompetitionModule.OnDebCupDrawLive`) | 0x3452C, 0x34A20 |
| `[APPROX]` Pausen von 13 BIOS-Takten als je 43 Bilder (Bewegung dazwischen `[ORIGINAL]`: der Streifen gleitet in 10 Bildern nach unten weg); Klick deckt nach dem laufenden Platz je Bild einen auf, rechte Taste und Tasten ebenso; Enter = „Aber klar“ (keine Leertaste, #205), Escape/rechte Maustaste = „Kein Gedanke“ | – |
| Im Endspiel zieht das Original die Aufdeckreihenfolge ebenfalls (DGROUP 0xE068 = 1), zeigt aber keinen Platz: Die Aufdeckfunktion 0x33E5E kehrt bei weniger als vier Plätzen sofort zurück. Hier ebenso (`CupDrawStep.Reveal`), danach nur die Übersicht | 0x349E3, 0x33E86 |

Fragefenster vermessen am Video (`emtool screens gamedata <ziel> debpokal-auslosung`, Bild `01_frage_spielstart` gegen
`oberflaeche_0346`): Rahmen orange x 77–240, y 109–181 wie im Video; „?“-Felder, Überschrift, Zeilen und Knöpfe beste
Verschiebung (0 | 0); mittlere Abweichung im Kasten 12,7 Grauwerte, 8,4 % der Pixel über 40 (Schriftkanten der Zeilen).
Seit Runde 6 auch gegen die neuen Reihen vermessen (Frage `folge01_00217`, `duell_s2a_02651`; aufgedeckt
`eisbaeren_f30_01719`, `eisbaeren_f52_03358`) und „DEB-Pokalspiele“ (`folge13_02545`, `duell_s2a_01217`, `duell_s6a_03100`,
`eisbaeren_f60_02758`) – Kennzahlen und zwei Befunde (Rundenname, Großschrift) im Abschnitt
[Pixelvergleich Runde 6](#pixelvergleich-runde-6-spur-pixel-wettbewerbe).

## Europapokal (`Core/Wettbewerbe/CupsEurope.cs`, `Core/Wettbewerbe/CupsGroup.cs`)

| Regel | Beleg |
|---|---|
| Acht Plätze aus den Europapokal-Gegnern (Datenbank 64–149) ohne Doppelte; Gegner mit Stärke unter 70 nur zu einem Viertel angenommen | 0x341AB (Wettbewerb 1) |
| Deutsche Teilnehmer: Deutscher Meister (zu Spielbeginn Verein 2) und Titelverteidiger, wenn deutsch (zu Spielbeginn 64 = kein deutscher Verein); jeder ersetzt einen zufälligen Platz eines ausländischen Gegners | 0x346D5, 0x43A12, DGROUP 0x388 |
| Gruppe 1 = Plätze 0–3, Gruppe 2 = 4–7; Endrunde = Erster und Zweiter von Gruppe 1, dann von Gruppe 2 | 0x30427 |
| Spielplan Vierergruppe „abcd / dabc / acbd“ (Sechsergruppe „abcdef / dafcbe / afcebd / cafbed / eabcdf“) | DGROUP 0x474 ff., 0x450 ff.; Video 13:11 |
| Gespielt in jedem Modus mit Vereinssaison, auch „nur Fahne“: Der Tageslauf fragt am Europapokaltag (Ereignis 0x20) den Modus nicht ab | Datei 0x55053–0x5505D (`r35_ablauf.py`); Video `folge04_01241`/`01243` mit gesperrter WM |
| `[ABWEICHUNG]` Wählt ein Manager beim Spielstart die Düsseldorfer EG (Meister) oder den EV Landshut (DEB-Pokalsieger), behält der Verein Titel und Europapokalplatz; im Original bleiben sie am Vereinsplatz und gehen an den verdrängten Verein | 0x36169 mit Schalter 0x80, Datei 0x3624D |
| Termine 0–5 Gruppen, 6–11 Endrunde; Sieger nach Termin 11, Meisterfoto nur für einen deutschen Sieger | 0x3139F; Karriere 29:41 |
| `[APPROX]` Rückrunde mit getauschtem Heimrecht; Tabelle nach 0x30852 (`CupGroup.Standings`, Spur tabellen-original-2); Gruppenspiele mit Unentschieden | – |

### Bildschirm „Europacup Gruppe 1/2 / Endrunde“ (`UI/Screens/Competitions/EuropeanCupScreen.cs`)

Funktion 0x31CD5: Fenster 13 × 10 Teile ab (4 | 3), Pokale kb\36 bei (13 | 7) und (286 | 7), Titel Bold Grundlinie 23,
Paarungen Mini ab Grundlinie 54 (26 je Runde, 6 je Paarung; Heim x = 25 Farbe 30, „-“ x = 120, Gast x = 137 Farbe 1),
Termine x = 230 / 276, Tabelle Flow ab Grundlinie 135 (10 je Platz), Knöpfe (79 | 196) und (193 | 196).
Zahlen mit Mindestbreite füllen fehlende Stellen mit der Breite der Ziffer 0 auf (`CompetitionWidgets.Number`).

Pixelvergleich `emtool screens gamedata ~/work/screens europapokal`, Bild `00_gruppe1_video_13_11` gegen
`oberflaeche_1311` (Person und Mauszeiger maskiert): mittlere Abweichung 7,2, 1,9 % der Pixel über 40.

Ergebnisse gespielter Begegnungen seit Runde 6 an `folge04_01241`–`01247`, `eisbaeren_f51_03346`, `eisbaeren_f58_01323`
vermessen: „links:rechts“ wie die Paarung (auch das Rückspiel), zweistellig; Termine nur, solange in der Gruppe noch nicht
gespielt wurde (Abschnitt [Pixelvergleich Runde 6](#pixelvergleich-runde-6-spur-pixel-wettbewerbe)).

## Weltmeisterschaft (`Core/Nationalmannschaft/CupsWorld.cs`)

| Regel | Beleg |
|---|---|
| Zwölf Nationalteams (Datenbank 52–63), zwei Gruppen à sechs, jeder gegen jeden an den Terminen 1–5 (14.–22.4.) | 0x30427 (Wettbewerb 0), Spielplan DGROUP 0x450 ff. |
| Viertelfinale nach Termin 5: A1–B4, A2–B3, A3–B2, A4–B1 (Gruppe 1 mit Heimrecht) | 0x30F8B |
| Weiterverteilung nach jedem K.-o.-Termin (Sieger vorn) nach DGROUP 0x12C: Termin 7 Halbfinale + „SPIELE 5.-8.“, Termin 8 „ENDSPIEL“, „SPIEL UM 3./5./7.PL.“ | 0x31152, Texte DGROUP 0x1D2A ff. |
| Weltmeister = Sieger des Endspiels; Meisterfoto „Weltmeister“ für jedes Land | 0x3136F, 0x31378 |
| Spielwerte der Nationalteams: Tabelle DGROUP 0x4C4E (je Land Kondition Abwehr, Technik Abwehr, Kondition Sturm, Technik Sturm, je −2) | Lader 0x2EFDE; Video „Stärken Länderteams – Gesamt“ 13:18 (Spalten Kondition/Technik = Mittel aus Abwehr und Sturm) |
| Gruppeneinteilung: Plätze 1–6 / 7–12 der Länderreihenfolge; beim Spielstart und zu jeder Saison 20 Tausche zweier Plätze random(52, 63), die Tausche wirken fort (`WorldCup.Mix`, `WorldCup.Order`) | 0x35EDD, Aufrufe 0x43A17 / 0x5644E |
| Ohne menschlichen Bundestrainer werden die Werte Deutschlands an den Tagen mit Markierung 255 (13. und 29. April) neu ausgewürfelt: Kondition random(84, 94), Technik random(79, 89), Form random(45, 55) – die WM spielt Deutschland also nie mit den Startwerten (`NationalModule.NationalRatings`) | 0x554CF |
| Spielstärke: keine eigene Formel – Vereinsfelder des Landes in 0x368B1/0x977F (Kondition/Technik je Teil aus 0x4C4E − 2, Form/Tagesform des Vereinsplatzes); `docs/spielberechnung.md` §20 (Runde 11, wettbewerbe-spiel Teil 3). `[APPROX]` Plätze 9–12 nach Gruppenplatz (K.-o.-Unentschieden seit Runde 11 nach dem Original: Endstand random(0, 2) je Seite mit Marke, `WorldCup.MarksOf`) | – |

### Bildschirm WM „Gruppe 1/2“ (`UI/Screens/Competitions/WorldCupScreen.cs`)

Funktion 0x2F5B6: Fenster 12 × 12 Teile ab (16 | 2), Titel Bold Grundlinie 21, Linie (27 … 292 | 24), Zeilen ab Grundlinie 57
im Abstand 28 (Farbe 7/30 im Wechsel), „n.“ Bold x = 25, 44 × „-“ Flow (Grundlinie + 7), rote Doppellinie unter Platz 4,
Flagge = Logo des Nationalteams bei (48 | y − 18) bzw. (104 | y − 18), Punkte und Tore Bold x = 170. Angemeldet unter
Paarungen → WM und Tabellen → Tabelle WM.

Pixelvergleich `emtool screens gamedata ~/work/screens wm`, Bild `00_gruppe1_video_13_13` gegen `oberflaeche_1313`:
mittlere Abweichung 13,1, 9,3 % der Pixel über 40 – an den kontrastreichen Flaggenkanten (Videounschärfe); Zahlen,
Ränge und Linien liegen pixelgenau.

K.-o.-Ansicht seit Runde 6 nach dem Original: eigener Bildschirm „WM-Endrundenspiele“ (`WorldCupKnockoutScreen`, dieselbe
Funktion wie „DEB-Pokalspiele“ mit Wettbewerb 3), vermessen an `eisbaeren_f35_00646` und `eisbaeren_f44_01330` (Abschnitt
[Pixelvergleich Runde 6](#pixelvergleich-runde-6-spur-pixel-wettbewerbe)). **Offen:** WM-Statistik wartet auf `livespiel`.

## Begegnungstabelle aller Wettbewerbe (Spur `wettbewerbe-spiel`, Teil 2; A111, #344)

Infoleiste (zweite Zeile) und Gegner-Fenster lesen eine Tabelle (`Core/Wettbewerbe/MeetingHistory.cs`, DGROUP 0xAB7B, Schreiber 0x4F5A8).
Eingetragen wird nur aus der Ergebniseintragung em.exe 0x50283, und zwar für jedes Spiel, das sie bekommt:

| Wettbewerb | Aufruf (Datei) | Remake |
|---|---|---|
| Liga, Code 7 | 0x50B45 | `GameState.PlayNextMatchDay` |
| DEB-Pokal, Code 6 | 0x34C5C in 0x34B76 | `DebCup.PlayDay` (neu) |
| Play-offs, Code 1 | 0x3165B in 0x315E9 (nur gespielte Spiele, < 100) | `CompetitionModule.RecordMeetings` – Aufruf im Play-off-Tag (`SeasonFlow.cs`) setzt die Integration |
| Aufstiegsrunden | 0x30942 in 0x30852, Wettbewerb 1 | wie Play-offs |
| WM-Gruppe, Code 8 / WM-Endrunde, Code 10 | 0x30942 (Wettbewerb 0) / 0x3108B in 0x30E7B | `EnterNationalResult` → `RecordMeeting` |
| Freundschaftsspiel, Code 0xD | 0x303BA | `EnterNationalResult` → `RecordMeeting` |
| Europapokal (Gruppen, Endrunde) | – (0x30852 ruft 0x50283 nur bei Wettbewerb < 2, Datei 0x3091C) | nicht eingetragen |

- Pokal-, Play-off- und WM-Endrunden-Ergebnisse gehen als Endstand **ohne Marken** ein (je − 30 im Heimbyte, solange > 29:
  Datei 0x34C06–0x34C2A, 0x31622–0x31631, 0x31052–0x31061). Im Remake ist das `KnockoutMatch.HomeGoals/AwayGoals`.
- Tabelle des Managers: Heimverein mit Manager (Vereinsfeld +0x16) → Seite 0, Gast → Seite 1. Das Land DGROUP 0x6AC schreibt
  in die Tabelle von Manager 0 (Datei 0x502B4–0x502C8), **auch ohne Bundestrainer**; 0x6AC ist Deutschland (einziger
  Schreiber: WM-Auslosung Datei 0x35FAC, im Remake ohne Indextausch). Vorher verlangte der Zweig einen ernannten
  Bundestrainer und Länderspiele hatten einen eigenen Schreibweg (#344).
- Nur die Begegnungstabelle: Tabellenfelder, Serien und Tagesform schreibt 0x50283 weiter nur bei Code 7/8 (Datei 0x5030D).
  Pokal-, Play-off- und Aufstiegsrundenspiele (Code 6 bzw. 1, Datei 0x35E7C, 0x31AB7) ändern die Serien also nicht; das
  Remake ruft `CountSeries` entsprechend nur aus Liga und WM-Gruppe (R11A-01, Runde 12, `SeriesSkaterRecountTests`).
- Play-offs nach Penaltyschießen: Endstand mit den Treffern (0x39770–0x397B3, kopiert nach DGROUP 0xCCB2 an Datei 0x31B0E–0x31B4D), so auch
  auf „Play-Off Spiele“ und in der Begegnungstabelle (0x315E9 → 0x50283). Stände aus 0.91 enthalten noch den Gleichstand mit Sieger; die
  Treffer sind dort nicht gespeichert, alte Ergebnisse bleiben deshalb, wie sie sind (kein Umstellungsschritt).

## Stärken (`Core/Statistik/StatisticsStrength.cs`, `UI/Screens/Statistics/StrengthScreen.cs`)

Funktion 0x51206 (Hauptmenü → Stärken → 1. Liga, 2. Liga, Oberliga, Länderteams):

| Regel | Beleg |
|---|---|
| Spalten Kondition, Technik, Form, Mittel; „Gesamt“ = Mittel aus Abwehr und Sturm, „Abwehr“/„Sturm“ = Einzelwert; jede Spalte auf 0–99 begrenzt; Mittel = (K + T + F) / 3 der ungerundeten Summen | 0x5167F ff., Begrenzung 0x120:0x52; Video 13:18 (Russland 99 99 51 → 85) |
| Sortierung absteigend nach K + T + F der Ansicht | 0x5151D |
| Fenster 10 × 12 Teile ab (30 \| 5), Füllfläche (36 \| 9) … (262 \| 211) Farbe 4 (übermalt die Kopfzeile), Titel Flow zentriert 61 … 248, Grundlinie 19, Farbe 10, Schatten 28, Linie y = 25 | 0x5127C ff. |
| Zeilen ab Grundlinie 34 im Abstand 15, Name x = 45, Werte ab x = 142 (je Zahl + zwölf Leerzeichen), Farbe 30 / Manager 24, Trennlinie y = 43 + 15 n | 0x515B0 ff. |
| Smiley (240 \| 36 + 15 n), Trendbalken von x = 250 bis 204 + Vereinsfeld 0x17, Farbe 12/24/18 | 0x518AB ff. |
| Knöpfe „Gesamt“, „Abwehr“, „Sturm“ bei x = 43 + 80 i, y = 212 | 0x51289 |
| `[APPROX]` Ligavereine: Werte aus der Aufstellung (Verteidiger = Abwehr, Stürmer = Sturm), weil das Remake keine Teamwerte führt; Form = Mittel der Spielerform; Trendbalken aus der Form; Smiley immer gelb (Wertverlauf nicht geführt) | – |

Pixelvergleich `emtool screens gamedata ~/work/screens staerken` (Smiley/Balken und Werte der Ligavereine maskiert, weil
zufallsabhängig): Länderteams gegen `oberflaeche_1318` mittlere Abweichung 8,8, 3,8 % > 40; Oberliga gegen `oberflaeche_1336`
9,5, 4,8 % > 40. Kondition und Technik der Länderteams stimmen mit dem Video überein.

## Statistiken über Saisons (`Core/Statistik/StatisticsHistory.cs`)

Fortgeschrieben genau einmal je Saison am 29. April (Anschluss in `GameState.Integration.cs`, vor der Titelvergabe).

| Regel | Beleg |
|---|---|
| Ewige Tabelle je Saison: Ligaplatz p (0-basiert) → 12 − p, dazu 40 (Bundesliga) bzw. 20 (2. Liga); ohne Liga 0; Meister +15, als Bundesligist +10; Erster einer unteren Liga +3; DEB-Pokalsieger +25; Europacupsieger +40 | 0x5667A; Video 16:38 (Berliner SC 5, Mannheim 52, Düsseldorf 116 nach einer Saison) |
| `[ABWEICHUNG]` Modus „nur Weltkugel“: Ohne gespielte Liga bleibt die Ewige Tabelle stehen. Das Original gibt jede Saison Punkte nach Platzfeld 0 und den stehenden Titelträgern einen weiteren Titel | 0x5667A ohne Prüfung des Modus; TAG06 → TAG07; Vergleichsschalter `StatisticsModule.OriginalEternalTable` |
| Titelzähler Meister, DEB-Pokal, Europapokal je Verein | 0x2E730 (Vereinsstruktur 0x82A3 + 80 · Verein) |
| Ewige Bilanz des Managers: Punkte, Tore, Siege, Niederlagen, Unentschieden aus den Ligaspielen, zu Hause/auswärts | Managerstruktur 0x9796 ff.; Video 16:38 (44 Spiele nach einer Saison) |
| Verlauf (Kachel „Verein“): je Saison Liga (Platz bzw. Play-Off-Aus 0x33–0x35 bzw. Meister 0x80), DEB-Pokal-Runde/SIEGER, Europacup Gruppe/Endrunde/SIEGER/Nicht im Wettbewerb | 0x2C099, 0x2C9D6 |
| 42 Vereine in der Ewigen Tabelle (Strukturindex 0–41, A197); die Plätze 42–47 fehlen | `archiv/analyse/re-saisonwechsel.md` §3, DOSBox-Beleg; `Core/Statistik/StatisticsHistory.cs` |

### Bildschirme

- **„Ewige Tabelle“** (Statistiken → Früher, `UI/Screens/Statistics/EternalTableScreen.cs`): Funktion 0x2E356.
  Fenster (50 \| 23) 9 × 6 und (50 \| 154) 9 × 4, Pokale kb\36, Pfeile kb\4 (20 \| 0) bei (165 \| 30), Liste über Zwischenbild
  (Zeile 6 + 6 n) mit Ausschnitt nach (57 \| 58), unten Bilanz des Managers am Zug. Pixelvergleich gegen `oberflaeche_1638`
  (Listen- und Wertebereiche maskiert): mittlere Abweichung 7,2, 1,2 % > 40.
- **Verlauf** (Statistiken → Verein, `HistoryScreen.cs`): Funktion 0x2C1EE. Drei Diagrammfenster mit Achsen (Farbe 6) und Textfeld; rote
  Markierung der angezeigten Saison (Farbe 16). Pixelvergleich gegen `oberflaeche_1652` (Text maskiert): 5,9, 1,1 % > 40.
  `[APPROX]` Balkenhöhen und -farbe.

„Spieler“, „Fairplay“ und „Totale“ (Serien) sind umgesetzt (Abschnitte der Spuren `statistiken` und `statistiken-verein` unten);
„WM-Statistik“ gehört zur Spur `nationalteam`. Nur die Über-/Unterzahl-Zähler im Bildschirm „Totale“ warten noch auf den
Anschluss in der Minutenrechnung (Spur `spielstaerke-manager`).

## Statistiken Spieler und Fairplay, Einzelprämien (Spur `statistiken`, Runde 8)

Umsetzung: `Core/Statistik/StatisticsPlayers.cs` (Ranglisten), `Core/Statistik/StatisticsClub.cs` (Strafminuten, Fair-Play-Tabelle,
Einzelprämien), `UI/Screens/Statistics/PlayerStatisticsScreen.cs`, `FairplayScreen.cs`; Ablauf `statistiken` in
`Tools/Scenarios/Statistiken.cs`. Belege im Einzelnen in `docs/reverse-engineering.md`, Abschnitt „Statistiken“.

| Regel | Fundstelle |
|---|---|
| Menü Statistiken: Sprungtabelle cs:0x2927 der Hauptmenüschleife – 0x2D5AE **Totale** (Serien: „!Serien“, „(noch keine...)“, Zuschauerschnitt 0x2DB79 – nicht 0x4D385), 0x2E356 **Früher** (Ewige Tabelle), 0x2C1EE **Verein** (Verlauf), 0x25E30(0) **Spieler**, 0x2A1E0(1) **Fairplay**, 0x3ADE1 (WM-Statistik); Kachelfolge im DOSBox-Lauf `statistik-kacheln` bestätigt (`analyse/dosbox-belege-1194-1195.md`) | Datei 0x457E1–0x45821 |
| Rangliste: Torhüter ab 400 Minuten nach −(Gegentore · 6000 / Minuten), Feldspieler nach Toren, Vorlagen oder beiden; Austauschsortierung, bei Gleichstand weniger Spiele vorn | 0x25F4E–0x26145 |
| Aufnahme: nur Vereine der Liga des Managers; Feldspieler ab 2 Scorerpunkten, Torhüter ab 399 Minuten; höchstens 12 Feldspieler und 3 Torhüter; Ansicht „Manager“ blendet andere Vereine aus, der Platz bleibt | 0x26365–0x26994 |
| Strafminuten je Verein nur am Ligaspieltag (Code 7), Rücksetzen nach den Prämien | 0x35967, 0x5647A |
| Fair-Play-Tabelle: zwölf Vereine der Liga aufsteigend nach Strafminuten, „PRO SPIEL“ = Minuten · 100 / Spiele | 0x2A1E0–0x2A5BD |
| Einzelprämien je 100.000 DM (300.000 Drittel): bester Torhüter (Symbol 12), Topscorer (3), Fair-Play-Erster (13) der eigenen Liga; Kennungen am 29. April je Manager | 0x5576E, 0x27184–0x2725D |
| `[APPROX]` Spielerpool: alle Kaderspieler der Liga statt der 199 Poolspieler des Originals (Reihenfolge nur bei völligem Gleichstand wirksam) | – |
| Knöpfe gedrückt nur beim Halten der Maustaste (0x4BEBD), nie für die gewählte Ansicht; Ansichtsknöpfe „LIGA“/„MANAGER“ (DGROUP 0x974/0x978), Text Mini Farbe 29, Schatten 1, Grundlinie y + 7 (Spur `statistiken-verein`, am Video bestätigt) | 0x4C154–0x4C188 |
| Klick auf einen Spieler, der im Kader eines Managers steht, öffnet das Spielerdaten-Fenster für diesen Manager (Spur `statistiken-verein`) | 0x26B13–0x26BF5 |

Pixelvergleich und Bildschirm „Totale“ (Serien): Abschnitt der Spur `statistiken-verein` unten.

## Statistik Serien (Kachel „Totale“), Pixelvergleich der Statistik-Bildschirme (Spur `statistiken-verein`, Runde 8, Welle 3)

Umsetzung: `Core/Statistik/StatisticsClub.cs` (Serien, Rekorde, Über-/Unterzahl, Torquoten, Benötigter Schnitt, Schulden),
`UI/Screens/Statistics/ClubStatisticsScreen.cs`; Ablauf `statistiken-verein` in `Tools/Scenarios/StatistikenVerein.cs`.
Belege im Einzelnen in `docs/reverse-engineering.md`, Abschnitt „Statistik Verein“.

| Regel | Fundstelle |
|---|---|
| Laufende Serien je Verein (GEWONNEN … OHNE TORERFOLG, Spalten G/H/A) aus jedem Ligaergebnis; sie laufen über das Saisonende weiter | 0x50443–0x50AB4 (in 0x50283) |
| Rekordserien je Manager: nach jedem Ligaspieltag das Maximum aus Rekord und laufender Serie des eigenen Vereins | 0x50CDB–0x50D65 (in 0x50B45) |
| TORE/SPIEL, GEGENTORE/SPIEL: Ligatabelle der Saison, Tore · 10 / Spiele, Anzeige „E.Z“ | 0x2ECA0 |
| Über-/Unterzahl: Tore je Lage beim Treffer, Zahl der Über-/Unterzahlspiele beim Strafwurf, Erfolg in %; Saisonwechsel 0 | 0xAA2C–0xAAEF, 0x35A84–0x35B18, 0x2D9D9–0x2DB22, 0x5588E |
| Zuschauer: Schnitt, BENÖTIGTER SCHNITT = (Ausgaben − Einnahmen) · 12 / 23 / Eintritt, Rekord/Minuskulisse mit Gegner; Balken der Heimspiele um k = Benötigter Schnitt / 1000 | 0x2DB30–0x2DDA1, 0x3EB30, 0x2DFD2–0x2E162 |
| Finanzen: Kontostand, Schulden gesamt (0x57768 Modus 0), Balken je Pixel mit Schwellen 70.000 bzw. 25.000 Drittel-DM | 0x2E162–0x2E286 |
| Einnahmen/Ausgaben je Monat (0x3E657(1), 0x3E811(1, 1)) mit Mindestbreite 8 | 0x2DDA9–0x2DE43 |
| Farbverlauf: 13 Paletteneinträge Grün → Rot nur für diesen Bildschirm | 0x2D666–0x2D6C0 |
| Über-/Unterzahl: Die Minutenrechnung zählt die sechs Zähler je Manager (`MatchEngine.PowerPlay.cs`: `CountPowerPlayStart`, Tore in Über-/Unterzahl; `Manager.PowerPlayCounts`, `PowerPlayCountersTests`); „ÜBERZAHL ERFOLG“ ohne Überzahl 0 %, „UNTERZAHL ERFOLG“ ohne Unterzahl 100 % (Bildschirm `ClubStatisticsScreen`, `ClubStatisticsPowerplayScreenTests`; R27-D5, #1075) | 0x2D9D9–0x2DB22, 0x35A84–0x35B18 |
| `[APPROX]` Benötigter Schnitt aus den Monatswerten in DM · 3 statt der Drittel-DM des Originals; Schulden je Partner im Remake verrechnet | – |
| `[APPROX]` Klick oder Taste schließt (das Original kehrt nach dem Zeichnen ins Menü zurück) | – |

**Pixelvergleich** (eigenes Bild um (−0,25 \| +0,5) verschoben und weichgezeichnet, Graustufen, Werte mit anderem
Spielstand maskiert; Ablauf `statistiken-verein`):

| Bildschirm | Vorlage | Maske | mittlere Abweichung | > 40 |
|---|---|---|---:|---:|
| Verein (Spielbeginn) | `folge01_00522` | 6,5 % (Werte rechts, Kontobalken, Monatswerte) | 8,5 | 4,1 % |
| Verein (nach drei Spieltagen) | `folge01_01022` | 34,8 % (alle Werte und Balken) | 9,2 | 4,3 % |
| Spieler | `folge17_01752` | 40,4 % (Listenzeilen) | 5,0 | 0,8 % |
| Spieler | `folge15_01007` | 40,0 % (Listenzeilen, Mauszeiger) | 6,5 | 1,2 % |
| Fairplay | `folge15_01001` | 32,4 % (Listenzeilen) | 5,4 | 0,8 % |

Die Abweichungen liegen an Schriftkanten. Zeilenlagen der Fair-Play-Tabelle stimmen pixelgenau (Grundlinien 55 + 8 n).
In `folge01_01022` zeigt das Video die Balken in der Standardpalette (ohne Farbverlauf), in `folge01_00522` mit
Farbverlauf; das Remake setzt den Verlauf wie der Code (0x2D666) immer.

## Bundestrainer: WM-Kader und „WM Vorbereitung“ (`Core/CupsNational*.cs`)

Freundschaftsspiele gibt es im Original nur für den **Bundestrainer** – im Spielmodus „nur Weltkugel“ und im Modus 4,
wenn ein Manager ernannt wurde (Abschnitt „Bundestrainer im Modus 4“ unten).

**Spielmodus** (Spielvorbereitung, Datei 0x28506/0x2985C): zwei Knöpfe aus kb\1 (57 × 13, Quelle x = 113), links die
deutsche Fahne (Bit 0, y = 76/89), rechts die Weltkugel (Bit 1, y = 102/115), Vorgabe beide an. Daraus DGROUP 0xD0B9:
nur Fahne → 2 (Liga, DEB-Pokal und Europapokal, keine WM), beide → 4, **nur Weltkugel → 1**. Im Modus 1 wird keine Liga
gespielt (z. B. Datei 0x4C759, 0x5D4F6): Der Tageszähler springt bis zum Ereignis 0x10, Manager 0 wird Bundestrainer
(DGROUP 0xD0BA, Datei 0x54D19/0x55809) und bekommt am Saisonende-Abschnitt die Nation DGROUP 0x6AC samt Etat
(DGROUP 0xA055 += 0x29C, Datei 0x554A6). Umgesetzt mit der Spur `wettbewerbe-weltkugel` (Abschnitt unten).

**Ablauf als Bundestrainer:** Der Nationalteam-Zug läuft als „Manager 5“ (DGROUP 0xA70E = 5) mit eigenem Kader,
eigenem Kontostand (DGROUP 0xA055, anfangs 0) und eigener Freischaltung der Kacheln (DGROUP 0x5159 + 42, Datei 0x44FBD):
Mannschaft → Aufstellung, Taktik, „Transfer“ = **„Spieler in WM-Kader“** (Stub 0xF8:0x5C, Datei 0x457C0) und
„Training“ = **„WM Vorbereitung“** (Stub 0xF8:0x57, Datei 0x457D9); dazu WM-Statistik, Tabelle WM, WM, Stärken
Länderteams und Gemischtes. Am ersten WM-Termin wählt das Original den Kader automatisch, wenn DGROUP 0x1DB gesetzt ist
(Datei 0x54D25).

| Regel (umgesetzt in PR 6) | Beleg |
|---|---|
| Etat beim Amtsantritt: DGROUP 0x29C = 1.500.000 Drittel-DM = 500.000 DM; nach jeder WM 100.000 DM, Platz 1–8 (11 − Platz) · 100.000 DM | Datei 0x554A6, 0x31293 ff. |
| Kader: höchstens 29 (Zähler &gt; 28 → abgelehnt); Klick auf Kaderspieler entlässt, Ausländer werden nicht aufgenommen, Verletzte schon | 0x3CAD5, 0x3C928 |
| „auto“: Kader leeren, dann 3 Torhüter, 10 Verteidiger, 16 Stürmer (DGROUP 0x4EDE) – je Art der Spieler mit der höchsten Summe Kondition + Technik + Form des Pools, auch Verletzte; Kaderplätze 0–2/3–12/13–28 je Art absteigend, Gleichstand: zuerst durchsuchter Poolplatz | 0x3CA06, 0x3CC01, 0x3CCBA; DOSBox FILE18 |
| Am Saisonende kehren alle Kaderspieler zurück, das Amt endet | 0x557B0, 0x5580E |
| Kosten (Drittel-DM, DGROUP 0x26C, je Land 52–63): 300.000, 165.000, 180.000, 135.000, 120.000, 150.000, 90.000, 60.000, 105.000, 75.000, 45.000, 195.000 – im Remake durch 3 (100.000 … 15.000 DM), Heimspiel doppelt | 0x3BE78 |
| Höchstens 8 Spiele je Saison (DGROUP 0xD0C1), „Nicht mehr als / 8 Freundschaftsspiele“; zu wenig Geld: „Sie haben nicht / genug Geld !“ | 0x3BF9B, 0x3C2A3 |
| Spiel sofort (0xE8:0x39), Ergebnis in DGROUP 0xD0C3 ff. | 0x3C05E, 0x3C248 |
| Bonus: x = (Kosten in Drittel-DM / 2000 + random(0, 50)) / 50; b = eigene Tore − Gegentore; auswärts mit x &gt; 0 b += random(1, x), sonst b −= 1; x &lt; 2: b −= 2 − x − (auswärts ? 1 : 0); x &gt; 2: b += x; b auf (x &gt; 2 ? 1 : 0) … (x &lt; 2 ? 1 : 2) begrenzt; x &gt; 3: b + 1 | 0x3BFCC–0x3C183 |
| Bonus auf drei Werte jedes Kaderspielers, einer eins weniger (x &gt; 2: der erste, sonst der zweite), höchstens 99 | 0x3C18C |
| Länderspiele zählen je WM-Termin und Freundschaftsspiel für alle Spieler des Satzes 5, auch ohne Aufstellung (Pool +0x19) | 0x8676–0x8737; FILE18 → FILE19, TAG07 → AUTO08 |
| `[ORIGINAL]` Spielabrechnung auch für Satz 5, vor den Minuten: im Heimspiel die Zuschauerformel ohne Stadion (zwölf Würfe, 0 Zuschauer, keine Einnahme), je Kaderplatz random(0, 4) für die eingespielte Reihe, im Heimspiel random(0, 135); Managerwert von Satz 5 immer 0; Länder beginnen mit Einsatz, Angriff und Reihen ihres letzten Spiels | 0x544C0, 0x09672; Mitschnitt TAG07 → AUTO08 (`MatchEngine.National.Record.cs`) |
| `[ORIGINAL]` Liste: Poolplätze 1 … 0xB3 in Poolfolge mit den Poolwerten +0x15–0x17, Ausländer (Pool +0x13 ≠ 0) in Farbe 3 und nicht aufnehmbar; „auto“ bei Gleichstand der frühere Platz; jeder Aufgenommene bekommt einen eigenen Kaderplatz im Satz 5 (0x42CB1: Poolwerte, Belastung random(80, 120)), Bonus, Belastung, Verletzung und Zähler der Länderspiele bleiben dort (Spur national Teil 3, A020/A487/A412) | 0x3C5C9, 0x3CC01, 0x3CABF |
| Stärke des Nationalteams wie ein Managerverein aus dem Kader des Bundestrainers (0x98F8 mit Manager 5, + Länderspiele / 8, alle vier Blöcke; `docs/spielberechnung.md` §20). `[APPROX]` ohne Aufstellung die Automatik (bester Torhüter, je Reihe 2 Verteidiger + 3 Stürmer). Aufstellung und Taktik: Abschnitt „Aufstellung und Taktik des Nationalteams“ | 0x98F8, 0x55494 |
| `[APPROX]` Felder 0x10–0x12 des Kaderplatzes als Kondition, Technik, Form gedeutet (Spaltenfolge „KO TE FO“) | – |
| `[APPROX]` Energie 70 aller Kaderspieler (Kaderfeld 0x13) setzt das Original beim Öffnen von „WM Vorbereitung“, das Remake beim ersten Freundschaftsspiel der Saison vor dem Spiel (Bildschirme ändern beim Öffnen nichts; Nutzerentscheidung PR #189). Erneutes Öffnen setzt im Original wieder 70, im Remake nicht; Abzug je Spiel fehlt (Spur `spielberechnung`) | 0x3BB51; DOSBox: nach drei Freundschaftsspielen Energie aller Eingesetzten 46, Datum unverändert, Deutschland +3/+3/+5 (`docs/dosbox-befunde.md`) |

Bildschirme (Aufbau aus em.exe; Videobilder seit der Reihe `bundestrainer`, Pixelvergleich steht aus;
Bildschirmfotos `emtool screens gamedata ~/work/screens nationalteam`):
`UI/Screens/Competitions/NationalSquadScreen.cs` („Spieler in WM-Kader“, 0x3C37C) und `FriendliesScreen.cs`
(„WM Vorbereitung“, 0x3B8F7), Bausteine in `NationalWidgets.cs` (Kasten 0x3B700, Mannschaftsfeld 0x3B4C6). Im Spielmodus
„nur Weltkugel“ sind beide über das Menü des Bundestrainers erreichbar (Abschnitt unten).

## Aufstellung und Taktik des Nationalteams (Spur `nationalteam-2`, `Core/Nationalmannschaft/CupsNational.Lineup.cs`)

Der Bundestrainer („Manager 5“) benutzt im Original dieselben Bildschirme wie ein Verein: Aufstellung 0x108:0x2a
(Datei 0x40364) und Taktik, beide aus dem Menü über 0x118:0x43 (Datei 0x48E28) mit Kennwert 0. Overlay-Aufrufe
aufgelöst mit Datei = 0x255C0 + Dword im Stub-Kopf (+4) + Funktionsoffset aus dem Stub-Eintrag (`CD 3F <offset>`).
Kaderplatz 52 Byte: DGROUP 0x5DC3 + 0x618 · Manager + 0x34 · Platz, 29 Plätze.

| Regel | Beleg |
|---|---|
| Feld 0x0A „eingesetzt“ (0/1), Feld 0x15 Platz in der Aufstellung; „Eingesetzt: n“ zählt Feld 0x0A ≠ 0 (0x120:0x66 Modus 3) | Datei 0x4BE17, 0x41D20 |
| Aufnahme in den WM-Kader nullt den Platz: neue Kaderspieler sind weder eingesetzt noch aufgestellt; Kader nach Art sortiert | 0x42E2A, 0x42D46 |
| Auf einen Platz setzen macht eingesetzt; bei 22 Eingesetzten wird ein weiterer abgewiesen: „Schon 22 Mann / im Team !“ (DGROUP 0x11D5) | 0x415B2, 0x40E2A–0x40E61 |
| Platz leeren (aus dem Menü, Kennwert 0): auch nicht mehr eingesetzt | 0x40CF8–0x40D0D |
| Rechtsklick (Mausereignis 3) auf einen eingesetzten, nicht aufgestellten Spieler nimmt ihn heraus, auf einen nicht eingesetzten setzt ihn ein (A010, Runde 13; vorher Linksklick) | 0x40F35–0x40F59, 0x411FE; Ereignisse 0xBBF:0x24DF |
| Auswahl nach Reihe (A010, Runde 13): Klick auf einen Block bzw. den Torhüterkasten wählt die Reihe (Nummer in Farbe 0x10); Linksklick auf einen nicht Aufgestellten setzt ihn auf den ersten freien Platz seiner Art in der Reihe, sonst „Kein / Platz mehr !“, ohne Reihe „Keine Reihe / ausgewählt !“, Torhüter/Feldspieler im falschen Kasten „Der darf da / nicht rein !“; Klick auf einen Aufgestellten nimmt ihn heraus (Linksklick: nicht mehr eingesetzt, Rechtsklick: eingesetzt) und wählt seine Reihe | 0x40890–0x40943, 0x40E77–0x40EB9, 0x40F7C–0x411FE, 0x41287–0x414C6; DOSBox `file19_06`–`file19_08` |
| `[APPROX]` Volle Hälfte der Reihe: das Original versucht die andere Hälfte und öffnet in Reihe 1 einen sechsten Feldspielerplatz; das Remake (feste Plätze je Art) meldet gleich „Kein / Platz mehr !“ | 0x413E8–0x414ED |
| NR = Zeile im Kader (1–29), nur bei Eingesetzten; sonst NR und STATUS leer | Video 00056 |
| „Eingesetzt: n“ in Farbe 16 (Füllung 4) | 0x41D61–0x41D9D |
| `[APPROX]` Auto-Aufstellung „A“ wie beim Verein (drei Blöcke), dazu die stärksten Übrigen bis 22 eingesetzt; „C“ leert alle Plätze | – |
| `[APPROX]` Spielerinfo auf Rechtsklick (0x40872) nicht übernommen | – |
| Länderwerte (Vereinsfelder 0x18–0x1D des Landes) schreibt 0x952C mit Manager 5 aus Reihe 0–2 der Aufstellung, leere Plätze zählen 0: beim Verlassen der Aufstellung, im Tageslauf und nach dem Menü an WM-Tagen – nicht nach Freundschaftsspielen; gelesen wird der gespeicherte Stand (A009, Runde 13). `[APPROX]` Verlassen nur nach einer Änderung, Rechnung im Remake an jedem Tag vor dessen Spielen, leere Aufstellung → Automatik | 0x0952C, 0x41506, 0x54F9C, 0x555D6; DOSBox FILE18–FILE20 |
| Stärke aus den eingesetzten Spielern aller vier Blöcke, Taktik über Einsatz/Angriff im Spiel (0x98F8, 0x939A; kein Zuschlag). `[APPROX]` ganz leere Aufstellung → bisherige Automatik | 0x98F8, 0x8EF2 |

Spielstand Schema 4 (Migration 3 → 4: leere Aufstellung, Grundtaktik, niemand eingesetzt).
Bildschirmfotos: `emtool screens gamedata ~/work/screens nationalteam-2` (Belegung wie im Video).

**Pixelvergleich** (Grauwerte, mittlere Abweichung / Anteil > 40; Sprecher unten links und Mauszeiger maskiert; „pegelbereinigt“
= nach linearer Anpassung Video ≈ 0,67…0,86 · Bild + 27…52, weil das Video Mitteltöne aufhellt und Weiß absenkt):

| Bildschirm / Bereich | roh | pegelbereinigt |
|---|---|---|
| Aufstellung `bundestrainer_00056`, ganz | 18,9 / 11,2 % | 15,4 / 7,7 % |
| – ohne Listeninhalt (andere Spieler und Werte als im Video) | 15,4 / 5,3 % | 11,3 / 4,2 % |
| – Blöcke, TW, „Eingesetzt“, Umschalter (x ≥ 241) | 13,4 / 3,1 % | 8,2 / 2,2 % |
| Taktik `bundestrainer_00058`, ganz | 14,2 / 4,0 % | 9,5 / 4,5 % |
| – ohne Wertefelder Einsatz/Angriff (00058 / 00059) | 14,1 / 4,3 % / 4,2 % | 9,5 / 3,9 % · 9,4 / 4,1 % |

Lage aller Teile stimmt (bester Versatz 0 | 0); Rest sind Schriftkanten, die anderen Spielerdaten und die Wertefelder.
Behoben: Farbe von „Eingesetzt“ (17 → 16).

### Taktikwerte, Vereinsaufstellung (Spur `taktik-verein`, Befunde aus #103)

Taktik von Verein und Nationalteam (`Core/Kader/Squad.Tactics.cs`, Belege dort im Klassenkommentar):

| Regel | Beleg |
|---|---|
| Je Block und Spielstand ein Byte: Zeile „Grundwert“ = Grundwert, die fünf übrigen Zeilen = Zuschläge darauf. Je Manager 4 Blöcke × 6 Werte (Einsatz DGROUP 0xCAE9 + 0x30 · Manager, Angriff 0xCB01); der Verein (61-Byte-Struktur) hält eine Arbeitskopie in den Feldern 0x26–0x2B (Einsatz, 0x2D = Grundwert) und 0x35–0x3A (Angriff) | Datei 0x485DD–0x48645, 0x48A9E–0x48B0A |
| Einsatz ist ein Prozentwert bis 100, Angriff eine Stufe bis 7; Zuschlag ≤ Obergrenze − Grundwert, Grundwert ≤ Obergrenze − größter Zuschlag der Zeilen „hohe Führung“ bis „knapper Rückstand“ („hoher Rückstand“ wird nicht geprüft); Schritt 1, untere Grenze 0 | 0x488E9–0x48925, 0x48971–0x48A4F |
| Modi 0 „AUTOM.“, 1 „SEMI“, 2 „MANUELL“ (Einsatz DGROUP 0xA6FB, Angriff 0xA707 je Manager); nur „SEMI“ zeigt die Werte hell und lässt sie ändern | Texte DGROUP 0x5A4; 0x47D9B, 0x488F6, 0x48930 |
| Automatik vor jedem Spiel (je Paarung, auch für Vereine ohne Manager): doppelte Stärken weniger als 25 auseinander → Einsatz 60 mit 0/25/20/30/0, sonst 40 mit 20/20/15/20/0; Angriff 0 mit 5/6/4/4/0 für den Schwächeren, sonst 4/5/6/7/4 | 0x8365–0x84D6, Tabellen DGROUP 0x4912/0x491C; Aufruf 0x36D12 |
| Im Spiel: Grundwert + Zuschlag des Spielstands, „hoch“ ab 3 Toren; Einsatz auf 0…100 begrenzt, Angriff in drei Bit; bei „MANUELL“ setzt das Spiel die Werte nicht | 0x939A–0x9527 |
| `[APPROX]` Ohne Spielvorbereitung je Paarung zeigt „AUTOM.“ die Zeile für ein ausgeglichenes Spiel (wie Video 00058/00059); eigene Werte starten mit derselben Zeile; „MANUELL“ spielt bis zum Live-Spiel mit den eigenen Werten; Energieabzug (Einsatz − (50 − Energie) unter 50 Energie, 0x9463) nicht übernommen | – |
| `[APPROX]` Stärkezuschlag: „AUTOM.“ 0, sonst je Block (Einsatz bei Gleichstand − 80) / 10, begrenzt auf ±3, gewichtet wie die Blöcke (bisheriger Wertebereich) | – |

Vereinsaufstellung (`Core/Kader/Squad.Lineup.Club.cs`, `UI/Screens/Team/LineupScreen.cs`): derselbe Code wie beim Nationalteam
(Kennwert 0) – „Eingesetzt: n“ in Farbe 16, höchstens 22 Eingesetzte („Schon 22 Mann / im Team !“), Aufstellen setzt
ein, Platz leeren nimmt heraus, Linksklick nimmt einen Reservisten heraus, Rechtsklick setzt ein (Belege in der Tabelle
oben). `[APPROX]` Ohne Änderung von Hand gelten die Aufgestellten und die stärksten übrigen einsatzfähigen Spieler bis 22
als eingesetzt (Video Aufstellung ~9:00: „Eingesetzt: 20“ bei 20 Spielern); STATUS bleibt bei nicht Eingesetzten leer,
NR zeigt weiter die Rückennummer; „Eingesetzt“ wirkt noch nicht auf die Spielstärke.

Spielstand Schema 5 (Migration 4 → 5, `SaveGame.Migration4.cs`): eigene Taktikwerte aller Vereine und des Bundestrainers
werden auf die Startwerte gesetzt (alte Werte −3…+3 sind nicht umrechenbar), Modi bleiben; Vereine bekommen „Eingesetzt“
mit automatischer Auswahl.

**Pixelvergleich Taktik Nationalteam** (Bildschirmfoto `03_taktik_wie_video_00058` aus `emtool screens gamedata … nationalteam-2`,
Maße wie oben; „Wertefelder“ = die 12 Felder Einsatz/Angriff): ganz 00058 roh 14,1 / 4,1 %, pegelbereinigt 9,4 / 3,9 %
(00059 gleich); Wertefelder roh 13,8 / 1,2 %, pegelbereinigt 6,9 / 2,7 % (vorher mit lauter Nullen 14,0 / 1,2 % bzw.
7,2 / 2,7 %). Sichtprüfung: alle zwölf Werte stimmen mit dem Video überein; der Rest sind Schriftkanten.

### Taktik des Nationalteams ohne Startwert (Spur `nationalteam`, #192)

Beleg: DOSBox `nur-weltkugel/26` (Modus 1 nach „auto“, vor dem ersten WM-Spiel: Einsatz/Angriff „AUTOM.“, alle Werte 0)
und em.exe 0x8365 (`docs/dosbox-befunde.md`). Umsetzung `Core/Kader/Squad.Tactics.cs` (`Tactics.National`, `RecordAutoLine`,
`Shown*`) und `Core/Nationalmannschaft/CupsNational.GameState.cs`; Tests `NationalTacticsStartTests`.

| Regel | Beleg |
|---|---|
| `[ORIGINAL]` Kein Start- oder Ernennungswert, keine Unterscheidung nach Modus: „AUTOM.“ zeigt 0 bis zum ersten Spiel des Landes, danach die Werte, die die Automatik vor dem letzten Spiel in den Vereinssatz geschrieben hat (Einsatz 0x26–0x2B, Angriff 0x35–0x3A; Einsatz und Angriff getrennt, nur bei „AUTOM.“ bzw. ohne Manager) | Datei 0x8421–0x847D, 0x8481–0x84BD; Aufrufe nur je Paarung 0x36D12/0x36D49, 0x36F27/0x36F5A |
| `[ORIGINAL]` Eigene Werte des Bundestrainers beginnen bei 0 (DGROUP 0xCAE9/0xCB01 + 0x30 · 5 schreiben nur Taktikbildschirm und Laden) | Datei 0x48607 ff., 0x5C38C, 0x5CD7D |
| `[ORIGINAL]` Die Taktik gehört dem Nationalteam: Werte und Modi bleiben über Saisonwechsel und neue Ernennung stehen (Video `bundestrainer_00058` zeigt 60/0/25/20/30/0 aus einer späteren Saison) | Suche nach `0xCAE9`/`0xCB01` in em.exe: nur 0x48607 ff. (Bildschirm) und 0x5C38C/0x5CD7D (Sichern/Laden). Für die Vereinsfelder 0x26–0x3A Deutschlands ist keine Rücksetzung beim Saisonwechsel gefunden; die Suche nach Schreibzugriffen über Zeiger ist nicht vollständig |
| `[ORIGINAL]` Freundschaftsspiele schreiben keine Werte (0x3BFC4 ruft 0x8365 nicht) | Aufrufliste oben |
| Stärken für die Automatik: `NationalMatchStrength` beider Länder = 0x149D:0x61 = 0x368B1(Land, 1, 0, 0, 1) (Runde 11, wettbewerbe-spiel Teil 3) | Datei 0x83AD/0x83CA |
| `[APPROX]` Wirkung im Spiel unverändert (`Effective*`/`Auto*`, Spur `spielstaerke-manager`); nur Anzeige und eigene Werte sind betroffen | – |

Spielstand: neues Feld `_vacantNationalTactics` (Taktik ohne Bundestrainer) und je Taktik die Anzeige unter „AUTOM.“
(`SaveGame.Migration.Nationalteam.cs`, in diesem PR vorläufig 11 → 12). Alte Stände: Anzeige beginnt bei 0; eigene Werte
eines Bundestrainers, die noch auf dem alten Startwert stehen, werden 0, von Hand geänderte bleiben (`[APPROX]`).
Bildschirmfotos: Ablauf `nationalteam-taktik` (`Tools/Scenarios/Nationalteam.cs`). Hinweis: Der ältere Ablauf
`nationalteam-2` (`03_taktik_wie_video_00058`) zeigt jetzt den Stand vor dem ersten Spiel (Nullen); für den Vergleich mit
00058 braucht er ein gespieltes WM-Spiel gegen einen gleich starken Gegner.

## Nationalteam, Welle 3 (Spur `nationalteam-2`, Runde 8)

Belege: DOSBox `nur-weltkugel/06`, `17`, `20`, `21`, `24`; Videos `bundestrainer_00437`, `eisbaeren_f07_03843`;
Disassembly (Fundstellen im Code und in `docs/reverse-engineering.md`, Abschnitt „Nationalteam, Welle 3“). Tests
`NationalTacticsLineTests` (Core), `NationalTeamWorldOnlyScreenTests` (UI), Bildschirmfotos `cup-paarungen`, `wm-statistik` (`Tools/Scenarios/Nationalteam.cs`).

| Regel | Beleg |
|---|---|
| `[ORIGINAL]` #195: Im Modus 1 läuft nach „Los jetzt!“ zuerst die Tagesfunktion (Sprung zum WM-Termin, Ernennung), das Hauptmenü kommt erst am Tagesende – der erste Halt ist der 14. April, ein Menü am 10. Sept. gibt es nicht (`SetupScreen` ruft einmal `Continue()`) | Datei 0x54C9F (0x54CEE Sprung, 0x555A3 Hauptmenü 0x44E22 für Manager 5); DOSBox 06 |
| `[ORIGINAL]` #194: Paarungen → WM = Seite 8 des Seitenwählers 0x3A88A, Paarungsansicht „Gruppe n   m.Spieltag“ 0x2FC2F (`CupPairingsScreen`); Startspieltag = gespielte WM-Termine (DGROUP 0x7AE, höchstens 5.); Pfeile blättern mit Umlauf; „Gruppe n“ = Seite 9 − Gruppe; „Endrunde“ = Seite 10 (0x32E23), deren „Gruppe“ zur vorigen Seite zurückkehrt; Pokale nur, wenn nicht der Bundestrainer am Zug ist; Rahmen Rot für das Land mit Manager | Datei 0x2FC2F–0x30364, 0x3AC29, 0x3AC67–0x3AC81, 0x458A2; DOSBox 20, 21, 24; Video `bundestrainer_00437` (Anzeige im Spielablauf) |
| `[ORIGINAL]` Tabellen → Tabelle WM = Seiten 11/12 des Seitenwählers (Gruppentabelle 0x2F5B6): nur der Knopf „Gruppe 2“/„Gruppe 1“ bei (237 \| 211), 57 × 12 (nur aus dem Menü), kein Knopf „Endrunde“ – die Endrundenspiele nur über Paarungen → WM; ein Linksklick außerhalb der Zeilen und des Knopfs bewirkt nichts, zurück mit Rechtsklick (A293, A294, Runde 13; `[APPROX]` Escape als Komfort) | Datei 0x2F625–0x2F690, 0x2FA2D–0x2FADC, 0x3AC84, Sprungtabelle 0x3ACCB |
| `[ORIGINAL]` Europapokal: 0x2FC2F liest nur die WM-Tabellen (DGROUP 0xCED8/0xCDB8, 2 × 6 × 6 Byte); „Paarungen → Europapokal“ bleibt 0x31CD5 (`EuropeanCupScreen`, unverändert) | Datei 0x3004B, 0x30115 |
| `[ORIGINAL]` WM-Statistik 0x3ADE1 (`WorldCupStatisticsScreen`): Punkte je Land Σ (9 − Platz) über die Plätze 1 … 8 aller WMs, Rangfolge per Tauschsortierung der WM-Reihenfolge (Gleichstand: WM-Reihenfolge, DOSBox 17); je WM eine Spalte mit der Flagge auf dem Platz; unten alle zwölf Länder in WM-Reihenfolge; kleine Flaggen kb\12 in Datenbankreihenfolge | Datei 0x3AE7C–0x3B3FF; DOSBox 17; Video `eisbaeren_f07_03843` (22/21/18/14/13/8/7/4 P. nach drei WMs) |
| `[ORIGINAL]` WM-Geschichte: Das Original führt je Land die Platzierungen ab Feld 0x34 des Satzes DGROUP 0x8257 + 0x50 · Verein; Schreibstelle nach den Platzierungsspielen: Folge voll (16) → alle zwölf rücken nach vorn, die älteste WM entfällt; neues Byte 11 für alle, dann Plätze 1 … 8 aus den vier Platzierungsspielen. Das Remake hält je WM die Abschlussreihenfolge (`NationalModule.WorldCupRankings`, höchstens 16, die jüngsten; Spur `wettbewerbe-komplett` Teil 2, `WorldCupPlacementsTests`) | Datei 0x311CF–0x31351, 0x3B22F–0x3B245 |
| `[ORIGINAL]` Klick auf eine Flagge (WM-Tabelle, Paarungsansicht, WM-Statistik) öffnet das Gegner-Fenster 0x128:0x2A mit Seite „Gesamt“ (`TeamInfoWindow`): Stärke, Bilanz der WM-Gruppenspiele, Bilanzzeichen, Serien, Rekorde (Höchster Sieg … Kassierte Tore) und die letzten zehn Ergebnisse gegen Deutschland (WM, Endrunde, Freundschaftsspiele); Spur `wettbewerbe-komplett` Teil 2, `NationOpponentWindowTests`, `OpponentWindowWorldCupTests` | Datei 0x4D385, 0x2FA37, 0x302AA, 0x3B4AE |
| `[APPROX]` Gegner-Fenster: dritter Knopf (Einschätzung des Gegners) fehlt, das Gesicht neben der Flagge bleibt gelb, „Tore / Spiel“ als Tore · 10 / Spiele; die Zeile „Historische Ergebnisse“ steht immer (Original: nur bei Wettbewerbscode 0, also nicht nach Freundschaftsspielen desselben Tages). Vereinsfenster aus der Infoleiste: `ClubInfoWindow` (Runde 12, UM-2; „Spielplan“ ohne Wirkung, Rekorde der Vereine noch nicht eingetragen); aus „Stärken“ nicht angeschlossen | Datei 0x4D4EE, 0x4DD81 |
| `[ORIGINAL]` R8-B04: Ohne Bundestrainer schreibt die Spielvorbereitung die Anzeige „AUTOM.“ unabhängig von den Modi (Vereinsfeld 0x16 Deutschlands = 0; Ernennung setzt 6) | Datei 0x842B, 0x5540E, 0x55494, 0x55752 |
| `[ORIGINAL]` Hinweiszeile der Nationalaufstellung = Hinweiszeile 0x41683 der Vereinsaufstellung (Aufruf 0x40845; R8W3-06) | Datei 0x40364, 0x40845 |

Pixelvergleich (Kennzahl wie `pixel-verein`: mittlere Graudifferenz / Anteil der Pixel über 40, beide Bilder leicht
weichgezeichnet; DOSBox-Fensterfotos auf 320 × 240 verkleinert, Versatz über die Knopfreihe gesucht):

| Bild | Bereich | Kennzahl |
|---|---|---|
| `cup-paarungen/01` ↔ DOSBox 20 | Titel (40 … 280 \| 12 … 34) / Knöpfe (36 … 286 \| 178 … 220) / Ergebnisse | 4,6 / 0,0 % · 2,7 / 0,0 % · 2,3 / 0,0 % |
| `cup-paarungen/02` ↔ DOSBox 21 | Titel / Knöpfe | 4,7 / 0,0 % · 2,7 / 0,0 % |
| `cup-paarungen/03` ↔ DOSBox 24 | ganzes Bild | 5,1 / 2,1 % |
| `cup-paarungen/05` ↔ `bundestrainer_00437` | Fenster (16 … 304 \| 2 … 173) / Flaggenkästen / Ergebnisse (leere Fläche als Bezug: 9,0 / 0,0 %) | 10,5 / 0,7 % · 11,2 / 0,4 % · 10,0 / 1,1 % |
| `wm-statistik/02` ↔ `eisbaeren_f07_03843` | oberes Fenster / Tabelle / unteres Fenster ohne Ecke | 5,0 / 0,0 % · 5,2 / 0,0 % · 6,3 / 0,1 % |
| `wm-statistik/01` ↔ DOSBox 17 | oberes Fenster (unten andere WM-Auslosung) | 3,9 / 0,6 % |

Die Flaggen der Paarungsansicht im Vergleich mit DOSBox 20/21 unterscheiden sich, weil die WM-Auslosung ein anderer Zufall
ist; Aufbau und Lage stimmen (Begegnungen in Auslosungsfolge „abcdef“, „dafcbe“ wie im Bild).

## Spielmodus „nur Weltkugel“ (Spur `wettbewerbe-weltkugel`, `Core/Nationalmannschaft/CupsNationalMode.cs`)

| Regel | Beleg |
|---|---|
| Knöpfe: Bit 0 Fahne, Bit 1 Weltkugel, Vorgabe 3; Modus = (Bits = 2) + 2 · (Bits = 1), Bits 3 → 4 | Datei 0x28191, 0x29838–0x29862 |
| Klickflächen: x &gt; 190, 45 &lt; y &lt; 61; Fahne bis x &lt; 254, ab 254 Weltkugel; Bild kb\1 (113 \| 76 + 13 · Bit 0) bzw. (113 \| 102 + 13 · Bit 1) bei (193 \| 47) und (259 \| 47) | 0x286F6 ff., 0x28506 |
| Fahne nur mit höchstens einem benannten Manager umschaltbar | 0x28717–0x2873E |
| Ohne Knopf (Bits 0) nimmt „Los jetzt!“ keinen Klick an | 0x295DF |
| Modus 1: Am ersten Tag springt der Tageszähler ohne Tagesverarbeitung bis zum ersten Termin mit Ereignis 0x10 (WM, 14. April) | 0x54CEE–0x54D0E |
| Danach DGROUP 0xD0BA[0] = 1 und Ernennung samt Etat (Konto des Nationalteams) für jeden Manager mit gesetztem Wert; Modus 2 ernennt nie | 0x54D19, 0x55436–0x554BA |
| Am Saisonende setzt Modus 1 DGROUP 0xD0BA[0] wieder: Ernennung in jeder Saison | 0x55802 |
| Automatische Kaderwahl am Sprungtag nur im Durchlauf ohne Halt (DGROUP 0x1DB, versteckter Klick 0x4540E ff.) | 0x54D1E |
| Sperrtabelle DGROUP 0x5159: 7 × 6 Bytes Verein (alle frei) + 7 × 6 Bytes Nationalteam (Manager alles, Mannschaft nur „Verträge“, Statistiken außer WM-Statistik, Tabellen und Paarungen außer WM, Stärken außer Länderteams gesperrt) | 0x44FBD |
| Modus 2 sperrt Platz 6 der Statistiken, Tabellen, Paarungen und Platz 4 der Stärken (WM-Kacheln) | 0x44FE8–0x4501D |
| Gesperrte Kachel: Symbol kb\3 (157 \| 203) 38 × 28, kein Klick | 0x45B63 |
| Menü des Bundestrainers: „Transfer“ = „Spieler in WM-Kader“, „Training“ = „WM Vorbereitung“ | 0x457C0, 0x457D9 |
| Halt nach dem Sprung vor dem ersten WM-Spiel (Hauptmenü am 14. April); im Original bestätigt. Seit #195 gleich nach „Los jetzt!“ (Spur `nationalteam-2`) | DOSBox `dosbox/nur-weltkugel/06` (`docs/dosbox-befunde.md`); Datei 0x54C9F |
| `[APPROX]` Modus 1 nur mit genau einem Manager („Los jetzt!“ mit Meldung gesperrt) | – |
| `[APPROX]` Modus 1 ohne Europapokal, Auf-/Abstieg, Oberliga-Wechsel, Prämien, Ligastatistik, Finanzen, Training, Markt und Vertragsmeldungen (kein Tageslauf vor der WM) | – |
| Menü des Bundestrainers schon vor der Ernennung, Mannschaft und Stärken bis dahin gesperrt – im Modus 1 seit #195 nicht mehr erreichbar: Die Ernennung (0xD0BA, 0x54D19) liegt vor dem ersten Menü; die Bilder 07–11 zeigen schon den 14. April nach der Ernennung (Spur `nationalteam-2`) | DOSBox `dosbox/nur-weltkugel/06–11` (`docs/dosbox-befunde.md`) |
| „Highscore“ im Menü des Bundestrainers: Der Aufbau überschreibt Platz 6 der Reihe Manager mit „DGROUP 0x256 = 0 oder (Zug Manager 5 und Modus 4)“, ohne die Ernennung (0xD0BA) abzufragen. Modus 1 hat immer die Bestenliste 30000 → **offen**, vor wie nach der Ernennung (Spur `weltkugel-dosbox`, `NationalMenu.CoachHighscoreLocked`, Tests `WeltkugelDosboxTests`). Das WM-Video zeigt sie gesperrt (`bundestrainer_00042`, Saison 2008) – mit em.exe nur bei 0x256 = 0 erklärbar, offen | 0x44FBD–0x4504A; DOSBox `dosbox/nur-weltkugel/07`, `19` |
| Tabellen-Reihe mit sechs Kacheln: 1. Liga, 2. Liga, Oberliga, DEB-Pokal, Europapokal, WM (Symbolstart 17, ab Platz 4 eine Spalte versetzt); „Tabelle WM“ damit auf Platz 6. „Tabelle DEB-Pokal“ und „Tabelle Europapokal“ rufen dieselben Bildschirme auf wie „DEB-Pokal“ und „Europapokal“ bei den Paarungen (0xE8:0x75 bzw. 0xF8:0x3E mit Seitenwert 3, Datei 0x4584A/0x4584C; Spur `tabellen-highscore`, `CupTableMenuEntries`). 0xE8:0x75 ist die Übersicht „DEB-Pokalspiele“ (Datei 0x32E23, Gegner und Ergebnisse), nicht die Auslosung – seit R4-01 (#108) als `DebCupGamesScreen` unter „Tabelle DEB-Pokal“ gebaut (Aufbau, Rahmenformel, Spalten, Farben im Klassenkommentar; [ORIGINAL] Seitentausch nach Termin 1 und 2, Überlauf-Punkt nur bei Verlängerung, Datumszeile ab Tag 212 weg; offen nur Penalty-gegen-Verlängerung und Punktform); die Paarungs-Kachel „DEB-Pokal“ öffnet seit demselben PR ebenfalls die Übersicht (im Original derselbe Stub); die Auslosung ist ohne Kachel und wird nur im Spielablauf gezeigt (Abschnitt „Live-Auslosung im Spielablauf“) | DGROUP 0x5149/0x5151, Datei 0x45B95, 0x45829 ff. |
| Kachelsperren der Spielvorbereitung (Reihe Manager): „Neuer“ gesperrt bei vier Managern (DGROUP 0x386), „Werbung“ gesperrt bei der Spieldauer „eine Saison“ (Spielende DGROUP 0x5A14 = 1994) | Datei 0x45057, 0x45079, 0x2987C; `UI/Screens/TileLocks.cs` |

Das Nationalkonto führt eine Buchungsliste (`NationalModule.NationalBookings`: Etat, Freundschaftsspiele); Spielstand
Schema 3. Pixelvergleich der Modusknöpfe mit dem Video „Die Oberfläche von EM“ (2:13–2:19 nur Weltkugel, 2:30 beide),
mittlere Abweichung / Anteil > 40: Fahne aus 10,4 / 4,5 % (`oberflaeche_0214`), Weltkugel 12,1 / 6,5 % (`0219`); zum
Vergleich beide an 9,0 / 2,0 % und 11,9 / 6,3 % (`0230`). Das Menü des Bundestrainers zeigt die Reihe `bundestrainer`
(unten); ein Pixelvergleich steht noch aus
(Bildschirmfotos: `emtool screens gamedata ~/work/screens weltkugel`).

**Kachelsperren im Modus 2 gegen das Karriere-Video** (die Karriere läuft im Modus „nur Fahne“; Ablauf `nurfahne`):
Das Video zeigt dieselbe Belegung wie das Remake – Tabellen 1. Liga, 2. Liga, Oberliga, DEB-Pokal, EuroCup, WM gesperrt
(`karriere_00443`); Stärken 1. Liga, 2. Liga, Oberliga, Länderteams gesperrt, zwei leere Plätze (`karriere_03730`);
Statistiken mit gesperrter WM-Statistik auf Platz 6 (`karriere_03442`). Mittlere Abweichung je Kachel (38 × 28):
Tabellen 20,3 / 19,3 / 21,3 / 23,0 / 31,4 / **19,2**, Stärken 20,1 / 18,9 / 21,4 / **17,6** / 18,1 / 18,9, Statistiken
35,4 / 24,7 / 26,2 / 31,4 / 28,0 / **19,6** (fett = gesperrte Kachel). Die Werte liegen über denen aus „Die Oberfläche
von EM“, auch für unveränderte Kacheln; eine Verschiebung um ±1 Pixel verbessert sie nicht – das Karriere-Video ist
unschärfer. Die gesperrten Kacheln liegen nicht schlechter als die übrigen.

### Bundestrainer im Modus 4 (Spur `bundestrainer-modus4`, `Core/Nationalmannschaft/CupsNationalMode.cs`)

DGROUP 0xD0BA[Manager] („wird Bundestrainer“) setzt das Original an genau drei Stellen: Modus 1 am Sprungtag (0x54D19)
und zum Saisonende (0x55809) sowie in jedem Modus über die Tabellensuche 0xE8:0x93(0x7F) (Datei 0x34769, Schreibzugriff
`[bx+0xD0B9]` mit bx = Manager + 1). Gespeichert wird es mit 4 Bytes (0x5BED8, 0x5C8BC).

| Regel | Beleg |
|---|---|
| An Tagen mit Markierung 255 (13. und 29. April), solange Deutschland keinen Bundestrainer hat: nach dem Tageswechsel die ersten fünf Plätze der 1. Liga von oben durchsuchen (DGROUP 0x5CCB = Liga · 12 + Platz, Vereinsfeld 0x16 = Manager + 1); der erste Verein mit Manager bestimmt den Bundestrainer | Datei 0x55364–0x553AE, 0x34769–0x347EE |
| Ernennung wie im Modus 1 (Etat aufs Nationalkonto, Name des Managers für „Manager 5“), Modus 2 ernennt nie | 0x55436–0x554BA |
| Gibt es danach weiter keinen Bundestrainer, werden die Werte Deutschlands ausgewürfelt | 0x554CF ff. |
| Am ersten WM-Tag (14. April) folgt nach den Vereinsmanagern der Zug „Manager 5“ (DGROUP 0xA70D = 0xA70E = 5) mit dem Menü des Bundestrainers; an den WM-Tagen 2–8 kommt nur er an den Zug, denn die Tagesschleife springt an der Managerschleife vorbei | 0x55399–0x553A0, 0x55587–0x555D6, 0x55724–0x55731 → 0x55570 (`r35_ablauf.py`) |
| Sperrtabelle im Zug „Manager 5“ wie im Modus 1 (DGROUP 0x5159 + 42); „Highscore“ im Modus 4 ausdrücklich gesperrt (Wert = 0x256 = 0 oder Bundestrainer und Modus 4); im Modus 1 offen (Schlüssel 30000, 0x2899D; DOSBox `dosbox/nur-weltkugel/07`) | 0x45020–0x4504A |
| Am Saisonende kehren die Kaderspieler zurück, das Amt endet (in allen Modi); nur Modus 1 setzt 0xD0BA[0] neu | 0x557A5–0x5580E |
| Infoleiste im Zug des Bundestrainers: WM-Gegner Deutschlands und Nationalkonto (wie Modus 1, Video `bundestrainer_00026`) | – |
| Platzierung aus der Abschlusstabelle der Hauptrunde (Gesamt): 0x5CCB steht beim Lesen immer in der Gesamtordnung – die Tabellenansicht sortiert für „Heim“/„Auswärts“ nur vorübergehend und beim Verlassen wieder nach „Gesamt“ (0x50256), der Tagesbeginn ebenso (0x36CD3). `[APPROX]` Nur die Reihenfolge vollständig gleicher Vereine kann abweichen (Spur `tabellen-original-2`) | 0x50B45, 0x4FA8D, 0x50256 |
| `[ORIGINAL]` Zug des Bundestrainers (Modus 4) und Halt im Modus 1 an jedem WM-Tag, auch wenn Deutschland ausgeschieden ist oder nicht spielt („Spielfrei“); danach Saisonwechsel ohne Halt (A028, Runde 13; vorher nur an Spieltagen Deutschlands) | 0x5557F–0x555A3; DOSBox `file19_28`, `file20_02`, `file20_04` |
| `[APPROX]` Reihenfolge: Zug des Bundestrainers vor dem Austragen des Tages, damit Kader und Aufstellung für das WM-Spiel gelten | – |

Unterschiede zu Modus 1: keine Ernennung zu Saisonbeginn und kein Sprung – die Vereinssaison läuft normal; Ernennung
erst am 13. April und nur für einen Manager unter den ersten fünf der 1. Liga; das Vereinsmenü bleibt, der Bundestrainer
bekommt am ersten WM-Tag einen zusätzlichen Zug, an den übrigen den einzigen; ohne Ernennung spielt Deutschland mit ausgewürfelten Werten. Spielstand
Schema 5 (`_nationalTurn`, Migration `SaveGame.Migration4.cs`). Bildschirmfotos: `emtool screens gamedata ~/work/screens
bundestrainer-modus4`.

**Videobeleg Modus 4 (Spur `pixel-verein`, Eisbären-Reihe Folge 24, 14. April 2005):** Ablauf
`emtool screens gamedata ~/work/screens pixel-verein-bundestrainer` (Düsseldorfer EG, Saison bis zum ersten Zug des
Bundestrainers). Kachelsperren im Zug „Manager 5“ stimmen mit dem Video überein: Reihe Manager alles gesperrt
(`eisbaeren_f24_00049`), Mannschaft frei bis auf „Verträge“ (`_00051`), Statistiken nur „WM-Statistik“ (`_00053`),
Tabellen nur „WM“ (`_00057`). Pixelvergleich der Kachelreihen (Infoleiste, Moderator unten links maskiert, Verschiebung
und Unschärfe je Bild angepasst): mittlere Abweichung 7,9–8,1, 0,7 % der Pixel über 40.

| Befund | Original | Stand |
|---|---|---|
| PV-04 Infoleiste vor einem WM-Spiel: Symbol „WM“ (Weltkugel) auch nach der Vereinssaison, **kein** Heim-/Auswärtssymbol – in beiden Modi des Bundestrainers | `eisbaeren_f24_00039`, `_00115`; `bundestrainer_00030`, `_00101` | behoben (`MainMenuScreen.cs`), Tests `PixelVereinTests.CoachInfoBar_*` |
| PV-03 Lampen der Infoleiste sind Warnlampen des Managers am Zug; beim Bundestrainer Lampen 2–5 grün, Lampe 0 rot ohne vollständige WM-Aufstellung (im Video rot) | em.exe 0x42996–0x42CA6, `eisbaeren_f24_00115` | behoben (`Screens/MenuLamps.cs`) |
| PV-08 Ohne Nachricht keine Nachrichtenleiste (Hintergrund sichtbar) | `eisbaeren_f24_00040`, `_00424` | offen (#170) |

Offen (außerhalb dieser Spur): Die Tabellensuche setzt bei jedem Manager unter den ersten fünf zusätzlich Statusbit 0x40
(Manager-Feld 0x974E, außer Modus 2, 0x553BD–0x553F2) → Saisonende-Symbol 8 (`docs/finanzen-rekonstruktion.md`), im
Remake nicht geführt. (Berichtigt in Spur `weltkugel-dosbox`: Der Highscore-Schlüssel 0x7530 „nur Weltkugel“ ist erreichbar
– Vergleich mit 2 bei 0x2899D vor der Bedingung „Fahne gedrückt“ 0x289A3, `docs/highscore.md`; DOSBox
`dosbox/nur-weltkugel/19` zeigt die Liste.)

**Vorlagebilder (Modus „nur Weltkugel“):** Seit der Reihe `bundestrainer` (WM-Video, `docs/referenz-videos.md`;
Bildnummer = `bundestrainer_<nummer>.png`) **liegen vor:**

- Hauptmenü des Bundestrainers, Infoleiste nach dem Sprung zum 14. April (00026–00041: Gegner Schweiz, Nationalkonto
  500.000 DM; nach den Freundschaftsspielen 400.000 / 290.000 / 160.000 / 100.000 / 0 DM bei 00132, 00211, 00257, 00336,
  00404) und an den WM-Tagen 16.–28. April (00450, 00515, 00545, 00603, 00630, 00700, 00726).
- Kachelreihen und Sperren: Mannschaft = Aufstellung (vom Sprecher verdeckt), Taktik, gesperrt (Verträge), Transfer,
  Training, leer (00053, 00057, 00100); Stärken = drei gesperrt, „WM“ (Länderteams) offen, zwei leer (00108, 00136, 00611);
  Manager = alle sechs gesperrt (00042, 00220, 00418). Mannschaft, Stärken passen zur Sperrtabelle DGROUP 0x5159
  (Pixelvergleich steht aus); „Highscore“ widerspricht DOSBox und em.exe (siehe oben).
- „Spieler in WM-Kader“ 00044–00052; Aufstellung 00056 und Taktik 00058–00059 des Nationalteams.
- „WM Vorbereitung“ 00104–00106 (Knopf „Heim“ 00106), 00116–00119, 00141–00156, 00224–00245, 00307–00323,
  00349–00352 („Auswärts“ 00350) u. a.; danach Banner „Freundschaftsspiel“ (00120) und Live-Spiel (00122–00129).
- „Stärken Länderteams – Gesamt“ im Modus „nur Weltkugel“ 00109–00111, 00214–00218, 00605–00607.
- WM-Spiele: Banner „Weltmeisterschaft“ (00422), Live-Spiel mit Anzeigetafel und Reporter (00424–00436), Ergebnisse
  „Gruppe 1/2 60. Min.“ (00437–00445, 00529–00534), Tabelle WM „Gruppe 1/2“ nach jedem Spieltag (00446–00449,
  00535–00544, 00559–00602), „WM-Endrundenspiele“ (00642–00645, 00647–00653, 00719–00725, 00744; dazwischen „Spiele laufen“ 00646), Weltmeister `kb\16` (00745–00809);
  Gegner-Fenster aus der Infoleiste 00417, 00610, 00657–00659.

**Weiterhin fehlen** (Stand nach `folge01` … `folge29` und `videos-roh-2`, `docs/referenz-videos.md`; ✅ = erledigt,
◐ = nur teilweise belegt). `videos-roh-2` zeigt den Modus **Liga mit Weltkugel** (Bundestrainer neben dem Verein), nicht
„nur Weltkugel“:

- ✅ Spielvorbereitung mit den Modusknöpfen – `folge01_00000`–`00151`, `folge08_00000`–`00052`, `speedrun_t1_00056`
  (außerdem „Die Oberfläche von EM“ 2:13–2:30).
- ✅ Infoleiste am Saisonbeginn – „Vor dem ersten Spieltag“ im Vereinsmodus `folge01_00221`; Hauptmenü des Bundestrainers
  am 14. April in Liga mit Weltkugel `eisbaeren_f24_00115`; im Modus „nur Weltkugel“ (Saisonbeginn = Halt nach dem Sprung)
  DOSBox `dosbox/nur-weltkugel/06`, nach „auto“ `30`.
- ◐ Kachelreihen Statistiken, Tabellen und Paarungen – Vereinsmodus mit gesperrten WM-Kacheln (`folge01_00526`,
  `folge03_00018`, `folge06_01251`, `duell_s2a_01203`); Liga mit Weltkugel mit **offenen** WM-Kacheln: Tabellen/Paarungen
  `eisbaeren_f01_01431`, Stärken `eisbaeren_f01_01430`, Statistiken `eisbaeren_f01_01011`; Sperren im Modus
  „nur Weltkugel“ aus der Reihe `bundestrainer` und DOSBox `dosbox/nur-weltkugel/07`–`11`, `30`, `40` (Fensterfotos).
- ✅ „Tabelle WM“ – Gruppentabellen nach dem Spieltag vielfach (`eisbaeren_f35_00531`); über die Tabellen-Kachel vor dem
  ersten Spiel DOSBox `dosbox/nur-weltkugel/12`, `13`. „Paarungen → WM“ ist im Original eine eigene Ansicht
  „Gruppe n  m.Spieltag“ mit Knöpfen ←, „Endrunde“, „Gruppe 2“, → (DOSBox `20`, `21`) – im Remake noch die Tabelle, offen.
- ✅ Die geöffneten Kacheln „Tabelle DEB-Pokal“ (Übersicht „DEB-Pokalspiele“: mit Ergebnissen `folge13_02545`, ohne Ergebnisse
  `duell_s2a_01217`, Endspiel `eisbaeren_f60_02758`) und „Tabelle Europapokal“ (`folge04_01241`–`01247`, `eisbaeren_f51_03346`,
  Endrunde `eisbaeren_f58_01323`).
- ✅ WM-Statistik – `eisbaeren_f07_03843`, `eisbaeren_f56_01126`.
- ✅ WM-Endrunde (K.-o.-Ansicht „WM-Endrundenspiele“) – `eisbaeren_f35_00646`, `eisbaeren_f44_01330`; vor den Spielen
  „Die Paarungen stehen noch nicht fest...“ DOSBox `dosbox/nur-weltkugel/24` (seit Spur `weltkugel-dosbox` gebaut).
- Saisonende im Modus „nur Weltkugel“ – offen (Saisonende im Vereinsmodus vielfach, z. B. `folge03_01807`).
- ✅ Torszenen – `eisbaeren_f01_01149`–`01234`, `duell_s2b_00503`, `duell_s4c_02052`; Schalter in den Einstellungen
  `speedrun_t2_04024`.
- ◐ Highscore – über die Kachel DOSBox `dosbox/nur-weltkugel/19`; am Spielende offen (in keinem Video).
- ✅ Spielvorbereitung ohne Modusknopf: leerer Haken statt Notizblock unten links (DOSBox `dosbox/nur-weltkugel/03`): Die
  Einstellungen zählen nicht für die Bestenliste (em.exe 0x2899D–0x28A23).

Die Beschreibung in `docs/anforderungen/bildschirme.md` (Gegner aus Liga oder Europapokal, Heimspiel an einem freien
Termin) stammt aus dem früheren Portierungsversuch und ist damit nicht belegt. Bildschirm „Paarungen Liga“: seit Spur
`paarungen-liga` allein aus em.exe gebaut (Abschnitt „Paarungen Liga“ unten); ✅ Videobilder für einen Pixelvergleich gibt
es seit den neuen Reihen: Oberliga `folge06_01256`, `duell_s2a_01138`, Zweite Liga `folge17_02406`, `eisbaeren_f14_01518`,
Bundesliga `folge21_02149`, `folge29_00152`, 60. Minute `eisbaeren_f40_01833`. Handbuchkorrektur im `infofile`: WM-Platzierungsspiele 9–12 (Verlierer/Sieger der
Spiele 5–8).

## Paarungen Liga (Spur `paarungen-liga`, Runde 5)

Kacheln „Paarungen 1. Liga“, „Paarungen 2. Liga“, „Paarungen Oberliga“ → `LeaguePairingsScreen`. Der Aufbau stammt aus der
statischen Disassemblierung von em.exe und ist seit Runde 6 an Videobildern bestätigt (keine Abweichung, Kennzahlen im
Abschnitt [Pixelvergleich Runde 6](#pixelvergleich-runde-6-spur-pixel-wettbewerbe)). Aufbau und Farben stehen im Klassenkommentar.

| Befund | Fundstelle |
|---|---|
| Kachel → Seitenwähler 0xF8:0x3E (Seite, Liga, 0) → Seite 7 → Bildschirmfunktion 0x128:0x39 | Datei 0x43150 (Sprungtabelle), 0x4E8A3 |
| Fenster (4 | 15) 312 × 152, drei Knöpfe (48 × 38) bei x = 30 / 140 / 250, y = 180; Pfeile aus kb\4 | 0x4E8A3 ff. |
| Kopfzeile „Liga   n.Spieltag  t.m.“ (Flow, Farbe 10, Schatten 28); n hat Mindestbreite 2, wenn der zuvor gezeichnete Tag gespielt war | 0x4E8A3 ff. |
| sechs Zeilen y = 48 + 20 k: Namen, „n. Platz, Stärke m“ (Mini), Ergebnis „g:g“ bzw. „--:--“ | 0x4E8A3 ff. |
| Start: gespielte Tage + 1 (nach dem Ende: 1); Pfeile blättern mit Umlauf; Rechtsklick/Esc zurück | 0x4E8A3 ff. |
| Mittlerer Knopf → Seite 1: Bundesliga „Play-Off Spiele“ (0x32E23, Wettbewerb 2), sonst „Aufstieg  n.Liga“ (0x31CD5, Wettbewerb 1); deren Knopf „Liga“ zurück (Spur `ui-rest`, A280) | Datei 0x4F059, 0x3AA21, 0x33A99, 0x32A85 |
| Klick auf eine Begegnung (k = (y − 40) / 20, Gast ab x = 161) → Vereinsfenster; ebenso auf den Seiten „Play-Off Spiele“ und „Aufstieg“ | Datei 0x4F079, 0x33AAF, 0x32944 |
| Zuletzt gezeigte Seite DGROUP 0x5125 für alle drei Kacheln, Startwert 7, Saisonwechsel setzt zurück | Datei 0x4587E, 0x564AF |

**[APPROX]:** Stärkewerte (`StrengthTable`) sind eine Näherung des Remakes. Der Spielplan folgt seit Runde 17 dem Original
(`Schedule.ForSlots`, Datei 0x4E7C7 über die Satzfolge; A113, Spur `wettbewerbe-rest`), ebenso die Termine der Aufstiegsrunde
(`RelegationGroup.DateIndices`, A142). Die Trefferfläche der Pfeilknöpfe ist der Rahmen (48 × 38). Play-Offs kennen keine
Verlängerungsmarke (zwei Punkte).

**Pixelvergleich (Spur `ui-rest`, Runde 17)** – Verfahren wie unten (Runde 6), Mauszeiger maskiert; Abläufe `pixel-playoff`,
`pixel-aufstieg` (`Tools/Scenarios/PlayoffAufstiegVideo.cs`):

| Bildschirm | Vorlage | Abweichung / > 40 | pegelbereinigt |
|---|---|---|---|
| Play-Off Spiele, alle drei Runden | `folge21_02150` | 4,1 / 0,5 % | 3,4 / 0,5 % |
| Play-Off Spiele, alle drei Runden | `folge23_02017` | 4,2 / 0,5 % | 3,5 / 0,5 % |
| Aufstieg 2.Liga, vier Termine gespielt | `folge06_01257` | 3,7 / 0,3 % | 2,8 / 0,3 % |
| Aufstieg 2.Liga, vor dem ersten Spiel | `folge07_03307` | 3,6 / 0,3 % | 2,8 / 0,3 % |

## Pixelvergleich Runde 6 (Spur `pixel-wettbewerbe`)

Die Wettbewerbsbildschirme, die bisher nur aus em.exe gebaut waren, gegen die neuen Referenzreihen (`docs/referenz-videos.md`).
Bildschirmfotos mit nachgestelltem Zustand (Vereine, Plätze, Stärken, Ergebnisse, Datum und gelb markierte Vereine wie im Bild):
`emtool screens gamedata <ziel> pixel-debpokal | pixel-auslosung | pixel-paarungen | pixel-europapokal | pixel-wm`
(`Tools/Scenarios/WettbewerbeVideo.cs`); jedes Bild heißt wie seine Vorlage.

**Verfahren** (wie bei den Modusknöpfen): Grauwerte (0,299 R + 0,587 G + 0,114 B), eigenes Bild bilinear verschoben – beste
Verschiebung im Raster ±1,5 Pixel zu 0,25 –, Gauß-Weichzeichnung σ = 0,6; Kennzahl = mittlere absolute Abweichung / Anteil der
Pixel mit Abweichung > 40. Maskiert: Mauszeiger, Sprecher unten links (Eisbären-Reihen), bei den Anzeigen „60.MINUTE“ außerdem
Kopfzeile und Knopfbereich. „Pegelbereinigt“ zieht den Median der Helligkeitsdifferenz ab (Reihen mit abweichendem Videopegel).

| Bildschirm | Vorlage | Abweichung / > 40 | pegelbereinigt |
|---|---|---|---|
| DEB-Pokalspiele, erste Runde mit zwei Ergebnissen | `folge13_02545` | 6,3 / 2,6 % | 5,6 / 2,6 % |
| DEB-Pokalspiele, erste Runde ohne Ergebnisse | `duell_s2a_01217` | 6,9 / 3,8 % | 6,1 / 3,8 % |
| DEB-Pokalspiele, Achtelfinale | `duell_s6a_03100` | 6,4 / 3,6 % | 5,5 / 3,6 % |
| DEB-Pokalspiele, Endspiel | `eisbaeren_f60_02758` | 5,9 / 3,0 % | 5,2 / 3,0 % |
| Live-Auslosung, Frage (32 Plätze) | `folge01_00217` | 4,0 / 0,5 % | 3,4 / 0,5 % |
| Live-Auslosung, Frage (16 Plätze) | `duell_s2a_02651` | 3,3 / 0,5 % | 2,5 / 0,5 % |
| Live-Auslosung, aufgedeckt (16) | `eisbaeren_f30_01719` | 10,2 / 0,8 % | 2,9 / 0,4 % |
| Live-Auslosung, aufgedeckt (32) | `eisbaeren_f52_03358` | 7,6 / 0,7 % | 4,7 / 0,9 % |
| Paarungen Oberliga | `folge06_01256` | 5,2 / 1,9 % | 4,6 / 1,9 % |
| Paarungen Zweite Liga | `folge17_02406` | 5,3 / 1,4 % | 4,7 / 1,4 % |
| Paarungen Bundesliga | `folge21_02149` | 5,5 / 1,7 % | 4,9 / 1,7 % |
| Paarungen-Fenster in der Anzeige „60.MINUTE“ | `duell_s2a_01138`, `eisbaeren_f14_01518`, `eisbaeren_f40_01833` | 6,7 / 3,5 %, 6,4 / 2,8 %, 6,3 / 2,8 % | 5,9 / 3,5 %, 5,7 / 2,8 %, 5,7 / 2,8 % |
| Europacup Gruppe 1 / Endrunde / Gruppe 2 / Endrunde | `folge04_01241`, `01243`, `01245`, `01247` | 3,8–4,0 / 0,3 % | 3,0–3,2 / 0,3 % |
| Europacup Gruppe 2 nach den Hinspielen | `eisbaeren_f51_03346` | 7,3 / 0,5 % | 4,3 / 0,8 % |
| Europacup Endrunde nach vier Terminen | `eisbaeren_f58_01323` | 8,0 / 0,4 % | 4,4 / 0,7 % |
| WM-Endrundenspiele, Viertelfinale | `eisbaeren_f35_00646` | 19,5 / 0,9 % | 3,6 / 0,3 % |
| WM-Endrundenspiele, alle Abschnitte („60.Minute“) | `eisbaeren_f44_01330` | 7,1 / 1,7 % | 5,3 / 1,9 % |

Die verbleibenden Abweichungen sind Schriftkanten (Videounschärfe). Die Tabellen von Europapokal und WM-Endrunde rechnet das
Remake aus den eingetragenen Ergebnissen; Punkte, Tore und Reihenfolge stimmen mit allen Bildern überein.

**Befunde** (Regressionstests in `tests/EishockeyManager.UI.Tests/PixelWettbewerbeTests.cs`, vor dem Fix rot):

| Nr. | Befund | Beleg |
|---|---|---|
| PW-01 | „DEB-Pokalspiele“: In der ersten Runde ab der zweiten Saison steht kein Rundenname, nur das Datum. Index DGROUP 0x7AD in die Namenstabelle 0xB5C („“, „Erste Runde “ …) ist beim Programmstart 1, wird beim Saisonwechsel gelöscht (0x565D3–0x565EC) und nur beim Ziehen der Runden 2–5 gesetzt (0x348E2). `[APPROX]`: ein geladener Spielstand der ersten Saison zeigt „Erste Runde“. | `oberflaeche_0400` (erste Saison) gegen `duell_s2a_01217`, `folge13_02545`; Datei 0x3322E |
| PW-02 | „DEB-Pokalspiele“: Gruppenüberschriften in Großbuchstaben („BUNDESLIGA GEGEN ZWEITE LIGA:“). | alle vier Vorlagen |
| PW-03 | Europapokal: Ergebnisse „links:rechts“ wie die Paarung, auch im Rückspiel, beide Zahlen zweistellig (vorher Rückspiel „Heim:Gast“, ohne Auffüllen). | `folge04_01241` (Dynamo 12:0 Punkte), `eisbaeren_f58_01323` |
| PW-04 | Europapokal: Termine nur ohne Merker „im Spiel“ [bp+0xA] (Datei 0x32294) – die Bilder ohne Termine sind Seiten im Spielablauf; im Hauptmenü Termine der offenen Spiele in der ersten Zeile wie bei der Aufstiegsrunde (Spur `live-seiten-rest`, `analyse/live-spieltag.md` §11). | `eisbaeren_f51_03346`, `eisbaeren_f58_01323` (Live-Seiten), `folge06_01257` |
| PW-05 | WM: K.-o.-Ansicht ist „WM-Endrundenspiele“ (Datei 0x32E23, Wettbewerb 3): Rahmen aus n = Begegnungen + 1 − 6 + Abschnitte (1/3/7, DGROUP 0x4DFD), ohne laufendes Spiel ab neun Teilen oben; Pokalbild (0 \| 66); Überschrift → Zeile 7; Ergebnis bei x = 233 (0x3394E); ungespielt „0: 0“; Knopf „Gruppe“ (136 \| 201); im Spielablauf sieben Leerzeichen vor „n.Minute“ (DGROUP 0x4E5F). Punkte = Marken (einer nach Penaltyschießen, zwei nach Tor in der Verlängerung; Runde 11, wettbewerbe-spiel Teil 1). `[APPROX]`: Anzeige im Spielablauf noch ohne Aufrufer. | `eisbaeren_f35_00646`, `eisbaeren_f44_01330` |

Ohne Abweichung: Live-Auslosung (Frage und Ziehung) und Paarungen Liga. Die Anzeige „60.MINUTE“ der Ligapaarungen im
Spielablauf (gleiches Fenster ohne Knöpfe, Kopfzeile mit Minute) gibt es im Remake noch nicht.

<details><summary>Vergleichsskript (Python, numpy/scipy/PIL)</summary>

```python
# python3 -I vergleich.py <eigen.png> <video.png> auto [x0,y0,x1,y1 ...]   (Masken: x0/y0 inklusive, x1/y1 exklusive)
import sys, numpy as np
from PIL import Image
from scipy import ndimage
own_path, ref_path, masks = sys.argv[1], sys.argv[2], [tuple(map(int, m.split(","))) for m in sys.argv[4:]]
gray = lambda p: np.asarray(Image.open(p).convert("RGB"), dtype=float) @ [0.299, 0.587, 0.114]
own0, ref = gray(own_path), gray(ref_path)
valid = np.ones_like(ref, dtype=bool)
for x0, y0, x1, y1 in masks:
    valid[y0:y1, x0:x1] = False
blur = lambda dx, dy: ndimage.gaussian_filter(ndimage.shift(own0, (dy, dx), order=1, mode="nearest"), 0.6)
grid = [v / 4 for v in range(-6, 7)]
dx, dy = min(((x, y) for x in grid for y in grid), key=lambda p: np.abs(blur(*p) - ref)[valid].mean())
o = blur(dx, dy); d = np.abs(o - ref)[valid]
level = np.median((ref - o)[valid]); lv = np.abs(o + level - ref)[valid]
print(f"Versatz ({dx:+.2f} | {dy:+.2f}) {d.mean():.1f} / {100 * (d > 40).mean():.1f} %, pegelbereinigt {lv.mean():.1f} / {100 * (lv > 40).mean():.1f} %")
```
</details>
