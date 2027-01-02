# Live-Spieltag: Minutenschleife 0x37A62 über alle Paarungen (Spur `live-verschraenkt`, Runde 26)

Teil 1 der Spur (Beleg vor Umbau, `docs/arbeitspakete.md` Runde 26): Nachbildung der Minutenschleife Datei 0x37A62 (Ov 0xF0,
`0xF0:0x7F`, 3183 B, einziger Aufrufer der Spieltagsablauf 0x36B5D) über alle Paarungen eines Spieltags. Skript
`tools/reverse-engineering/live/minutenschleife.py` führt den Originalcode von 0x37A62 mit dem Emulator
`tools/reverse-engineering/abweichungen/emu16.py` aus und protokolliert die Aufrufe der Minutenrechnung in der Reihenfolge, in der
das Original sie ausführt; alles außerhalb von 0x37A62 ist ein Stub (Aufruf: `python3 tools/reverse-engineering/live/minutenschleife.py`).
Gelesen mit `disasm.py em.exe 0x36B5D 0x3901B`. Ausgaben enthalten nur Adressen und Zahlen.

## 1. Aufruf aus dem Spieltagsablauf

[ORIGINAL] 0x36B5D bereitet erst alle Paarungen vor (0x544C0 Datei 0x36DBD/0x36F9C, 0x8365 Datei 0x36D12/0x36D49/0x36F27/0x36F5A)
und ruft dann 0x37A62 **einmal je Drittel für alle Paarungen des Tages** (Datei 0x37192, 0x371BE, 0x371E5: Minuten 1–20, 21–40,
41–60; Verlängerung Datei 0x37254/0x37276: 61–65, 66–70 nach 0x32AA3 Schalter 0, Datei 0x37211; danach 0x32AA3 Schalter 1 mit
Penaltyschießen 0x3901B, Datei 0x3728B). Argumente (cdecl, von links): Ligamaske, Pokalmaske (Zeilenbits), –, Drittelanfang,
Drittelende, Anzeige (DGROUP 0x5A56), Pokalzeile. Pokalmaske ≠ 0 nimmt den Pokalzweig (Datei 0x37D8C → 0x380D0), sonst den
Ligazweig (Datei 0x37D98).

## 2. Ablauf einer Minute (Nachbildung, Fälle 1–3)

Je Minute (Schleife Datei 0x37C6B–0x3855C):

1. Mit Anzeige, `[0x1DB]` = 0 und Geschwindigkeit < 70: Zwinkerwurf lrandom(0, 4) und Pause (Datei 0x37C6B–0x37CBD, wie
   `LiveClock`), dann `DGROUP 0xE19E` = Minute (Datei 0x37CD2), Taste lesen (Datei 0x37CFA).
2. Leertaste (bzw. Fensterobjekt 0xC147 meldet 0/0 bei `DGROUP 0x5A16` = 1): Spielmodus-Optionen 0x2CD1C, Live-Bildschirm neu,
   Lampe (10|228) aus, dann **Sprung an das Minutenende ohne Rechnung** (Datei 0x37D89 `jmp 0x38551`): in dieser Minute rechnet
   keine Paarung, auch die Tafel 0x52BD6 wird nicht gezeichnet (Fall 2: Minute 7 ohne Chancen und ohne Tafel; Minute 8 normal).
3. **Alle Paarungen nacheinander** in fester Reihenfolge:
   - **Liga** (Datei 0x37DB7–0x380CD): Ligen 0, 1, 2 (Bit der Ligamaske), je Liga die Paarungen des Spieltags in Tabellenreihenfolge
     (Heim DGROUP 0x5D7B + 12 l + 2 p, Gast + 1, Anzahl 0x7B1[l]). Spielwertung (Ergebnisbyte 0x5A) wird übersprungen.
   - **Pokal** (Datei 0x380D0–0x3853E): Zeilen 0 (DEB-Pokal), 1, 2 (Play-off), 3 (WM-Endrunde) nach der Pokalmaske, je Zeile die
     Paarungen ab 0xCFF8[Zeilenargument] bis 0xFF; übersprungen werden Spielwertung (0x5A), entschiedene Runde/Serie (≥ 100 in
     DGROUP 0xD014 + 32 · 0xD074 bzw. 0xCCB2 + 14 · 0xCCA3) und **in der Verlängerung jede Paarung ohne Marke** (Ergebnisbyte
     < 30, Datei 0x3825F–0x3826C); bei Maske 0xC (Play-off und WM zugleich) rechnet die WM-Zeile keine Verlängerung (Datei 0x381C6).
4. Je Paarung (Fall 1, Liga; Pokal gleich ohne 0x874D):
   1. nur Paarung in der Reihenliste (0x52B91, Datei 0x37E7B bzw. 0x38277) und `DGROUP 0x5A16` ∈ {1, 3}: **Eingriffsmenü 0x38D96**
      (Datei 0x37EB5 bzw. 0x382B3) – also je Managerpaarung einmal je Minute, unmittelbar vor deren Rechnung;
   2. Vereinsfeld +0x16 von Heim oder Gast ≠ 0: Verletzungen 0x38B8F (Datei 0x37F06 bzw. 0x38304);
   3. Chancen 0x9F5C, Abschluss Heim, dann Gast 0xA484 (Torszene/Tormeldung im Abschluss, A832 Datei 0xABB4–0xAD71);
      Pokal, Verlängerung: ein Tor schreibt 0x36AAA und beendet die Minute **dieser** Paarung (Datei 0x383DF–0x38418);
   4. Liga: 0x874D Heim, Gast;
   5. nur Reihenpaarung: 0x87F7 Heim, Gast, random(0, 1) Seitentausch, ungerade Minute 0x80CB, 0x8EF2 ×2, gerade Minute 0x939A ×2;
   6. außer Minute 60/70: Strafen 0x35818 (Reporter) für beide Seiten.
5. Minutenende: Anzeigetafel aller Reihen 0x52BD6(0xFF) (Datei 0x3854A), auch ohne Anzeige (zeichnet dann nur die Uhr).

Ausgabe Fall 1 (3 Ligen × 6 Paarungen, Reihen Verein 2 und 41): Reihenfolge in jeder Minute 1–20 gleich
`[0, 2, 4, 6, 8, 10, 20, 22, … 30, 40, … 50]`; je Minute zwei Eingriffsabfragen und zwei Würfe random(0, 1), je an der Stelle der
Reihenpaarung. Fall 4 (Verlängerung, DEB-Pokal): in 61–65 rechnen nur die Paarungen mit Marke (`[100, 104]`), die entschiedene
Reihenpaarung (Verein 102) bekommt **keine** Eingriffsabfrage. Fall 6: treffen in derselben Verlängerungsminute beide Seiten,
schreibt 0x36AAA nur das Gasttor (`[bp-0x4]` = 2 überschreibt 1; Nebenbefund außerhalb dieser Spur, siehe §5).

## 3. Abweichungen des Remakes (vor dem Umbau)

| Befund | Remake | Original (Beleg oben) |
|---|---|---|
| A442, A547 | `GameState.PlayNextMatchDay` und die Pokal-/Play-off-Tage rechnen Paarung für Paarung alle Minuten (`PlayWithEvents`); der Live-Treiber bekommt je Managerpaarung einen eigenen `LiveMatchDay` mit einer Paarung | eine Minutenschleife je Drittel für alle Paarungen, Minute für Minute in der Reihenfolge §2 Punkt 3, gemeinsamer Zufall |
| A450, A555 | spätere Managerpaarungen erscheinen erst mit ihrem Spiel | alle Reihen von Minute 1 an (0x544C0 vor den Minuten, Tafel 0x52BD6 je Minute für alle Reihen) |
| A454 | Maus je Bild, Befehle wirken ab der nächsten Rechnung | Abfrage 0x38D96 je Managerpaarung und Minute vor deren Rechnung |
| A766 | fertig gerechnete Paarung (nacheinander) nimmt keine Befehle | in der Verlängerung rechnet nur die Paarung mit Marke; die entschiedene bekommt keine Abfrage (Fall 4) – mit verschränkter Rechnung also wie im Original |
| A909, A954 | Tormeldungen der Paarungen ohne Reihe vor dem Halt an der Reihenpaarung | Meldung im Abschluss 0xA484 an der Stelle der Paarung in der Minute |
| A541/A542 | umgesetzt in Runde 36 (R36-E10, §15) | – |

## 4. Vorgabe und erwartete Werte für die Teile 2–4

**Teil 2 (S01):** Ein Spieltag mit Minutenweg rechnet alle Paarungen eines Termins in einem `LiveMatchDay` (Reihenfolge Liga 0 → 2,
je Liga die Paarungen des Spielplans; Pokal je Wettbewerb in Paarungsreihenfolge) aus dem gemeinsamen Zufallsstrom; mit
Live-Treiber bekommt der Treiber **einen** `LiveMatchDay` je Termin. Rote Tests (erwartete Werte):

- **E1:** Liga-Spieltag mit zwei Managerpaarungen in verschiedenen Ligen, Treiber eingesetzt: genau ein `Run` je Spieltag; der
  `LiveMatchDay` enthält alle Paarungen des Tages in obiger Reihenfolge; nach jedem `Step` haben beide Reihenpaarungen dieselbe
  `LastMinute` (heute: zwei `Run`, je eine Paarung).
- **E2:** Ergebnis des Spieltags ohne Treiber = Ergebnis mit Treiber ohne Eingriff = `LiveMatchDay.Begin(alle Paarungen, gemeinsamer
  Zufall)` mit `Finish` (gleicher Startwert; heute ungleich, sobald zwei Paarungen den Minutenweg nehmen).
- **E3 (A454):** Eingriffsabfrage je Minute einmal je Reihenpaarung, unmittelbar vor deren Minutenrechnung, in Paarungsreihenfolge;
  Paarungen ohne Reihe nie.
- **E4 (A766):** In 61–70 rechnen nur die Paarungen mit Gleichstand nach 60; entschiedene Paarungen bekommen weder Rechnung noch
  Abfrage. Penaltyschießen erst nach Minute 70 aller Paarungen, in Paarungsreihenfolge (0x32AA3 Schalter 1).
- **Mehrsaisonprobe** (4 Wechsel, zwei Manager, Live an): Ergebnisse und Geld plausibel.

`[APPROX]` bleibt: bitgenaue Zufallsfolge (A442/A547 nur Verteilung der Würfe je Minute, Folge nicht bitgenau – R26-D2 = A), der
Zwinkerwurf aus eigenem Generator (`LiveClock`, Review #795), Termine mit Paarungen verschiedener Wettbewerbe (Maske 0xC) laufen
je Wettbewerb, wenn der Ablauf des Remakes sie getrennt aufruft.

**Teil 3 (S04):** unabhängig von dieser Nachbildung (Fundstellen 0x3183C, 0x35CBE).

**Teil 4 (S05):**
- **E5 (A456):** Reihenfolge der Meldungen einer Paarung in der Minute: Verletzung (0x38B8F, vor den Chancen) → Chancen/Tor
  (0xA484) → Strafe Heim, Strafe Gast (0x35818); über die Paarungen in Paarungsreihenfolge.
- **E6 (Leertaste, Teil von A449):** Leertaste in Minute n: Zwinkerwurf und Pause der Minute n, dann Spielmodus-Optionen; Minute n
  wird für **keine** Paarung gerechnet, die Tafel nicht gezeichnet; weiter mit Minute n + 1 (Fall 2). Enter/Escape bleiben (#205).

## 5. Nebenbefund (nicht Teil der Spur)

Pokal-Verlängerung, beide Seiten treffen in derselben Minute: 0x36AAA bekommt nur das Gasttor (Datei 0x383D7–0x383DB `[bp-0x4]` = 2
überschreibt 1, Datei 0x383EB–0x38412), der Rest der Minute dieser Paarung entfällt (Datei 0x38418). Ob das Remake das so rechnet,
ist nicht geprüft – Meldung an die Leitstelle.

## 6. Umsetzung Teil 2 (S01)

- **Kern:** `MatchEngine.PlayMatchDay` (`Core/MatchEngine.LiveDriver.cs`) rechnet einen Ligaspieltag als einen `LiveMatchDay`
  über alle Paarungen aller Ligen (Reihenfolge §2 Punkt 3) aus dem gemeinsamen Zufall; `GameState.PlayNextMatchDay` ruft es
  einmal je Spieltag (gemeinsame Datei, minimal). Mit Live-Treiber bekommt der Treiber den ganzen Spieltag (ein `Run`).
  `LiveMatchDay.Step` schließt Paarungen (Reihe, Penaltyschießen) erst nach der Minute aller Paarungen ab (0x32AA3 nach
  0x37A62); das Ziel der Tormeldung steht nach der Vorbereitung aller Paarungen fest (A909).
- **Oberfläche:** `LiveSession.Shown` = alle Paarungen mit Reihe des Termins ab Minute 1; `LiveMatchScreen` zeigt je Minute die
  Meldungen der Reihen und die Tormeldungen der Paarungen ohne Reihe in Paarungsreihenfolge.
- **A454:** Klicks wirken zwischen zwei Minuten statt an der Abfragestelle je Paarung; gleiche Wirkung, weil 0x38D96 keinen
  Zufall zieht und nur die Felder der eigenen Paarung schreibt (Aufrufe 0x53453, 0x534BC, 0x53508, 0x5434C, 0x08E5F, 0x0C097).
- **Tests:** `LiveVerschraenktTests` (E1, E2, E4, Mehrsaisonprobe 4 Wechsel passiv/aktiv), `LiveVerschraenktUiTests`;
  Szenarien `live-verschraenkt-2`, `live-verschraenkt-3` (drei Reihen in Minute 21 gleichzeitig).

## 7. Umsetzung Teil 2b (S01, Pokaltermine)

Entscheidung Leitstelle 25.11.2026 (PR #1032): Pokaltermine wie im Original verschränken, Dateigrenzen um `Playoffs.cs`,
`CupsDeb.cs`, `CupsGroup.cs`, `CupsWorld.cs` erweitert (je minimal).

- **Kern:** `MatchEngine.PlayDate` (`Core/Spiel/MatchEngine.LiveDriver.cs`) rechnet je Minute alle Paarungen der Pokalzeile in Paarungsreihenfolge (Datei
  0x380D0–0x3853E; ein Treiberaufruf je Termin). Wann die Schleife und wann der schnelle Weg gilt: §15.
- **Anschluss:** DEB-Pokal (`DebCup.PlayDay`, Zeile 0), Play-offs und Aufstiegsrunden in einem Aufruf (`Playoffs.PlayDate`, Zeilen 2 und 3,
  Maske 0xC), Europapokal beide Gruppen (`EuropeanCup.PlayDay`, Zeile 3, seit Runde 36), WM-Gruppen beider Gruppen und WM-Endrunde
  (`WorldCup.PlayDay`, Zeile 3).
- **Tests:** `LiveVerschraenktPokalTests` (DEB-Pokaltermin mit zwei Managerpaarungen: ein Treiberaufruf, rot vorher; erste Saison
  mit = ohne Treiber), Mehrsaisonprobe aus Teil 2 deckt die Pokaltermine mit ab.

## 8. Teil 3 (S04): Seiten nach dem Drittel

Gelesen mit `disasm.py em.exe 0x36B5D 0x3901B` und `0x3A88A 0x3ACE3`, **nachgebildet** mit
`tools/reverse-engineering/live/drittelseiten.py` (Ende von 0x37A62 Datei 0x3855F–0x386CD und Seitenwähler 0x3A88A aus den
Bytes, Seitenfunktionen als Stubs) und `tools/reverse-engineering/live/pokalseiten.py` (0x32E23 mit Minute 0/20/60, Texte und
Lage aus den Zeichenaufrufen 0x0B6A5/0x0B651).

- **Aufrufe** (auch ohne Anzeige): am Ende jedes Aufrufs von 0x37A62, also nach Minute 20, 40, 60 und in der Verlängerung 65, 70
  (Datei 0x37192–0x37276), sowie nach dem Penaltyschießen, wenn 0x32AA3(Schalter 1) eines meldet (Datei 0x37297–0x372AC, Minute
  70, nur die Seite des Wettbewerbscodes). Liga: vorher 0x369C7(2, 0) (laufende Stände), bei Minute 60 die Tabellen 0x50B45,
  0x51049, 0x052CF; je Liga der Maske Seite 7 (0x4E8A3(Liga, 2, Minute, 1)). Pokal: 0x369C7(2, 1), dann nach Code DGROUP 0xD0C2:
  1 → Seite 1 (Play-off 0x32E23(2, Minute)) und bei Spiel DGROUP 0xCCA3 ∈ {0, 2} Seite 2 (Aufstiegsrunde 0x31CD5, bei Minute 60
  vorher Tabelle 0x30852); sonst Seite = Code (6 DEB-Pokal 0x32E23(0, m), 3 Europapokal 0x31CD5, 8 WM-Gruppen 0x2FC2F beider
  Gruppen, 10 WM-Endrunde 0x32E23(3, m), 13 Freundschaftsspiel: keine).
- **Filter** (Datei 0x3A8A3–0x3AA01, Ausgabe Fall 1–4): Merker „Drittelpause“ = Minute 20 oder 40.

  | Seite | nach 20/40 | nach 60 (65, 70) |
  |---|---|---|
  | 7 Liga l | Matrix 3l + 0 („Drittelpause“) | Matrix 3l + 1 („Ergebnisse“) |
  | 1 Play-Off Spiele | Index 0 | Index 1 |
  | 2 Aufstiegsrunde | Index 3 | Index 4 bei 60, Index 3 bei 65/70 |
  | 6 DEB-Pokal | Index 0 | Schalter DEB-Pokal (Index 10) |
  | 3 Europapokal | Schalter 11 und Index 0 | Schalter 11 |
  | 8 WM-Gruppen, 10 WM-Endrunde | Schalter 12 und Index 0 | Schalter 12 |

  „Tabelle“ (Zeile 2) zeigt im Spiel keine Seite; erst nach der Minutenschleife des Ligaspieltags die Tabellen je Liga
  (Datei 0x37841–0x378A4, `Core/MatchDayTables.cs`). Mit dauerhaftem Eisfeld (DGROUP 0x5A55 = 1: Darstellung 2 mit Anzeige, Datei
  0x37112/0x37227) erscheint keine Seite (die Live-Tore werden trotzdem abgelegt). Mit den Anfangswerten (nur DEB-Pokal an)
  erscheint also genau „DEB-Pokalspiele“ ab Minute 60.
- **Live-Tore** (F068): Play-off kopiert DGROUP 0x5C8B/0x5C8C → 0xCCB2 + 14 · Spiel (Datei 0x3AA30–0x3AA84), Aufstiegsrunde,
  Europapokal und WM-Gruppen 0x3183C (bei Minute 60 statt dessen die Tabelle 0x30852); die Seiten zeigen damit den laufenden Stand
  wie ein gespieltes Ergebnis.
- **0x32E23 mit Minute** (A292, A436; `pokalseiten.py`): statt Rundenname und Datum „       n.Minute“ (sieben Leerzeichen DGROUP
  0x4E5F, Minute, 0x37A4A) auf derselben Grundlinie, ohne Knopf (Play-off/WM; Datei 0x33A70); DEB-Pokal: Spalten nach den
  vergangenen Terminen wie ohne Minute (x = 207 − 10 · (n − 1)), der laufende Termin als Spalte n dahinter (2. Termin: 207 und
  243; 1. Termin: 217); Play-off: laufendes Spiel in seiner Spalte (Spiel 1: x = 213); Bedienung wie ohne Minute (Rechtsklick
  oder Taste weiter, Linksklick auf einen Verein öffnet sein Fenster).
- **Marken:** die erste setzt 0x32AA3(Schalter 0) erst nach den Seiten der Minute 60 (Datei 0x37211) – ein Punkt ab Minute 65,
  nach dem Penaltyschießen zwei Punkte mit Treffern (C07).

**Umsetzung:** `LivePages.After` (`Core/MatchEngine.LivePages.cs`, Filter wie oben), `LivePageScreens`
(`UI/Screens/Live/LivePageScreens.cs`, Seiten mit Minute und laufendem Stand), `LiveMatchScreen` zeigt sie nach dem Drittel bzw.
nach dem Penaltyschießen; „DEB-Pokalspiele“ und „Play-Off Spiele“ haben eine Ansicht mit Minute, „WM-Endrundenspiele“ und die
WM-Gruppenpaarungen nutzen ihre vorhandene. Tests: `LivePagesTests` (Filter, Werte aus `drittelseiten.py`), `LiveSeitenUiTests`
(DEB-Pokaltag mit Anfangswerten und mit Drittelpause; rot vorher: keine Seite).

**Erledigt:** Seiten 7, 2 und 3 in §10 und §11, Penalty-Anzeige in §10, Seiten ohne Live-Anzeige in §12.

## 9. Teil 4 (S05): Reporter und Tasten

- **A456 (E5):** Reporter in der Reihenfolge der Rechnung je Paarung: Verletzungen 0x38B8F (Datei 0x37F06 bzw. 0x38304, vor den
  Chancen), Chancen/Tore 0x9F5C/0xA484, Strafen 0x35818 der beiden Seiten in der Reihenfolge des Kerns (nach dem Seitentausch
  random(0, 1), Datei 0x37F9B–0x38073). Umsetzung `LiveMatchScreen.Messages`; Test `LiveTastenUiTests.ReporterOrder_…` (rot
  vorher: Verletzungen kamen zuletzt).
- **Leertaste (E6, Teil von A449):** Datei 0x37CFA liest die Taste in jeder Minute nach Zwinkern und Pause, ausgewertet nur mit
  Anzeige (Datei 0x37D02 prüft nur `[bp+0x10]`, also auch im Schnelldurchlauf). 0x20 → Sicherung DGROUP 0xE19B/0xE19C nach
  0x262/0x226 (Datei 0x37D29–0x37D34), 0x45D46, Optionen 0x2CD1C, neu sichern (Datei 0x37D41–0x37D4A), Neuaufbau 0x5353C, Lampe
  aus (0xE19A = 0, 0x53453), dann `jmp 0x38551` – die Minute rechnet für keine Paarung, die Schleife zählt weiter. Drittelpause
  0x37A86 steht vor der Schleife, das Ende 0x32AA3 nach ihr; beide bleiben. Umsetzung `LiveMatchDay.Skip`, `LiveSession.Skip`,
  `LiveMatchScreen` (`GameOptionsScreen`); Tests `LiveTastenTests` (kein Zufallszug, Minute 60 übersprungen: Gleichstand geht in
  die Verlängerung), `LiveTastenUiTests.Space_…` (rot vorher: keine Optionen). Die Tafel bleibt danach wie im Original
  auf dem Stand des Neuaufbaus (§14).
- **A448:** Pause 0x130EE: n / 3 mit Vorzeichen als vorzeichenloses Wort Ticks (n = −1, −2 → 0; −3 … −5 → 0xFFFF Ticks) – jetzt
  wie im Original (`LiveReporter.PauseFrames`); erreichbar weder dort noch im Remake (Regler nur Zehner, `SetMatchSpeed`).
- **A457:** Reporterbild Datei 0x53658–0x5367E über 50h:BD3h (0x13B23) ohne Maskenargument; 0x13B23 springt bei Quelle im Speicher
  nach 0x13C0B → 0x11283, deren Pixelschleifen Farbe 0 auslassen (Speicher → Speicher Datei 0x1134C, Speicher → Bildschirm Datei
  0x11469: `or al, al` / `jz`). Also durchsichtig wie bisher, jetzt `[ORIGINAL]`; Test `ReporterImage_Color0LeavesBackground`.
- **A475:** Mindestbreite DGROUP 0x374 an der Zuschauerzeile (Datei 0x53AA7) = 1: 0x5353C ruft vorher den Grafiklader 0xC17D
  (Datei 0x535DB, 0x537E7, 0x53992), der als Erstes `mov byte [0x374], 1` schreibt (Datei 0x0C1A1); dazwischen rufen nur 0x139C9,
  0x0BEFA, 0x0B6A5, 0x021CA (keine Schreiber, `disasm.py --xref 0x374 0x374`). Wert 1 wie bisher, jetzt `[ORIGINAL]`.
- **A453:** bestätigt (Plattformersatz 70 Hz → 60 Bilder/s, E).

## 10. Teil 3b (S04 Rest): Ligapaarungen, Penalty-Bildschirm; offen Aufstiegsrunde und Europapokal

Entscheidung Leitstelle 26.11.2026 (PR #1032): (a) wie im Original, Dateigrenzen um `LeaguePairingsScreen.cs`,
`PromotionRoundScreen.cs`, `EuropeanCupScreen.cs` erweitert; (b) Penalty-Bildschirm mit den drei Farbstreifen (F076) hier, das eigene
Eis mit den Schüssen (T7) in `torszene-dauer` Teil 2.

- **Seite 7 Ligapaarungen** (0x4E8A3(Liga, 2, Minute, 1), Datei 0x3ABEA–0x3AC05): Modus 2 zeichnet Fenster, Linien und Zeilen wie
  aus dem Hauptmenü, aber keine Knöpfe und Pfeile (Datei 0x4E90A: nur Modus 0) und wertet sie nicht aus (Datei 0x4EFE0, 0x4F01D).
  Kopfzeile (Datei 0x4EA9F–0x4EC1F): Liga, „   “, Spieltag, „.Spieltag  “ ohne Datum, „  “, Minute, „.MINUTE“ – z. B.
  „Bundesliga   5.Spieltag    60.MINUTE“. Ergebnisse (Datei 0x4EE89: gespielte Tage + 1 &gt; Tag) für jede Paarung des Tages aus
  der Ergebnistabelle DGROUP 0xA0BF, in die 0x369C7(2, 0) vorher die laufenden Stände schreibt (Datei 0x38598). Breite des
  Spieltags: 2 nach einer vorigen Ligaseite der Folge (Datei 0x4EEA4), sonst `[APPROX]` 1. Bedienung: Rechtsklick oder Taste
  weiter, Linksklick auf einen Verein öffnet sein Fenster. Umsetzung `LeaguePairingsScreen` (Ansicht mit Minute),
  `LivePageScreens`; Test `LiveSeitenUiTests.LeagueDay_Reports_PairingsPageWithMinute` (rot vorher: keine Seite).
- **Penalty-Bildschirm** (F076, Datei 0x35CBE, 0x3917F–0x39373, 0x3958D–0x39769): Grund Farbe 11, Streifen y 1–79 Farbe 0,
  80–159 Farbe 0x12, 160–238 Farbe 0x18 (x 1–318), Schrift 1; Ankündigung „!    Penaltyschiessen    !“ (Grundlinie 32, Farbe
  0x1E), Heim (99, 0x18), „gegen“ (123, 0x1E), Gast (152, 0x18), Klick; nach den Schüssen Pause 50 und „Endergebnis:“ mit
  „h : g   n.P.“ (212, 0x10) aus den Treffern des Penaltyschießens, Klick. Nur im Anzeigeweg (ein Verein der Paarung live
  zugesehen, Datei 0x390B8–0x390D6), nach den Seiten der Minute 70 (Datei 0x3728B), je Paarung in Paarungsreihenfolge, danach die
  Seiten nach dem Penaltyschießen. Umsetzung `LivePenaltyScreen`, `LiveMatchScreen.Shootouts`; Tests `LivePenaltyUiTests`.
  `[APPROX]` die Schüsse dazwischen (Datei 0x3941A–0x39588) zeigt das Remake noch nicht (T7, `torszene-dauer` Teil 2).
- **Seite 2 Aufstiegsrunde und Seite 3 Europapokal:** umgesetzt in Spur `live-seiten-rest`, siehe §11.

## 11. Spur `live-seiten-rest` (S04 Rest): Aufstiegsrunde und Europapokal im Spielablauf

Gelesen mit `disasm.py em.exe 0x31CD5 0x32A80` und `0x3A88A 0x3ACE3`, **nachgebildet** mit
`tools/reverse-engineering/live/aufstieg_europapokal.py` (Seitenwähler aus den Bytes mit 0x31CD5 als Stub; 0x31CD5 aus den Bytes mit
vorbereiteten Paarungen DGROUP 0xCED8 und Ergebnissen 0xCDB8 + 0x48 · Wettbewerb + 0x24 · Gruppe + 6 · Spiel; Seitenwähler wie aus
dem Hauptmenü zusammen mit 0x31CD5).

- **Argumente** von 0x31CD5 (Datei 0x3AB05–0x3ABCE, sieben Wörter): Wettbewerb (1 Aufstiegsrunde, 2 Europapokal-Gruppen, 3
  Endrunde), Gruppe (Seite 2: [bp+8] − 1; Seiten 3/4: Seite − 3; Seite 5: 0), Merker „im Spiel“ [bp+0xA] = (Minute ≠ 0),
  Terminzahl [bp+0xC], 0 ([bp+0xE], nur die Gegnersuche 0x44A48 setzt ihn), Kalendermaske [bp+0x10] (0x40 bzw. 0x20), Merker
  „Drittelpause“ [bp+0x12] (Minute 20/40, Seitenwähler [bp−4]). Terminzahl = Basis + (Minute ∈ {0, 60}) − 1 mit Basis
  Aufstiegsrunde min(2 · DGROUP 0x7B0 + (0xCCA3 &gt; 0) + (0xCCA3 &gt; 2), 7), Europapokal-Gruppen min(0x7AF, 6), Endrunde 0x7AF − 6
  (bei 0x7AF &gt; 5, sonst 0x7AF). Ergebnis der Nachbildung (Gruppe 1, 0x7AF = 2): Minute 0 → (Zahl 2, Pause 0), 20/40 → (1, 1),
  60 → (2, 0), 65/70 → (1, 0). Die Basis ist während des Termins die Zahl der Termine davor (0x7AF zählt erst nach dem Termin
  hoch, Datei 0x314FC).
- **Regel in 0x31CD5** mit c = Terminzahl + Pause: Ergebnis für Spiel g = Runde + 3 · Rückspiel, wenn g &lt; c oder (g = c und „im
  Spiel“) (Datei 0x324C7–0x32515); Termin nur in der ersten Zeile einer Runde, ohne „im Spiel“ und für g ≥ c (Datei
  0x3228D–0x322C6). Im Spielablauf also nie ein Termin, nach 20/40/60 der laufende Termin mit seinem Stand (Live-Tore 0x3183C
  nach 20/40/65/70, Datei 0x3AAD9–0x3AAF8 bzw. aus 0x37A62), nach 65/70 ohne den laufenden Termin. Tabelle: erst bei Minute 60
  mit dem Termin (0x30852, Datei 0x38691).
- **Folge im Spielablauf:** Play-off-Tag mit Code 1 und Spiel 0xCCA3 ∈ {0, 2}: nach „Play-Off Spiele“ Seite 2 zweimal
  (Datei 0x38699–0x386C5: 0x3A88A(2, 1, m) und 0x3A88A(2, 2, m)), gefiltert mit Index 3 · Gruppe + (Minute = 60) – Gruppe 0
  „Drittelpause/Ergebnisse 2.Liga“ (3/4), Gruppe 1 „… Oberliga“ (6/7). Europapokal: Code 3 → Seite 3 (Gruppe 1) in den
  Gruppenterminen, Code 5 → Seite 5 (Endrunde) ab dem siebten Termin (Datei 0x31490–0x314A1). Die Knöpfe geben die nächste
  Seite an den Seitenwähler zurück, der sie ohne Filter mit derselben Minute ruft (Datei 0x3ACBB–0x3ACC1).
- **PW-04 aufgelöst:** Die Videobilder ohne Termine nach den ersten Spielen sind Seiten im Spielablauf – `eisbaeren_f20_02950`/
  `02951` (davor das Live-Spiel 02930), `eisbaeren_f51_03311`/`03314` (Minute 60 des zweiten Termins nach dem Live-Spiel 03300),
  `eisbaeren_f51_03345`/`03346` (Minute 60 des dritten Termins: drei Spiele in der Tabelle, keine Termine), `eisbaeren_f58_01323`
  (Endrunde, vier Spiele in der Tabelle, danach das Eis 01332). Im Hauptmenü zeichnet em.exe dagegen die Termine offener Spiele
  (Nachbildung Teil 3: 0x7AF = 3 → Termine der drei Rückspiele), wie die Aufstiegsrunde in `folge06_01257`.

**Umsetzung:** `EuropeanCupScreen` (`ShownGames`, `ShowsResult`, `ShowsDate`, `Cell`, `Standings`, Ansicht mit `GroupLive`),
`PromotionRoundPage.Of(game, group, live)`, `LivePageScreens` (Fall Aufstiegsrunde und Europapokal, zweite Aufstiegsgruppe in
`For`, Ansicht der Europapokalseite). Tests `LiveSeitenAufstiegEuropapokalTests` (Regeln aus der Nachbildung, Aufstiegstag mit beiden Gruppen,
Gruppe mit laufendem Termin, Endrunde ab Termin 7, Europapokal-Termin im Live-Spiel) und `PixelWettbewerbeTests` (PW-04).
Bildschirmfotos: Ablauf `live-aufstieg-europapokal` (`Tools/Scenarios/LiveSeitenAufstiegEuropapokal.cs`), Vergleich mit `eisbaeren_f51_03346` und
`eisbaeren_f58_01323` (Fenster nach Verschiebung um (−0,25 | +0,5) und Unschärfe: mittlere Abweichung 7,3 bzw. 8,0 Graustufen,
5 bzw. 0 Pixel über 60).

**[APPROX]/offen:** (1) Erledigt: Beide Europapokalgruppen eines Termins laufen in einer Schleife (§15). (2) Erledigt: Die Knöpfe
„Liga“ der Aufstiegsseite öffnen die Ligapaarungen mit derselben Minute (Seite 7, `abgleich/r36_regeln.py`). (3) Der Bildschirmfoto-Ablauf
`pixel-europapokal` (`WettbewerbeVideo.cs`, außerhalb der Dateigrenzen) zeichnet `eisbaeren_f51_03346` und `eisbaeren_f58_01323`
weiter als Hauptmenü und zeigt nun Termine; der Vergleich steht im neuen Ablauf.

## 12. Seiten und Verlängerung ohne Live-Anzeige

Nachbildung: `tools/reverse-engineering/live/funde_spiel.py`; Seitenwähler wie §8.

- **Seiten ohne Anzeige:** Der Seitenwähler läuft auch dann, wenn kein Manager zusieht („Spiele laufen“). Der Kern rechnet den Tag
  dafür schrittweise und hält nur an den Seiten (`LiveMatchDay.LiveDisplay` = falsch, `ILiveMatchDriver.StopsWithoutRow`); ohne Seite
  läuft er durch. Ein Klick führt zur nächsten Seite. Termine des schnellen Wegs (WM-Endrunde ohne eigenes Land) zeigen ihre
  Seite nach der Rechnung (`AlreadyPlayed`).
- **Verlängerung:** [0x5A56] ist nach Minute 60 nur gesetzt, wenn eine eigene Paarung unentschieden steht. Sonst laufen die Minuten
  61–70 ohne Eis, Klick und Zwinkern; die Seiten nach 65 und 70 erscheinen trotzdem.
- Tests: `SeitenOhneAnzeigeUiTests`, `OvertimeDisplayTests`, `LiveSeitenAufstiegEuropapokalTests`.

## 13. Tempo des Live-Spiels je Geschwindigkeitsstufe

Messung: DOSBox Staging, 3000 Zyklen/ms, `FILE02`, 1. Spieltag, Torszenen aus, je Stufe ein eigenes Spiel (#1588, Aufträge Optiplex 6 und 8,
01.01.2027). „Vorher“ ist das Paket 0.92 in derselben Messung, „nachher“ gerechnet: Bilder je Minute zu 1/60 s, am laufenden Spieltag durch
`LiveTempoTests` bestätigt. Median einer Minute ohne Ereignis in Sekunden:

| Stufe | Original | vorher | nachher | Abstand | Original, Zwinkern | vorher | nachher | Abstand |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 0 | 1,00 | 0,84 | 1,05 | +0,05 | 0,80 | 0,63 | 0,85 | +0,05 |
| 10 | 0,91 | 0,72 | 0,95 | +0,04 | 0,71 | 0,53 | 0,73 | +0,02 |
| 20 | 0,78 | 0,62 | 0,83 | +0,05 | 0,59 | 0,44 | 0,63 | +0,04 |
| 30 | 0,73 | 0,56 | 0,78 | +0,05 | 0,55 | 0,34 | 0,57 | +0,02 |
| 40 | 0,65 | 0,44 | 0,67 | +0,02 | 0,44 | 0,25 | 0,47 | +0,03 |
| 50 | 0,54 | 0,34 | 0,57 | +0,03 | 0,35 | 0,14 | 0,35 | 0,00 |
| 60 | 0,48 | 0,28 | 0,50 | +0,02 | 0,30 | 0,09 | 0,30 | 0,00 |
| 70 | 0,22 | 0,02 | 0,23 | +0,01 | – | – | – | – |
| Lampe | 0,23 | 0,02 | 0,23 | 0,00 | – | – | – | – |

- **Ergebnis:** Auf jeder Stufe ist das Original um dieselbe Zeit länger als seine Pause (0,16 bis 0,21 s). Das ist Rechen- und Zeichenzeit, keine
  weitere Wirkung der Geschwindigkeit. Das Remake ersetzt sie durch einen festen Wert, `LiveComputeTime.Seconds` = 0,235 s je Minute samt dem Bild am
  Minutenende.
- **Wahl des Werts:** Der Median spricht für rund 0,2 s, das ganze Spiel bei 70 für mehr: 16,0 s / 60 = 0,27 s, weil einzelne Minuten im Original deutlich
  länger dauern. Gewählt ist der größte Wert, mit dem jede Stufe höchstens 0,06 s neben ihrem Median bleibt. Ein Spiel bei 70 dauert damit rund 14,6 s
  (vorher 1,1 s).
- **Warum bei 70 etwas mehr:** Die Pause endet immer auf einem BIOS-Tick (Datei 0x130EE). Mit Pause zählt deshalb vermutlich nur die auf ganze Ticks (55 ms)
  abgerundete Rechenzeit, bei 70 die volle.
- **Minute 20 und 40** stehen im Original auf jeder Stufe nur rund 0,3 s. Grund (Nachbildung `tools/reverse-engineering/live/tempo.py`, Abschnitt 1): Die Uhr folgt der
  Rechnung. Das Ende der Minute zeichnet sie (0x52BD6, Datei 0x5304D), ebenso jede Chance (Datei 0x541CB) und jeder Neuaufbau (Datei 0x53BC0), auch nach
  Optionen, Aufstellung, Taktik und einer einzelnen Torszene (Darstellung 1, Datei 0x56EB4, Abschnitt 3 der Nachbildung). In Pause und Rechnung
  der Minute n steht also noch n − 1. Nur die erste Minute eines Drittels steht schon vor ihrer Pause (Datei 0x37C56) und damit doppelt so lange; die letzte des
  vorigen sieht man nur beim Neuaufbau. Das Remake macht es ebenso (`LiveMatchScreen.ClockMinute`, `LiveComputeTime.PeriodChangeSeconds`).
  Pausen, Zufallszüge und die Dauer der Minuten ändert das nicht; je Drittelwechsel kommen die 0,3 s dazu.
- **Ereignis ohne Spielernamen (O8-1):** Die Zusammenfassung erreicht im Original den Bildschirm nicht: Die erste Zeile geht nur in die Hilfsfläche (Datei 0x529DA), auf
  den Bildschirm kopiert erst das Sprechen des Namens (0x52430), und das entfällt ohne Namen (Datei 0x52ACB). Nach dem Blinken bleibt der Kasten leer; bei 60 blinkt der
  Ereignistext nur einmal und bleibt groß stehen. Die Pause danach (Datei 0x52B23) vergeht trotzdem (Nachbildung Abschnitt 2). Das Remake zeigte die Zeile,
  jetzt wie im Original.
- **Eingabe:** Klicks wirken in der Rechenzeit sofort, die Leertaste beendet sie. „Spiele laufen“ behält seine 1/3 s je Minute.

**Alle Stellen in em.exe, die die Geschwindigkeit (DGROUP 0x262) lesen oder schreiben** (`disasm.py --xref 0x262 0x263 --imm`, dazu die Suche nach dem Wort in
der ganzen Datei; weitere Treffer sind keine Speicherzugriffe auf 0x262):

| Datei | Wirkung | Remake |
|---|---|---|
| 0x2D0C4, 0x2D548, 0x2D54C | Optionen: Regler zeichnen, setzen (acht Stufen 0 … 70) | `GameOptionsScreen`, gleich |
| 0x36B6E, 0x37838 | Spieltag: sichern und zurückschreiben | `LiveClock.BeginMatchDay`, `EndMatchDay`, gleich |
| 0x37C7A, 0x37C9D, 0x37CA8 | je Minute unter 70: Zwinkern und Pause 30 − g/2, sonst Pause 45 − g/2 | `LiveClock.Minute`, gleich |
| 0x37D2E, 0x37D41 | Leertaste: vor den Optionen zurück, danach neu sichern | `LiveClock.BeforeOptions`, `AfterOptions`, gleich |
| 0x38571 | nach Minute 60/70 unter 70 auf einen Klick warten | `LiveClock.WaitsForClick`, gleich |
| 0x38DFA, 0x38E13 | Lampe „Schnelldurchlauf“: 70 bzw. Sicherung | `LiveClock.ToggleLamp`, gleich |
| 0x45441 | versteckter „Durchlauf ohne Halt“ (Klick auf 318, 239): 70 | bewusst weggelassen |
| 0x5238C | Mundbewegung nur bis 40 | `LiveReporter.MoveMouth`, gleich |
| 0x524D9 | Zeile sprechen: über 40 ohne Mundfolge | `LiveReporter.Speak`, gleich |
| 0x52534 | ab 70 keine Meldung | `LiveReporter.Message`, gleich |
| 0x5263A, 0x526E1, 0x52714, 0x5276A, 0x52771 | Kopftext: Pause 5 bei 50, zweimal statt viermal bei 60, Pause 80 − g, nach dem Verein Pause 25 bei 50 und 60 | `LiveReporter.Message`, gleich |
| 0x52897, 0x52901, 0x52949 | Ereignistext: Pause 5 und 2 statt 1 bei 50, einmal statt viermal bei 60 | `LiveReporter.Message`, gleich |
| 0x52B23 | Zusammenfassung: Pause 45, ab 50 nur 35 | `LiveReporter.Message`, gleich |
| 0x5C314, 0x5CD05 | Spielstand sichern und laden | Import und Export, Feld `0262` |

Torszenen lesen die Geschwindigkeit nicht. Die Reporter-Meldungen dauern auf allen Stufen wie im Original (Chance gesamt 5,86 / 5,83 s bei 0, 2,31 / 2,38 s bei
50), dort kommt nichts dazu.

**Offen:** „Spiele laufen“ (ohne Live-Anzeige) zeigt die laufende Minute; im Original folgt die Uhr auch dort der Rechnung (Datei 0x52C00).

## 14. Wann die Anzeigetafel gezeichnet wird

Nachbildung: `tools/reverse-engineering/live/tafel.py`. Messung: #1588, Aufträge Optiplex 9 bis 12 (DOSBox, `FILE02`, Stufe 40).

- **Drei Stellen zeichnen die Tafel 0x52BD6:** das Ende der Minute alle Reihen (Datei 0x3854A), jede Chance ihre Reihe (Datei 0x541CB) und jeder Aufbau 0x5353C alle
  Reihen (Datei 0x53BC0). Den Stand allein (0x51FEA) zeichnen außerdem der Abschluss 0xA484 (Datei 0xABAA) und das Penaltyschießen (Datei 0x394E3).
- **Spielstand ohne Torszene:** 0xA484 zählt das Tor (Datei 0xAB24, Pokal 0xAB43) und ruft erst dann die Torszene 0x53C57. Diese meldet „Chance:“ bis zur
  Zusammenfassung (0x52520, Datei 0x54115) und zeichnet danach die Reihe. Der Stand wechselt also am Ende der Meldung; gemessen 1,2 bis 3,2 s nach „TOR!“.
- **Mit Torszene (Darstellung 1):** Der Abspieler 0x567C8 baut am Ende den Bildschirm neu auf (Datei 0x56EB4). Das Tor ist da schon gezählt: Der neue Stand steht ab dem
  ersten Bild nach der Szene, noch vor der Meldung (gemessen 11 von 11 Toren, in der eigenen wie in der fremden Paarung; beide Reihen werden neu gezeichnet). Vor der Szene steht der alte, auch in
  ihrer Kopfzeile (Datei 0x53EC5–0x53EE3).
- **Dauer-Eisfeld (Darstellung 2):** keine Tafel (Datei 0x52BEB). Die Kopfzeile zählt das Tor am Ende der Szene (Datei 0x56DD9–0x56E11); so war es schon.
  Nach der Szene bleibt das Eis stehen: Modus 2 kehrt zurück (Datei 0x56E37–0x56E3F), bevor 0x0C5CE das Bild aus- und einschaltet (Datei 0x56E8D, 0x56EC4). Das Remake legte
  dort 150 ms lang das Zwischenbild darüber (O12-1). Am Anfang jeder Szene schaltet auch Modus 2 aus und ein (Datei 0x56BDB, 0x56CD2), das bleibt.
- **Verschwiegene Chance:** Mit ein bis drei Eingesetzten und leerem Platz des Schützen entfällt nur die Meldung (Datei 0x540F7), Tafel und Uhr folgen (Datei 0x541CB). Ohne
  Eingesetzte kehrt 0x53C57 vorher zurück (Datei 0x53D87), nur der Stand wird gezeichnet (Datei 0xABAA).
- **Mehrere Spiele:** Die Chance zeichnet nur ihre Reihe. Ein Aufbau mitten in der Minute zeigt die Paarungen davor fertig gerechnet, die danach noch gar nicht.
- **Verlängerung** wie die regulären Minuten (Datei 0x383DF erst nach Meldung und Tafel). **Penaltyschießen** auf dem Live-Bildschirm: Stand nach der Meldung jedes Schusses; so
  war es schon.
- **Einsatz, Angriff und Reihen:** Der Klick schreibt nur das Feld (Datei 0x38EFE, 0x38F40, 0x38FAA) und zeichnet nichts; der Balken wechselt mit der nächsten Tafel der
  Reihe. Nur die Lampe „Schnelldurchlauf“ zeichnet sofort (Datei 0x38DEB).
- **Strafen:** 0x35818 meldet (Datei 0x35C73) ohne Tafel. Feldspieler, Strafbank und Strafminuten wechseln am Ende der Minute, ebenso Energie und Reihe auf dem Eis.
- **Energie nach der Drittelpause:** 0x84D7(1) läuft vor dem Aufbau (Datei 0x37A86, 0x37B42), die erholten Werte stehen also vor der ersten Minute des Drittels da.
- **Gesichter, Logos, Namen, Zuschauer** zeichnet nur der Aufbau; sie ändern sich im Spiel nicht.

| Anlass | Was wechselt | Remake vorher | jetzt |
|---|---|---|---|
| Chance, Tor | Stand, Chancen, Tore je Drittel, Feldspieler nach Gegentor in Unterzahl | vor „Chance:“ | nach der Meldung |
| Torszene vorbei | alle Reihen, soweit gerechnet | vor der Szene | mit dem ersten Bild danach |
| Klick auf Einsatz, Angriff, Reihe | Balken, Lampen, Energie | sofort | nächste Tafel der Reihe |
| Strafe, Reihenwechsel, Nachführen | Feldspieler, Strafbank, Strafminuten, Energie, Lampen, Balken | vor den Meldungen | Ende der Minute |
| Beginn eines Drittels | Energie | nach der ersten Minute | vor der ersten Minute |
| Optionen, Aufstellung, Taktik | alle Reihen | sofort | sofort |

**Umsetzung:** `LiveBoard` ist eine Kopie der gezeichneten Werte, `LiveBoards` erneuert sie an den Stellen des Originals. Der Spielkern ist unverändert: Er rechnet die Minute weiter am
Stück, die Anzeige holt sie Meldung für Meldung nach. Nach Enter oder Escape steht der Endstand. Tests `LiveStandUiTests` lesen das gezeichnete Bild.

**[APPROX]:** (1) Nach einem Gegentor in Unterzahl zählt das Original die Feldspieler eines Managervereins neu (0x38A36). Die Kopie rechnet einen Spieler dazu; hat die Reihe auf dem
Eis Lücken, kann die Zahl bis zum Ende der Minute um eins abweichen. Ebenso die Neuzählung am Anfang der Minute (Datei 0x38BAE). (2) Öffnet ein Klick während der Meldungen
Aufstellung oder Taktik, zeigt die eigene Mannschaft danach ihre aktuellen Werte; das Original fragt die Maus erst vor der nächsten Rechnung ab.

## 15. Welche Spiele eines Tages gemeinsam laufen (R36-E10)

Nachbildung: `tools/reverse-engineering/live/spieltag_gemeinsam.py`. Jeder Wettbewerb ruft den Spieltagsablauf 0x36B5D je Tag einmal mit allen seinen Paarungen:

1. Alle Paarungen vorbereiten (0x8365) und abrechnen (0x544C0), in ihrer Reihenfolge. Hat eine Paarung einen Managerverein oder das Land des Bundestrainers, setzt 0x544C0
   den Merker DGROUP 0xA729 + Satz (Datei 0x545A6, 0x547C7). Mit Managerwert 100 (weniger als neun Spieler, Wertung 0:2) kehrt es vorher zurück, auch der zweite
   Manager derselben Paarung setzt dann keinen.
2. Merker sammeln (Datei 0x36FEA–0x3700B). **Ist einer gesetzt, laufen alle Paarungen Minute für Minute** (Datei 0x37028), vor jeder Prüfung des Wettbewerbs.
3. Ohne Merker entscheidet der Wettbewerb:

| Wettbewerb (DGROUP 0xD0C2) | Paarungen in Reihenfolge | ohne Managerverein | Seite nach Minute 20, 40, 60 (65, 70) |
|---|---|---|---|
| Liga (7) | Ligen 0 bis 2, je Liga nach Spielplan | immer Minute für Minute | je Liga die Paarungen |
| DEB-Pokal (6) | Zeile 0 in Platzfolge, ohne entschiedene Duelle | nur mit Schalter „DEB-Pokal“ (0x227) | alle Duelle der Runde |
| Play-offs und Aufstiegsrunde (1) | Zeile 2 (Serien), dann Zeile 3 (Gruppe 1, 2) | nur mit „Ergebnisse“ einer Liga (0x21E, 0x221, 0x224) | Play-offs, dann beide Aufstiegsgruppen |
| Europapokal (3, Endrunde 5) | Zeile 3: Gruppe 1, dann Gruppe 2 (Datei 0x31404–0x314B1) | nur mit Schalter „Europapokal“ (0x228) | Gruppe 1, Knöpfe zu Gruppe 2 und Endrunde |
| WM-Gruppen (8) | Zeile 3: Gruppe 1, dann Gruppe 2 | nur mit Schalter „WM-Spiele“ (0x229) | beide Gruppen |
| WM-Endrunde (10) | Zeile 3: vier Spiele | nie, immer schneller Weg 0x3731F | alle vier Spiele |
| Freundschaftsspiel (13) | ein Spiel, immer mit dem eigenen Land | – | keine |

- **Zeitpunkt der Seiten:** Der Seitenwähler 0x3A88A läuft am Ende jedes Abschnitts der Minutenschleife, also nach der Minute aller Paarungen. Spielwertungen stehen da schon im
  Ergebnis (0x369C7). Nach Minute 60 ist die Liste deshalb vollständig. Auch der schnelle Weg endet dort, mit Minute 60 (Datei 0x377DE).
- **Dauer des Merkers:** Der Tageslauf löscht ihn vor den Spielen (Datei 0x54FF3). Die WM-Schleife (Datei 0x55570–0x55740) tut das nicht; dort löscht ihn erst 0x32AA3 nach Minute 60
  eines K.-o.-Termins. Scheidet das Land des Bundestrainers in der Gruppe aus, läuft der erste K.-o.-Termin also noch Minute für Minute, die zwei übrigen nehmen den
  schnellen Weg. Ein Freundschaftsspiel dazwischen setzt den Merker neu.

**Umsetzung:** `MatchEngine.PlayDate` mit `RunsInMinuteLoop`, `EuropeanCup.PlayDay`, `WorldCup.PlayDay` (Merker über die Termine). Die Einstellung „Ganzer Tag“ (`GameOptions.ManagerDayMinuteLoop`)
und der Weg je Paarung sind entfallen. Tests: `SpieltagGemeinsamTests`, `SaisonManagerTagTests`, `ErgebnislisteAlleSpieleTests`.

**Offen, nicht umgesetzt:** Nimmt ein Termin mit Spielwertung den schnellen Weg (nur wenn kein anderer Manager spielt), rechnet das Original auch die gewertete Paarung und überschreibt das
Ergebnis danach mit 0:2 (Datei 0x3743A, 0x369C7). Das Remake rechnet sie nicht; die Ergebnisse sind gleich verteilt, nur die Zufallsfolge danach weicht ab.
