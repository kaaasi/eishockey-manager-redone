# Zugfolge eines Tages: Remake gegen Mitschnitt FILE52 (Spur `spiel-zuege`)

Vergleich der Zugfolge des Remakes mit den Mitschnitten des Originals aus der Spur `dosbox-debug` (Referenz-Repo
`original/spielstaende/verlauf/file52/mitschnitt/tagNN/zuege-original.tsv.gz`, Bericht [dosbox-debug.md](dosbox-debug.md)).

Stand: Branch `paket/spiel-zuege` (PR #1314), Lauf vom 15.12.2026.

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
| 5 | Zug 907, 0x3ED20 | Zug 22.028, 0x09FB9 | Zug 907, 0x3ED20 | Zug 22.028, 0x09FB9 |
| 6 | Zug 4, 0x3F408 | Zug 294 | Zug 819, 0x38CAD | Zug 1.588, 0x08BBE |
| 7 | Zug 1.149, 0x579B2 | gleich | **gleich (1.868)** | **gleich (25.505)** |
| 8 | Zug 454, 0x3883D | gleich | **gleich (1.458)** | **gleich (25.985)** |

Tage 1, 2, 3, 4, 7 und 8: beide Ströme samt Ergebnissen gleich (Spieltag, Tagesabschluss, Wanderung, Takt, Jugend, Hauptmenü).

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

## Offene Abweichungen (Fortsetzung)

- **Tag 5 (DEB-Pokal):** lrandom ab Zug 22.028: Original `lrandom(0, 7)` an 0x09FB9, Remake `lrandom(0, 12)`; rand ab Zug 907:
  Remake zieht in der Minutenschleife weiter (`rand(0, 1)`), das Original ist schon im Tagesabschluss – Pokalspiel endet im Remake
  später bzw. anders (Verlängerung/Penaltyschießen prüfen).
- **Tag 6:** lrandom ab Zug 1.588 in der Energie 0x87F7 der Managerpaarung: Original drei Würfe 0x08BBE (Reihe nicht auf dem Eis,
  Energie < 90) vor dem ersten Spieler auf dem Eis, Remake einer – Energie bzw. Einsatz der Kaderplätze nach dem Laden von TAG05
  prüfen (`MatchEngine.PreparedPlayerEnergy`, Belastung).
