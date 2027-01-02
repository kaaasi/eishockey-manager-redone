# Finanzen: Rekonstruktion der Buchungspfade (Spur `finanzen-2`)

Belege aus `em.exe` (Disassembly, Dateioffsets) und den Referenzbildern (Karriere-Video `karriere_hmmss.png`,
UI-Video `oberflaeche_mmss.png`, nur im privaten Referenz-Repo). Alle Beträge im Original intern in **Drittel-DM**
(Anzeige ÷ 3, `docs/reverse-engineering.md`). Hier stehen die Formeln so, wie der Code sie rechnet; die Umsetzung
im Remake rechnet in DM (÷ 3 am Ende).

## Werkzeug

- Overlay-Einsprünge: Segmenttabelle Datei `0x163C0`, Stub-Segment je Overlay, Stub-Kopf `+4` = Dateioffset des
  Codes relativ zu `0x255C0` (nach dem `FBOV`-Kopf). Stub-Eintrag `CD 3F oo oo` = Offset im Overlay. Das Finanz-Overlay
  (Einsprung `0x100`) liegt ab Datei `0x3CFA0`; `0x100:0x39` Einnahmen, `0x100:0x3E` Ausgaben, `0x100:0x48`
  Stadionwert, `0x100:0x4D` Tagesabschluss, `0x100:0x52` Zuschauer, `0x100:0x57` Sponsor-Bewertung, `0x100:0x5C`
  Werbeangebote. Bank-Overlay `0x138` ab `0x57480` (`0x138:0x2A` Schulden/Zinsen).
- Managerstruktur 0x1AF Byte je Manager; Felder (DGROUP-Offset bei Manager 0): `0x973F` Eintrittspreis (DM),
  `0x9746` Liga als Kostenstufe (0 = Bundesliga, 2 = Oberliga; bei Spielstart gesetzt, am Saisonende aus dem
  Vereinsindex neu bestimmt, Datei `0x563C0`),
  `0x97CE` Sponsor-Bewertung (Wort), `0x97E6/E8` Zuschauerrekord-Hilfswerte (99.999 Start), `0x97EA` **Kontostand**,
  `0x97EE` Trainingskosten/Woche, `0x97F2` zuletzt berechnete Einnahmen, `0x97F6+4·i` Darlehen (i = 0–3 Manager,
  4 = Bank; negativ = „ich schulde i“ im eigenen Satz, Zinssätze 2,5 % Manager / 4 % Bankkredit / 1 % Sparbuch),
  Stadion ab `0x9771` (9 Wörter Ausbaustufen, `+0x1D` Sitzplätze, `+0x21` Stehplätze). Spieler 0x34 Byte je Slot ab
  `0x5DC3` (+0x28 Gehalt, +0x30 Versicherung, +0xF belegt), 29 Slots je Manager, Manager 4 = Transfermarkt (12 Slots).
- Global: `[0xED8]` = 5 − Spiel-Level (Spielstart `0x2988D`), `[0x2BC]` = 100 (Preisindex), `[0x2C0]` = 110.

## Spielstart (Datei `0x29BD5` ff.)

- **Konto** = 1.200.000 + 150.000 · (5 − Level) Drittel = **400.000 + 50.000 · (5 − Level) DM**. Belegt: Karriere-Video
  500.000 DM (Level 3, Standard), UI-Video 400.000 DM (Level 5).
- Stadion: Überdachung = 2 − Start-Liga (Oberliga OHNE DACH, 2. Liga HALBOFFEN, Bundesliga HALLE); Anzeigetafel,
  Kühlanlage und Verkehrsanbindung 1 nur in der Bundesliga; Gastronomie 1 (Imbißbude) in Bundesliga und 2. Liga;
  Zustand 2 (MITTEL); Sitzkomfort, Kino, Bowling 0. Plätze: Stehplätze += 2.500 (Sitzplätze je Liga aus Tabelle).
- Jugendteams: 3 Teams auf Platz 6 der Start-Liga, Förderung 0 (Schritt 500 · 2^Team, Deckel
  10.000 · 2^Team).

## Monatsabschluss (`0x3F02C` ff., am Monatsletzten)

Läuft, wenn `[0x5A20]` (Tag) = Monatslänge (DGROUP `0x393`) ist, also am **Monatsletzten** (#134; bis Runde 5 im Remake am
Ersten des Folgemonats). `Konto += Einnahmen(0) − Ausgaben(0,0) + Zinskonto[Manager]`, danach Konto auf ±500.000.000 Drittel begrenzt und
Zinskonto = 0. **Keine** Trainingskosten, keine Zinsen in den beiden Funktionen – die laufen über das Zinskonto
(Tagesabschluss) bzw. je Trainingstag.

### Einnahmen (`0x3E657`, Anzeige „Einnahmen (Sponsoren…)“)

```
grund   = 5 · Spielerzahl · (KondAbwehr + KondSturm + TechAbwehr + TechSturm)      [Vereinsfelder 0x18–0x1B]
werbung = Σ Monatsbetrag der 11 Werbeverträge (7 Bande, Trikot, Fernsehen, 2 Eistafeln), auch abgelaufener mit Option
```
Anzeige zusätzlich (Flag 1): Zinsertrag auf Forderungen (2,5 % Manager, 1 % Sparbuch). Gebucht wird davon nichts
direkt (siehe Tagesabschluss). Belegt: ESC Wolfsburg (Oberliga, 20 Spieler) 4.066 DM = 12.200 Drittel → Summe
der vier Teamwerte 122; Berliner SC 3.966 DM → 119.
Remake (Spur geld Teil 2, A035): Vereinsfelder = Datenbankstärke + Abweichung aus Lader und Wanderung
(`MatchEngine.TeamValuesOf`), nicht mehr aus den Spielerwerten; vor dem ersten Spiel Abweichung 0 ([APPROX]).

### Ausgaben (`0x3E811`, Anzeige „Ausgaben (Gehälter…)“)

```
grund    = 130.000 − 10.000 · (5 − Level) − 20 · T[Liga]             T = [2400, 1800, 990] (Bundesliga, 2. Liga, Oberliga)
         + 175.000 · (Preisindex − 25) / 100 · (2 − Liga)             (Oberliga 0)
         − 60.000 falls Liga = 1 (2. Liga)
gehalt   = Σ (Gehalt + Versicherung) aller eigenen Spieler, auch der auf dem Transfermarkt angebotenen
stadion  = Σ Stufe_i · U_i, U = [24000, 7500, 33000, 3000, 4800, 9000, 15000, 15000, 7500]
           (Überdachung, Anzeigetafel, Kühlanlage, Sitzkomfort, Zustand, Verkehrsanb., Gastronomie, Kino, Bowling)
         + 15 · Sitzplätze + 12 · Stehplätze
jugend   = Σ Förderung der 3 Jugendteams
```
Anzeige zusätzlich (Flags 1,1): 8,5 × Kosten je Trainingstag (= 4,25 Wochen; korrigiert in der Nachprüfung, vorher 5/8), Kreditzinsen (Bank 4 %, Manager 2,5 %) und 10 % des
Kontostands, falls negativ (Überziehung). Negative Summe → 0.

Beleg UI-Video Berliner SC (Level 5, Oberliga, 2.000/2.500 Plätze, Zustand 2, Gehälter 23.200 DM aus dem
Verträge-Bildschirm 10:20): Formel 83.133 DM, Anzeige 83.233 DM (Differenz 100 DM = ein abgelesenes Gehalt).
**Wolfsburg (geklärt in der Nachprüfung):** Das Karriere-Video zeigt 87.370 DM, weil vor der Werbeseite alle 20 Verträge
auf 4 Jahre neu verhandelt werden (0:02:24–0:03:52); die Gehälter steigen von 20.710 auf 34.104 DM. Mit den neuen Gehältern
ergibt die Formel exakt 87.370 DM (Abschnitt „Unabhängige Nachprüfung“).

### Tagesabschluss (`0x3ED01`, täglich)

- Je Werbefläche (11) mit Wahrscheinlichkeit 1/11 das Flag `0xCC09 + 11·Manager + Fläche` löschen.
- Zinskonto += (Zinsertrag Forderungen [2 % Manager, 1 % Sparbuch] − Kreditzinsen − 10 % des negativen Kontostands)
  / (Tage im Monat + 1).
- Am Monatsletzten und am Tag ⌊Monatslänge/2⌋ (`0x3EE6B`): Werbeangebote neu (`0x100:0x5C`), dazu mit 50 % eine
  ein neuer **Preis der Talentsuche** 60.000 + 10.000 · random(0,10) DM, · 3 in Drittel, auf 3.000 Drittel abgerundet (Feld
  `0x20D + 4·Manager`, Leser nur die Transferliste 0x465F1; früher hier als „Prämie“ gedeutet). Umgesetzt in Spur `geld`
  Teil 6, Abschnitt „Talentsuche“.
- Am 1. (`0x3EF52`): Werbeverträge: Restmonate −1; bei 0 ohne Option still gelöscht, mit Option bleibt der Vertrag (und
  zahlt) und es kommt einmal die Meldung „Ein Werbepartner mit Verlängerungsoption / bittet Sie an den Verhandlungstisch.“
- Am Monatsletzten der Monatsabschluss (oben). Nach dem Tagesabschluss berechnet `0x5569F` die Werbebewertung neu und
  speichert sie (`0x97CE`).

## Zuschauer und Eintritt (`0x3F185`, Aufruf `0x5464A` je Heimspiel eines Managervereins)

Eingaben: Heimstärke `hs`, Gaststärke `as` (Mittel der sechs Vereinswerte Kond/Tech/Form Abwehr+Sturm, `0x128:0x25`),
Tabellenplatz Heim `hp`, Gast `gp` (0–11; bei Ligaunterschied: Gast aus höherer Liga → `gp` = 0, aus niedrigerer →
`gp` = 11; > 11 → 5), Ligen `hl`, `al` (0 = Bundesliga), Wettbewerbsbonus `x` (0; 1 bei Wettbewerb 1 oder 6; 2 bei 3;
Deckel 3), Eintritt `p`, Stadion.

```
hs' = hs + 17, as' = as + 17
F   = ((5·hs'/4 + 5·as'/4) / 2  +  200 · (22 − hp − gp/2) / 22) / 2
z   = 70 · F + L[hl]                                   L = [4800, 3250, 1200]
    + 3500 · (hl − al) falls hl > al, − 800 · (al − hl) falls hl < al
    + Σ_i Stufe_i · random(G·A_i/60, G·B_i/60),  G = 110 − 2·hp
      A = [350,100,60,30,30,80,50,50,50], B = [450,150,100,55,80,190,80,90,90]
    + 500 · (5 − Level)
    + random(1400, 1800) falls Stehplätze < Sitzplätze + 2000
z  *= (100 + 20·x) / 100
H   = min(90, (hs' + as' + 30) / 2)
K   = 100 − 5 · ((3p)/2);  K < −30 → K += K/2;  −30 ≤ K < 80 → K −= random(K/5, K/2)
z   = z · (100 + K · (100 − 9H/10) / 50) / 100
z  −= 9000
z < random(150,200): bei 16 + 3·(2−hl) > (3p)/2 → z /= random(2,5), sonst solange z < random(200,300): z += 50
hl = 0 und Überdachung < 2: z *= (50 + 25·Überdachung)/100;  hl = 0 und Kühlanlage = 0: z = 2z/3
z  *= (93 + 3·Zustand)/100;  z *= (95 + 5·Sitzkomfort)/100
z < 50 → z = random(50, 100);  z = min(z, Sitz + Steh)
Konto += z · p · 3 (Drittel)   → Eintritt = z · p DM, **keine Gastronomie-Einnahme**
```
Danach: Zuschauerzahl/1000 in die Saisonkurve, Saisonsumme, Rekord/Minuskulisse mit Gegner.

Belege Karriere-Video: erstes Heimspiel ESC Wolfsburg (Oberliga, 4.500 Plätze, 11 DM) ausverkauft, Konto +49.500 DM;
Saison 1 Schnitt 3.049, Minuskulisse 1.046, Rekord 4.500. Statistik „Benötigter Schnitt“ = (Ausgaben − Einnahmen) /
(p · 23/12) (in allen acht Saisons des Videos erfüllt; damit Eintritt je Saison: 11, 11, 12, 12, 13, 12/15, 17, 17 DM).

## Werbung

### Bewertung des Vereins (`0x3F833`, Feld `0x97CE`, 0–100)

Korrigiert in der Spur `finanzen-werbung` (#132):
```
S  = (2 − StartLiga) · (80 · M + 170)
   + [n ≠ 0] · 32 · (P · (n+1) − 2)  + 47 · E · ([0x7AF]+1),   n = [0x5CF3] (DEB-Pokal-Runde)
   + 12 · (11 − Ø-Platz der Platzfelder N−5 … N−1 der laufenden Saison, Summe 0 → 6)      (Spur geld Teil 2, A036)
   + Ø(Spielerwert / 5500)  + random(20,50) · min(4, #Spieler mit Wert/7000 > Ø(Wert/5500) · random(35,55)/10)
   + 3 · W
R  = min(100, (((S mod 2^16) / 12 + 10 · (2 − StartLiga)) · 85 mod 2^16) / 100)
Stadionwert W (0x3EBEA) = [min(50000, (1,5·Sitz + Steh)/2) + Σ adj_i · V_i] / 700,
   V = [4333, 2333, 1166, 2833, 2000, 3333, 2333, 3166, 2250], adj: Überdachung − 1 (falls > 0), Kühlanlage ≥ 1,
   Sitzkomfort fest 2, Zustand fest 3, sonst Stufe.
```
M, P, E sind 0/1 aus `0x110:0x61` (Datei `0x44A48`, Aufruf mit Flag 1): 1, sobald der Verein in den Paarungen der
laufenden Runde steht – Maske 0x40 Meisterrunde (`[0xCCA3]`, Liste `0x5D3B`), 0x08 DEB-Pokal (Runde `[0x5CF3]`, Paarungen
`0x5CFA`), 0x20 Europapokal (Termin `[0x7AF]`, Gruppen bzw. Endrunde). Keine Titelzähler.
Pokalterm (Nachprüfung #75): Der Hilfswert `[bp−0xC]` startet mit **2** (0x3F840) und wird nur bei `[0x5CF3] ≠ 0` zu
`P · ([0x5CF3] + 1)` (0x3F870–0x3F898); addiert wird `32 · (Hilfswert − 2)` (0x3F8EE, `random(32, 32)`).
`[0x5CF3]` ist die Runde des DEB-Pokals: 0 beim Programmstart (BSS) und zu Beginn der Auslosung (0x341CC), 1 nach der
Auslosung (0x346B3), +1 je Runde (0x348DD, höchstens 5).
Star-Spieler (0x3FA24–0x3FAC3): je Spieler ein eigener Zug random(35, 55); Vergleich 32 Bit ohne Vorzeichen.
Ende (0x3FAC5–0x3FB2E): alles in 16 Bit, Division ohne Vorzeichen, nur nach oben gekappt (S = −12, Oberliga → 53).
Gespeichert wird R beim Spielstart (`0x2A03B`), nach jedem Tagesabschluss (`0x5569F`) und beim Klick auf einen Vertrag
mit Option (`0x2B7A6`); die Angebote rechnen mit dem gespeicherten Wert.
[APPROX] im Remake: Abbildung von M/P/E auf die Wettbewerbe des Remakes (`FinanceModule.CurrentParticipation`), Europatermin =
Zahl der gespielten Europapokaltermine; Spielerwert = Kaufpreis × 3.
**Ø-Platz (0x3F915–0x3F98E, Spur geld Teil 2):** N = `[0x7A9 + Liga]` (Spieltagszähler, 1 vor dem ersten Spieltag); für
i = N − 5 … N − 1 und nur i > 0: Summe += Platzfeld(i) + 1 (0x43BED, Halbbyte i ab DGROUP 0x828B + 0x50 · Verein,
0 = Platz 1); Ø = Summe / (N − max(0, N − 5)), Summe 0 → 6. Platzfeld i schreibt 0x51049 aus der Minutenschleife beim
Spieltag i + 1 (Index `0x7A9 − 1`, vor `inc 0x7A9` in 0x37897): Feld 0 zählt nie, Feld N − 1 gehört zum noch nicht
gespielten Spieltag und trägt den Wert der Vorsaison (geleert nur beim Spielstart, 0x54CE9 → 0x436DD), in der ersten
Saison 0. Nach dem 44. Spieltag (N = 45) liest Feld 44 das untere Halbbyte der Strafminuten (DGROUP 0x82A1). Remake:
`SponsorRating.AverageRank`, `FinanceModule.RankSlot`, Verlauf je Verein `Club._rankSlots` (Schema 24, vorläufig).

### Angebote (`0x3FB47`, am Monatsletzten und zur Monatsmitte, beim Spielstart und zu Saisonbeginn)

Je Art k (0 Bande, 1 Trikot, 2 Fernsehen, 3 Eistafel 1, 4 Eistafel 2; #133) und Partner p (0–9), W = 10 · gespeicherte
Bewertung (`0x97CE`, nicht neu berechnet):
```
ohne Flag (Flag nur beim Spielstart eines Spiels über eine Saison, 0x2A051): Partner p wird nur mit Wahrscheinlichkeit
   1/(⌊2p/3⌋ + 1) neu bedient (sonst bleibt das alte Angebot); Fernsehen nur Partner 0–4 (fünf Sender, sonst gelöscht);
   random(0, 5 − W/200) ≠ 0 und random(0,4) ≤ p → Angebot gelöscht, sonst neu:
m      = random(20, 22)
betrag = random(W·m, 13·(W·m/10)) · K[k] / 10 · (65 + 8·(p + 3·[k = Fernsehen])) · 6 / 100 · ([0x2C0] − 20) / 100   (Drittel)
         K = [8, 20, 32, 15, 15]   (Bande, Trikot, Fernsehen, Eis 1, Eis 2)
felder = random(0, m − 15) = 0 ? random(2, 3) : 1          (nur Bande relevant)
laufzeit = 12 · random(1, 2) Monate; Option: random(0,7) = 0 → 12 · random(1, 3 − laufzeit/12) Monate, sonst 0
feld +8 = W/10 (Bewertung beim Angebot, geht in den Vertrag)
```
Aufrufe: Spielstart `0x2A061` (Flag = Spielende 1994), Tagesabschluss `0x3EEA7` (Flag 0), Saisonbeginn `0x56650` (Flag 0).
Die Funktion liest keine Verträge: auch Partner mit laufendem Vertrag dieser Art bekommen Angebote (Spur geld Teil 2, A039).
Eistafel 1 ist im Werbebildschirm nur mit Überdachung HALLE (Stufe 2), Eistafel 2 nur mit Kühlanlage 'MEGAFROST' (Stufe 2)
nutzbar (`0x2B56A–0x2B587`).

**Vertragsende und Verhandlung (#133):** Am 1. Restmonate −1 (`0x3EF52`); bei 0 ohne Option gelöscht, mit Option bleibt
der Vertrag mit Restlaufzeit 0 und zahlt weiter. Erst ein Klick auf die Fläche im Werbebildschirm (`0x2B75F`) verhandelt:
x = random(90, 120) · Bewertung_beim_Angebot / 100, dann Bewertung neu (`0x2B7A6`); bei x < Bewertung_neu die Frage
„Möchten Sie den Vertrag mit … verlängern ?“ (Ja: Restlaufzeit = Option, Nein: gelöscht), sonst „Die Firma … wird den
Vertrag nicht verlängern.“ und gelöscht; die Option ist danach 0.
Beleg UI-Video (Oberliga, Spielbeginn): Bande 3.454 und 5.464 DM/Monat (12 Monate), Fernsehen 16.503 DM (24 Monate)
→ R ≈ 20–25. Karriere-Video: Rushware 13.899 DM/Monat in Saison 2.

## Stadionunterhalt und Gastronomie

Unterhalt siehe Ausgaben (`stadion`). Gastronomie ist nur eine Ausbaustufe (Zuschauer, Unterhalt, Stadionwert); eine
eigene Einnahme „Gastronomie“ gibt es im Original nicht.

## Bank (`0x46432` ff., Bildschirm Finanzen)

Kontostand = Feld `0x97EA`; Schulden = Σ meiner negativen Darlehenssalden; Anlagen = Σ Aktien · Kurs + Forderungen;
Saldo = Kontostand + Anlagen − Schulden. Karriere-Video: Kredit 584.000 DM, Zins 23.360 DM/Monat = 4 % (Kreditlimit
also > 500.000 DM).

## Saisonende (`0x26F20` ff., Aufruf `0x5645D`)

- Aufstieg (Statusbit 0 ohne Bit 1): 1.500.000 Drittel, wenn die neue Liga die Bundesliga ist, sonst 900.000
  (= 500.000 / 300.000 DM); alle 11 Werbeverträge bekommen Flag 0x80.
- Ereignissymbole aus Statusbits 0–6 (Tabelle `0x4B2E` = 2, 1, 0, 5, 4, 6, 8).
- Zwei Kennungen aus dem Saisonwechsel (`0xC8:0x20`, High-/Low-Byte je Manager): Symbol 12 bzw. 3, je 300.000 Drittel
  (100.000 DM) – nicht aufgelöst, im Remake Pokal- und Europapokalsieg.
- `0xE0:0x20(0)` = Erster der **Fair-Play-Tabelle** (Strafminuten, `0x2A1E0`; siehe Tabelle unten): Symbol 13, 100.000 DM –
  **in jeder Liga**, auch Bundesliga. Berichtigt in Runde 10: DOSBox-Beleg `re-saisonwechsel` (Krefelder EV als Letzter
  der Hauptrunde mit Zelle 13, Datei 0x2721D).
- Meisterprämie 1.500.000 Drittel im Play-Off-Pfad (`0x55CD3`, schon in #41).

## Nebenpunkte

- Gehaltspauschale bei leerem Kader: im Original Gehälter = Summe der Spieler, bei leerem Kader 0 → Pauschale entfällt.
- Bundestrainer-Etat (`0x554A6`): `[0xA055] += [0x29C]` = Konto des Nationalteam-Datensatzes (Manager-Satz 4, Name per
  strcpy vom Manager), nicht das Vereinskonto. Freundschaftsspiele der WM-Vorbereitung werden von dort bezahlt
  (`0x3BFC4`). Der Rest bleibt für den nächsten Amtsantritt stehen.
- WM-Titel: geht nur an Nationalteams; im Remake jetzt ausdrücklich ohne Vereinsprämie.

## Unabhängige Nachprüfung (Runde 5, Spur `finanzen-nachpruefung`)

Begonnen von ChatGPT (29.10.2026, drei Teilbefunde), abgeschlossen von Claude Code (Opus 5.5, frische Sitzung ohne
Implementierungskontext, 30.10.2026). **Unabhängigkeit:** geprüft nur gegen `em.exe` (SHA-256 `f41eb08a…2294b`,
`ndisasm`) und das Karriere-Video. Die `[ORIGINAL]`-Kommentare und die Abschnitte oben wurden nicht als Quelle genutzt;
jede Routine wurde über Overlay-Einsprungtabelle, Aufrufgraph, Datenfelder oder Texte selbst gefunden und die
Kommentaradresse erst danach verglichen. **Alle Kommentaradressen treffen die richtige Routine**; die Abweichungen
liegen in der Deutung.

Zeilennummern beziehen sich auf den Stand vor dieser Spur (`a09c81e`). „Behoben“ = mit rotem Regressionstest
(`tests/EishockeyManager.Core.Tests/FinanceFormulaCrossCheckTests.cs`) korrigiert; „Issue“ = belegt, aber außerhalb der
Dateigrenzen dieser Spur oder zu groß für sie (Folgespur).

| Fundstelle | Ergebnis | Beleg (Dateioffsets) |
|---|---|---|
| `FinanceMonthly.cs:14` Startkonto | bestätigt | `0x29BD5`: 150.000 · [0xED8] + 1.200.000 Drittel, [0xED8] = 5 − Level (`0x2988D`) |
| `FinanceMonthly.cs:21` Sockel | bestätigt | `0x3E819–0x3E868`: 130.000 − 10.000·[0xED8] − 20·Tabelle DGROUP `0x52C2` (2400, 1800, 990) |
| `FinanceMonthly.cs:27` Preisterm | bestätigt | `0x3E9A1–0x3EA07`: 175.000·([0x2BC] − 25)/100·(2 − Stufe), 2. Liga −60.000; [0x2BC] = 100, nur Laden/Speichern schreibt |
| `FinanceMonthly.cs:32/94` Grundausgaben `0x3E811` | bestätigt | Aufrufe: Anzeige `0x2AE94`/`0x2DDF0` mit (1, 1), Monatsabschluss `0x3F0BE` mit (0, 0) |
| `FinanceMonthly.cs:44/87` Grundeinnahmen | bestätigt | `0x3E657–0x3E706`: Σ Vereinsbytes +0x18/+0x19/+0x1A/+0x1B · 15 · Spielerzahl / 3; Werbeverträge `0x3E70C` |
| `FinanceMonthly.cs:67` Kostenstufe | bestätigt | gesetzt `0x29F22` (Start-Liga), Saisonende `0x563C0`: Vereinsindex ≥ [0x7C1] (12) und ≥ [0x7C2] (24) |
| `FinanceMonthly.cs:74/122` Zinskonto | Formel bestätigt, **Zeitpunkt abweichend (#134), behoben in `finanzen-werbung`** | täglich `0x3ED4F–0x3EE67`: (Forderungen 2 %, Sparbuch 1 %, Kredite, 10 % Überziehung)/(Monatslänge+1) nach DGROUP `0x2A0`; gebucht wird bei `0x3F02C` am **Monatsletzten** ([0x5A20] = Monatslänge), im Remake am Ersten |
| `FinanceMonthly.cs:100` Forderungszinsen | bestätigt | `0x3E73B–0x3E7C6` (Flag 1): Manager 25/1000, Bank (Sparbuch) 10/1000 |
| `FinanceMonthly.cs:111` Kreditzinsen | bestätigt | `0x57768` (Modus 1) mit `0x57C64`: Manager 25/1000, Bank 4/100 |
| `Finance.cs:86` Gehälter | bestätigt (auch Teilbefund ChatGPT) | `0x3E8DC–0x3E99F`: Gehalt (+0x28) und Versicherung (+0x30) über eigene Slots und eigene Spieler auf der Transferliste (Besitzer +0x1A) |
| `GameState.Manager.cs` Anzeige „Ausgaben“, Training | **abweichend, behoben** | `0x3E86B–0x3E8B5`: Kosten je Trainingstag X um 3 nach **links** (0:0x52A) + X/2 = 8,5·X; vorher W/8 + W/2 |
| `FinanceStadium.cs:79` Start-Eintritt | bestätigt | `0x29F26–0x29F61`: ((20 − 2·Liga)·2)/3 → 13/12/10 DM |
| `FinanceStadium.cs:64/65` Eintrittsgrenzen (ohne Marker) | **abweichend, behoben** | `0x3DDB8–0x3DDC5`: neuer Preis nur bei 9 < Preis < 31; vorher 5–50 DM |
| `FinanceStadium.cs:96` Startstadion | bestätigt, **Zusatz behoben** | `0x29F77–0x2A027`; zusätzlich `0x29FB3`: Spielende 1994 (Dauer eine Saison, `0x2986E`) → +1.200 Sitz-, +2.500 Stehplätze |
| `FinanceStadium.cs:190/196` Unterhalt | bestätigt | `0x3EA0B–0x3EA8C`: Stufen · DGROUP `0x94` (24000, 7500, 33000, 3000, 4800, 9000, 15000, 15000, 7500) + 15·Sitz + 12·Steh |
| `FinanceStadium.cs:204` Zuschauer | **abweichend in einem Punkt, behoben** | `0x3F63C–0x3F65B`: geteilt durch rnd(2, 5) nur bei 16 + 3·(2 − Liga) **<** Preis·3/2 (teure Karten); Rest der Formel, Tabellen `0x4FD0/0x4FE0/0x4FF2`, Rundung und Buchung bestätigt |
| `FinanceStadium.cs:281` Stärke | bestätigt | `0x4D316` (0x128:0x25): Σ der sechs Teamwerte / 6 |
| `SpectatorRules.Strength` (Runde 12) | umgesetzt | liest die Vereinsfelder 0x18–0x1D (Computerverein Lader/Wanderung, Manager Aufstellung 0x952C), nicht mehr die Spielerwerte; Test `StadiumStrengthTests` |
| Monatsabschluss, Kontogrenze (ohne Marker) | **fehlte, behoben** | `0x3F10E–0x3F165`: Kontostand auf ±500.000.000 Drittel begrenzt |
| `FinanceMonthly.cs` Meisterprämie | **abweichend, behoben** | `0x55CD7` vergleicht mit [0x387] = **DEB-Pokalsieger** (Titelbild `0x350B6`); Meister [0xD0E6] nur Statusbit (`0x55BE4`). Video: Pokalsieg 600.000 DM, Meister 200.000 DM |
| `FinanceMonthly.cs` Einzelprämien 100.000 DM | **abweichend**: Pokal/Europapokal behoben, **fehlende Ereignisse #135** | `0x271A9` bester Torhüter, `0x271EF` Topscorer der eigenen Liga im Kader (Rangliste 0xC8:0x20), Europapokalsieg ohne Geld (`0x55D86`) |
| `FinanceMonthly.cs` Aufstieg | bestätigt | `0x270A8–0x27124`: 500.000 / 300.000 DM; Video 0:18:40, 0:57:50 |
| `FinanceMonthly.cs` Tabellenprämie | **abweichend**: Tabellenprämie gestrichen, **Fair-Play #135** | 0xE0:0x20 (`0x2A1E0`) ist die Fair-Play-Tabelle (Strafminuten); Video 0:35:54 „1. Platz der Zweite Liga, Prämien: keine“ |
| `FinanceSponsorRating.cs:20` Stadionwert | bestätigt | `0x3EBEA–0x3ED00`, Tabelle DGROUP `0x4F9C` |
| `FinanceSponsorRating.cs:4/57` Bewertung | **abweichend (#132), behoben in `finanzen-werbung`** | `0x3F833–0x3FB46`: Wettbewerbsterme 0/1 für „aktuell im Wettbewerb“ (keine ewigen Titel), Europaterm ·(Runde+1), Star-Schwelle ·Kaderschnitt, Ende in 16 Bit ohne Untergrenze 0 |
| `FinanceSponsors.cs:80` Option | bestätigt | `0x3FD52–0x3FD91`: Feld +6, 1/8, 12·rnd(1, 3 − Jahre) |
| `FinanceSponsors.cs:110/174` Angebote | Betrag und Wahrscheinlichkeiten bestätigt, **Zuordnung der Arten abweichend (#133), behoben in `finanzen-werbung`** | Faktortabelle DGROUP `0x4F05` = 8, 20, 32, 15, 15: Fernsehen 32 (p+3, nur 5 Sender), Trikot 20, Eisfläche 15 (zwei Felder, nur HALLE bzw. MEGAFROST) |
| `FinanceSponsors.cs:169` Startangebote | **abweichend (#133), behoben in `finanzen-werbung`** | Flag nur bei Spieldauer eine Saison (`0x2A051`); sonst auch beim Start gewürfelt; zusätzliche Erneuerung zu Saisonbeginn (`0x56650`) |
| `FinanceSponsors.cs:218` Erneuerung | **abweichend (#133), behoben in `finanzen-werbung`** | `0x3EE6B–0x3EEA2`: am Monatsletzten und am Tag ⌊Monatslänge/2⌋ |
| `FinanceSponsors.cs:265` Monatsbuchung | **abweichend (#133), behoben in `finanzen-werbung`** | Laufzeit −1 am 1. (`0x3EF52`), Buchung am Monatsletzten in Dritteln; Verträge mit Option zahlen bis zur Verhandlung weiter |
| `FinanceInbox.cs:129` Vertragsende | **abweichend (#133), behoben in `finanzen-werbung`** | `0x3EFB2`: mit Option nur Meldung, Frage erst im Werbebildschirm und nur bei rnd(90, 120)·Bewertung_alt/100 < Bewertung_neu; ohne Option still |

**Zufall** 0x38:0x847(a, b): beide Grenzen inklusiv, bei b < a getauscht (Borland-Generator, 15 Bit) – wie
`SquadSetup.Between`.

**Nicht sicher prüfbar:** Herkunft der Rang-Historie für den Ø-Rang der Bewertung (Index 0) und die Einheit des
Spielerwerts (0x118:0x70) gegenüber dem Transferpreis. Nebenbefund ohne Marker, nicht verfolgt: `0x562C6–0x562DE`
setzt beim Oberliga-Austausch den Kontostand eines Managers auf 400.000 DM. Zuschauerstatistik (`0x54664` ff.),
Strafe 200.000 DM bei weniger als neun Spielern (`0x54420`) und Spielbedeutung 0–2 (Wettbewerbscode [0xD0C2]) fehlen im
Remake (#136).

### Wolfsburg-Differenz (Abnahme 1)

Geklärt, kein Formelfehler. Im Karriere-Video werden vor der Werbeseite (0:05:42, „Ausgaben 87.370 DM“) alle 20
Verträge auf 4 Jahre neu verhandelt (0:02:24–0:03:52); die Gehälter steigen von 20.710 auf 34.104 DM (Kaderliste
0:03:52). 90.200 (Sockel Level 3, Oberliga) + 69.600 (Startstadion) + 3 · 34.104 = 262.112 Drittel = **87.370 DM**,
Training 0 DM (Trainingsbildschirm 0:04:00). Test: `MonthlyExpenses_Wolfsburg_AfterRenegotiation_MatchCareerVideo`.

### Mehrsaisonprobe (Abnahme 3)

`FinanceCalibrationTests` (vier Wechsel, passiv und aktiv, drei Seeds, Originaldaten) bleibt in der Sollspanne.
`RngTwinProbeTests` (vier Wechsel, passiv und aktiv): Trainingsanteil, Ein-Saison-Stadion und Kontogrenze lassen alle
Abdrücke unverändert (geprüft je Commit). Zuschauerformel und Prämien verschieben den Verlauf; fünf Abdrücke sind mit
unverändertem Generator neu ermittelt, der passive Lauf mit Originaldaten bleibt gleich.

**Ursache je geändertem Abdruck (FN-01, #139).** Ermittelt mit einer Probe, die die Mehrsaisonprobe auf den Codeständen
`27fa1c4` (Base), `bcf0b0b` (Training, Ein-Saison-Stadion, Kontogrenze), `af1d24e` (Zuschauer, Eintritt) und `e3abc90`
(Prämien) laufen lässt und den Zustand nach jedem Saisonende sowie nach jedem Schritt (`Continue`) samt Zufallsquellen
vergleicht. Jeder Abdruck ändert sich in genau einem Schritt; `bcf0b0b` ändert keinen.

| Fall | ändert sich mit | erste Zustandsdifferenz | Ursache |
|---|---|---|---|
| synthetisch passiv, Seed 3 | `e3abc90` | Saisonende 1993: Konto Manager 0 −100.000 DM, danach unverändert −100.000 DM; sonst kein Feld | Verein 2 ist 1993 Europapokalsieger (Bundesliga Platz 4); die Europapokalprämie entfällt (0x55D86) |
| synthetisch aktiv, Seed 3 | `e3abc90` | wie passiv, Seed 3 | wie oben |
| synthetisch passiv, Seed 11 | `e3abc90` | Saisonende 1993: Konto −100.000 DM, danach gleichbleibend | Verein 2 Europapokalsieger 1993 (Platz 3); Europapokalprämie entfällt |
| synthetisch aktiv, Seed 11 | `e3abc90` | wie passiv, Seed 11 | wie oben |
| Originaldaten aktiv (Verein 42) | `af1d24e` | Saison 1994, Tag 28: Heimspiel-Einnahme +1.620 DM; zugleich anderer Stand von `FinanceRandom` (einzige betroffene Zufallsquelle) | Teilung der Zuschauer durch random(2, 5) nur noch bei teuren Karten (0x3F63C): ein Zug aus `FinanceRandom` entfällt. Die Kontoabweichungen liegen unter der Untergrenze der Probe (10 Mio. DM) und sind an den Saisonenden ausgeglichen; im Abdruck bleibt nur der Stand von `FinanceRandom`. |

Tabellen-, Meister- und Pokalprämie wirken in keinem der fünf Fälle (kein Hauptrunden-Erster, kein Meister, kein
Pokalsieg des Probe-Vereins; Originaldatenfälle durch `e3abc90` unverändert). Der passive Originaldatenfall bleibt mit
allen vier Codeständen gleich.

## Spur `finanzen-werbung` (Runde 6): #132, #133, #134

Umgesetzt nach den Abschnitten oben (Bewertung, Angebote, Vertragsende, Monatsabschluss am Monatsletzten); Regressionstests
in `tests/EishockeyManager.Core.Tests/FinanceWerbungTests.cs` und `tests/EishockeyManager.UI.Tests/FinanceWerbungScreenTests.cs`.
Neuer Zustand (Schema 7, `SaveGame.Migration6.cs`): gespeicherte Bewertung je Manager (−1 in alten Spielständen, beim
nächsten Gebrauch berechnet), Bewertung in Angebot und Vertrag (alte Verträge 0 → Verhandlung endet immer mit der Frage),
zweite Eistafel als eigene Art. Offene Verlängerungsfragen alter Spielstände bleiben im Posteingang beantwortbar.
Nicht umgesetzt: Drittel-DM-Summe der Werbeverträge (Remake: DM je Vertrag).

**Mehrsaisonprobe, Ursache je geändertem Referenzwert.** Ermittelt mit einer Probe, die `RngTwinProbeTests.Run` auf
Base `1e4731b` und auf dem Spur-Stand laufen lässt und nach jedem Schritt Zustand, Konto und alle vier Zufallsquellen
vergleicht. In allen Fällen bleiben Haupt-, Pokal- und Vertragszufallsquelle in jedem Schritt gleich – keine
Spielergebnisse, Auslosungen, Titel oder Vertragsentscheidungen verschieben sich.

| Fall | erste Differenz | Ursache |
|---|---|---|
| synthetisch passiv/aktiv, Seed 3 und 11 (4 Abdrücke) | FinanceRandom im ersten Schritt (Tag 3); Konto im Schritt bis Tag 21 (Monatsletzter 30.9.) | Bewertung nach jedem Tagesabschluss zieht aus FinanceRandom (`0x5569F`); Monatsabschluss am 30.9. statt 1.10. (#134), andere Werbeangebote (#132/#133) |
| Originaldaten passiv/aktiv (Verein 42) | FinanceRandom und Konto im ersten Schritt (Tag 3) | wie oben; das Heimspiel an Tag 3 zieht für die Zuschauer aus dem verschobenen FinanceRandom (Einnahme −880 DM) |
| Modus 4 (`GameModeTests`, Vereine 2 und 30) | nur Kontostände beider Manager | wie oben; Titel, `R…` und `C…` unverändert |

## Heimspiel-Statistik (Runde 6, Spur `heimspiel-statistik`, #136)

Geprüft an `em.exe` (`ndisasm`); Overlay der Spielabrechnung ab Datei `0x51E90` (Einsprung `0x93` = `0x544C0`,
aufgerufen vom Spieltagsablauf `0x36B5D` über `0x36DBD`/`0x36F9C`).

**Zuschauerstatistik** (`0x54664–0x54760`, Managerfelder als DGROUP-Offset bei Manager 0): Verlauf `[0x9759 + n]` =
Zuschauer/1000 (Byte), Summe `[0x97DE]`, Rekord `[0x97E2]` mit Gegner `[0x976F]` (übernommen bei Rekord ≤ Zuschauer),
Minuskulisse `[0x97E6]` mit Gegner `[0x9770]` (bei Minuskulisse ≥ Zuschauer), Zähler `[0x9748]`. Nur **Ligaspiele**:
Pokale, Play-Off-/Aufstiegsrunden und WM übergeben dem Spieltagsablauf eine Teilnehmerzahl, dann springt `0x54658` an
der Statistik vorbei; der Eintritt wird vorher (`0x5464A`) immer gebucht. Saisonwechsel `0x55A86–0x55ADB`: Rekord,
Summe, Zähler 0, Minuskulisse 99.999 (`0x1869F`, auch Spielstart `0x29C2F`); die Gegner bleiben stehen. Anzeige
„Schnitt“ `0x2DB79` = Summe / Zähler. Remake: `StadiumStatistics` (`ManagerFinance.HomeStatistics`), Schema 7 → 8
(`SaveGame.Migration7.cs`; in der Integration Runde 6 umnummeriert, weil `finanzen-werbung` 6 → 7 belegt).

**Spielbedeutung** (`0x545CD–0x54601`): x = [Code 6] + 2·[Code 3] + [Code 1] mit dem Wettbewerbscode DGROUP `0xD0C2`.
Zuordnung der Schreibstellen: Code 7 Ligaspieltag (`0x35EC4`, Teilnehmerzahl 0), Code 6 DEB-Pokal (`0x35E7C`, Schalter
DEB-Pokal `0x227`), Code 1 Play-Off-/Aufstiegsrunden (`0x31AB7`, Gruppen aus DGROUP `0xCF20`, Zähler `0x7B0`),
Code 3 Europapokal-Gruppen und Code 5 Endrunde (`0x31490`/`0x3149B`: +2 bei Termin `[0x7AF]` > 5), Code 8/10 WM
(`0x30F53`/`0x31017`). Ergebnis: DEB-Pokal 1, Play-Off/Aufstieg 1, Europapokal-Gruppen 2, **Europapokal-Endrunde 0**
(vorher 2, behoben), Liga und WM 0.

**Karriere-Video** (Abnahme 2, ESC Wolfsburg Saison 1: Schnitt 3.049, Minuskulisse 1.046, Rekord 4.500): Ein passiver
Lauf mit Originaldaten (11 DM, Level 3, acht Seeds) ergibt 22 Ligaheimspiele, Rekord bis 4.500 (ausverkauft) und
Minuskulissen 240–1.700, aber einen Schnitt von 1.400–2.800. Der Video-Manager spielt aktiv (Aufstiegssaison, stärkere
Mannschaft); die Nachfrage hängt an Stärke und Tabellenplatz. Kein Hinweis auf einen Fehler der Statistik; die Höhe
der Nachfrage bleibt eine Frage der Formel (`SpectatorRules`) und der Spielstärke, nicht dieser Spur.

**Weniger als neun Spieler** (`0x54420`, Prüfungen `0x54589` Heim / `0x547AA` Gast): Der Managerwert `[0x974B]` wird
in `0x952C` auf 100 gesetzt, wenn weniger als neun Kaderplätze aufgestellt und eingesetzt sind (`0x9698`, Zählung
`0x388F6`). Dann: Meldung „Weniger als neun Spieler!“ (DGROUP `0x54E9`), Konto − 200.000 DM (`0x5448D`: 0x30D40 · 3),
keine Zuschauer, kein Eintritt, keine Statistik; das Spiel wird 0:2 bzw. 2:0 gewertet (`0x36DC5–0x36DE9`). Gilt für
Heim- und Gastmannschaft eines Managers in allen Wettbewerben. Umgesetzt in `StadiumStatistics.SettleMatchGate` (#167,
Entscheidung Nutzer 30.10.2026: originalgetreu, Option a). `[APPROX]`: Meldung im Posteingang, Abzug unter „Strafen“,
Verletzte/Gesperrte zählen nicht, entlassene Manager zahlen nicht.

**Spielwertung** (#165, `0x36DC5–0x36DE9` Liga, `0x36F9C` ff. Spiele mit Teilnehmerzahl): Die Spielabrechnung liefert
1 (Heimmanager nicht spielfähig) bzw. 2 (Gastmanager); der Spieltagsablauf trägt das Spiel über `0x36D2A` ohne
Spielberechnung als 0:2 bzw. 2:0 ein (Argumente `push 2, push 0` bzw. `push 0, push 2`). Remake: `MarkShortHandedClubs`
setzt vor den Spielen jedes Tages `Club.ForfeitsMatch`, `MatchEngine.Play` wertet dann ohne Zufallszug (Liga, Play-Off,
Aufstiegsrunde, DEB-Pokal, Europapokal; kein Penaltyschießen). Schema 8 → 9 (`SaveGame.Migration8.cs`). `[APPROX]`: Sind
beide Vereine nicht spielfähige Managervereine, wertet das Remake immer 0:2 (das Original prüft in Managerreihenfolge).

**Wirkung auf bestehende Proben.** Ein passiver Manager verlängert keinen Vertrag; die Startverträge laufen nach 1994 aus,
ab 1995 hat sein Verein keinen Spieler und zahlt je Spiel 200.000 DM (rund 9 Mio. DM je Saison) bis zur Entlassung.
Proben, deren Zweck einen spielfähigen Manager über mehrere Saisons voraussetzt, halten den Kader
(`TestSeason.KeepSquad`, UI: `KeepSquadHelper`: angebotene Verlängerungen zur Forderung, eigener Generator); Abdrücke,
die nur Generator- und Formatänderungen bewachen, sind neu ermittelt. Ursachen aus einem Vergleichslauf gegen `main`
`a50a799` (Zustand und alle vier Zufallsquellen nach jedem Schritt):

| Test | Änderung | erste Zustandsdifferenz | Ursache |
|---|---|---|---|
| `RngTwinProbeTests`, synthetisch passiv, Seed 3 / 11 | neuer Abdruck | 1995, Tag 3: Konto −200.000 DM (Strafen) | leerer Kader; Zuschauerberechnung und ihr Zug aus `FinanceRandom` entfallen (Seed 3 ab Tag 17, Seed 11 ab Tag 3 anderer Stand); Haupt-, Pokal-, Vertragsquelle und Titel in jedem Schritt gleich |
| `RngTwinProbeTests`, Originaldaten passiv | neuer Abdruck | 1995, Tag 3: Konto −200.000 DM | wie oben (`FinanceRandom` ab Tag 7) |
| `GameModeTests.Mode4_ReferenceValues_Unchanged` | Manager 0 hält den Kader, neuer Abdruck | 1994, Tag 21: Gehälter Manager 0 (Verlängerung zur Forderung + 100) | ab 1995 hat Verein 2 19 statt 0 Spieler: Vertragsquelle (Saisonwechsel), `FinanceRandom` (Tag 3), Hauptquelle (Tag 7), Pokalquelle (Tag 21); ohne Kaderhalten würde Manager 0 1995 entlassen |
| `DebCupTests`, `EuropeanCupTests`, `WorldCupTests` (Mehrsaisonproben) | beide Manager halten den Kader | – | Eintritt je Heimspiel wird exakt geprüft; ohne Kader gäbe es ab 1995 keinen Eintritt |
| `FinanceCalibrationTests` (passiv, 4 Fälle) | Verlängerung erst nach dem letzten Monatsabschluss; Überziehungszinsen zugelassen | – | Gehälter der Saison bleiben fest; mit Kader rutscht der passive Oberligist in Saison 3–4 ins Minus, Zinsen nach 0x3ED4F (höchstens 12 · 10 % des tiefsten Kontostands) |
| `DebCupDrawFlowTests.MultiSeason_CupResultsUnchanged…` | Kader halten, neue Referenz 1995/1996 | 1995 (Verein mit Kader statt leer) | 1993/1994 unverändert; ohne Kaderhalten Entlassung und Spielende |
| `SaveLoadScreenTests.AutoSave_OverFiveSeasons…`, `SeasonUiTests.ThreeSeasons…` | Kader halten | – | sonst Entlassung des einzigen Managers 1995, Spielende vor dem Prüfpunkt |
| `RngTwinProbeTests`, alle drei passiven Fälle (Spielwertung #165, Vergleich gegen `7833e2d`) | neuer Abdruck | 1995, Tag 3: erstes Spiel 0:2 bzw. 2:0 ohne Berechnung, Hauptquelle ohne die Torzüge | danach Pokalquelle (Tag 14 bzw. 17), `FinanceRandom`, Vertragsquelle (Saisonwechsel); Titel ab 1995 anders; die drei aktiven Fälle in keinem Schritt verändert |

**Oberliga-Austausch** (Nebenbefund `0x562C6–0x562DE`): In der Saisonwende scheidet aus der dritten Gruppe (Oberliga)
ein Verein aus; gehört er einem Manager (Vereinsfeld +0x16) ohne Statusbit 0x04, bekommt der Manager Statusbit 0x02
und das Konto wird auf 1.200.000 Drittel = **400.000 DM** gesetzt. Belegt, aber im Remake nicht erreichbar: Dort
verlassen Managervereine die Oberliga nie (`SeasonFlow.FinishClubSeason`, `[APPROX]`). Nicht umgesetzt; Folge-Issue.

## Börse (Spur `boerse-start`, #169)

Belege aus `em.exe`, Overlay `0x138` (Code ab Datei `0x57480`, Einsprung `0x2F` = `0x5784A` Tagesrechnung, `0x52` =
`0x588CA` Kursverlauf zeichnen, `0x4D` = `0x585C2` ein Abschnitt; Bildschirm Finanzen ab `0x58A57`). Umsetzung
`Core/Finanzen/FinanceStocks.cs`, `UI/Screens/Manager/FinanceScreen.cs`; Tests `BoerseStartTests`, `BoerseStartScreenTests`.

**Daten (DGROUP).** Je Aktie `0x48` Byte ab `0xD0F4`: 36 Wörter Kursverlauf in Drittel-DM, das letzte (`0xD13A`) ist
der Kurs. Basiswert `0x1FD + 4·i` (32 Bit, Hundertstel-DM; Zielkurs = Basiswert / 100), Vorgabe 10.000 / 11.000 /
13.500 / 17.000. Restdauer der Tendenz `0xA891 + i`, Tendenz `0xA895 + i` (0 fallend, 2 steigend). Bestand je Manager
`0xD214 + 32·m + 8·i`: Kaufpreis (32 Bit), `+4` Stückzahl. Namen `0x1DC5` ff., Schriftfarben `0x552A`, Linienfarben
`0x5533` (oben) und `0x5537` (unten). Alle Blöcke stehen im Original-Spielstand (`docs/formate/spielstand-original.md`:
`D214`, `D0F4`, `01FD`, `A891`, `A895`).

**Spielstart (`0x43AA4`–`0x43AE0`).** Kurs = Basiswert / 50 Drittel (66 / 73 / 90 / 113 DM), dann **90 Börsentage**.
Danach ist der ganze Verlauf gefüllt, die Startkurse sind ausgewürfelt. FILE01 (Neustart 10.09.1993): Kurse 84 / 119 /
135 / 147 DM, Basiswerte 10.273 / 11.283 / 13.864 / 17.443 (ohne Ereignis 10.270 / 11.270 / 13.860 / 17.450);
FILE03 zehn Tage später: Verlauf um 10 Tage verschoben, Basiswerte je +30 / +30 / +40 / +50 (= 10 Börsentage).
folge01: 98 / 96 / 134 / 126 DM. Die festen Remake-Startkurse 101 / 120 / 79 / 174 (UI-Video 5:45) entfallen.

**Tagesrechnung (`0x5784A`)**, Zufallszahlen in dieser Reihenfolge, `random(a, b)` mit beiden Grenzen:

1. Alle Basiswerte += Basiswert · 3 / 10.000 (ganzzahlig).
2. Je Aktie i: v = Kurs in DM, Ziel = Basiswert / 100. v += Tendenz − 1; unter 10 → 10.
3. Restdauer > 0 → −1; ist sie 0: Tendenz = random(0, 2) bis ≠ 1, Restdauer = random(2, 8) (fallend) bzw. random(2, 9).
4. Mit random(0, 400 − 50·i) = 0: v ± random(v/5, v/2) (Vorzeichen random(0, 1)); mit random(0, 1) = 0 dazu
   Basiswert = v · 100 ± 15.
5. Mit random(0, 22 − 2·i) = 0: v ± random(2, 10); mit random(0, 3) = 0 dazu Basiswert ± random(2, 10).
6. Mit random(0, 1) ≠ 0: v += random(0, 2) − 1.
7. Ist v > Ziel oder random(0, 1) ≠ 0 (nur gezogen, wenn v ≤ Ziel): bei steigender Tendenz v − 1. Ist v < Ziel oder
   random(0, 1) ≠ 0: bei fallender Tendenz v + 1 (Vergleiche vorzeichenlos).
8. Verlauf um einen Tag schieben. v > 2.000 → **Aktienteilung**: v = 1.000, Stückzahlen aller Manager × 2 (Kaufpreise
   bleiben).
9. Kurs = v · 3 als 16-Bit-Wort (ein negatives v würde zu einem Kurs über 21.000 DM; im Remake nachgebildet).

**Kursverlauf (`0x588CA`).** Zeichenfläche 106 × 130 bei (134 | 107), Tag k bei x = 3·k (36 Tage über die ganze
Breite). Zeile = 130 − Kurs/2 + Versatz/2 (Drittel-DM, ganzzahlig; Maßstab 2 = 1,5 Pixel je DM). Je Aktie 0–3 eine
Linie von Tag zu Tag: zwei Zeilen in der oberen, eine in der unteren Farbe; Abschnitte außerhalb werden auf die Zeilen
0/130 gekürzt (`0x585C2`). `[APPROX]` Pixelschritte nach Bresenham (Linienroutine des Originals nicht nachgeprüft).

**Anfänglicher Ausschnitt (`0x58BD4`–`0x58CAC`).** Mittel = Σ Kurse (Drittel) / 4; Versätze v von max(0, Mittel − 200)
bis unter Mittel + 200 in Zehnerschritten; gezählt werden Verlaufspunkte mit 0 < Kurs/2 − v/2 < 130; der erste Versatz
mit den meisten Punkten gewinnt, gemerkt wird v + 10 (Eigenheit des Originals), ab mehr als 140 Punkten Abbruch.
folge01_00510: Versatz 160, Bildmitte (Zeile 172) bei 96,7 DM – wie gemessen. Vorher im Remake: Mitte zwischen höchstem
und niedrigstem Kurs (115 DM).

**Pixelvergleich** `emtool screens gamedata <ziel> boerse-start`, Bild `02_finanzen_folge01_00510` (Kursverläufe aus dem
Bild zurückgerechnet, ±1 DM) gegen `folge01_00510`, mittlere Abweichung in Grauwerten / Anteil der Pixel über 40:

| Bereich | vorher (`15d0733`) | nachher |
|---|---|---|
| Kursverlauf (x 134–239, y 107–236) | 11,5 / 11,0 % | 3,1 / 1,8 % |
| untere Hälfte (y 98–239) | 16,4 / 12,9 % | 13,8 / 9,9 % |

Rest in der unteren Hälfte: Logos, Schriftkanten und die Übersicht rechts (nicht Teil der Spur).

**Abweichungen und offene Befunde:**

- Der Tagesabschluss `0x3ED01` (mit der Börsenrechnung `0x3ED4A`) läuft im Original **je menschlichem Manager** (Schleife
  bis `[0x386]`, Aufrufe `0x5522B`, `0x5569A`, `0x56512`): mit zwei Managern rechnet die Börse zwei Tage pro Tag.
  **Entscheidung Nutzer (30.10.2026, #188):** Das Remake rechnet den Börsentag einmal je Kalendertag, nach dem
  Tagesabschluss des letzten Managers (`GameState.AdvanceFinanceTo`), damit kein Manager einen Vorteil hat.
- **Klick** auf eine Aktie setzt den Versatz sofort auf Kurs − 130 (`0x59C6B`–`0x59C8F`). **Entscheidung Nutzer
  (30.10.2026, #188):** sofort wie im Original; der bisherige langsame Bildlauf (nach dem Video) entfällt.
  **Berichtigung (#206):** Die Deutung aus #188 als „Überfahren“ war falsch. Der ganze Auswahlblock `0x59B37`–`0x59D3F`
  läuft nur, wenn die Maustaste `DGROUP 0x5A16 == 1` (links) ist (`0x59B2D`: sonst Sprung nach `0x59D42`, wo `== 3` den
  Bildschirm verlässt). Erst der Klick wählt Bank, Mitmanager oder Aktie, zeichnet den Auswahlrahmen und setzt bei einer
  Aktie den Ausschnitt; Überfahren ändert nichts. Klickfelder: Bank x < 106, y < 54 (`0x59BB8`); Mitmanager k = 0–2
  117 + 71·k < x < 174 + 71·k, y < 54, nur besetzte Kästen (`0x59B40`, Tabelle `DGROUP 0x553B`); Aktie x < 47, y > 101,
  Index (y − 102) / 34 (`0x59BF2`) – nur die Logospalte, nicht das Infofeld. Im Remake `FinanceScreen.BankSelectArea`,
  `PartnerSelectArea`, `StockSelectArea`; das Bankbild öffnet dort zusätzlich das Finanzbuch (`[APPROX]`, Remake).
- Regler für Ausschnitt und Maßstab: siehe Abschnitt „Kursverlauf-Regler“ (Spur `finanzen-rest`, Teil 3, #196).
- Die Basiswerte `0x1FD` sind vorbelegte Daten und werden bei „Neues Spiel“ ohne Programmneustart nicht zurückgesetzt.

## Jugendteams – Funktionskarte 0x3A24B (Spur `finanzen-rest`, Teil 1)

Overlay 0xF8, Dateioffset 0x3A24B (Bildschirm), 0x39BBD (Förderbalken), 0x39AD6 (Kästchen). Managersatz DGROUP
`0xA078 + 0x15 · Manager`: Platz je Team `+0..2`, Liga `+3..5` (0-basiert), Förderung `+6` (3 Langwörter, Umrechnung über
DGROUP 0x79D/0x7A1). Umgesetzt in `Core/Finanzen/FinanceYouth.cs` und `UI/Screens/Manager/YouthScreen.cs` (`[ORIGINAL]` mit Fundstelle).

| Befund | Original | Remake vorher | Beleg |
|---|---|---|---|
| Plätze je Jugendliga | 12, Fahne 2 px je Platz: Stangenspitze `y = 0x36 + 24 · Liga + 2 · Platz` (0x3A3B2) | 6, 4 px je Platz | Folge 4 0:28:25 „12.Platz 3.Liga“ an der Unterkante (Spitze 121 = 124 − 3) |
| Startstand | Platz 5 (= 6.), Liga = Start-Liga (Spielstart 0x29BAA/0x29BC1, DGROUP 0x11A) | 6. Platz 3. Liga für alle | UI-Video 8:35 (Oberliga) |
| Förderschritt | `500 · 2^Team` (0x3A6B7, LXMUL) | 1.000 für alle | UI-Video 8:36 Schüler 1.000 = 2 Schritte, 8:38 Jugend 2.000 |
| Förderdeckel | `10000 · 2^Team` (0x3A72F) | 10.000 für alle | UI-Video 8:39 „Jugend : 19000“ |
| Klick in den Balken | `⌊⌊(x − 120) · 2^Team · 10000 / 70⌋ / Schritt⌋ · Schritt` für x 121–190 (0x3A798) | gerundeter Anteil | Videowerte oben |
| Pfeile | Zeile y 168–177 (+ 24 · Team) über die volle Breite: x > 190 + Schritt bis zum Deckel, x < 121 − Schritt bis 0 | fehlten | – |
| Balken | Umriss (120\|167)–(190\|178) Farbe 0x1D, innen 5; Füllung Kästchen (121\|y+1)–(119+w\|y+10), `w = Förderung · 70 / Deckel`, ab w > 2 | Y 168, Farben 50/48, Füllung flach | UI-Video 8:37: dunkle Umrisslinien x 120/190, y 167/178 |
| Kästchen | hell oben/links, Mitte, dunkel unten/rechts, Farben DGROUP 0x4EAE `{18,17,16}{15,13,12}{23,22,8}`; Farbkästchen (110\|y+2)–(117\|y+7) | flach 7 × 5 bei y+3 | Video: Kästchen y 169–174 |
| Teamfarben (Stange, Schrift) | DGROUP 0x4ED5 = 18, 15, 23 | 18, 15, 151 | – |
| Fahne | kb\33 (Grafik 0x21) ab x = 30 + 16 · Team, 16 × 10, an (x\|y − 3) | gezeichnet | Video 8:35 Spitze y 109 |
| Beschriftung | Grundlinie y − 5, bei y < 0x70 außerhalb 0x43–0x47/0x5B–0x5F 16 px tiefer (0x3A435) | fest 21 px über der Stange | Video: Schrift y 103–107 |
| Förderfenster | Rahmen bei (104\|156) | 157 | Video 8:37 Oberkante 156, Unterkante 1 px höher |
| Innenfläche beider Fenster | Farbe 4 (81, 113, 130) | 2 | Video 8:37 (77, 111, 129) |

**`[APPROX]`, offen:** Durchsichtige Farbe der Fahnen = Hintergrundfarbe 4 der Grafik (Blit-Parameter 0xC0 nicht
entschlüsselt); Abstand „n.Platz“ – „m.Liga“ gemessen (im Original eine Zeichenkette mit Feldbreite DGROUP 0x374).
Talentsuche: Der frühere Rabatt je 1.000 DM Förderung ist seit Spur `geld` Teil 6 entfallen (Abschnitt „Talentsuche“).

**Wirkung (Runde 11, Spur `geld` Teil 3, G2):** Managersatz tatsächlich ab DGROUP `0xA075` mit Stärke je Team `+0..2`
davor (re-geld.md „Jugendteams“). Umgesetzt in `Core/Finanzen/FinanceYouth.cs`:

| Stelle | Original | Remake |
|---|---|---|
| Startwerte | Spielstart 0x29B76–0x29BC1: Stärke `(2 − StartLiga) · 14 + 52` (80/66/52), Platz 6, Liga = Start-Liga DGROUP 0x11A | `YouthTeam.StartTeams(ManagerSetup.StartLeague)` (#327; vorher Vereinsliga) |
| Ligaspieltag | Datei 0x39DEC aus dem Tagesablauf 0x55008 an Tagen mit Kalenderbit 0–2, vor den Spielen; Stärke strebt gegen `X = Förderung · 100 / Deckel / 2 + 40`, Platz gegen den Ligabezug DGROUP 0x4EBA (85, 70, 57) − Platz, Schrittweite `random(1, T[0x7A9])` mit fallender Tabelle T | `FinanceModule.YouthMatchDay` aus `AdvanceFinanceTo` (`DailyYouth`), Zufall aus `FinanceRandom` über `TransferRules.Random16` |
| Saisonwechsel | Datei 0x3A13B (aus 0x55889), t = 2, 1, 0: Platz 1–2 auf (Start 11./12.), Platz 12 ab (Start 2.), sonst Platz 6; jüngeres Team rückt nach `(2 · s[t] + s[t − 1]) / 3` | `FinanceModule.YouthSeasonChange` aus `StartFinanceSeason` |
| Förderung | Monatsbuchung Datei 0x3E811 | `SettleYouth` (nur Buchung; die genäherte Monatswirkung entfällt) |

`[APPROX]`: Zähler über 44 kommen im Remake nicht vor (letztes Feld T[44] = Endwert von a, wie im Stapel des Originals);
Start-Liga ohne Eintrag in der Spielvorbereitung = Vereinsliga; ältere Spielstände (Schema ≤ 24) bekommen die Startstärke
der aktuellen Liga (`SaveGame.Migration.Geld3.cs`). Ob die Jugendstärke außerhalb von Ov 0xF8 weiter wirkt (Talentsuche,
Jugendspieler), ist offen (re-geld.md „Offen“, Teil 6).

**Pixelvergleich** (normierte Kreuzkorrelation der Graustufen, Remake gegen Videobild; vorher `main` 48c027e):

| Bereich | Videobild | vorher | nachher |
|---|---|---|---|
| Förderfenster (106–197 × 160–230), Jugend 19.000 | UI 8:39 | 0,52 (beste Verschiebung dy = 1) | 0,79 (dy = 0) |
| Förderfenster, Ausgangsstand | UI 8:35 | 0,61 (dy = 1) | 0,74 (dy = 0) |
| Fahnen und Schrift (58–249 × 104–126), 12. Platz 3. Liga | Folge 4 0:28:25 | 0,34 | 0,47 |
| Fahnen und Schrift, 6. Platz 3. Liga | UI 8:34 | 0,58 | 0,55 |

Die Lage stimmt zeilengenau (Stangenspitze, Fahne, Schrift); der Rest der Abweichung sind Videounschärfe, die Stange in
voller Teamfarbe (Video verwischt) und die unveränderte Achse links. Szenario `jugend-original` (`Tools/Scenarios/Finanzen.cs`).

## Bandenwerbung – Angebots- und Vertragsfeld 0x2A9AD (Spur `finanzen-rest`, Teil 2)

Overlay 0xE0, Datei 0x2A9AD (Feld unten), Aufrufer 0x2B0C0 (Bildschirm Werbung) mit Modus 0 = Vertrag der Fläche unter
der Maus (0x2B633, Satz DGROUP `0xC15B + 0x6E · Manager + 10 · Fläche`) und Modus 1 = Angebot nach dem Klick (0x2BE95, Satz
`0xC313 + 500 · Manager + 100 · Art + 10 · Partner`). Satz: `+0` Betrag (Drittel-DM), `+4` Banden (Angebot) bzw. Partner
(Vertrag), `+5` Laufzeit bzw. Restmonate, `+6` Option (Bit 0x80 = kündbar), `+7` Logo. Text 0x30:0x885 (Farbe 0, ohne
Schatten). Umgesetzt in `UI/Screens/Manager/AdvertisingScreen.cs` (`PanelTexts`, `[ORIGINAL]` mit Fundstelle).

| Befund | Original | Remake vorher | Beleg |
|---|---|---|---|
| Schrift | Bezeichnung x 156, Wert „: …“ als ein Text bei x 191, Grundlinien 179/189/197/205, Farbe 0 | x 155, Doppelpunkt 190, Wert 194, Farbe 144 | Video 6:40: Schrift ab x 156 |
| Dauer | „: n“, mit Option „ - n+Option“, „ Monat“ + „e“ bei n > 1 oder Option (0x2AB6F–0x2AC27) | „n Monat(e)“, Option fehlte | – |
| Vertrag | „Prämie“ statt „Angebot“ (0x2AD91); „! Option !“ bei x 275, wenn Restlaufzeit 0 und Option (0x2AC51); Banden = Zahl der Banden desselben Partners (0x2AD15) | „Angebot“, kein Hinweis | – |
| Zeigen und Klick | siehe „Vom Zeigen bis zum Angebot“ | Klick zeigte den Vertrag | – |
| Angebot ohne freie Banden bzw. auf belegter Fläche | Angebotssatz wird gezeigt, nur „Annehmen“ fehlt (0x2BF7A–0x2BFD6) | „Es liegt momentan kein Angebot vor...“ | – |
| Gesperrte Eistafel | Feld bleibt leer (0x2B589) | „kein Angebot“ | – |
| Logo | 0x30:0x16D: 35 × 25 aus kb\11 (Spalte 0 bzw. 35 für Sender, Zeile 25 · Logo) nach (100\|179) | 33 × 23 bei (101\|180) auf weißer Fläche | Video 6:40 |
| Leere Fläche | schwarz (100\|179) 35 × 25 (0x30:0x800, rechts/unten ausschließlich) | ganzer Kasten schwarz, auch ohne Auswahl | Video 6:20 schwarz, 6:24 hohl |
| Umrandung Logokasten | (99\|178)–(135\|204) Farbe 0x18, ab dem Klick 7 (0x2B6AD/0x2B719) | Farbe 213 bzw. 7 als Fläche | Video 6:24 gelb, 6:40 hell |
| Pfeile | kb\4 (20\|0) 10 × 17 bei (138\|183), Rahmen (137\|182)–(148\|200) Farbe 0x18 (0x2B2CE/0x2B300) | gezeichnet | – |
| Trennlinie | 0x30:0x995 (90\|213)–(310\|213), Farbe 0x1C | (89\|212), 223 px, Farbe 144 | Video: dunkle Zeile 213, Rotanteil ≈ Farbe 28 |
| Auswahlrahmen | Farbe 0x12 (0x2B63F) | 110 | – |

**Vom Zeigen bis zum Angebot** (0x2B336–0x2C025; Umsetzung `AdvertisingScreen.Point`, `Enter`, `StartBrowsing`, Tests
`BandenwerbungKlickTests`). Maustaste in `[0x5A16]`: 1 = links, 3 = rechts.

| Schritt | Original | Fundstelle |
|---|---|---|
| Zeigen | Die äußere Schleife bestimmt die Fläche ohne Prüfung der Taste. Wechselt sie, folgen roter Rahmen und Vertrag; neben den Flächen und auf einer gesperrten Eistafel ist das Feld leer. Bei beiden Eistafeln ist zusätzlich das Zuschauerfeld gerahmt, auch bei Sperre (Video 6:19–6:39) | 0x2B372–0x2B3FD, 0x2B40A, 0x2B470, 0x2B633, 0x2B665 |
| Klick | Umrandung weiß, dann vom letzten Partner (9, Sender 4) abwärts der erste Angebotssatz mit Betrag ≠ 0, ohne Angebot Partner 0; der erste Durchlauf zeigt ihn sofort und ohne Rollen, auch auf belegter Fläche (Video 6:40 CCH, 6:44 JWE ohne Angebot, 6:48 4 SAT) | 0x2B6F7–0x2B734, 0x2B92E–0x2B995, 0x2BE0A–0x2BE95 |
| Klick bei abgelaufenem Vertrag mit Option | Verhandlung statt Angebot, danach wieder Zeigen; kam der Klick aus den Angeboten, folgen die Angebote. Die Umrandung ist bei Frage und Absage schon weiß und bleibt es, bis die Fläche wechselt. Ebenso bleibt der alte Vertrag im Feld stehen; Logo auf der Fläche und Summen folgen gleich nach Meldung oder Antwort (0x2B905, 0x2B91F) | 0x2B719–0x2B734, 0x2B75F–0x2B92B, 0x2B353–0x2B35F, 0x2B40A |
| In den Angeboten | Blättern ohne Umlauf; Klick auf die gewählte Fläche ändert nichts, auf eine andere beginnt dort neu | 0x2BE10–0x2BE3C, 0x2BA53–0x2BA5C |
| „Annehmen“ | Bleibt eine Bande frei, weiter wie nach einem Klick, sonst zurück zum Zeigen | 0x2BCF6–0x2BD1A |
| Rechte Taste | aus den Angeboten zurück zum Zeigen, erst dort aus dem Bildschirm | 0x2C002–0x2C01E |

`[ABWEICHUNG]` Klick aus den Angeboten auf eine gesperrte Eistafel: Das Original hält sie fest (0x2B359 setzt `[0x5A16]` in jedem
Durchlauf auf 1, die rechte Taste wirkt nicht), bis die Maus eine andere Fläche berührt; das Remake kehrt zum Zeigen zurück.

**Reihenfolge der Banden** (0x2BAD4–0x2BC91, `Sponsoring.SortBoards`, Tests `BandenReihenfolgeTests`): „Annehmen“ kopiert das Angebot je Bande in
das erste freie oder kündbare Feld ab Feld 0 und sortiert danach alle sieben Felder aufsteigend nach Betrag; freie Felder (Betrag 0) stehen
links. Verfahren: Feld i gegen jedes j > i, Tausch des ganzen 10-Byte-Satzes nur bei Betrag i > Betrag j (32 Bit mit Vorzeichen), Durchgänge
bis keiner mehr tauscht. Bei gleichem Betrag bleibt die Folge deshalb nicht immer erhalten (900, 900, 500 → 500, 900, 900 mit vertauschten
Verträgen); Felder eines Vertrags können dann auch getrennt liegen. Nachgerechnet mit den Bytes von em.exe im 16-Bit-Emulator (400 Zufallsfälle
gleich) und bestätigt durch FILE76: Der erste Vertrag (Nummer 1, 34.468) steht auf Feld 6, der zweite (2 × 30.129) auf 4 und 5.
Sortiert wird nur hier: nicht bei Trikot, Fernsehen und Eis (0x2BACB), nicht bei Ablauf (0x3EFBC) oder Verlängerung (0x2B825–0x2B8F2).
Die Feldnummer lesen sonst nur Zeichnen (0x2A6D7), Lampe 4 (0x42BE9), Einnahmen (0x3E70C) und „Kündbar“ (0x2713F), jeweils über alle Felder
und ohne Rücksicht auf die Reihenfolge; Werbebewertung (0x3F833) und Halle lesen die Verträge nicht.

**Angebotsreihe der Eistafeln** (`Sponsoring.OfferFrom`, Tests `EistafelAngebotTests`): Im Original zeigen und nehmen beide Tafeln die Angebote der
Reihe 3 (0x2B3FD und 0x2BA49 setzen `[bp−0x2F]` = 2, 0x2B711 addiert 1). Leser der Tabelle DGROUP `0xC313` sind nur 0x2B96A (Suche des letzten
Angebots) und 0x2BE6F (Anzeige, „Annehmen“, Löschen 0x2BCC4), Schreiber der Wurf 0x3FB47, dazu Sichern und Laden (0x5C2B0, 0x5CCA1). Der Wurf
füllt fünf Reihen zu zehn Plätzen, auch die Reihe 4 mit eigenen Zügen und demselben Faktor 15; gelesen wird sie nie. `[ABWEICHUNG]` (Fehler des
Originals): Im Remake zeigt und nimmt die zweite Tafel ihre Reihe 4, „Annehmen“ leert nur die Reihe der gewählten Tafel. Wurf, Zugfolge und
Spielstand sind die des Originals.

**Kündbar, Verfall, Trefferflächen; offen ist nur der letzte Punkt:**
- **Kündbar** (umgesetzt, A582, Spur `einzelpunkte`): Beim Aufstieg (Zweig der Aufstiegsprämie 0x270A8, gemeinsamer Abschluss 0x27131)
  setzt 0x2713F in allen elf Verträgen Bit 0x80 der Option (`SponsorContract.Cancellable`, `FinanceModule.MarkContractsCancellable`).
  Solche Verträge zeigen im Vertragsfeld „Kündbar.“ (x 275, 0x2AC84), zählen als freie Fläche bzw. freie Bande (0x2BAF3, 0x2BECD,
  `Sponsoring.IsFree`) und werden beim Annehmen eines neuen Angebots überschrieben (0x2BB3E). Lampe 4 im Hauptmenü zählt sie als belegt,
  sie prüft nur den Betrag (0x42BFF–0x42C07). „Ja“ in der Verhandlung löscht mit der Option auch „Kündbar“ (0x2B88C). `[ABWEICHUNG]` Das
  Original übernimmt Bit 0x80 dabei in die Restlaufzeit (0x2B825: 140 statt 12 Monate); das Remake verlängert nur um die Option. `[APPROX]` „Kündbar.“ hat Vorrang vor „! Option !“.
- **Verfall offener Optionen** (umgesetzt, `FinanceModule.LapseOptions`, Tests `OptionsverfallTests`): Als Letztes im Hauptmenü, nach „weiter“ und nicht
  beim Rücksprung aus einem Bildschirm (0x4596A), setzt 0x459A2–0x45A4F bei jeder der elf Flächen mit Restlaufzeit 0 und Feld +6 ≠ 0 Betrag und Option
  auf 0 – nur beim Manager am Zug und nur bei Zug < Zahl der Manager, also nicht im Zug des Bundestrainers. Reihenfolge: Der Monatserste zählt die
  Laufzeit im Tageswechsel vor den Menüs herunter (0x3EF52), gebucht wird erst am Monatsletzten (0x3F02C). Wer nicht im selben Zug verhandelt,
  verliert den Vertrag, bevor er noch einmal zahlt; nur in Zeiten ohne Menü (Sommerpause) zahlt er weiter. Nachgerechnet mit den Bytes von em.exe im
  16-Bit-Emulator (300 Zufallsfälle gleich). `[ABWEICHUNG]` Das Original löscht ohne ein Wort; das Remake fragt vorher (`OptionLapseQuestion`,
  Tests `OptionsverfallHinweisTests`): eine Frage je Klick auf „Tag weiter“ mit Fläche und Partner aller betroffenen Verträge, „Zurück“ ändert nichts.
- Trefferflächen (umgesetzt): Banden 0x24 < x < 0x11A, 0x1C < y < 0x36 (0x2B372–0x2B395; `AdvertisingScreen.BoardHit`), also fünf Zeilen
  über und zwei Spalten links vom gezeichneten Feld. Trikot und Fernseher teilen sich 3 < x < 0x50 ab y > 0x55 lückenlos bis zum unteren
  Rand, ab y > 0xA1 der Fernseher (0x2B39C–0x2B3C1, beim Blättern 0x2B9E9–0x2BA0A; `JerseyPanel`, `TvPanel`).
- Summenzeilen (0x2AE8A) und Knöpfe „Info“/„Annehmen“ (0x120:0x75) nicht nachgemessen.

**Pixelvergleich** (normierte Kreuzkorrelation der Graustufen, Remake weichgezeichnet gegen Videobild; vorher Base
`da3b15c`; Szenario `werbung-original` in `Tools/Scenarios/Finanzen.cs`):

| Stand | Videobild | Feld (97–315 × 170–209) | Logo und Pfeile (97–150 × 176–206) | Trennlinie (88–312 × 211–216) |
|---|---|---|---|---|
| Start, nichts gewählt | UI 6:24 | 0,16 → 0,95 | 0,48 → 0,94 | −0,20 → 0,89 |
| Leere Bande | UI 6:20 | 0,89 → 0,98 | 0,90 → 0,98 | −0,19 → 0,90 |
| Angebot CCH, 12 Monate, 1 Bande, 3.454 DM | UI 6:40 | 0,76 → 0,90 | 0,82 → 0,95 | −0,20 → 0,89 |
| JWE ohne Angebot | UI 6:44 | 0,72 → 0,90 | 0,78 → 0,93 | −0,20 → 0,89 |


## Kursverlauf-Regler (Spur `finanzen-rest`, Teil 3, #196)

Overlay 0x138, Bildschirmschleife ab Datei 0x58A57, Regler 0x58D1E–0x58F4D. Umsetzung: `FinanceScreen.UpdateRegulator`,
Tests `ChartRegulatorTests`, Szenario `kursregler`.

| Zuordnung | Fundstelle | Remake |
|---|---|---|
| Start: linke Taste (`[0x5A16] == 1`), Mausspalte 131–242 (`> 0x82`, `< 0xF3`), Mauszeile 107–235 (`> 0x6A`, `< 0xEC`) | 0x58D30–0x58D72 | `RegulatorArea` (das ganze Verlaufsfeld samt Rändern, nicht nur ein Streifen) |
| Modus aus der Mausspalte beim Drücken: x < 180 (`0xB4`) = Ausschnitt, sonst Maßstab; später nicht neu gelesen | 0x58DA7 | `_dragOffset` |
| Schleife bis `[0x5A16] == 2` (Taste losgelassen); je Runde neue Mauszeile, ab der zweiten auf 0x68–0xEA begrenzt; unverändert → kein Neuzeichnen | 0x58D88–0x58D98, 0x58F00–0x58F4D | `LeftDown`, `Math.Clamp` |
| Loslassen: Die Schleife endet, ohne die letzte Mauszeile auszuwerten; nach schnellem Ziehen bleibt die Marke nahe der Druckstelle (DOSBox, #1588 Auftrag Optiplex 18: 0 von 80) | 0x58F46–0x58F50 | `[ABWEICHUNG]` (R36-E11): Die Zeile des Loslassens gilt (`InputState.LeftPath`) |
| Höchster Wert aller 4 × 36 Verlaufswerte in Drittel-DM (`[bp-0x20]`) | 0x58BED–0x58C1A | `HighestHistory` |
| Ausschnitt: Versatz = Maximum − (y − 106) · Maximum / 131 (vorzeichenbehaftete Langdivision, abgeschnitten) | 0x58DF6–0x58E35 | `_offset` |
| Maßstab: (32 − (y − 106) · 32 / 131) · 2, mindestens 2 (Bereich 2–64) | 0x58E7E–0x58EC5 | `_scale` |
| Streifen (Farbe 0, x 0x84–0x85 bzw. 0xF0–0xF1, Zeilen 0x68–0xEC) löschen, Marke 2 × 2 (Farbe 0x18) bei der Mauszeile | 0x58DB0–0x58DF3, 0x58E38–0x58E7B | `DrawRegulator` |
| Neuzeichnen des Verlaufs über 0x88CA nur bei geändertem Versatz oder Maßstab; Maßstab beginnt bei jedem Betreten mit 2 | 0x58ECA–0x58EF5, 0x58CAF | `Enter`, `Draw` |

Anders als im Befund von #196 liegen die Streifen an **beiden** Rändern des Verlaufs (x 132/133 für den Ausschnitt,
x 240/241 für den Maßstab); die linke Taste im Verlaufsfeld löst den Regler aus, die rechte Maustaste hat hier keine
Wirkung (`[0x5A16] == 1` ist Bedingung). Damit ist die offene Frage „welche Maustaste“ beantwortet.

**Pixelvergleich:** Der Standardzustand (Maßstab 2, anfänglicher Ausschnitt) ist unverändert (`boerse-start`: 3,1 / 1,8 %).
In den Referenzvideos (`oberflaeche`, 1 Bild/s; Bilder 540–620 zeigen die Börse) ist kein Zug am Regler zu sehen: keine
Spalte x 131–133 oder 240–242 mit hellem 2 × 2-Block. Marke und Streifen sind daher aus dem Code, nicht aus dem Bild belegt.

**`[APPROX]`:** Streifen und Marke bleiben nach dem Loslassen bis zum Verlassen des Bildschirms stehen (das Original löscht
sie nicht; ob ein anderes Neuzeichnen sie später entfernt, ist nicht nachgeprüft). Der Klick auf eine Aktie setzt den
Versatz wie bisher (0x59C6B), der Maßstab bleibt dabei erhalten. Die Anfangssuche des Ausschnitts (`InitialChartOffset`)
rechnet weiter mit Maßstab 2.

## Bedienung (Spur `geld`, Teil 5, G4)

Bildschirmschleife Datei 0x58A57 (Ov 0x138), Betragsbalken Datei 0x58409 (Regel in
[archiv/analyse/re-geld.md](archiv/analyse/re-geld.md), „Datei 0x58409 – Betragsbalken“). Umsetzung `FinanceScreen.Update`,
`FinanceAmountBar`; Tests `FinanceOperationLimitsTests` (Core), `FinanceAmountBarTests` (UI), `FinanceScreenTests`. Ereignisse `[0x5A16]`: 1 = links
gedrückt, 2 = losgelassen, 3 = rechts (Ende). Zustand: Auswahl `[bp-0x16]` (0xFF = keine, anfangs keine), Seite
`[bp-0x1c]` (0 / 36 / 167), Betrag `[bp-0x2a]` (−1 = keiner), Höchstwert `[bp-0x2e]`, q `[bp-0x32]`.

| Klick (Reihenfolge der Prüfung; die letzten beiden Zeilen auch ohne Klick) | Fundstelle | Wirkung |
|---|---|---|
| Seite gewählt, Taste 1, Mauszeile 74–87, Spalte 4–34 (links) bzw. 284–314 (rechts) | 0x58F50–0x590A1 | Knopf „+“ (x < 19 bzw. x > 299) oder „−“: ±3.000 Drittel bzw. ±1 Stück, gehalten wiederholt (Pause (8 − k) / 3 Takte nach dem k-ten Schritt); ohne Betrag (−1) nichts |
| Seite gewählt, Spalte 4–314 außer 159, Zeile 90–98 | 0x590AD–0x5911A | Balken: s = x − 160 bzw. 158 − x (andere Hälfte: s < 0 → Höchstwert) |
| Zeile 73–88, Betrag ≠ 0 und ≠ −1 | 0x5911D–0x5952D | Buchung (jede Spalte, auch auf den Knöpfen der anderen Seite); danach Auswahl 0xFF |
| Zeile 73–100, Auswahl vorhanden, andere Hälfte als die gewählte Seite | 0x59531–0x59ADB | Seite wählen: Hinweis (Grundlinie 80/86, Farbe 30), Höchstwert und Vorgabe, Balken mit Vorgabe |
| sonst | 0x59ADD–0x59D3F | Hinweis und Balken löschen, keine Seite; bei Taste 1 Auswahl neu (Rahmen: Bank Farbe 7, Mitmanager 7, Aktie 0x18; alter Rahmen in Farbe 0) |

**Abweichungen vom Remake vorher:** zwei getrennte Beträge mit ±10.000 DM / 10 Stück (Rechtsklick zehnfach), Hinweis beim
Überfahren, gedrückter Knopf mit weißem Rahmen, Leihen beim Mitmanager als Anfrage in den Posteingang, Anfangsauswahl Bank.

**Höchstwerte** (Datei 0x596C2–0x59A12) wie in re-geld.md; dazu: der Abzug „was ich schulde“ bzw. „was er mir schuldet“
gilt nur bei positivem Darlehensfeld (Datei 0x597FE, 0x59924), links ist die eigene Forderung immer Mindest-Höchstwert
(auch bei leerem Konto des anderen, dessen Konto dann negativ wird), Bank links je Buchung max(2 Mio. − Kredit, Sparbuch).

**Stehen gebliebener Betrag:** Im Original bleibt er im Speicher, wirkt aber nie mehr: Ohne Seite überspringt die Schleife die Buchungszeile
(0x58F5A–0x58F60), jede neue Seite löscht ihn zuerst (0x596B8). Nachbildung: `tools/reverse-engineering/abweichungen/finanzen_betrag.py`. Die Seite
wird schon beim Überfahren des Streifens gewählt, ohne Taste (0x59531 fragt `[0x5A16]` nicht ab); seit Runde 35 auch im Remake.

**`[APPROX]`:** Gehaltene Knöpfe: Takte in Bilder bei 60 Hz
umgerechnet. Negatives s zeichnet keinen Balken; die Balkenlänge ist auf 0–154 begrenzt. Im Video wird nicht gebucht
(re-geld.md), die Bedienung ist daher nur aus dem Code belegt.

## Talentsuche (Spur `geld`, Teil 6, R-K1)

Funktionen: Transferliste 0x465F1 (Knopf „Talent“, Rückfrage, Start), Tagesabschluss 0x3ED01 (Preis), Talentsuche 0x06FA5
(Takt, Ergebnis), Talent anlegen 0x06D7F, Besitz zählen 0x3CCEB. Umsetzung: `Core/Finanzen/FinanceTalent.cs`, `Core/Transfer/Transfer.Talent.cs`,
`PlayerFactory.ApplyScoutedTalentValues` (`Core/Kader/Player.Factory.cs`); Tests `TalentSearchTests`.

| Regel | Fundstelle | Inhalt |
|---|---|---|
| Knopf | 0x46704, 0x468C1 | „Talent“ wird nur bei Zähler 0 gezeichnet und ausgewertet (Managersatz +0xEC = DGROUP 0x9747 + 0x1AF · m) |
| Rückfrage | 0x468E7–0x4696E | „Möchten Sie, daß Ihr 'Spion' / für Sie auf Talentsuche geht?“ (DGROUP 0x1339/0x133D), „Preis: “ + Betrag + „ DM“ (0x1341, 0x14C9), Knöpfe „Aber immer!“ / „Lieber nicht.“ (0x1311/0x1315); kein „Rabatt:“ (der Text gehört zur Stadion-Rückfrage, Datei 0x1B187) |
| Start | 0x4697D–0x46A10 | nur mit Konto **>** Preis (sonst „Sie haben nicht / genug Geld !“, 0x1211/0x1215); Preis vom Konto (0x469CA); Zähler = random(3, 10), mit random(0, 3) = 0 zusätzlich + 6; keine Prüfung des Kaders |
| Preis | DGROUP 0x20D + 4 · m; 0x3EEA2–0x3EF4E | Start 0x41EB0 Drittel = 90.000 DM; an Monatsmitte und Monatsletztem nach den Werbeangeboten (0x3FB47(0)) mit random(0, 1) ≠ 0 neu: 60.000 + 10.000 · random(0, 10) DM |
| Takt | 0x54C9F, 0x55253–0x5528A | Tageszähler ≡ 0 oder 4 (mod 7), wie die kleine Wanderung der Teamwerte |
| Ergebnis | 0x06FA5 | je Manager: Zähler 0 → nichts; sonst − 1; bei 0 Erfolg mit random(0, 5 − ⌊(5 − Level) / 2⌋) = 0 (1/4, 1/5, 1/6); Misserfolg „Ihr Talentspäher gibt die / Suche ohne Erfolg auf... Pech...“ |
| Talent | 0x06D7F(m, random(40, 90), 80) | Besitz ≥ 28 (0x3CCEB) → nichts, **keine Nachricht**; sonst Poolplatz random(1, 179) bis Besitzer 6; Alter random(18, 21), Form random(45, 55), Technik/Kondition random(s − 5, s + 1); Kaderplatz 0x42CB1 (Energie random(80, 120)); +0x19 = random(3, 12) · 16 + random(3, 12); Gehalt Wert(Gehalt) · 80 / 100; Laufzeit random(2, 3); Meldung „Ihre Talentsuche war ein Erfolg. / Ein junger Spieler stößt zu Ihrem Kader.“ |
| Besitz | 0x3CCEB | eigener Satz ganz, aus den Sätzen der anderen Manager und des Markts die Plätze mit Poolbesitzer = m (verliehene Spieler) |

`[APPROX]`: Der Preis wird als Ausgabe „Talentsuche“ gebucht (Original: direkt vom Konto). Tendenz (0x4907A) und Preis +0x2C
des neuen Kaderplatzes sind wie beim Kauf nicht abgebildet; Energie auf 99 begrenzt; nach 1.500 vergeblichen Poolversuchen (bzw.
ohne Pool) ein neuer Spieler (Original: Suche ohne Grenze). Im Fenster „Jugendteams“ gibt es keinen „Spion“ mehr (A328). Die
Meldungen „Ihr 'Spion' geht / auf Talentsuche.“ und „… ist schon …“ stehen nicht in em.exe; die zweite braucht nur der
Knopf des Remakes, solange er bei laufender Suche sichtbar ist (Anschluss Leitstelle, `UI/Screens/Team/TransferScreen.cs`).

## Dateidialog (em.exe 0x5DBE5, Teil 4 der Spur `finanzen-rest`)

Funktion Datei 0x5DBE5–0x5E88F (Ov 0x140), `SaveLoadScreen.cs`. Maustaste in `[0x5A16]`: 1 = links, 3 = rechts. Lokale Offsets +0x5DBE5.

| Befund | Fundstelle | Remake |
|---|---|---|
| Liste: DOS-Suche, Verzeichnisse (Attribut 0x10) zuerst (höchstens 19), Dateien danach (höchstens 199); 3 Spalten × 16 Zeilen = 48 je Seite, Zeilenabstand 7, Spaltenabstand 80 | 0x5DD7D–0x5DFD5, 0x5E0C5 | stimmt (`EntryRect`) |
| Laufwerksknöpfe: Anzahl aus `[0xE349]` (nur vorhandene), Lage x 53 + 59·i, y 207/220; LÖSCHEN = Knopf 7 mit Rückfrage, löscht die Datei hinter „FILENAME“ | 0x5DD62, 0x5E705–0x5E783 | umgesetzt (Runde 35), auch für `*.HOK` und im Dialog „Sichern“, Fragefenster 0x4C246 mit „FILE“, Name, „Wirklich löschen ?“; gelöscht wird genau die angeklickte Datei; ein fehlendes Laufwerk meldet das Remake |
| Linksklick auf Datei: Name im Feld gleich Eintrag → übernehmen und beenden, sonst Name ins Feld | 0x5E66A–0x5E6AF | umgesetzt (vorher nur „zweiter Klick auf denselben“) |
| Rechtsklick auf Datei: Spielstand-Info 0x5B661 (Kopf bzw. „Kein Eishockey Manager Spielstand.“), Namensfeld unverändert, Dialog bleibt | 0x5E5ED–0x5E667 | Feld und Dialog unverändert; Infofeld fehlt `[APPROX]` (R9I-F1, #326) |
| Links- oder Rechtsklick auf die beiden Zeilen, 42 < x < 266: y 184–193 Verzeichnis, 194–202 Name. Links: Feld leeren und tippen (nur Tastatur, höchstens 60 Zeichen, unter 140 Pixel), dann Verzeichnis wechseln bzw. ausführen. Rechts: ausführen, ohne Namen nichts | 0x5E42E–0x5E594 | umgesetzt (Runde 35), Esc leert den Namen und lässt den Dialog offen (0x0BBEF); ein Fehler des Wechsels wird gemeldet und ein Pfad auf einem anderen Laufwerk sofort gezeigt, beides `[ABWEICHUNG]` |
| Rechtsklick sonst: Name leeren, beenden (Abbruch) | 0x5E79F | stimmt |
| Links- oder Rechtsklick auf Verzeichnis, auch „.“ und „..“: wechseln und Liste ab Seite 1 neu lesen, Namensfeld bleibt; Fehler des Wechsels wertet das Original nicht aus | 0x5E59A–0x5E5DF, 0x020F7 | umgesetzt; bei Fehler oder in der Wurzel zusätzlich eine Meldung `[ABWEICHUNG]` |
| DOS-Suche `*.*` mit Attribut 0x10: versteckte und Systemeinträge fehlen, „.“ und „..“ stehen vorn | 0x5DF2F, 0x030BA | umgesetzt (sortiert statt Folge des Dateisystems) |
| Laufwerk und Verzeichnis des Dialogs werden beim Verlassen gemerkt (auch nach Abbruch) und beim nächsten Öffnen wiederhergestellt; das Programmverzeichnis bleibt | 0x5DC6C–0x5DC87, 0x5E806–0x5E835 | umgesetzt (`SaveContext.DialogDirectory`) |
| Hover: Eintrag unter der Maus wird hervorgehoben (Farbe 0 / 3), ohne Taste | 0x5DE45–0x5DF2C | nicht umgesetzt, offen |
| Sichern über eine vorhandene Datei: Fragefenster 0x4C246 „File existiert“, „bereits.“, „Überschreiben ?“, „Ach bitte !“ / „Bloß nicht !“; bei Nein zurück in den Dialog | 0x5BA94–0x5BAEC | umgesetzt (Runde 35); geschrieben wird genau die angeklickte `*.ems` |
| Beenden: Name ohne „.HOK“ wird um „.HOK“ ergänzt | 0x5DB4B–0x5DB7F | Remake nutzt „.ems“ |

Tests: `SaveLoadScreenTests.RightClickOnEntry_TakesNameButDoesNotLeaveOrLoad`, `LeftClickOnEntry_WithSameNameTyped_LoadsAtOnce` (beide vor dem Fix rot). Zeichnung unverändert; Pixelvergleich nicht neu erhoben (Referenzbilder `oberflaeche_0100`–`_0103` wie in der Klassenbeschreibung).

## Vermerk Tagesanschlüsse (R11G-06, Runde 12)

`DailyYouth`, `DailyTalentSearch`, `DailyStadium` und `YouthSeasonChange` hängen in `GameState.Manager.cs` in der bestehenden
täglichen Finanzschleife bzw. im Saisonwechsel (statt `GameState.Integration.cs`). Reihenfolge wie im Original (0x55008,
0x54C9F, 0x3ED19); bewusst so belassen, weil es dieselbe Schleife ist, die früher `AdvanceTalentSearch` rief.

## Pixelprobe G7/G8 gegen Video (Runde 12, Spur geld Teil 3)

Vorlage: Oberflächen-Video `oberflaeche_0813` (Stadion, Spielbeginn; Auswahl per Differenz gegen `emtool screens … stadion`, 7,5 % der
Pixel weichen ab) und `folge01_00510` (Finanzen, Bank, Spielbeginn). Messung: Verschiebung (dx, dy) mit kleinstem mittlerem
Grauwertfehler, Videobild ca. (−0,25 | +0,5) Pixel gegenüber dem Original (`docs/portierung.md`).

- **G7 Stadiontabelle (0x3D45F, 0x3E52B):** Linke Tabelle (Namen, Doppelpunkt, Stufentexte, neun Zeilen) deckt sich bei (0, 0); die
  Zeilenabstände stimmen. Rechter Block (Sitz-/Stehplätze, Eintritt mit ▲▼, Konto): Video 1 Pixel weiter rechts (dx = +1; Eintritt
  und Pfeile dx = +1, dy = +1). Aus einem Einzelbild ist das nicht von Skalierungsrauschen zu trennen – **keine Änderung** am Code,
  Messung offen für den Abgleich mit der Zeichenroutine (`[APPROX]` bleibt für die x-Lage des rechten Blocks; Konstanten
  `RightLabelX`/`RightColonX`/`RightValueX` in `StadiumScreen.cs`). Das Kontostand-Feld (500.000 vs. 400.000 DM) ist Zustand, kein Layoutbefund.
- **G8 Finanzübersicht (0x57CFB, 0x57ECF, 0x581C2):** Rechte Übersicht (Kontostand, Untereinander, Bank, Aktien, Kaufpreis, Depot-Wert,
  Depot-Saldo) hat dieselbe Reihenfolge, Beschriftung und Ausrichtung (Beschriftungen links, Beträge rechtsbündig in „DM“); die Zeilen
  liegen im Video 1–2 Pixel tiefer (Kaufpreis ≈ +2 gegenüber der Aktien-Zeile). Die Kästen links (Kurs/Zahl/Kauf/Wert) und der Kursverlauf
  waren im Video ein anderer Zustand (Spielbeginn nach dem Laden, Kurse zufällig), sie sind nur nach Layout (Farben je Papier) vergleichbar. Kein Befund
  mit Sollwert; eine Änderung der Zeilenhöhen braucht ein zustandsgleiches Bild (gleiche Kurse und Kontostand).
- **Ergebnis:** G7 und G8 sind geprüft, ohne Code-Änderung; offene Maße oben. Für eine verbindliche Korrektur fehlt ein Bild mit
  gleichem Spielzustand.

### Nachmessung G7/G8 mit DOSBox-Bildern (Runde 12, Spur geld, Fortsetzung 1)

Vorlage: `original/spielstaende/bilder/file15_2_stadion.png` und `file15_3_finanzen.png` (Referenz-Repo, DOSBox 0.74, ungeschnitten,
2×-Pixelverdopplung, Spielfläche ab (1 | 26)), Zustand `FILE15.HOK` (Eintritt 12 DM, Konto 650.000 DM). Zustandsgleich gerendert
(Stufen, Plätze, Eintritt, Konto, Kurse 104/95/62/156 DM) und Spalten bzw. Zeilen je Element gemessen – die frühere Video-Unschärfe entfällt.

- **G7 Stadion, [ORIGINAL] statt [APPROX]:** rechter Block: Beschriftung ab x = 213 (vorher 212), Doppelpunkt x = 267 (262), Werte
  ab x = 271 (266), Konto-Betrag rechtsbündig bis x = 310 (309), Zeile „Eintritt“ in y = 190 (189). Linke Liste ist unverändert
  (Doppelpunkt/Werte dort schon ± 0). Korrigiert in `StadiumScreen.cs`, Test `RightBlockColumnsMatchDosBoxImage`.
- **Offen:** ▲▼ sind im Original Grafik (Bereich x 192–210, y 190–195, schattiert), bei uns gezeichnete Dreiecke (`[APPROX]`);
  der Hinweistext „… ausbauen“ beginnt bei x = 213, y = 201 (Randzeile, nicht geändert, solange die Auswahl-Zeilen ohne Bild bleiben).
- **G8 Finanzübersicht:** rechte Übersicht stimmt zustandsgleich ohne Verschiebung (dx = dy = 0; Zeilen 130, 154, 166, 214 praktisch
  pixelgleich). Die 1–2 px tieferen Zeilen im Video waren Videoversatz. **Keine Änderung nötig**, G8 erledigt.
- **Nachtrag (Runde 36, Spur `funde-verein`):** Stadion (`pixel_stadion`, `file43_*`, `file44_1`, `file44_2`) ist pixelgleich, in den Finanzen (`pixel_finanzen`, `file08_2`,
  `file15_3`, `file41_2` bis `_8`) bleiben nur der Knopf „Buch“ und einzelne Pixel der Kurslinien. Die Beträge der Übersicht stehen linksbündig ab x 246 und werden auf neun Stellen
  aufgefüllt (DGROUP 0x374), sie sind nicht rechtsbündig. Ablauf: `emtool screens gamedata <ziel> pixel-vereinskasse`.
  In der Tabelle „Bau“ des Stadions haben die Restwochen die Mindestbreite 2. Die Tabelle wird nur bis x 188 gelöscht, deshalb bleibt nach dem Zurückschalten die Klammer
  von „SITZE MIT KISSEN (Noch 8 Wochen)“ bei x 189–190 stehen (`file43_7`).
