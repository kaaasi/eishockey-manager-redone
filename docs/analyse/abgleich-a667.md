# Abgleich A667: doppelter Zwangsabstieg FILE84 → FILE85 (Spur `abgleich-a667`, Runde 28)

Befund A667 (Klasse D, `SeasonFlow.Zwangsabstieg.cs` `ResolveDoubleMoves`): „Mit doppeltem Platz kann ein Zweitligist, der nur
den Platz wechselt, als Absteiger gelten; das ist nicht an einem Spielstand geprüft.“ Vorlage und Prognose:
[hok-tabellen.md](hok-tabellen.md) Fall 3 und Weg C. Aufnahme: Referenz-Repo PR #44 (`runde-22` Sitzung 5), Spielstände
FILE84A, FILE84B, FILE84, FILE85, Bilder `file84b_1`, `file85_01…19` (`original/spielstaende/README.md`).

## Ergebnis in Kürze

- **Ligen der neuen Saison: Original = Nachbildung = Remake** für alle 36 Vereine bis auf die zwei Neulinge aus der
  Regionalliga (Zufall in allen drei Fassungen). Der Zweitligist auf Platz 1 der Aufstiegsrunde (EC KASSEL), der beim ersten
  Tausch nur den Platz wechselt, geht in die Oberliga; der Bundesliga-Zwangsabsteiger (KÖLNER EC) bleibt in der 2. Liga; der
  Zweitliga-Zwangsabsteiger (ES WEIßWASSER) spielt in der Bundesliga. Die `[APPROX]`-Aussage von A667 ist damit belegt →
  **Klasse X** (Marker veraltet, Code belegt; Umstellung auf `[ORIGINAL]` im Generatorlauf von `pruefung-karte`).
- **Fenster „Saisonende“ weicht ab** (neu, V-Vorschlag #1099, umgesetzt in Fortsetzung 1, PR #1096): Das Original zeigt Plätze, nicht Vereine; mit doppeltem
  Platz steht ES WEIßWASSER in der Spalte Bundesliga **zweimal** grün und EC BAD NAUHEIM in der Spalte Zweite Liga rot **und**
  grün (`file85_01`). Das Remake zeigt ES WEIßWASSER einmal und in Rot nur KÖLNER EC. Die Nachbildung aus den Bytes trifft
  das Bild in allen festen Einträgen.
- Fenster „Ereignisse“: Symbol Zwangsabstieg und Platzzeile bei beiden Managern wie im Original. Abweichung bei ES WEIßWASSER:
  Original drei Symbole (Zwangsabstieg, bester Torhüter, Topscorer) und 200.000 DM, Remake ohne „bester Torhüter“, 100.000 DM –
  kein Zwangsabstiegsthema, P3 an `pruefung-karte` (#1100).

## Ausführen

```
python3 -I tools/reverse-engineering/abgleich/a667_saisonwechsel.py            # Original, Nachbildung, Remake (braucht dotnet)
python3 -I tools/reverse-engineering/abgleich/a667_saisonwechsel.py --ohne-remake
dotnet run --project src/EishockeyManager.Tools -- abgleich ~/referenz/original/spielstaende/FILE84.HOK \
       ~/referenz/original/spielstaende/FILE85.HOK [--alle]                     # Feldvergleich des ganzen Stands
```

Das Skript liest die Ligen des Originals aus den Vereinssätzen (Satz 0–11 Bundesliga, 12–23 2. Liga, 24–35 Oberliga; Name
Feld +0x00), lässt den Saisonwechsel von em.exe aus den Bytes laufen (`hok/zwangsabstieg.py`, Datei 0x55F00–0x563AD, auf
Gruppentabellen, Platzliste und Managern von FILE84) und spielt das Remake wie `emtool abgleich` bis zum Saisonende
(`HokCompare.Import`, `OnMainMenu`, `Continue`; Hilfsprojekt im Temp-Ordner), dann `StartNextSeason`.

## Ausgabe (Head dieses PRs, 30.11.2026)

```
Prüfsummen gültig: FILE84 True, FILE85 True
Nachbildung: Tausche 0x36169 (3,15), (3,16), (16,34), (23,33), (26,38), (25,40); Statusbyte je Manager 0x04, 0x04
Remake: Halt Montag, 29. April  1994 (Saison 1993, Tag 231, SeasonOver, Manager 0)

== Bundesliga (neue Saison)
   vorher (FILE84):           DÜSSELDORFER EG, EC HEDOS MÜNCHEN, EC RATINGEN, EHC FREIBURG, EISBÄREN BERLIN, ESV KAUFBEUREN, EV LANDSHUT, KREFELDER EV, KÖLNER EC, MANNHEIMER ERC, SB ROSENHEIM, SC PREUSSEN BERLIN
   Original (FILE85):         DÜSSELDORFER EG, EC HEDOS MÜNCHEN, EC RATINGEN, EHC FREIBURG, EISBÄREN BERLIN, ES WEIßWASSER, ESV KAUFBEUREN, EV LANDSHUT, KREFELDER EV, MANNHEIMER ERC, SB ROSENHEIM, SC PREUSSEN BERLIN
   Nachbildung − Original:    – / fehlt: –
   Remake − Original:         – / fehlt: –

== ZweiteLiga (neue Saison)
   vorher (FILE84):           AUGSBURGER EV, EC HANNOVER, EC KASSEL, ECD SAUERLAND, EHC 80 NÜRNBERG, EHC ESSEN-WEST, ERC SCHWENNINGEN, ES WEIßWASSER, ESC FRANKFURT, EV LANDSBERG, SC MEMMINGEN, SV BAYREUTH
   Original (FILE85):         AUGSBURGER EV, EC BAD NAUHEIM, EC HANNOVER, ECD SAUERLAND, EHC 80 NÜRNBERG, EHC ESSEN-WEST, ERC SCHWENNINGEN, ESC FRANKFURT, EV FÜSSEN, EV LANDSBERG, KÖLNER EC, SV BAYREUTH
   Nachbildung − Original:    – / fehlt: –
   Remake − Original:         – / fehlt: –

== Oberliga (neue Saison)
   vorher (FILE84):           EA KEMPTEN, EC BAD NAUHEIM, EC BAD TÖLZ, EC HARZ BRAUNLAGE, ESC WEDEMARK, ESC WOLFSBURG, ETC TIMMENDORF, EV FÜSSEN, HEC HEILBRONN, SC RIESSERSEE, SCHALKER HAIE, TSV ERDING
   Original (FILE85):         EA KEMPTEN, EC BAD TÖLZ, EC KASSEL, ESC WOLFSBURG, ETC TIMMENDORF, HEC HEILBRONN, REV BREMERHAVEN, SC MEMMINGEN, SC RIESSERSEE, SCHALKER HAIE, TEV MIESBACH, TSV ERDING
   Nachbildung − Original:    1.EV WEIDEN / fehlt: REV BREMERHAVEN
   Remake − Original:         EHC STRAUBING, ESV KÖNIGSBRUNN / fehlt: REV BREMERHAVEN, TEV MIESBACH
   (Neulinge aus der Regionalliga, zufällig: Original REV BREMERHAVEN, TEV MIESBACH)

== Fenster „Saisonende“: rot (Absteiger hinein) / grün (Aufsteiger hinein); Bild file85_01
   Bundesliga Nachbildung: rot – | grün ES WEIßWASSER, ES WEIßWASSER
              Remake:      rot – | grün ES WEIßWASSER, ES WEIßWASSER
   ZweiteLiga Nachbildung: rot KÖLNER EC, EC BAD NAUHEIM | grün EC BAD NAUHEIM, EV FÜSSEN
              Remake:      rot KÖLNER EC, EC BAD NAUHEIM | grün EC BAD NAUHEIM, EV FÜSSEN
   Oberliga   Nachbildung: rot EC KASSEL, SC MEMMINGEN | grün 1.EV WEIDEN, TEV MIESBACH
              Remake:      rot EC KASSEL, SC MEMMINGEN | grün EHC STRAUBING, ESV KÖNIGSBRUNN

== Fenster „Ereignisse“ (Remake; Bilder file85_02, file85_03)
   KÖLNER EC: 12. Platz Bundesliga, ForcedRelegation, Prämie 0 DM
   ES WEIßWASSER: 1. Platz ZweiteLiga, ForcedRelegation,TopScorer, Prämie 100000 DM

Ligen ohne Zufallsneulinge gleich: ja
```

## Auswertung

**Ligen.** Die Tauschfolge der Nachbildung ist die Prognose aus der Vorlage (README FILE84, `zwangsabstieg.py --hok`): Gruppe
0 nach dem Einschub `[15, 16, 3, 3]` (Satz 3 = KÖLNER EC doppelt auf Platz 3 und 4), Gruppe 1 `[34, 33, 16, 23]` (Satz 16 =
ES WEIßWASSER als Zwangsabsteiger der 2. Liga auf Platz 3). Tausch (3,15) setzt Köln auf Satz 15 (2. Liga) und EC KASSEL auf
Satz 3, Tausch (3,16) setzt Weißwasser auf Satz 3 (Bundesliga) und Kassel auf Satz 16, Tausch (16,34) bringt Kassel in die
Oberliga und EC BAD NAUHEIM auf Satz 16. FILE85 zeigt genau diese Ligen; das Remake (`ResolveDoubleMoves` über
`RelegationPlaces`) ebenso. Statusbyte 0x04 bei beiden Managern (Nachbildung) entspricht dem Symbol 0 in `file85_02`/`file85_03`.

**Fenster „Saisonende“ (V-Vorschlag).** em.exe füllt je Tausch 0x36169(a, b) die Listen DGROUP 0xD0ED + 2g + k = a (Satz der
oberen Liga) und 0xD0E7 + 2g + k = b (Satz der unteren Liga) (Datei 0x56339–0x5636D, geleert Datei 0x560EB–0x5612E). Das
Fenster druckt den Verein, der beim Zeichnen auf dem Satz steht (Datei 0x4CBD5–0x4CC59 → 0x4CCB4): grün unter Liga L
0xD0ED[2L + k], rot unter Liga L ≥ 1 0xD0E7[2(L − 1) + k]. Mit doppeltem Platz ist a beide Male Satz 3 → zweimal ES WEIßWASSER;
b = 15, 16 → KÖLNER EC und der Verein, der danach auf Satz 16 steht (EC BAD NAUHEIM). Das Remake bildet „Plätze statt Vereine“
nur für den Doppelwechsel ohne doppelten Platz nach (`ShownRelegatedInto`, Spur saisonwechsel Teil 6, `file16_8`); die grüne
Spalte nimmt `PromotedInto` (Vereine, ohne Doppelung). Spielwirkung: keine (nur Anzeige), Ligen stimmen.

**Fenster „Ereignisse“.** Köln: Symbol 0, „12. Platz der Bundesliga“, „keine“ Prämien – wie Remake. Weißwasser: Platzzeile
„1. Platz der Zweite Liga“ wie Remake; Topscorer gleich (WERNER, ES WEIßWASSER, im Remake Platz 1 der 2. Liga). „Bester
Torhüter“ gibt das Remake an HOPPE (ERC SCHWENNINGEN, 68 Gegentore in 2494 Minuten); die Torhüter von Weißwasser haben in FILE84
110 bzw. 160 Minuten (ZANKL 6 Gegentore). Das Original vergibt die Prämie an Weißwasser – welcher Schlüssel (Mindestminuten,
Gegentore absolut, Liga nach dem Tausch) gilt, ist nicht nachgebildet → P3 #1100.

**Übrige Felder (`emtool abgleich FILE84 FILE85`, 382 Abweichungen).** Fast alle aus dem Kader von ES WEIßWASSER (Original 22
Spieler, Remake 0) und den Konten: Der Nutzer hat am Saisonende Verträge verlängert (Bilder `file85_04…11`); `emtool abgleich`
spielt ohne Eingriff, abgelaufene Verträge enden wie „Abbruch“. Dazu Zufallsereignisse (Köln: DEB sperrt 400 Stehplätze,
23.06.1994, `file85_12`). Kein Bezug zu A667, nicht eingeordnet.

## Klassen und Folgen

| ID | Klasse | Beleg |
|---|---|---|
| A667 | X | dieser Bericht: Ligen Original = Nachbildung = Remake (FILE84 → FILE85, `file85_01`, `file85_16…18`) |
| #1099 | V, umgesetzt (Fortsetzung 1) | Fenster „Saisonende“ mit doppeltem Platz: Liste nach Sätzen (Datei 0x56339–0x5636D, 0x4CBD5–0x4CC59); roter Test im Issue |
| #1100 | P3, offen | Einzelprämie „bester Torhüter“ ES WEIßWASSER (`file85_03`) |

Umsetzung des V-Vorschlags erst nach Entscheidung des Nutzers (Fortsetzung dieser Spur; Ort: `GameState.ShownRelegatedInto`
und eine grüne Gegenfunktion, `SeasonEndScreen`).

## Restlücken

- Die Neulinge aus der Regionalliga sind Zufall (Nachbildung mit fester Folge); nicht verglichen.
- Die Tabellen „Gesamt 1. Spieltag“ (`file85_16…18`) sind nur als Ligazugehörigkeit verglichen, nicht als Reihenfolge.

## Umsetzung #1099 (Fortsetzung 1, Entscheidung R28-E1 = A)

- `GameState.ShownPromotedInto` (neu, grüne Spalte) und `GameState.ShownRelegatedInto` (rote Spalte) zeigen bei Platztausch innerhalb
  der unteren Liga (`SeasonRecord.InnerMoves`) je Tausch den Satz mit dem Verein nach allen Tauschen; Ligen, `PromotedInto`,
  `RelegatedInto` und Startordnung unverändert. `SeasonEndScreen` nimmt für Grün `ShownPromotedInto`.
- Tests `SaisonendeDoppelterPlatzOriginalTests`: FILE84 bis zum Saisonende (Originaldaten) und synthetisch dieselben Gruppentabellen
  (ohne Daten, CI); dazu doppelter Platz in Gruppe 2. Liga/Oberliga (nur Disassembly, ohne DOSBox-Beleg).
- Bildschirmfoto (FILE84 im Laden-Dialog, weiter bis „Saisonende“, temporärer Ablauf, nicht eingecheckt) gegen `file85_01`:
  Bereiche rot/grün der Spalten Bundesliga und Zweite Liga sowie rot Oberliga 0 abweichende Pixel; grün Oberliga (Zufallsneulinge)
  und Weltmeister (Zufall) weichen ab.


## Nachtrag #1127 (Runde 29, Spur `saisonende` Teil 1)

- Befund (Review #1123 P2-1): Startordnung der 2. Liga in FILE85 falsch (EC BAD NAUHEIM Platz 12 statt 1). `LeagueTable.SuccessorOrder`
  nahm für den Satz von ES WEIßWASSER den Verein nach Gruppe 0 (EC KASSEL); der zieht in Gruppe 1 in die Oberliga weiter.
- Umsetzung: Plätze mit Tausch innerhalb der unteren Liga (`InnerMoves`) tragen den Verein nach beiden Gruppen, dieselbe Satzabbildung
  wie das Fenster „Saisonende“ (`GameState.ShownRelegatedInto`). Bundesliga und Oberliga unverändert.
- Abgleich: `a667_saisonwechsel.py` vergleicht zusätzlich die Startordnung (Platzliste DGROUP 0x5CCB aus FILE85 gegen
  `LeagueTable.Compute` am Spieltag 0; Oberliga ohne die zwei Zufallsneulinge). Exit 0 mit Fix, Exit 4 ohne Fix (Zweite Liga
  „ABWEICHUNG“). Damit gilt die Restlücke „Tabellen `file85_16…18` nur als Ligazugehörigkeit“ für die Reihenfolge als geschlossen.
- Tests `SaisonendeStartordnungTests`: FILE84 → Saisonwechsel (Originaldaten) und synthetisch gegen eine Satztausch-Nachbildung
  (beide Gruppen nacheinander, 0x36169), dazu doppelter Platz nur in Gruppe 1.

## Nachtrag #1100 (Runde 29, Spur `saisonende` Teil 3): Prämie „bester Torhüter“

Ausführen: `python3 -I tools/reverse-engineering/abgleich/a1100_bester_torhueter.py --spielstaende "$EM_SAVEGAMES" --gamedata "$PWD/gamedata"`
(`--ohne-remake` nur die Nachbildung).

- **Schlüssel im Original** (em.exe, Disassembly): 0x25E30 (`0xC8:0x20(1)`) wird je Manager bei Datei 0x5576E gerufen, **vor** dem
  Austausch (Datei 0x56137 ff.); die Liga ist das Managerfeld DGROUP 0x9746 der alten Saison (Datei 0x25E41–0x25E50). Sortiert wird
  nur der Spielerpool far:8253 (Index 1–199): Torhüter mit mehr als 399 Minuten (+0x1F) nach −(Gegentore +0x1B · 6000 / Minuten),
  sonst −99.999; aufgenommen nur Spieler mit Verein +0x1D im Ligabereich DGROUP 0x7C6/0x7C7 und ≥ 399 Minuten. Die Kennung setzt
  Datei 0x26482–0x264D7, wenn der erste aufgenommene Torhüter zum Verein des Managers am Zug gehört (DGROUP 0x966F + 0x1AF · m =
  +0x1D) und dieser ein Managerverein ist (Vereinsfeld +0x16 ≠ 0). Gegentore absolut zählen nicht; es gilt die Quote.
- **Nachbildung FILE84:** 2. Liga: Pool 12 DIETZSCH (ES WEIßWASSER, Besitzer 6, ohne Kaderplatz) 2640 min, 103 Gegentore,
  Schlüssel −234, vor Pool 18 DE RAAF (ESC FRANKFURT) −502 → Kennung 1 für Manager 1 (ES WEIßWASSER), wie `file85_03` (drei Symbole,
  200.000 DM). Bundesliga: SELIGER (KREFELDER EV) → Kennung 0 für Manager 0.
- **Remake:** `PlayerStatistics.Ranking` sortiert alle Spieler der Kader der Liga (A198). Die Computervereine haben vollständige
  Datenbankkader (HOPPE, ERC SCHWENNINGEN, 68 Gegentore in 2494 min, liegt vorn); DIETZSCH ist ein freier Poolplatz ohne Kader, seine
  Werte aus FILE84 übernimmt der Import nicht (0 Minuten). Liga beim Aufruf und Schlüssel sind gleich (`StatisticsClub.SinglePremiumEvents`
  am 29. April vor dem Austausch, Liga der alten Saison).
- **Klasse:** Ursache ist A198 („alle Spieler der Liga statt der 199 Poolspieler“). Die Begründung in der Abweichungsliste („nur
  die Reihenfolge bei völligem Gleichstand kann abweichen“) trifft nicht zu: Die Menge der Spieler ist eine andere, damit auch die
  Einzelprämien Torhüter und Topscorer und die Ranglisten „Die besten …“. Eine originalgetreue Umsetzung bräuchte Ranglisten über die
  Poolplätze **und** Statistikwerte der freien Poolplätze von Computervereinen (Import und Spielbetrieb); das ist eine
  Verhaltensänderung über #1100 hinaus und wird dem Nutzer vorgelegt (Runde 29: neue Abweichung mit Verhaltensänderung).

## Umsetzung #1100 (Runde 29, Spur `saisonende` Fortsetzung 2; Entscheidung Nutzer E1 = C, A198 entfällt)

- **Ranglisten und Einzelprämien** (`PlayerStatistics.Ranking`, `StatisticsPlayers.cs`): sortiert werden nur die Plätze des Spielerpools
  (Index 1–199, Ausgangsfolge Poolindex, alle Ligen, Aufnahme danach über den Verein +0x1D) wie em.exe 0x25E30. Spieler eines
  Managerkaders zählen mit ihren Ligatoren (Kaderplatz +0x03 → Pool +0x1B, Datei 0x25E6E–0x25EE2); `PlayerRankingEntry.Goals`, Anzeige im
  Ranglisten-Bildschirm. `[APPROX]` ohne Pool (alte Spielstände, synthetische Spiele) wie bisher alle Kader.
- **Import** (`OriginalImport.Market.cs`, `ApplyPoolStatistics`): Plätze ohne Kaderplatz eines Managers übernehmen Pool +0x1B
  (Tore/Gegentore), +0x1C (Spiele), +0x1F (Vorlagen/Minuten). FILE84 Pool 12 DIETZSCH: 103, 42, 2640.
- **Spielbetrieb** (`MatchEngine.Live.cs`, `Credit`): nach jedem Spiel eines Computervereins zuerst wie 0x5028 die freien und
  Marktplätze des Vereins in Poolreihenfolge (`PlayerStatistics.FreePoolPlayers`; Gegentore 0x4DB6 nur in der Liga, dann Spiele, Tore,
  Vorlagen), danach wie bisher der Datenbankkader (`[APPROX]`, Kader- und Spieleranzeigen des Remakes). Neue Saison: auch die
  Poolwerte auf 0 (`ResetMatchCounters`; FILE85: alle Poolwerte 0).
- **Ergebnis:** FILE84 → 29. April: ES WEIßWASSER bester Torhüter (DIETZSCH) und Topscorer, 200.000 DM wie `file85_03`
  (`SaisonendeBesterTorhueterTests`). Die Rundreise-Regel „far:8253 +0x1E–0x20“ hat keine Treffer mehr und ist entfallen.
- **Folgen:** Die zusätzlichen Würfe aus dem gemeinsamen Strom ändern interne Abdrücke und Saaten seedabhängiger Proben (Liste im PR
  #1142). Einzelprämien für Manager werden seltener: Poolspieler der Computervereine sammeln wie im Original die Tore ihres Vereins
  (FILE84: Spitze 37 + 28 Punkte).
- **Restlücken:** Pool +0x1B/+0x1C exportiert das Remake weiter als 0 (`OriginalExport.Squads.cs`, fremde Datei, A588); Spiele +0x1C der
  Managerspieler (Nebenschlüssel) aus den Remake-Zählern; Text der Abweichungsliste A198 → `pruefung-karte`.
