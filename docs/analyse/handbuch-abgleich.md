# Abgleich Original-Handbuch ↔ Remake (Spur `handbuch`, Runde 30)

**Quelle:** gescanntes Handbuch der DOS/Amiga-Ausgabe (© 1993 Software 2000, 60 Seiten) im Referenz-Repo unter
`original/handbuch/` (PDF und Texterkennung `handbuch-ocr.txt`, Referenz-PR #49). Gedruckte Seitenzahl = PDF-Seite.
Wiedergabe nur sinngemäß mit Seitenangabe (Regel 2.1). **Stand:** `main` `cec4805`, PR #1193, 07.12.2026.

**Vorgehen:** 92 überprüfbare Aussagen (Regel, Zahl, Ablauf, Bedienung) erfasst und gegen Code, Tests und `docs/` geprüft; wo
Code oder Doku eine em.exe-Fundstelle nennen, gilt diese (Regel „wie im Original“ meint das Programm). Zahlen und Tabellen der
Seiten 13–14, 20–21, 24–25, 30–31, 33–34, 36–38, 41, 46–47, 49–50 mit neuer Texterkennung (300 dpi) und Sichtprüfung des PDF
nachgeprüft: alle Zahlen der Texterkennung bestätigt (einziger Lesefehler: S. 21 „| Millionen“ = 1 Million). Die
Kachelzuordnung der Statistiken (H-D7) zusätzlich am Video `oberflaeche_1637`/`_1638` geprüft.

**Einstufung:** stimmt · Remake weicht ab · im Remake nicht vorhanden · Handbuch widerspricht em.exe (dann gilt em.exe) ·
nicht prüfbar · offen (Beleg fehlt, Prüfung nötig). IDs H-A… (Vormenü, Optionen, Gemischtes), H-B… (DEB-Auslosung,
Hauptmenü, Spieltag), H-C… (Finanzen, Werbung, Stadion, Kader), H-D… (Aufstellung, Taktik, Statistiken, Wettbewerbe,
WM-Modus, Saisonende). Pfade relativ zu `src/EishockeyManager.`.

**Ergebnis:** 3 neue belegte Abweichungen (Issues #1194–#1196), 3 bekannte bewusste Abweichungen, 8 offene Punkte, 20 Aussagen
„Handbuch widerspricht em.exe“ (teils nur in Einzelheiten); die übrigen Aussagen bestätigt oder nicht prüfbar (Installation, Amiga, Support, Historisches).

## 1. Abweichungen und Lücken

### 1.1 Neu belegt (je ein Issue, Label `handbuch`, P3)

| ID | Seite | Handbuch (sinngemäß) | Remake | Fundstelle | Einstufung | Vorschlag | Issue |
|---|---|---|---|---|---|---|---|
| H-D7 (mit H-D8, H-D9) | 32–33 | Statistik-Kacheln: „Totale“ = Serien, Einnahmen/Ausgaben, Zuschauer; „Früher“ = Ewige Tabelle; „Verein“ = Verlauf 50 Jahre | Totale öffnet die Ewige Tabelle, Früher den Verlauf, Verein die Serien | `UI/Screens/Statistics/EternalTableScreen.cs:139`, `:142`; `ClubStatisticsScreen.cs:398`; em.exe Menüsprung 0x457E1 (Index 0–2 → 0x2D5AE, 0x2E356, 0x2C1EE); Video `oberflaeche_1637` (Zeiger auf „Früher“) → `_1638` Ewige Tabelle | weicht ab | Anmeldung tauschen, Doku nachziehen; V-Kandidat, klein, Plan-Nachtrag (Verhaltensänderung → Nutzer) | #1194 |
| H-B21 | 42, 44 | Nach dem Spieltag zeigt ein weiterer Rechtsklick die neue Tabelle; Ausgabe je Liga in den Einstellungen schaltbar | Schalter „Tabelle“ der Meldungsmatrix wird geführt, aber nie gelesen; nach dem Spieltag nur Ergebnisseiten | `Core/GameOptions.cs:13`, `:89` (kein Leser von `ReportKind.Table`); em.exe 0x37889 (Schalter DGROUP 0x21F + 3 · Liga) | nicht vorhanden | Tabelle nach dem Spieltag bei gesetztem Schalter; V-Kandidat, klein–mittel, Plan-Nachtrag | #1195 |
| H-D21 | 49 | Saisonende-Symbol Europa-Karte: für den Europapokal qualifiziert | Symbol 7 fehlt im Fenster „Saisonende“ | `UI/Screens/SeasonEndSummaryScreen.cs:50-60`; em.exe 0x2726D → 0x34872; `docs/analyse/inventur.md` A390 (offen seit Runde 17) | nicht vorhanden | umgesetzt in Runde 35 (`CompetitionModule.NextSeasonGermanEntrants`, Symbol 7 nach den Einzelprämien) | #1196 |

### 1.2 Bekannt und bewusst (kein neues Issue)

| ID | Seite | Handbuch | Remake | Fundstelle | Stand |
|---|---|---|---|---|---|
| H-A3 | 10 | Klick auf die Kopfzeile des Vormenüs ruft „Laden“ auf | Laden nur über das Notizbuch unten rechts | `UI/Screens/SetupScreen.cs:47`, `:192-196` | bereits Issue #1187 („Laden im Original über das Logo“) |
| H-A24 | 40–41 | Laufwerke, Wurzelverzeichnis, Verzeichniseingabe; ERROR.HOK bei Absturz; AUTOSAVE.HOK nach je 10 Hauptmenüs; gesicherter Stand erst nach Neustart ladbar | fester Ordner, keine Verzeichnisnavigation, kein ERROR.HOK, Autosave schaltbar, keine Ladesperre | `UI/Screens/SaveLoad/SaveLoadScreen.cs:36-39`, `AutoSave.cs:10-22`; `docs/analyse/abweichungen-v1.md` (R12-D2 = C) | bewusst (E); Info per gehaltener rechter Taste und Zähler 10 wie im Original |
| H-A25 | 42 | Einstellungen: Systeminfo, Hintergrundgrafik und Scrolling abschaltbar | Systeminfo-Zeile fehlt, Hintergrund fest an; Scrolling schaltbar (#1462) | `Core/Ablauf/GameOptions.cs` (`[APPROX]` Index 13), `UI/Screens/GameOptionsScreen.cs` | bewusst (E), reine Darstellung |

### 1.3 Offen (Beleg fehlt, kein Issue; Prüfung per em.exe oder DOSBox)

| ID | Seite | Handbuch | Remake | Fundstelle | Was fehlt |
|---|---|---|---|---|---|
| H-A9 | 12 | Rechtsklick auf Portrait oder Wappen entfernt den Manager | Entfernen nur per Rechtsklick aufs Namensfeld | `UI/Screens/SetupScreen.cs:150-155`; `docs/anforderungen/bildschirme.md:46` | Klickauswertung der Spielvorbereitung in em.exe |
| H-A15 | 13 | Ein-Jahr-Spiel allein: Teilnahme am Europacup | Managerverein wird auf Startplatz 0 getauscht (em.exe 0x29D28–0x29D7F); EC-Teilnehmer ist „Verein 2“ (0x346D5) | `Core/NewGame.cs:96-106`, `:280-291`; `Core/CupsEurope.cs:14` | Ob der Tausch den Managerverein zum Meister/EC-Teilnehmer macht (Platz- vs. Vereinsindex) |
| H-B15, H-D18 | 26, 45 | Unbelegte bzw. gesperrte Kacheln im WM-Modus zeigen einen Sternenhimmel | leere Felder Fisch, gesperrte kb\3 (157\|203) | `UI/Screens/MenuTiles.cs:6-7`; `UI/Screens/Competitions/NationalMenu.cs:12-17` | Bildinhalt kb\3 (157\|203), Füllung leerer Felder im Bundestrainer-Menü |
| H-C1 | 19 | Kreditkästen: Schuld rot, Guthaben grün | Kastenbeschriftung immer Farbe 212 | `UI/Screens/Manager/FinanceScreen.cs:628-641` | Farbe im Video bzw. em.exe 0x5811F ff. |
| H-D17 | 39 | Stärken: Deutschland gelb, wenn man Bundestrainer ist | gelb nur für Managervereine | `UI/Screens/Statistics/StrengthScreen.cs:138`, `:152` | Färbung über Vereinsfeld 0x16 in em.exe |
| H-A4, H-A13, H-A18 | 11, 13, 14 | 3 Damen/9 Herren; Levelnamen (Baby … Opa); Nagel statt Block | 12 Köpfe, 6 Level, Sperrsymbol – nur Grafik | `Core/GameSetup.cs:32-53`; `Core/Highscore.cs:254-267` | Bildinhalte, ohne Spielwirkung |

## 2. Handbuch widerspricht em.exe (em.exe gilt, kein Auftrag)

| ID | Seite | Handbuch | em.exe / Remake | Fundstelle |
|---|---|---|---|---|
| H-B1 | 14 | Startknopf „Alles klar“ | „Aber klar“ | `UI/Screens/Competitions/DebCupDrawLive.cs:79` (DGROUP 0x132D) |
| H-B2 | 15 | Unterklassige haben im DEB-Pokal immer Heimrecht | Heimrecht in Spiel 1 und 3, Spiel 2 getauscht | `Core/CupsDeb.cs:13-14`, `:131-133` (0x347EF, 0x34DCD) |
| H-B3 | 15 | Linksklick während der Auslosung → sofort Spielplan | Klick deckt alles auf, erst der nächste führt weiter | `DebCupDrawLive.cs:67-68` (DGROUP 0x5A16, 0x34A88) |
| H-B5 | 15 | Verlängerung als Sudden Death über 2 × 5 Minuten | Verlängerung läuft beide Abschnitte voll, dann Penaltyschießen | `Core/MatchEngine.Minutes.cs:451-452` (0x36B5D, 0x37176–0x37295) |
| H-B20 | 44 | Knopf links unten gedrückt halten = Höchstgeschwindigkeit | Umschalter (an: Geschwindigkeit 70, Torszenen aus) | `Core/LiveClock.cs:19-20` (0x38DBB–0x38E19) |
| H-C3 | 20 | Kursverlauf 30 Tage | 36 Tage | `Core/FinanceStocks.cs:11-12` (DGROUP 0xD0F4) |
| H-C4 | 20 | Verleihender Manager erhält 2,5 % je Monat | Anzeige 2,5 %, gebucht werden 2 % | `Core/FinanceMonthly.cs:139-152` (0x3ED4F–0x3EE6B) |
| H-C7 | 21 | Verkauf von Aktien gebührenfrei | 1,5 % auch beim Verkauf | `Core/FinanceStocks.cs:215-227` (0x5915F–0x5952D) |
| H-C8 | 22 | Firma mit dem höchsten Ansehen wird automatisch gezeigt; Lautsprecherfläche | Klick zeigt den laufenden Vertrag; Flächen: Eistafel 1 (Überdachung), Eistafel 2 (Kühlanlage) | `UI/Screens/Manager/AdvertisingScreen.cs:202` (0x2B633); `Core/FinanceSponsors.cs:4-24` |
| H-C12 | 29 | Spalte „SE“, „VDAUER“ | „ST“, „V.DAUER“ (DOSBox-Bild) | `UI/Screens/Team/ContractsScreen.cs:292-301` |
| H-C13 | 30 | Versicherung: Verletzung 6-fache Prämie, Kündigung nach einem Monat | 4-fache Prämie; Versicherung bis Saisonwechsel gesperrt | `Core/Player.Contract.cs:318-322` (0x7089); `:44-50` (0x4AA74) |
| H-C14 | 30 | Transferliste: Kürzel blau = eigener, rot = Ausländer | Kürzel nach Spielerart gefärbt (Video) | `UI/Screens/Team/TeamUi.cs:10-15` |
| H-C19 | 49 | Saisonende: drei Monate ohne Eingriff | 1. Mai – 9. September, vier Monatsabschlüsse | `Core/GameState.DailyRun.cs:398-415` (0x564D2–0x56593, A526) |
| H-C21 | 51 | Sauna auch in der Sommerpause | Sommerpause ohne Training (nur Bau, Tagesabschluss, Heilung) | `Core/GameState.DailyRun.cs:418-431` (A526) |
| H-C22 | 51 | Späher mit Tageskonditionen | Preis nur an Angebotstagen neu gewürfelt | `Core/FinanceTalent.cs:59-68` (0x3EEAB–0x3EF4E) |
| H-D6 | 29 | Reiter 1–4 = Speicherplätze für Taktiken | Reiter 1–4 = Blöcke (Werte je Block) | `UI/Screens/Team/TacticsScreen.cs:12`, `:39-40` (DGROUP 0xCAE9) |
| H-D10 | 33 | Torhüter nach 400 Minuten | Liste ab 399, Sortierung ab 400 Minuten | `Core/StatisticsPlayers.cs:57-60` (0x263FD, 0x25FC7) |
| H-D11 | 34 | WM-Statistik: linke Spalte Durchschnitt | Punktsumme Σ(9 − Platz) | `Core/CupsNational.WorldCupHistory.cs:35-41` (0x3B216) |
| H-D14 | 36–37 | WM-Endrunde: Halbfinale Sieger 1–3/2–4, Platzierungsspiele wie gedruckt (in sich widersprüchlich) | HF Sieger VF1–VF2 und VF3–VF4; Spiele um 5.–8. und Finale/Platz 3 nach Termin 8 | `Core/CupsWorld.cs:47-52`, `:72-80` (0x30F8B) |
| H-D19 | 46 | WM-Transfer: Ausländer hellblau, nicht einsetzbar | kein Widerspruch: Zeile in Farbe 3, Klick ohne Wirkung | `UI/Screens/Competitions/NationalSquadScreen.cs` (0x3C603, 0x3C952) |

Zum Saisonende-Symbol „Opa“ (S. 49, Ausscheiden wegen Alter oder Invalidität) kennt die belegte Symbolfolge von em.exe kein
Gegenstück (`docs/reverse-engineering.md`, Saisonende-Symbole 0x06CA6) – ebenfalls kein Auftrag.

## 3. Bestätigte Aussagen

| Seite | Aussagen (IDs) | Fundstellen |
|---|---|---|
| 7, 11–14 | bis 4 Manager, Einstieg später (A1); Namenseingabe (A5); Vereinswahl mit Bildlauf über 4 Ligen (A6); Start nur Ligen 1–3, Tausch mit Verein der Startliga (A7); RETURN behält Namen (A8); Modus-Icons, beide aus = kein Start (A10); Bundestrainer aus den ersten Fünf (A11); „nur WM“ nur allein (A12); 6 Level, Vorgabe 4 (A13); Dauer 1/3/5/unendlich (A14); Startliga, Start-Stärke, Grundwerte (A16, A17, A19); Highscore-Bedingungen (A18) | `Core/GameSetup.cs`, `Core/NewGame.cs:242-261`, `Core/CupsNationalMode.cs:121-139`, `Core/Highscore.cs:254-267` |
| 10, 16, 25, 42 | Rechtsklick verlässt (A2); Credits und Infodatei in der Kopfzeile (A22); „Neuer“ (A20); Highscore-Liste, ein Eintrag je Name und Verein (A21); „Leider ja“ (A23) | `UI/Screens/CreditsScreen.cs`, `InfoFileScreen.cs`, `SetupScreen.cs:13-17`, `Statistics/HighscoreScreen.cs`, `QuitQuestion.cs` |
| 14–19 | Farben der Auslosung (B1 Teil); Best of Three (B4); Vereinsfenster mit Kurve und Smileys (B6); Kamera/Kopfhörer/aus, eigene Kamera, höchstens 4 (B7); „Reicht mir“ (B8); Manager-Zeile, Spielplan 1./2. Runde, 4 Runden (B9); Wettbewerbs- und Heim/Auswärts-Symbole (B10); Buch und Kontostand (B11); sechs Lampen in Handbuchfolge (B12); Nachrichten, Wappen = weiter (B13); 8 Hauptpunkte, 6 Manager-Punkte (B14) | `Core/Cups.cs:15-16`, `Core/GameState.Watch.cs`, `UI/Screens/MainMenuScreen.cs:363-379`, `UI/Screens/MenuLamps.cs:10-22`, `UI/Screens/MenuTiles.cs:19-27` |
| 43–45 | 2-Minuten-Strafe endet beim Gegentor, 5 Minuten nicht (B16); Spieltaganzeige mit Lampen, Balken, Zuschauer nur daheim, Chancen je Drittel (B17); Wappen links/rechts → Aufstellung/Taktik (B18); Drittelergebnisse, Spielzeitbalken (B19); ein/zwei Punkte hinter dem Ergebnis (B21 Teil); WM-Modus ohne Kurve, Fahne startet, danach kein Training (B22) | `Core/MatchEngine.Minutes.cs:61-65`, `UI/Screens/Live/LiveMatchScreen.cs`, `UI/LiveWidgets.cs`, `UI/Screens/Competitions/NationalMenu.cs:72-75` |
| 19–25 | Eingabezeile links leihen/rechts einzahlen, ± 1.000, Abbruch beim Verlassen (C2); Zinsen Bank 4 %, Sparbuch 1 %, Überziehung 10 %, Schuldzins Manager 2,5 % (C4 Teil); Kreditgrenzen 2 Mio./1 Mio. (C5); Kursfenster verschieben/skalieren (C6); Kaufgebühr 1,5 % (C7 Teil); 7 Banden, Trikot, TV, 10 Firmen, Option bis 36 Monate (C8 Teil); Stadion: Kostenfarbe, Rabatt und Bauzeit, 25.000 Plätze, Eintritt 10–30 DM, Bau-Übersicht (C10); Jugend 10.000/20.000/40.000 (C11) | `Core/Finance.cs:72-94`, `UI/Screens/Manager/FinanceScreen.cs`, `Core/FinanceSponsors.cs`, `Core/FinanceStadium.cs`, `Core/FinanceYouth.cs:4-9` |
| 29–32, 49–51 | Gehaltsforderung bei neuer Dauer, Prämie fest, Invalidität 60-fach (C13 Teil); Talentsucher, Kauf- und Leihpreis (C14 Teil); Gebot und Verhandlung, eigener Spieler zurück (C15); Spieltage Mi/So, 9 Trainingsarten, 14.000 + 8.000 DM je Woche bei Preisstufe der 1. Liga (C16); 4 Einheiten je Tag, 3 × 3 Balken (C17); zwei Werbetermine je Monat (C18); Laufbahnende ab 38 (C20, Ankündigung im eigenen Kader schon ab 36); Stadionunterhalt (C23); Prämien Torschützenkönig/Torhüter/Fairplay (C24) | `Core/Player.Contract.cs`, `UI/Screens/Team/TransferScreen.cs`, `Core/Squad.Training.cs:10-64`, `Core/Transfer.Squads.cs:24-75`, `Core/FinancePremiums.cs:15-23` |
| 26–28, 33–39 | Spalten der Aufstellung (D1); 22 Eingesetzte in 4 Blöcken (D2); Ein-/Ausreihen, Reserve, sechster Feldspieler (D3); Taktik-Knopf (D4); 6 Einsatzmodi, Minuten bis 20 (D5); Ewige Tabelle mit 42 Vereinen (D8 Teil, `Core/StatisticsHistory.cs:75`); Tabellen Heim/Gesamt/Auswärts, TD, Bilanz 8 Spiele (D12); Europacup 2 Gruppen à 4 (D13); WM-Viertelfinale (D14 Teil); Play-off Best of Five 1–8 … 4–5 (D15); Relegation 11./12. gegen 1./2. (D16); Stärken-Knöpfe und Moralbalken (D17 Teil); WM-Sperrtabelle (D18); WM-Kader höchstens 29, „auto“ (D19 Teil); Freundschaftsspiele: 11 Gegner, bis 8, Etat nach Erfolg (D20) | `Core/Squad.Lineup.cs`, `Core/Squad.Tactics.cs`, `UI/Screens/TableScreen.cs`, `Core/CupsEurope.cs`, `Core/Playoffs.cs`, `UI/Screens/Competitions/NationalMenu.cs`, `Core/CupsNational.cs` |
| 48–49 | Saisonende-Symbole Lizenzentzug, Ab-/Aufstieg, Torschützenkönig, Meister, Fairplay, DEB-Pokal, Europapokal, bester Torhüter, Bundestrainer, Jugendspieler (D21 Teil) | `UI/Screens/SeasonEndSummaryScreen.cs:50-90` |

## 4. Nicht prüfbar

Seiten 2–9 (Virenwarnung, Amiga, Installation und Hardware unter MS-DOS), 52 (Registrierung, Hotline), 53–55 (Historisches),
59 (Mitwirkende) sowie die Tipps auf S. 49–51 ohne Regelgehalt (z. B. Stadion früh ausbauen, Jugend fördern).
