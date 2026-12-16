# Zugfolge eines Tages: Remake gegen Mitschnitt FILE52 (Spur `spiel-zuege`)

Vergleich der Zugfolge des Remakes mit den Mitschnitten des Originals aus der Spur `dosbox-debug` (Referenz-Repo
`original/spielstaende/verlauf/file52/mitschnitt/tagNN/zuege-original.tsv.gz`, Bericht [dosbox-debug.md](dosbox-debug.md)).

Stand: Branch `paket/spiel-zuege` (PR #1314), Läufe vom 15. und 16.12.2026.

**Lauf (Cloud, ohne PowerShell):** je Tag k das Szenario `verlauf-tag` mit `EM_VERLAUF_HOK` = `FILE52.HOK` (k = 1) bzw.
`TAG(k−1).HOK`, `EM_VERLAUF_UHR=1993-09-10T08:00:10` (DOS-Uhr `09/10/1993` aus `verlauf.txt` ist Monat/Tag/Jahr),
`EM_VERLAUF_SRAND` Vorgabe 2; Zustand im Hauptmenü nach dem Laden an allen Tagen `0xB7F391E9` / `3204375` wie im Original.
Danach `tools/dosbox/zuege-abgleich.py <mitschnitt>/tagNN/zuege-original.tsv.gz <ausgabe>/verlauf-tag/zuege.txt`.
Ergebnisse (Zugprotokolle) enthalten Spielinhalt und bleiben außerhalb dieses Repos.

## Erste Abweichung der Gesamtfolge je Tag

„Zug“ = Nummer im Strom (rand bzw. lrandom) ab dem Hauptmenü nach dem Laden.

| Tag | `main` f28b6f7: rand | lrandom | Branch: rand | lrandom |
|---|---|---|---|---|
| 1 | Zug 713, 0x4F564 (Tagesform) | gleich | **gleich (1.706)** | **gleich (25.791)** |
| 2 | Zug 46, 0x3F408 (Zuschauer) | Zug 129 (Aufwärmen) | **gleich (2.571)** | **gleich (26.137)** |
| 3 | Zug 1.499, 0x579B2 (Börse) | gleich | **gleich (1.951)** | **gleich (26.203)** |
| 4 | Zug 46, 0x3F408 | Zug 129 | **gleich (1.588)** | **gleich (25.301)** |
| 5 | Zug 907, 0x3ED20 | Zug 22.028, 0x09FB9 | **gleich (1.303)** | **gleich (22.603)** |
| 6 | Zug 4, 0x3F408 | Zug 294 | **gleich (1.922)** | **gleich (23.639)** |
| 7 | Zug 1.149, 0x579B2 | gleich | **gleich (1.868)** | **gleich (25.505)** |
| 8 | Zug 454, 0x3883D | gleich | **gleich (1.458)** | **gleich (25.985)** |

Alle acht Tage: beide Ströme samt Ergebnissen gleich (Spieltag, Tagesabschluss, Wanderung, Takt, Jugend, Hauptmenü); Tag 5 und 6
ab Fortsetzung 1 (16.12.2026).

## Behobene Ursachen (Fundstelle, Beleg)

| Bereich | Ursache im Remake | Original (Datei, Mitschnitt) |
|---|---|---|
| Spieltag, Abschluss | Tagesform je Paarung nach deren Statistik | je Liga erst Tabelle 0x50CB1 → 0x4F527 (0x4F564) aller Paarungen, dann Statistik 0x385E0 → 0x4DB6/0x5028; Tag 1 Nr 26605–26617 |
| Spieltag, Statistik | Datenbankkader zogen ein zweites Mal aus dem gemeinsamen Strom | nur Poolspieler; nach den Poolzügen eines Vereins folgt der nächste (Tag 1 ab Nr 26617) |
| Spieltag, Zuschauer | Wurf 0x3F408 nur für Ausbaubereiche mit Stufe > 0 | alle neun Bereiche (Tag 2 Nr 675–683) |
| Spieltag, Abrechnung | Wurf 0x54B81 fehlte | `random(0, 4 · (30 − (Steh − Sitz) / 1000) + 15)` nach der eingespielten Reihe (Tag 2 Nr 713) |
| Tagesabschluss | Börsentag nach allen Managern | in 0x3ED01 nach den Baufirmen (0x3ED4A), vor 0x3F833 (Tag 1 Nr 27159) |
| Tagesabschluss | `random(32, 32)`, `random(47, 47)`, `random(12, 12)` fehlten | 0x3F8F3, 0x3F909, 0x3F996 je Bewertung (alle Tage) |
| Tagesabschluss | Angebote: Arten in Enum-Folge, Fernsehen nur fünf Plätze, Bandenwurf nur Bande | Arten Bande, Trikot, Fernsehen, Eistafeln; zehn Plätze; Bandenwurf 0x3FD11 je Art (Tag 2 Nr 28352, Tag 7 Nr 26979, 27049) |
| Takt | Verletzung außerhalb des Spiels: Zuschlag 0x32 nach dem Ereignis von `day` | Ereignisbyte `[0x828 + T]` = Vortag (Tag 1 Nr 27861 `random(0, 312)`) |
| Spieltag, Schützenwahl | Gewicht 0x386D1 mit allen Saisontoren | Kaderplatz +0x03 = Ligatore, Tore im Spiel nur im Ligaspiel (Datei 0x3886C; Tag 8 Nr 25062 nach einem Pokaltor an Tag 5) |
| Spiel, Strafbank | Gegentor bei zwei Strafen: Spieler von Platz 1 zurück | Uhr von Platz 1 frei, aber Satz von Platz 0 wieder eingesetzt, Platz 1 rückt nach (0x35691, Datei 0x356D9 → 0x35706, 0x35726–0x35806; Tag 6 Nr 2342) |
| Spiel, Verlängerung | lief nach einem Tor bis Minute 70 weiter | erstes Tor entscheidet: 0x36AAA (Heimbyte 0x5A, Liste DGROUP 0xA918/0xA928), Rest der Minute und weitere Minuten entfallen (Datei 0x383DF, 0x38206; Tag 6 Nr 25071–25074, Tag 5) |
| Spieltag, Statistik | Poolstatistik auch für Pokal, Play-offs, Europapokal, Aufstiegsrunde | 0x18:0x114F nur aus der Minutenschleife der Ligen (Datei 0x385E0, einzige Aufrufstelle; Tag 5/6 ohne Zug an 0x04E6E/0x05112) |
| Takt, Training | Grundbonus −3 + (Alter − 30) / 3 | −3 + (Kaderplatz +0x0E − 30) / 3, +0x0E = Tendenzwert (Datei 0x065BD–0x065CF); Diff Tag 1–8: Kondition/Technik/+0x19 und Aufstellung Tag 2, 3, 6 danach gleich (Fortsetzung 2) |
| Spiel, Verlängerung | nach 60 Minuten entschiedene Paarungen erholten sich in den Pausen 61/66 nicht | 0x84D7(1) bei jedem Abschnitt mit Anfang ≠ 1 für alle 150 Vereinsplätze und alle Managerkader (Datei 0x37A7D–0x37A86, 0x85BB–0x8607, 0x86D6); Verlängerung in zwei Abschnitten (Datei 0x37254/0x37276); Tag 5/6 +0x1B und Vereinsfelder 0x1F–0x25 = min(e + 38, 90) (Fortsetzung 2) |
| Pokaltermin ohne Paarung | `PlayDate` setzte Energie und Anzeigereihen zurück | kein 0x36B5D, nur die Auslosung 0x3489D aus 0x34F62 (Tag 7 Nr 26873 ff.); Vereinsfelder 0x1F–0x25 und 0xA88D bleiben vom Ligaspiel (Fortsetzung 2) |

## Offene Abweichungen

Keine in FILE52 Tag 1–8. Zwischenstände der Fortsetzung 1 (gelöst, Zeilen oben):

- Tag 6, lrandom Zug 1.588 (0x08BBE): nach dem Gegentor mit zwei Strafen kam im Remake der Spieler von Platz 1 zurück.
- Tag 5 und 6, lrandom Zug 22.028 bzw. 22.979 (0x09FB9): Remake spielte nach dem Verlängerungstor weiter.
- Tag 6, rand Zug 1.466 (0x3ED20): Remake zog die Poolstatistik auch am K.-o.-Termin.

## Spielzähler und Tageszustand (Teil 3, #1293)

`emtool hok diff` des Remake-Tags (aus dem Original-Stand des Vortags, `verlauf-tag` + `hok export`) gegen `TAGnn.HOK`; davon
abgezogen die Rundreise desselben Ausgangsstands (`EM_VERLAUF_OHNE_TAG=1` + `hok export` gegen den Vortag, gleiches Feld mit gleichem
Wert). Stand Fortsetzung 2 (16.12.2026):

- Spielerpool: Spiele, Tore, Vorlagen und Torhüterminuten an allen acht Tagen gleich (Fortsetzung 1: nur an Ligaterminen).
- Behoben (Fortsetzung 2): Kondition, Technik und Halbbytes +0x19 des Managerkaders (Training mit Tendenzwert), Aufstellung
  Tag 2, 3, 6, Energie +0x1B und Vereinsfelder 0x1F–0x25 nach dem K.-o.-Termin (Tag 5/6) und nach dem leeren Pokaltermin (Tag 7),
  0xA88D (Tag 7).
- Stand Spur `hok-tore` (PR #1324, 16.12.2026): `emtool hok diff` an allen acht Tagen „Keine Abweichung“, ebenso die Rundreise
  jedes Ausgangsstands; Zugfolge rand/lrandom an allen acht Tagen gleich dem Mitschnitt. Behoben:
  - Kaderplätze Satz 4 (Markt) +0x1C–0x27: 0x42CB1 leert den Platz eines Poolangebots und kopiert nur +0x03/+0x06; die
    Vereinszähler bleiben 0 (`OriginalExport.Squads.cs`).
  - Satz 1 Platz 18/24 und Pool 0 +0x1B (Tag 3): 0x541D9 schreibt Tore des Vereinssatzes 0 (EISBÄREN BERLIN) dem ersten freien
    Managersatz (Feld 965B + 0x14 = 0) gut, auf dem Platz des zuletzt gewählten Schützen [0xE2A7] (`MatchEngine.ScorerRegister.cs`).
  - Vereinssätze 52–63 +0x1C–0x1E: die Wanderung 0x9D1B zählt Sätze; die Länder stehen in der Folge des Spielstarts, nicht nach
    Index (`MatchEngine.DriftOrder`).
  - Tag 5, 0x32/0x33 des Managervereins: 0x54C9F zählt nach allen Spielen des Tages die Strafbank jedes Managervereins leer
    (Datei 0x550A0, `MatchEngine.PenaltyBoxDayEnd.cs`).
  - Tag 7, C313 +0x04: der Bandenwurf steht bei jeder Angebotsart (`FinanceSponsors.cs`).
- Beide Tore in derselben Verlängerungsminute: Ereignis und Schützenzähler des Heimtors bleiben wie im Original (0xA484 läuft für
  beide Seiten, nur 0x36AAA lässt das Heimtor im Endstand weg; `MatchEngine.Minutes.cs`).
- Offen (beleg-strittig, nicht im Verlauf FILE52): WM-Torhüterminuten und -Gegentore des Bundestrainers. Der WM-Lauf ruft 0x36B5D
  mit Ligamaske 0 (Datei 0x30F58–0x30F65), 0x874D läuft nur im Ligateil (Datei 0x37F8B), 0xA3F7 nur bei Code 7 – danach zählte
  das Original keine; `NationalCountersTests.WorldCup_CreditsTheNationalLineup` (A412) verlangt sie. Umstellung bricht dazu drei
  weitere fremde Tests über geänderten Zufall; Entscheidung offen.
