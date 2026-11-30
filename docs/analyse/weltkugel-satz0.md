# Spur `weltkugel-satz0` – Kader und Konto von Satz 0 im Modus „nur Weltkugel“ (Runde 28)

PR #1095. Teil 1 (A411, #1085) und Teil 2 (A408, #1084) stehen in der PR-Beschreibung; hier die Auswertung von Teil 3 (A671).

## A671: Konto nach einem Jahr (FILE92 → FILE93)

Aufnahme (Referenz-PR #43): FILE92A neues Spiel Modus 1, Start-Liga Oberliga, SC PREUSSEN BERLIN; FILE92 = FILE92A mit
Managersatz 33 auf Oberliga-Platz 12 (`emtool hok patch … ligaplaetze=…`); FILE93 = FILE92 vom Nutzer bis 14.04.1995 gespielt.

### Nachrechnung des Originals

```
python3 -I tools/reverse-engineering/abgleich/a671_konto.py
```

```
FILE vorher: FILE92.HOK, Konto 1500000 Drittel = 500000 DM, Level 3, Kostenstufe 2, Managersatz 33
Platzliste Oberliga 0x5CCB+24: [32, 27, 25, 24, 29, 28, 31, 34, 30, 35, 26, 33] -> Managersatz auf Platz 12
29. April: Letzter/Vorletzter -> Konto gesetzt: 1200000 Drittel
Tabellen em.exe: Unterhalt DGROUP 0x94 [24000, 7500, 33000, 3000, 4800, 9000, 15000, 15000, 7500], Ligawert DGROUP 0x52C2 [2400, 1800, 990]
Monat (Drittel): Gehälter 59400 + Versicherung 0 (20 Spieler), Grundausgaben 90200, Stadion 69600 (Stufen [0, 0, 0, 0, 2, 0, 0, 0, 0], Sitz 2000, Steh 2500), Grundeinnahmen −8600 (5 · 20 · Σ[21, 21, 21, 23] nach der Wanderung, Satz 27)
4 Monatsabschlüsse (Mai–August): 1200000 − 4 · 210600 = 357600 Drittel = 119200 DM
FILE nachher: FILE93.HOK, Konto 357600 Drittel = 119200 DM -> gleich
Gegenprobe ohne Setzen am 29. April: 657600 Drittel = 219200 DM (ungleich)
```

Ergebnis: Das Original setzt das Konto im Modus 1 am 29. April auf 400.000 DM (Datei 0x562C1–0x56334, keine Modusprüfung) und
lässt den Managerverein durch den Doppeltausch in der Oberliga (FILE93: Managersatz wieder Platz 12, EC BAD TÖLZ von Platz 11
geht, REV BREMERHAVEN rückt nach). Danach bucht es genau vier Monatsabschlüsse (Ende Mai bis Ende August in der Sommerpause; die
WM-Schleife endet am 29. April, der Sprung zum 14. April rechnet nichts). Keine Zinsen, keine Werbung, Trainingskosten 0.

### Abweichungen des Remakes (vorher: 251.468 DM)

1. **Startordnung (400.000 DM nicht gesetzt).** Die Platzliste 0x5CCB steht beim Spielstart in Vereinsreihenfolge; die Mischung
   0x43A17 behält die Vereine der Liste, der Platztausch des Managervereins (Datei 0x29CF2, 0x36169 mit Schalter 0x80) lässt sie
   stehen – der gewählte Verein übernimmt den Tabellenplatz des Verdrängten. Beleg FILE92A: Oberliga in Vereinsreihenfolge mit
   PREUSSEN auf Platz 11 (Platz von Index 34), Bundesliga `2, 34, 0, 3 …`. Das Remake sortierte PREUSSEN nach seinem Index auf
   Platz 1. Ohne Ligaspiele (Modus 1) ist diese Liste die Abschlusstabelle der Oberliga-Prüfung.
   Umsetzung: `GameState.WorldOnlyStartTable` (`SeasonFlow.Oberliga.cs`), genutzt von `FinalTables` (`SeasonFlow.cs`) im Modus 1
   ohne Vorsaison. `[APPROX]`: Paare aus der Liga der Vereine abgeleitet (wie `OutsidePlaces`); Tausche innerhalb einer Liga und
   gepatchte Platzlisten eines Imports sieht sie nicht (FILE92: Platz 11 statt 12 – beide lösen A671 aus).
2. **Grundeinnahmen.** 0x3E657 liest Kondition und Technik 0x18–0x1B des Vereinssatzes ohne Modusprüfung (FILE92 Satz 33:
   28/28/28/28, nach der Wanderung FILE93 21/21/21/23). Der Import ließ die Teamwerte des Managervereins im Modus 1 leer (#747),
   die Grundeinnahmen rechneten mit der Datenbankstärke (Σ 328 statt 112). Umsetzung: `OriginalImport.cs` übernimmt sie (die
   Werte des Nachspielens 0x26/0x2C/0x2E/0x30 weiter nicht, #747). Neue Spiele hatten sie schon (Lader, `SwapStartSlot`).

Nach der Umsetzung (`WeltkugelSatz0KontoTests.File92To93_WorldOnly_AccountLikeOriginal`, Saaten 1, 2, 3, 77): Konto gesetzt,
Verein bleibt, Gehälter −79.200 DM und Unterhalt −213.064 DM wie im Original (4 · 159.800 Drittel, je Monat abgeschnitten),
Grundeinnahmen nach der eigenen Wanderung (Zufall); Saat 1: 121.600 DM gegen 119.200 DM.

### Offen (nicht Teil dieser Spur)

- `LeagueTable.StartOrder` (`Season.cs`, fremd) setzt den getauschten Managerverein in allen Modi nach seinem Index; wirkt dort
  nur bei vollem Gleichstand (Anzeige vor dem ersten Spieltag, Gleichstand am Saisonende). → P3 an `pruefung-karte`.
- Kommentare zu #747 in `MatchEngine.TeamValues.cs` (`Club.TeamValues` „null … nach dem HOK-Import“, Ausnahme in
  `EnsureTeamValues`) sind für Importe überholt (fremde Datei).
- `analyse/hok-tabellen.md` „Vorlage A671“ (offen „nur die Pfeile“) ist durch diese Auswertung beantwortet.
- Pfeile (Statusbits 0x01/0x02 des Managersatzes) im Modus 1: Das Remake zeigt im Modus 1 kein Saisonende-Fenster des Vereins
  und führt keine Ereignisse; an FILE93 nicht geprüft.
