# Zweigabdeckung von em.exe

Spur `zweigabdeckung` (#1276), Stand `main` baf2dc4, Bildschirme mit Regeln (Z-43 bis Z-56) Stand e9f00f5, 28.12.2026. Zahlen und
Zuordnung je Zweig: Stand `main` c7fe2fb, 31.12.2026 (Spur `zweige-liste`); die Zeile „übrige“ und die Summe nach den Spuren `zweige-1` bis `zweige-3`. Auf `fehlt` stehen 9 Zweige, alle aus den Funden in `zweigabdeckung-36-*.md` (Z1-04 und die Funde der Spuren `funde-live`, `funde-vertrag-markt`, `funde-verein`, `funde-bedienung`, `funde-tabellen` und `funde-mannschaft` sind erledigt). Alle Adressen sind Dateioffsets in `em.exe`. Die Zuordnung je Zweig steht in
[zweigabdeckung.csv](zweigabdeckung.csv), Werkzeug und Aufruf in `tools/reverse-engineering/zweige/README.md`.

## Ergebnis

Ein Zweig ist ein bedingter Sprung oder eine Sprungtabelle, die beim Verfolgen des Codes ab einem Funktionsanfang erreicht wird. Der Spielcode hat
**5.935 Zweige** in 320 Funktionen (5.911 bedingte Sprünge, 24 Sprungtabellen mit 179 Fällen).

| Thema | Funktionen | Zweige (Soll) | zugeordnet (Ist) | umgesetzt | ohne Wirkung | bewusst anders | fehlt | offen |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Spiel | 51 | 1042 | 1042 | 893 | 124 | 25 | 0 | 0 |
| Tagesablauf | 44 | 850 | 850 | 763 | 59 | 28 | 0 | 0 |
| Saisonwechsel | 21 | 363 | 363 | 303 | 56 | 4 | 0 | 0 |
| Wettbewerbe | 34 | 443 | 443 | 404 | 32 | 7 | 0 | 0 |
| Bildschirme mit Regeln | 5 | 680 | 680 | 633 | 27 | 20 | 0 | 0 |
| übrige (vor allem Bildschirme) | 165 | 2557 | 2557 | 2108 | 350 | 90 | 9 | 0 |
| **Summe** | 320 | 5935 | 5935 | 5104 | 648 | 174 | 9 | 0 |

Vor der Umsetzung in Runde 35 standen 179 Zweige auf `fehlt`.

Welche Funktion zu welchem Thema zählt, steht in `tools/reverse-engineering/zweige/themen.tsv`. Die Funktion 0x54C9F enthält Tagesabschluss **und**
Saisonwechsel und zählt ganz beim Tagesablauf.

„Bildschirme mit Regeln“ sind die fünf Bildschirmfunktionen, in denen nicht nur gezeichnet wird:

| Funktion | Bildschirm | Zweige | umgesetzt | ohne Wirkung | bewusst anders | fehlt | Funde |
|---|---|---:|---:|---:|---:|---:|---|
| 0x4A1DB | Vertragsverhandlung | 72 | 62 | 8 | 2 | 0 | Z-07, Z-44, Z-45, Z-49, Z-50 |
| 0x465F1 | Transferliste | 94 | 84 | 10 | 0 | 0 | Z-46, Z-48, Z-51 |
| 0x40364 | Aufstellung (Verein und Land, auch im Spiel) | 153 | 150 | 0 | 3 | 0 | Z-47, Z-52, Z-53 |
| 0x28165 | Spielvorbereitung und Managerschleife | 194 | 173 | 6 | 15 | 0 | Z-43, Z-54, Z-55, Z-56, Z-57 |
| 0x58A57 | Finanzen | 167 | 164 | 3 | 0 | 0 | – |

**Wie sicher ist das?** Beide Seiten wurden gelesen; em.exe wurde nur bei den Funden mit „nachgebildet“ ausgeführt. In den ersten vier Themen gilt: Eine zweite, blinde Zuordnung von 40 zufälligen Zweigen (10 je
Thema, ohne Schleifen) kam 35-mal zur selben Klasse. Von den fünf Abweichungen war eine ein übersehener Unterschied (0x56312, sehr selten, nachgetragen),
eine betraf einen schon gelisteten Fund (0x3487B, Teil von Z-27) und drei nur die Wahl der Klasse. Unter den „umgesetzten“ Zweigen stecken also
vermutlich noch einzelne unentdeckte Unterschiede. Für die Bildschirme mit Regeln gibt es noch keine zweite Zuordnung.

Spalte „Beleg“: **nachgestellt** = Wirkung im Remake mit einem Wegwerftest gezeigt; **nachgebildet** = die Bytes der Funktion im Emulator ausgeführt; **doppelt** = von zwei getrennten Durchgängen gefunden; sonst gelesen.
Vor jeder Umsetzung gilt `AGENTS.md` 2.6 (erst reproduzieren).

## P1 – Ergebnis, Geld oder Werte falsch

| Nr. | Zweige | Original | Remake | Wann | Beleg |
|---|---|---|---|---|---|
| Z-01 | ohne eigenen Zweig: Aufruf 0x55053–0x5505D | Der Europapokal wird an seinen Tagen auch im Modus „nur Fahne“ gespielt; der Modus wird dort nicht geprüft. | `Cups.GameState.cs:RegisterCompetitions` meldet ihn nur mit der Weltkugel an. Spiele, Einnahmen, Titel fehlen, die Zufallsfolge weicht ab. | jede Saison im Modus „nur Fahne“ | doppelt: Code und Video (`folge01_00526` mit gesperrter WM-Statistik, `folge04_01241`/`01243` mit gespieltem Europacup; laut `referenz-videos.md` beginnt erst Folge 8 ein neues Spiel) |
| Z-02 | 0x0A9DA 0x0A9E0 0x0A9E9 0x0A9EF 0x0A9F5 0x387C2 | Auch ohne Live-Verfolgung bekommt jedes Tor eines Managervereins Schütze und Vorlage. | `MatchEngine.Minutes.cs:Score` wählt nur mit Anzeigereihe Schützen. Tore und Vorlagen der eigenen Spieler bleiben 0. | sobald „Zusehen“ für den eigenen Verein aus ist oder nur Tore meldet | nachgestellt, doppelt: 8 Spieltage, Tore der Spieler 44 (live), 0 (nur Tore), 0 (aus) |
| Z-03 | 0x38D4E | Verletzt sich ein versicherter Spieler im Spiel, zahlt die Versicherung das Vierfache der Prämie, mit Meldung. | `TransferModule.PayInsurance` hat nur zwei Aufrufer: Verletzung außerhalb des Spiels und Laufbahnende. | jede Verletzung eines Versicherten im Spiel | gelesen, alle Aufrufer geprüft; `docs/spielberechnung.md` §8 nennt es offen |
| Z-04 | 0x091B6 | Minuten-Vorgabe: Fällt Reihe 4 weg, während sie auf dem Eis steht, liest das Original hinter der Tabelle weiter (Fehler des Originals). | `ChangeLines` greift auf eine fünfte Reihe zu: `IndexOutOfRangeException`, **Absturz**. | „Minuten-Vorgabe“ mit vierter Reihe. Ist sie dünn besetzt (je ein Verteidiger und Stürmer), genügt **eine** Strafe oder Verletzung; ebenso, wenn die Reihe vor dem nächsten Spiel herausgenommen wird | nachgestellt (Einzelaufruf von `ChangeLines`; im Review über normale Spieltage: Absturz bei 6 von 6 Startwerten, an Spieltag 2 bis 15); beheben, nicht nachbauen |
| Z-05 | 0x36251 | Platzwahl beim Spielstart: Meistertitel und Europapokalplatz bleiben am Platz. Wer die Düsseldorfer EG wählt, gibt beides an den verdrängten Verein ab. Ebenso der Titel des DEB-Pokalsiegers (0x387, Startwert 7 = EV Landshut). | Beides hängt am Verein, die DEG spielt im ersten Jahr Europapokal (`NewGame.cs:PlaceInStartLeague`). Beim **Hinzufügen** eines Managers bleiben Pokale und Titel dagegen schon am Platz wie im Original (`GameState.AddManager.Swap.cs`); nur der Spielstart weicht ab. | jedes neue Spiel mit der DEG oder dem EV Landshut | im Review nachgebildet und nachgestellt (20 von 20 Starts), dort eher als P2 gesehen; Eigenheit oder Fehler entscheidet der Nutzer |

## P2 – Wirkung im Spiel, selten oder klein

| Nr. | Zweige | Original | Remake | Wann |
|---|---|---|---|---|
| Z-06 | 0x3F091 0x3F093 0x3F098 | Am Monatsletzten wird die Kündigungssperre aller Versicherungen gelöscht (Handbuch: nach einem Monat kündbar). | `InsuranceLocked` bleibt, die Prämie läuft unkündbar weiter. | nach jedem Abschluss im Verhandlungsfenster |
| Z-07 | 0x4A3B3 0x4AD81 | Das Öffnen der Verhandlung verbraucht das Verlängerungsangebot, beim Schließen fällt die Meldung weg. | `Contracts.cs:Negotiate` setzt `Notice` nicht zurück: spätere Sperre trotz Verlängerung, altes Angebot nach Ablehnung weiter annehmbar. | jede Verhandlung nach einem Angebot |
| Z-08 | 0x4261C | Beim Anbieten auf dem Markt fällt die offene Meldung des Spielers weg. | `Transfer.Bidding.cs:Offer` lässt sie stehen, `HasOpenNotice` verhindert dann bis Saisonende jedes Gebot. | Verkauf mit offenem Verlängerungsangebot |
| Z-09 | 0x37B39 0x37C6F 0x37D06 0x38563 0x32BD6 0x32BFE 0x32DAE 0x32DD6 | In der Verlängerung läuft die Live-Anzeige nur weiter, wenn eine markierte Paarung gleich steht. | `LiveMatchScreen.cs:Script` zeigt 61–70 auch für fremde Paarungen, verlangt einen Klick und zieht unter Geschwindigkeit 70 bis zu zehn zusätzliche Zufallszahlen. | live verfolgte Pokalspiele, vermutlich mehrmals je Saison (doppelt) |
| Z-10 | 0x0585A 0x05863 | Die freien Spieler werden beim Spielstart nur bei endloser Dauer auf die Vereine der eigenen Liga verteilt, sonst behalten sie ihren Verein. | `DistributePoolAtStart` verteilt immer. | jeder Spielstart mit begrenzter Dauer oder „nur Weltkugel“ (doppelt; Auszählung FILE09/28/29 gegen FILE01/05/10/15) |
| Z-11 | 0x087B3 0x087D5 0x0A447 0x0A44E | Minuten und Gegentore zählen bei dem Torhüter, der gerade auf dem Eis steht. | `CreditLineup` bucht alles beim Torhüter am Spielende. | Torhüterwechsel, Verletzung, leeres Tor |
| Z-12 | 0x0920C | Mit besetzter vierter Reihe wird nicht nach Energie gewechselt, nur zwischen Reihe 1 und 2 (nicht gesetzter Zähler, jetzt nachgerechnet, A095). | `LinesByEnergy` sortiert alle vier Reihen. | vierte Reihe im Modus „energiestärkster Block“; Eigenheit oder Fehler entscheidet der Nutzer |
| Z-13 | 0x27ACB 0x27AD4 0x27AF2 0x27B02 0x27B16 0x27B24 0x27B2A 0x27B38 0x27B41 | Am Saisonende folgen die Meldungsschalter (Drittelpause, Ergebnisse, Tabelle) den neuen Ligen der Manager. | Die Schalter bleiben (`WritableReports`). „Ergebnisse“ steuert auch, wie fremde Play-offs gerechnet werden. | nach Auf- oder Abstieg, wenn ein Schalter an ist |
| Z-14 | 0x55731 | An den WM-Tagen 2–8 kommt nur der Bundestrainer an den Zug. | Vorher ist jeder Vereinsmanager am Zug (`GameState.HotSeat.cs:StartTurns`); Tests und `docs/wettbewerbe.md` beschreiben das als Original. | jede Saison mit Bundestrainer im Modus mit beiden Knöpfen; DOSBox-Bild wäre sinnvoll |
| Z-15 | 0x56429 | Das Spielende richtet sich nach dem Kalenderjahr. | Gezählt werden eigene Rückblicke, nach einem Import ab der zweiten Saison endet das Spiel zu spät. | importierte HOK-Stände mit 3 oder 5 Saisons |
| Z-16 | 0x42F95 | Kauf und Leihe tragen den Managerverein in den Pool ein. | `Transfer.Bidding.cs:Move` lässt den alten Verein stehen; am Saisonwechsel weichen Poolverteilung und Zufallsfolge ab. | jede Saison nach Käufen |
| Z-17 | 0x3094E 0x3097C 0x309A2 | Europapokalstufe des Managers 2 (Gruppe) bzw. 4 (Endrunde). | Bestenliste rechnet mit 1 bzw. 2, der Export schreibt fest 0x1E. **Widerlegt A059/R21-E1** („Original schreibt die Kennzahl nie“): neu vorlegen. | jede Saison im Europapokal |
| Z-18 | 0x34D71 | Der DEB-Pokalsieger steht auf Stufe 6. | Stufe 5, dadurch 7–8 Punkte zu wenig in der Bestenliste. | vom Endspiel bis zur neuen Auslosung, auch am Spielende (doppelt) |
| Z-19 | 0x31C94 0x31C9B | Meister und Siegerfoto stehen immer erst am fünften Endspieltermin fest. | Schon am Tag des dritten Sieges. Folge: Der Import eines Originalstands von Tag 201–207 nach 3:0 oder 3:1 dürfte abbrechen (`ApplyPostseason`, nur gelesen). | häufig; Abbruch nur bei solchen HOK-Ständen |
| Z-20 | 0x38BEE 0x38A5E | Verletzungen und Zählung der Feldspieler auch ohne Live-Verfolgung des eigenen Landes. | `NationalLiveTeam` nur mit Anzeigereihe. | Bundestrainer schaltet das Zusehen aus |
| Z-21 | 0x55CDB | 500.000 DM Pokalprämie vor der Schuldenprüfung. | Danach: Zwangsabstieg bei etwa −1,17 bis −0,67 Mio. DM trotz Pokalsieg. | sehr selten |
| Z-22 | 0x552EF 0x55329 | Am 14. April werden die Teamwerte der Managervereine neu berechnet. | Entfällt; berührt leicht die Grundeinnahmen Mai bis August. | jede Saison, kleine Beträge |
| Z-23 | 0x0A858 0x0A87C 0x35908 0x549AA 0x549B9 | Leeres Tor gilt auch ohne Live-Verfolgung; keine Strafe unter acht **Eingesetzten der Aufstellung**; Belastung wird vor dem Spiel auf 50–150 begrenzt. | Leeres Tor nur mit Anzeigereihe; geprüft werden die Gesunden des ganzen Kaders vor dem Spiel; Begrenzung nach dem Spiel. | selten |
| Z-24 | 0x07654 0x42D1C | Vereinsangebot verfällt nur mit offener Meldung; ein Spieler, dessen Platz schon dem eigenen Verein gehört, umgeht die Grenze von 29. | Verfall auch ohne Meldung; Grenze gilt immer. | sehr selten; das zweite ist vermutlich ein Fehler des Originals |
| Z-25 | 0x35642 0x357C4 | Strafbank: Eintrag von Platz 1 bleibt stehen. | wird verschoben. | bekannt, #1412 |
| Z-43 | 0x29CD5 0x29D7F | Platzwahl beim Spielstart: Gesperrt sind Platz 0 **und der Meisterplatz**, denn die Auslosung des Europapokals (0x298B1) läuft vorher. Gehört zu Z-05. | `NewGame.cs:PlaceInStartLeague` nimmt eine leere Tabelle an und sperrt nur Platz 0. Der Verein kann auf dem Meisterplatz landen, weitere Würfe fehlen. „Eine Saison, ein Manager“: Original Platz 0 oder Meisterplatz, Remake immer Platz 0. Der Kommentar „Tabelle noch leer“ (`[ORIGINAL]`) ist falsch. | etwa jeder zehnte Start in der Bundesliga; jedes Spiel über eine Saison |
| Z-44 | 0x4A708 | Hat der Spieler von sich aus eine Verlängerung angeboten, sind Laufzeit und Gehalt gesperrt („ist im Moment nicht verhandlungsbereit“). Man kann das Angebot nur annehmen oder abbrechen. | `Contracts.cs:Availability` lässt neu verhandeln, auch über eine längere Laufzeit. | jede Verhandlung nach einem Angebot, bis zum Saisonende |
| Z-45 | 0x4AC23 0x4AC28 0x4AC33 0x4AC35 0x4AC3A 0x4AA5A | Bleiben Laufzeit und Gehalt gleich, ist der Vertrag sofort angenommen. Ein leeres Gehaltsfeld heißt „bisheriges Gehalt“, auf das Drittel genau. | Nach einem Klick ins Gehaltsfeld ohne Eingabe (oder mit demselben Betrag) würfelt `Contracts.cs:Decide`: **meist abgelehnt und 10 bis 18 Tage gesperrt.** Bei einem Gehalt mit Drittelrest wird auch die leere Eingabe mit gleicher Laufzeit abgelehnt. | jeder Klick ins Gehaltsfeld ohne neue Laufzeit, gefolgt von „Mach' ich!“ |
| Z-46 | 0x47A8F 0x47A98 | Scheitert die Vertragsverhandlung nach einem Kauf vom Computermarkt, auch durch „Abbruch“, ist der Spieler für diesen Manager gesperrt („Angebot wurde bereits abgelehnt.“). | `Transfer.Purchase.cs:Sign` und „Abbruch“ sperren nicht, der Kauf lässt sich beliebig oft neu versuchen. | jede gescheiterte Verhandlung nach einem Kauf |
| Z-47 | 0x4128F 0x4129C | Im laufenden Spiel lässt sich nur aufstellen, wer vor dem Spiel eingesetzt war; bei den übrigen bleibt der Klick ohne Wirkung. | `Squad.Lineup.InMatch.cs:ClickPlayerInMatch` stellt jeden Spieler des Kaders auf, auch als 23. Mann (ebenso beim Land). | Eingriff im Live-Spiel, wenn nicht alle Spieler eingesetzt sind |
| Z-48 | 0x4784C 0x47A42 | „Schon 29 Mann“ kommt erst nach der Annahme des Gebots und der Geldprüfung; ein zu niedriges Gebot wird vorher abgelehnt und sperrt. | `Transfer.Bidding.cs:Bid` prüft den Kader zuerst: keine Sperre, keine Würfe. | Gebot mit vollem Kader |

**Beleg für Z-43 bis Z-48** (Original nachgebildet, Remake nachgestellt; Z-48 am Original nur gelesen):

| Nr. | Original | Remake |
|---|---|---|
| Z-43 | Review PR #1496: gesperrt sind Platz 0 und der Meisterplatz | 60 Starts mit Köln: 7-mal auf dem Meisterplatz; eine Saison: 20 von 20 auf Platz 0 |
| Z-44 | gemerkter Wert 102 an Tag 100: Meldung statt Eingabe; an Tag 233 frei | Angebot über 2 Jahre: Felder frei, 4 Jahre angenommen |
| Z-45 | 2 Jahre und 9.000 Drittel unverändert: angenommen, 0x49A3B nicht gefragt | 500 Verhandlungen mit gleichem Gehalt: alle gewürfelt, 434 abgelehnt und gesperrt |
| Z-46 | Marktplatz +0x1A danach 0x81; beim Kauf von einem Manager 0 | dreimal nacheinander geboten und gescheitert, nie gesperrt |
| Z-47 | nicht eingesetzt, beide Maustasten: +0x0A und +0x15 bleiben 0 | aufgestellt, danach 23 Eingesetzte |
| Z-48 | gelesen | 29 Mann, Gebot 1.000 DM: „Schon 29 Mann“ ohne Wurf und Sperre |

## P3 – Anzeige, Export, praktisch nie

| Nr. | Zweige | Unterschied |
|---|---|---|
| Z-26 | 0x44FA3 0x450DD 0x44E15 0x44D6A | Mehrere Manager, Pokal-, Europapokal- oder Play-off-Tag ohne eigenes Spiel: Original „Spielfrei“ mit Symbol des Tages, Remake kündigt das nächste Ligaspiel an (irreführend, doppelt). |
| Z-27 | 0x27275 0x3488A | Fenster „Saisonende“: Symbol 7 (Europapokal) fehlt, bekannt #1196. |
| Z-28 | 0x27462 0x2746F 0x27476 0x27480 0x27488 0x2767B 0x27B47 | Fenster „Saisonende“: Symbol 11 bei Laufbahnende oder Invalidität fehlt. #1196 bestreitet das „Opa“-Symbol; em.exe zeichnet es an fester Stelle (Bildzelle nicht angesehen). |
| Z-29 | 0x4B5CB | Meldungen zu Laufbahnende und Invalidität zeigt das Original sofort am Saisonende und löscht sie; im Remake kommen sie erst im ersten Menü der neuen Saison. |
| Z-30 | 0x4CB3D 0x4CBBD 0x4CA9D 0x4CAB3 0x4C99D 0x4C75E 0x26F3A | Titelfenster: Kopf und Name des Managers unter seinem Titel fehlen (doppelt); lange Namen beim Europapokalsieger ungekürzt; „Wer weiß...“ beim Europapokal im Modus „nur Fahne“ (Folge von Z-01); im Modus „nur Weltkugel“ dürften Titel- und Ereignisfenster nicht erscheinen. |
| Z-31 | 0x26BB6 0x26B0E | Rangliste am Saisonende: Klick auf Spieler der Transferliste bleibt ohne Folge, Klick neben dem Fenster wirkt. |
| Z-32 | 0x45277 0x42B00 | Zug des Bundestrainers: Remake löscht das Kennzeichen „neue Nachricht“ des Vereinsmanagers; Lampe 1 bleibt trotz offener Meldung zu WM-Spielern grün. |
| Z-33 | 0x54F0C 0x54F2E 0x54F37 0x54F92 0x3EFF1 | Meldungen altern im Remake nur an Tagen mit Halt; die Meldung zur Verlängerungsoption eines Werbepartners bleibt 3 statt 1 Menütag. |
| Z-34 | 0x54EA7 0x4B191 | Reihenfolge der Nachrichten, bekannt #1414. |
| Z-35 | 0x45555 0x458FE | Kachelauswahl nach „und tschüß“ (bekannt #1247) und nach dem Laden geht verloren. |
| Z-36 | 0x30FF7 0x3100D 0x30E90 0x313AF | WM-Tabellen nach jedem Gruppentermin fehlen; Banner „Weltmeisterschaft“ und „Europacup“ fehlen an Tagen ohne eigenes Spiel. |
| Z-37 | 0x38596 0x38611 | Seiten nach dem Drittel erscheinen im Original auch ohne Live-Anzeige (offen in [live-spieltag.md](live-spieltag.md) §8, ohne Marke am Code). |
| Z-38 | 0x44F24 0x44F2B 0x45400 0x4540C 0x45412 0x45419 0x45428 0x4543F 0x274F7 0x27B5F 0x33D65 0x54D23 | Versteckter Dauerlauf (Klick im Hauptmenü genau auf 318, 239; DGROUP 0x1DB) fehlt, ohne Marke und ohne Entscheidung des Nutzers. Der Kommentar in `LiveClock.cs`, der Wert werde nur gelesen, ist falsch (geschrieben bei 0x45436). Nach einer Entscheidung „nicht nachbauen“ sind die Zweige „bewusst anders“. |
| Z-39 | 0x37D1A 0x37D20 0x37D27 | Linksklick genau auf (0, 0) öffnet im Live-Spiel die Optionen. |
| Z-40 | 0x3E7D3 0x37831 0x0850F 0x0866B | Nur Export: gemerkte Einnahmen mit Zinsertrag, Strafbank des Landes nach dem Spiel (verwandt #1407), Linienwechsel-Modus, Energie an Tagen ohne eigenes Spiel (verwandt #1410). |
| Z-41 | 0x54CC2 | Spielstart: eine zusätzliche Werbebewertung fehlt, nur die Zufallsfolge eines neuen Spiels verschiebt sich. |
| Z-42 | 0x0A473 0x54217 0x50BDC 0x55AE8 0x55B34 0x56312 | Praktisch nie: Gegentore über 255; Tor mit unter vier Eingesetzten; Ligaspiel mit genau 30 Heimtoren; Bestenliste ab der 51. Saison; beide Pfeile bei doppeltem Zwangsabsteigerplatz (nur hergeleitet). |
| Z-49 | 0x4A806 0x4AA5A | Verhandlung am Saisonende: Eine leere Eingabe nimmt die zuletzt eingegebene Laufzeit bzw. die Forderung dazu, im Remake Laufzeit und Gehalt vom Öffnen des Fensters. |
| Z-50 | 0x4A640 0x4A646 0x4A765 0x4A76E | Verhandlung: Klicks wirken auch auf die Beschriftung der Zeile (x 3 bis 157), im Remake erst ab x 76. Steht die Maus nach der Absage genau auf (0, 0), lässt das Original die Eingabe trotz Sperre zu (versteckt). |
| Z-51 | 0x46AAA 0x46AB0 0x46BE2 0x46C0C 0x46CDB 0x46CF8 0x46DA1 0x472B3 0x474EE 0x47AED | Transferliste: Rechtsklick auf einen Spieler zeigt im Original seine Daten, im Remake verlässt er den Bildschirm. Kauf und Leihe gelten im ganzen Eintrag (Grenze x 250), im Remake nur in der Preiszeile. Ein Linksklick verlässt den Bildschirm nur oberhalb von y 14, im Remake auch neben und unter den Fenstern. Die Herkunft heißt „von“ statt „vom“, bei Spielern eines Managers steht dessen Name. Ein leeres Gebot bricht still ab. Ohne eigenen Zweig: Verkaufen geschieht ohne Rückfrage; nach „unfair“ folgt noch „Ihr Angebot wurde abgelehnt.“. |
| Z-52 | 0x40955 | Aufstellung: Linksklick oberhalb von y 14 verlässt den Bildschirm, im Remake nicht. |
| Z-53 | 0x40E75 | Aufstellung: Ein Genesener trägt seine alte Reihe noch. Der erste Linksklick auf ihn prüft im Original weder Reihe noch Art, ein Torhüter kommt so in eine Feldreihe (nachgebildet; vermutlich ein Fehler des Originals). |
| Z-54 | 0x285F2 0x285FB 0x28605 0x28672 0x2869D | Spielvorbereitung, versteckt: Rechtsklick genau auf (318, 239) startet sofort ein Spiel mit festem Managernamen (DGROUP 0x4B4B), Kopf 0 und dem Verein auf Platz 0. Fehlt ohne Marke. |
| Z-55 | 0x284CA 0x289D4 0x289DA 0x289E1 0x289E7 0x28A05 | Spielvorbereitung: Der Notizblock unten links hängt nur, wenn die Einstellungen für die Bestenliste zählen, sonst bleibt ein leerer Haken (kb\1, zwei Bilder übereinander). Das Remake zeichnet immer den Block. |
| Z-56 | 0x28B19 0x28B49 0x2926A 0x29273 0x29279 0x293EF 0x29438 0x29453 | Spielvorbereitung: Ein vergebener Kopf ist gesperrt, im Remake können zwei Manager denselben haben. Ein Name braucht mindestens zwei Zeichen. Eine geleerte Zeile bleibt leer stehen, im Remake rücken die übrigen auf. |
| Z-57 | 0x28B9E 0x28BA7 0x28F6E 0x28F74 0x28F7B | Spielvorbereitung bei offener Kopf- oder Vereinswahl: Ein Linksklick bei x 46 bis 135 und y ab 45 schließt das Fenster, unabhängig von der Zeile, also auch zwischen und unter den Namensfeldern (nachgebildet: `docs/reviews/2026-12-31-zweige-liste.md`). Die Kopf- und Wappenfelder aller Zeilen bleiben bedienbar (0x28A6D–0x28ADD): Linksklick wechselt direkt zu diesem Feld, Rechtsklick leert die Zeile. Beim Wechsel in dieselbe Auswahl einer anderen Zeile bleibt das Fenster ohne Neuzeichnen stehen (0x28B9E); beim Wechsel zwischen Kopf- und Vereinswahl wird es neu gezeichnet, ohne Blende (0x28BA7). Im Remake wirken dort nur Auswahl, Rechtsklick (schließt) und Esc (`SetupScreen.Update` ruft je Modus nur die Auswahl auf); am Original gelesen, am Remake nachgestellt. Umgesetzt in Runde 36. |

## Entscheidungen für den Nutzer (am Rundenende)

Alle drei Fragen sind entschieden (R35-E3, R35-E4, `docs/archiv/runde-35.md`); Ergebnis unter „Umsetzung“.

1. **Eigenheit oder Fehler des Originals?** Z-05 mit Z-43 (DEG verliert Titel und Europapokal, EV Landshut den Pokaltitel; beim Hinzufügen eines Managers macht es
   das Remake schon wie das Original), Z-12 (vierte Reihe), Z-24 (30. Spieler), Z-53 (Genesener).
2. **A059/R21-E1 neu vorlegen** (Z-17): Die Begründung der Entscheidung ist widerlegt.
3. **Versteckte Klicks:** Dauerlauf (Z-38), Schnellstart (Z-54) und Verhandlung trotz Sperre (Z-50) nachbauen oder als `[ABWEICHUNG]` weglassen.

## Umsetzung

Die Listen oben beschreiben den Stand vor der Umsetzung in Runde 35 (Z-57: Runde 36); der Stand je Zweig steht in
[zweigabdeckung.csv](zweigabdeckung.csv). Nachbildung am Original: `tools/reverse-engineering/abweichungen/r35_ablauf.py`, Tests: `AblaufSaisonFundeTests`,
`HokNachrichtenfolgeTests`, `SeasonEndCareerEndSymbolTests`. Z-25 und Z-40: Spur `export-reste`, Tests `StrafbankGegentorTests`,
`SpieltagRestfelderTests`, `HokEinnahmenTests`.

| Nr. | Ergebnis | Code |
|---|---|---|
| Z-01, Z-30 („Wer weiß...“) | umgesetzt: Europapokal in jeder Vereinssaison | `CompetitionModule.RegisterCompetitions` |
| Z-05 | bewusst anders (`[ABWEICHUNG]`): Titel und Europapokalplatz bleiben beim gewählten Verein, ebenso der Pokaltitel des EV Landshut | `EuropeanCup.InitialChampion`, `CompetitionModule.InitialDebCupWinnerName` |
| Z-10 | umgesetzt: Verteilung nur bei endloser Dauer mit Vereinssaison | `TransferMarket.DistributePoolAtStart` |
| Z-13 | umgesetzt | `GameOptions.FollowLeagues` |
| Z-14 | bestätigt und umgesetzt: ab dem zweiten WM-Tag nur der Bundestrainer | `GameState.StartTurns` |
| Z-15 | umgesetzt: Spielende nach dem Kalenderjahr | `SeasonModule.FinishSeason` |
| Z-17 | umgesetzt: Stufe 2 und 4; A059/R21-E1 widerlegt | `EuropeanCup.StageOf`, Export +0xE7 |
| Z-18 | mit Test bestätigt (schon vorher behoben) | `Manager.DebCupStage` |
| Z-19 | umgesetzt: Meister erst am fünften Endspieltermin | `Playoffs.Champion`, `Playoffs.DatesPlayed` |
| Z-21, Z-22 | umgesetzt | `SeasonModule.BookCupWinnerPremium`, `GameState.MainPathEventDayLineups` |
| Z-28 | umgesetzt: Symbol 11 nach dem Klick beim letzten Manager | `Club.HasCareerEnd`, `SeasonEndSummaryScreen` |
| Z-33 | umgesetzt | `GameState.MainPathRemainingListChanges`, `FinanceModule.CountDownSponsorContracts` |
| Z-41 | umgesetzt: Bewertung für den letzten Manager | `FinanceModule.FinishGameStart` |
| Z-42 | 0x55AE8, 0x55B34, 0x56312 umgesetzt; 0x50BDC (genau 30 Heimtore) bewusst anders; 0x0A473 und 0x54217 gehören zur Spielrechnung | `HighscoreRules`, `SeasonModule.MovedUpAndDown` |
| Z-43 | umgesetzt: Platz 0 und Meisterplatz gesperrt | `NewGame.PlaceInStartLeague` |
| Z-25 | bewusst anders (`[ABWEICHUNG]`, Fehler des Originals, #1412) | `PenaltyBox.MoveOccupant` |
| Z-40 | umgesetzt: Einnahmen ohne Zinsertrag, Linienwechsel-Modus, Strafbank der sechs Managersätze; die Energie schon vorher (#1410) | `FinanceModule.KeepLastIncome`, `Tactics.BeginMatchDay`, `SquadModule.InManagerRecord`, `SquadModule.PrepareMatchDayEnergy` |
| Z-51 | umgesetzt, alle zehn Zweige am Listing und am Code nachgeprüft; Tests `TransferListKlicksTests` | `TransferScreen.Update`, `.EntryBuy`, `.ShowPlayerData`, `.OriginText`, `TransferDialog.UpdateAmount` |
| Beifang | Saisonzahl der Bestenliste umgesetzt; Handbuchfrage und Stadionwert als `[ABWEICHUNG]` vermerkt | `HighscoreRules`, `CupsDeb.cs`, `SponsorRating` |

### Übrige Funde

Umgesetzt in den Spuren `funde-spiel`, `funde-vertrag`, `funde-anzeige`, `saison-reste` und Welle 1 der Runde 35. Geprüft ist hier jeder Zweig am Listing und am heutigen Code, nicht im Lauf.

| Nr. | Ergebnis | Code |
|---|---|---|
| Z-02, Z-42 (0x54217) | umgesetzt | `OriginalMinutes.Score`, `.ScorerIndex`, `.ScoringPlayers` |
| Z-03 | umgesetzt | `OriginalMinutes.Injuries`, `TransferModule.PayInsurance` |
| Z-04 | bewusst anders (Fehler des Originals): der Ring beginnt wieder bei Reihe 1 | `OriginalMinutes.ChangeLines` |
| Z-06 | umgesetzt | `Contracts.ReleaseInsuranceLocks` |
| Z-07, Z-44 | umgesetzt | `Contracts.CloseWindow`, `.Availability` |
| Z-08, Z-16, Z-48 | umgesetzt | `TransferMarket.Offer`, `.Move`, `.Close` |
| Z-09, Z-37, Z-39 | umgesetzt | `LiveMatchDay.StartOvertime`, `LivePageScreens.Any`, `LiveMatchScreen.Update` |
| Z-11, Z-42 (0x0A473) | umgesetzt | `OriginalMinutes.CountGoalieMinute`, `.CountGoalAgainst` |
| Z-12 | bewusst anders: alle besetzten Reihen zählen | `OriginalMinutes.LinesByEnergy` |
| Z-20, Z-23 | umgesetzt | `MatchEngine.NationalLiveTeam`, `LiveTeam.TooFewForPenalty`, `.OpenNet`, `MatchEngine.CountAtKickOff` |
| Z-24 | bewusst anders: Grenze 29 gilt immer, ein Angebot verfällt auch ohne Meldung | `TransferMarket.IsSquadFull`, `TransferModule.ExpireUnsolicitedOffer` |
| Z-26, Z-32, Z-35 | umgesetzt | `SeasonModule.UpcomingMatch`, `SeasonInfo.CompetitionIcon`, `GameState.OnMainMenu`, `MenuLamps.Red`, `SaveLoadScreen.ShowLoadedGame` |
| Z-27, Z-29, Z-31 | umgesetzt | `SeasonEndSummaryScreen.Icons`, `FinanceModule.ShowAtSeasonEnd`, `PlayerStatisticsScreen.OpenPlayerData` |
| Z-30 | umgesetzt; bewusst anders: ohne WM kein Kopf unter „Weltmeister“ (0x4CB3D) | `SeasonEndScreen.ManagersAt`, `.WinnerWidth`, `MatchDayScreen.Next` |
| Z-34 | umgesetzt, je Posteingang ohne freie Sätze (`[APPROX]`) | `FinanceModule.SortInbox`, `.SortMessages` |
| Z-36 | umgesetzt | `MatchDayScreen.Enqueue`, `WorldCup.GroupTables` |
| Z-38, Z-54 | bewusst anders: versteckte Klicks auf (318, 239) entfallen | `MainMenuScreen.Update`, `SetupScreen.UpdateNormal` |
| Z-45, Z-49 | umgesetzt | `ContractFields` |
| Z-46 | umgesetzt; 0x47A98 ist ohne Wirkung | `TransferMarket.CancelPurchase` |
| Z-47 | umgesetzt | `Club.ClickPlayerInMatch` |
| Z-50 | umgesetzt; bewusst anders: der versteckte Klick auf (0, 0) entfällt | `ContractsScreen.YearsField`, `ContractDialog.Update` |
| Z-52 | umgesetzt | `LineupScreen.LeaveBelowY` |
| Z-53 | bewusst anders: Reihe und Art gelten auch für Genesene | `Club.ClickPlayer` |
| Z-55, Z-56 | umgesetzt | `SetupScreen.DrawSettings`, `.UpdateHeadPicker`, `.UpdateNameEntry` |
| Z-57 | umgesetzt; bewusst anders: Rechtsklick bei „nur Weltkugel“ leert die angeklickte Zeile (0x28AD3) | `SetupScreen.UpdateBesidePicker`, `.ClearRow` |

Die 121 Zweige, die nach Runde 35 noch auf `fehlt` standen: 94 umgesetzt, 1 ohne Wirkung, 26 bewusst anders, 0 fehlen.

## Beifang ohne eigenen Zweig

Beim Vergleich aufgefallen, nicht weiter geprüft:

- Platzzeile im Fenster „Saisonende“: Original „Deutscher Meister“ bzw. „Play-Off …“ (0x2C099), `SeasonEndSummaryScreen.cs:PlaceText` immer „n. Platz“.
- Nachrichtenleiste 0x4B5F4 ist im Original eine eigene Warteschleife; im Remake öffnen Klicks darunter Kacheln.
- Penaltyschießen mit Anzeige: Das Original zählt je Treffer eine Vorlage (0x5424C), das Remake nicht.
- Freundschaftsspiele zählen im Original im Europapokal-Feld (Maske 8), im Remake in der Liga (`[APPROX]`, damit klärbar).
- Offene Meldung je Spieler (0x076AF, 0x07853, 0x07A54, `[APPROX]`): mit `HasMessageAbout` genauer machbar.
- Bestenliste: Die Begründung des `[APPROX]` zur Saisonzahl nennt nur Entlassene, betroffen sind auch später hinzugekommene Manager.
- Handbuchfrage im Pokal-Halbfinale (0x34D97) und ab Saison 10 (0x5668C): Die entfallenen Zufallszüge sind am Code nicht vermerkt.
- Stadionwert läuft im Original ab 21.846 Sitzplätzen über (16 Bit), im Remake nicht; es fehlt die Marke.
- Zu Z-46: `docs/transfer.md` und `Transfer.Purchase.cs` nennen „Abbruch“ nach einem Kauf „ohne Sperre“; das gilt nur für die Verhandlungssperre des Spielers.
- Zu Z-47: Der Test `LiveInterventionInMatchTests.Placing_InMatch_NoLimit22_RightClickPlacesLikeLeft` und `docs/archiv/analyse/re-livespiel.md` §15 beschreiben das Verhalten des
  Remakes als Original. Die Grenze 22 gilt im Spiel tatsächlich nicht, sie wird aber nie erreicht, weil nur Eingesetzte auf einen Platz kommen.
- Das `[APPROX]` in `Squad.Lineup.Club.cs` („zählt ihn das Original in seiner alten Reihe mit“) ist widerlegt: Der Rechtsklick auf einen Genesenen löscht die Reihe (0x4120D, nachgebildet).
- Finanzen: Das `[APPROX]` zum stehen gebliebenen Betrag (0x5914B) hat im Original eine Wirkung: Betrag wählen, Maus weg, anderen Mitmanager anklicken, dann bucht ein
  Klick in die Zeile sofort. Ein Klick bei x unter 47 und y 238 oder 239 wählt eine fünfte Aktie außerhalb der Tabelle (Fehler des Originals, im Remake ohne Wirkung).
- Leihe eines Poolspielers, dessen Verein (+0x1D) der eigene ist: im Original möglich, `Transfer.Bidding.cs:Bid` meldet „findet nicht statt“.

## Grenzen

- In den blinden Stichproben der drei Reviews (je 40 Zweige der übrigen Funktionen) fielen drei übersehene Unterschiede auf; einzelne weitere sind wahrscheinlich. In den fünf Bildschirmen mit Regeln fehlten 53 von 680 Zweigen (8 %), in den ersten vier Themen 126 von 2.698 (5 %).
- Ein Zweig „umgesetzt“ heißt: dieselbe Entscheidung mit derselben Wirkung gelesen, nicht im Lauf verglichen.
- Unterschiede ganz ohne Zweig (falsche Formel, falsche Reihenfolge, fehlender Aufruf) findet das Verfahren nur nebenbei.
- Systemsegmente (C-Laufzeit, Grafik, Datei, Ton) sind nicht gezählt.
