# Zweigabdeckung von em.exe

Spur `zweigabdeckung` (#1276), Stand `main` baf2dc4, 28.12.2026. Alle Adressen sind Dateioffsets in `em.exe`. Die Zuordnung je Zweig steht in
[zweigabdeckung.csv](zweigabdeckung.csv), Werkzeug und Aufruf in `tools/reverse-engineering/zweige/README.md`.

## Ergebnis

Ein Zweig ist ein bedingter Sprung oder eine Sprungtabelle, die beim Verfolgen des Codes ab einem Funktionsanfang erreicht wird. Der Spielcode hat
**5.935 Zweige** in 320 Funktionen (5.911 bedingte Sprünge, 24 Sprungtabellen mit 179 Fällen).

| Thema | Funktionen | Zweige (Soll) | zugeordnet (Ist) | umgesetzt | ohne Wirkung | bewusst anders | fehlt | offen |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Spiel | 51 | 1042 | 1042 | 859 | 124 | 23 | 36 | 0 |
| Tagesablauf | 44 | 850 | 850 | 729 | 59 | 21 | 41 | 0 |
| Saisonwechsel | 21 | 363 | 363 | 271 | 56 | 3 | 33 | 0 |
| Wettbewerbe | 34 | 443 | 443 | 390 | 32 | 5 | 16 | 0 |
| übrige (vor allem Bildschirme) | 170 | 3237 | 0 | 0 | 0 | 0 | 0 | 3237 |
| **Summe** | 320 | 5935 | 2698 | 2249 | 271 | 52 | 126 | 3237 |

Welche Funktion zu welchem Thema zählt, steht in `tools/reverse-engineering/zweige/themen.tsv`. Die Funktion 0x54C9F enthält Tagesabschluss **und**
Saisonwechsel und zählt ganz beim Tagesablauf.

**Wie sicher ist das?** Beide Seiten wurden gelesen, em.exe wurde nicht ausgeführt. Eine zweite, blinde Zuordnung von 40 zufälligen Zweigen (10 je
Thema, ohne Schleifen) kam 35-mal zur selben Klasse. Von den fünf Abweichungen war eine ein übersehener Unterschied (0x56312, sehr selten, nachgetragen),
eine betraf einen schon gelisteten Fund (0x3487B, Teil von Z-27) und drei nur die Wahl der Klasse. Unter den „umgesetzten“ Zweigen stecken also
vermutlich noch einzelne unentdeckte Unterschiede.

Spalte „Beleg“: **nachgestellt** = Wirkung im Remake mit einem Wegwerftest gezeigt; **doppelt** = von zwei getrennten Durchgängen gefunden; sonst gelesen.
Vor jeder Umsetzung gilt `AGENTS.md` 2.6 (erst reproduzieren).

## P1 – Ergebnis, Geld oder Werte falsch

| Nr. | Zweige | Original | Remake | Wann | Beleg |
|---|---|---|---|---|---|
| Z-01 | ohne eigenen Zweig: Aufruf 0x55053–0x5505D | Der Europapokal wird an seinen Tagen auch im Modus „nur Fahne“ gespielt; der Modus wird dort nicht geprüft. | `Cups.GameState.cs:RegisterCompetitions` meldet ihn nur mit der Weltkugel an. Spiele, Einnahmen, Titel fehlen, die Zufallsfolge weicht ab. | jede Saison im Modus „nur Fahne“ | doppelt: Code und Video (`folge01_00526` mit gesperrter WM-Statistik, `folge04_01241`/`01243` mit gespieltem Europacup; laut `referenz-videos.md` beginnt erst Folge 8 ein neues Spiel) |
| Z-02 | 0x0A9DA 0x0A9E0 0x0A9E9 0x0A9EF 0x0A9F5 0x387C2 | Auch ohne Live-Verfolgung bekommt jedes Tor eines Managervereins Schütze und Vorlage. | `MatchEngine.Minutes.cs:Score` wählt nur mit Anzeigereihe Schützen. Tore und Vorlagen der eigenen Spieler bleiben 0. | sobald „Zusehen“ für den eigenen Verein aus ist oder nur Tore meldet | nachgestellt, doppelt: 8 Spieltage, Tore der Spieler 44 (live), 0 (nur Tore), 0 (aus) |
| Z-03 | 0x38D4E | Verletzt sich ein versicherter Spieler im Spiel, zahlt die Versicherung das Vierfache der Prämie, mit Meldung. | `TransferModule.PayInsurance` hat nur zwei Aufrufer: Verletzung außerhalb des Spiels und Laufbahnende. | jede Verletzung eines Versicherten im Spiel | gelesen, alle Aufrufer geprüft; `docs/spielberechnung.md` §8 nennt es offen |
| Z-04 | 0x091B6 | Minuten-Vorgabe: Fällt Reihe 4 weg, während sie auf dem Eis steht, liest das Original hinter der Tabelle weiter (Fehler des Originals). | `ChangeLines` greift auf eine fünfte Reihe zu: `IndexOutOfRangeException`, **Absturz**. | „Minuten-Vorgabe“ mit vierter Reihe, dann deren Spieler verletzt, bestraft oder vor dem nächsten Spiel herausgenommen | nachgestellt (Einzelaufruf von `ChangeLines`); beheben, nicht nachbauen |
| Z-05 | 0x36251 | Platzwahl beim Spielstart: Meistertitel und Europapokalplatz bleiben am Platz. Wer die Düsseldorfer EG wählt, gibt beides an den verdrängten Verein ab. | Beides hängt am Verein, die DEG spielt im ersten Jahr Europapokal (`NewGame.cs:PlaceInStartLeague`). | jedes neue Spiel mit der DEG | gelesen, kein Spielstand mit DEG; Eigenheit oder Fehler entscheidet der Nutzer |

## P2 – Wirkung im Spiel, selten oder klein

| Nr. | Zweige | Original | Remake | Wann |
|---|---|---|---|---|
| Z-06 | 0x3F091 0x3F093 0x3F098 | Am Monatsletzten wird die Kündigungssperre aller Versicherungen gelöscht (Handbuch: nach einem Monat kündbar). | `InsuranceLocked` bleibt, die Prämie läuft unkündbar weiter. | nach jedem Abschluss im Verhandlungsfenster |
| Z-07 | ohne eigenen Zweig der vier Themen: 0x4A3BE, 0x4AD7D–0x4AD9F | Das Öffnen der Verhandlung verbraucht das Verlängerungsangebot, beim Schließen fällt die Meldung weg. | `Contracts.cs:Negotiate` setzt `Notice` nicht zurück: spätere Sperre trotz Verlängerung, altes Angebot nach Ablehnung weiter annehmbar. | jede Verhandlung nach einem Angebot |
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

## Entscheidungen für den Nutzer (am Rundenende)

1. **Eigenheit oder Fehler des Originals?** Z-05 (DEG verliert Titel und Europapokal), Z-12 (vierte Reihe), Z-24 (30. Spieler).
2. **A059/R21-E1 neu vorlegen** (Z-17): Die Begründung der Entscheidung ist widerlegt.
3. **Dauerlauf** (Z-38): nachbauen oder als `[ABWEICHUNG]` weglassen.

## Beifang ohne eigenen Zweig

Beim Vergleich aufgefallen, nicht weiter geprüft:

- Platzzeile im Fenster „Saisonende“: Original „Deutscher Meister“ bzw. „Play-Off …“ (0x2C099), `SeasonEndSummaryScreen.cs:PlaceText` immer „n. Platz“.
- Nachrichtenleiste 0x4B5F4 ist im Original eine eigene Warteschleife; im Remake öffnen Klicks darunter Kacheln.
- `NewGame.PlaceInStartLeague` nimmt eine leere Europapokaltabelle an, die Auslosung (0x298B1) läuft aber vorher; der Ausschluss des Meisterplatzes fehlt dadurch.
- Penaltyschießen mit Anzeige: Das Original zählt je Treffer eine Vorlage (0x5424C), das Remake nicht.
- Freundschaftsspiele zählen im Original im Europapokal-Feld (Maske 8), im Remake in der Liga (`[APPROX]`, damit klärbar).
- Offene Meldung je Spieler (0x076AF, 0x07853, 0x07A54, `[APPROX]`): mit `HasMessageAbout` genauer machbar.
- Bestenliste: Die Begründung des `[APPROX]` zur Saisonzahl nennt nur Entlassene, betroffen sind auch später hinzugekommene Manager.
- Handbuchfrage im Pokal-Halbfinale (0x34D97) und ab Saison 10 (0x5668C): Die entfallenen Zufallszüge sind am Code nicht vermerkt.
- Stadionwert läuft im Original ab 21.846 Sitzplätzen über (16 Bit), im Remake nicht; es fehlt die Marke.

## Grenzen

- **3.237 Zweige der übrigen 170 Funktionen sind nicht zugeordnet.** Es sind vor allem Bildschirme (Transfermarkt, Verhandlung, Finanzen, Aufstellung,
  Tabellen, Laden/Sichern). Dort liegen auch Regeln: Z-07 stammt aus dem Verhandlungsfenster 0x4A1DB (72 Zweige). Vorschlag für eine Folgespur in dieser Reihenfolge:
  0x4A1DB, 0x465F1, 0x40364, 0x28165, 0x58A57.
- Ein Zweig „umgesetzt“ heißt: dieselbe Entscheidung mit derselben Wirkung gelesen, nicht im Lauf verglichen.
- Unterschiede ganz ohne Zweig (falsche Formel, falsche Reihenfolge, fehlender Aufruf) findet das Verfahren nur nebenbei.
- Systemsegmente (C-Laufzeit, Grafik, Datei, Ton) sind nicht gezählt.
