# A1050 – Kaderlauf beim Saisonwechsel zwischen Vertragsablauf und Poolschleife (Runde 29, R29-E4 = B)

Bearbeiter: Claude Code (Opus 5.5), PR #1166, Base `main` `a94c3b4`. Hintergrund: #1134 (PR #1142,
`docs/reviews/2026-12-02-saisonende.md`, akzeptiertes `[APPROX]` „Reihenfolge Kaderlauf/Poolschleife“), Zeile A1050 in
`docs/analyse/restliste-v1-klassen.csv` (Branch `paket/pruefung-karte`, PR #1165: Klasse D).

**Ergebnis: Klasse V, umgesetzt** (vier Abweichungen A1050-1 … A1050-4, unten). Was das Remake darüber hinaus zwischen
Vertragsablauf und Poolschleife rechnet (Computerkader auffüllen, Vertragslose begrenzen, Lücken der Aufstellung der
Computervereine füllen), hat im Original kein Gegenstück und läuft mit eigenem Zufallsstrom – **E**. Liste, Gebote und
Aufstellungen der Manager folgen dem Original – **X**. Die Markerzeile A1050 entfällt (Klassenliste: X, umgesetzt); der Rest
steht als A1051 (E) im Kopf von `GameState.ResolveRenewals` (`Transfer.SeasonEnd.cs`), dazu A1052 (K, Datumswurf der Meldung
der Sportinvaliden; Text Art 6 wie im Original, #1175) und A1053 (E, Rückfall ohne Poolplatz). Der erzeugte Block in `restliste-v1.md` ist nicht neu geschrieben
(Generatorlauf der Spur `pruefung-karte`); `markerliste.py` meldet keine unklassifizierte Stelle.

## Nachbildung

`python3 -I tools/reverse-engineering/abgleich/a1050_kaderlauf.py [~/referenz/original/gamedata/em.exe]` spielt die beiden
Poolschleifen des Saisonendes 0x26F20 aus den Bytes von em.exe nach (Interpreter `abweichungen/emu16.py`), je Managerzug
(DGROUP 0xA70E = 0, 1; 0x386 = 2) von Datei 0x2742E bis 0x279ED. Aufbau: Pooltabelle (far DGROUP 0x8253), Kaderplätze in DGROUP
0x5DC3 + Satz · 0x618 + Platz · 0x34 mit +0x0F = Poolindex, Satz 4 = Transferliste:

| Pool | Satz | Besitzer +0x1A | Kaderplatz | Fall |
|---:|---:|---:|---|---|
| 10 | 0 | 0 | Laufzeit 2 | bleibt |
| 11 | 0 | 0 | Laufzeit 1, +0x18 = 0x80 | Vertragsende mit angekündigtem Ruhestand |
| 12 | 0 | 0 | Laufzeit 3, +0x0D = 0xFF, +0x30 = 100 | Sportinvalide mit Versicherung |
| 13 | 1 | 1 | Laufzeit 1 | Vertragsende (Verhandlung später) |
| 14 | 4 | 0 | Laufzeit 2 | eigener Spieler auf der Liste |
| 15 | 1 | 0 | Laufzeit 1 | von Manager 0 an Manager 1 verliehen |
| 16 | 4 | 4 | Laufzeit 1 | Markt-Platz |
| 17 | – | 6 | – | frei, Alter 45 |

Gehakt: 0x4C6B6 (Kaderplatz zum Poolplatz in Satz 0/1/4), 0x425B6 (Platz frei, folgende rücken auf), 0x42CB1 (neuer Platz),
0x105C4 (Kopie), 0x021CA (Langmultiplikation), Zufall 0x0C037 (random(37, 42) → 42, sonst Untergrenze); Meldungen 0x06CDF,
0x4B270, 0x4B2F6 nur protokolliert (deren Zufall, etwa random(0, 3) in Datei 0x4B33E, läuft deshalb nicht). Ausgabe (gekürzt
um die Würfe der freien Plätze mit Alter 20, je einer):

```
0x2742e              --- Zug Manager 0 (DGROUP 0xA70E = 0) ---
0x2758b  Schleife 1  0x42CB1 neuer Kaderplatz: Satz 0 Platz 3 (Pool 14)
0x275d2  Schleife 1  0x105C4 Kopie 0x34 Byte (Rückkehr zum Besitzer)
0x27628  Schleife 1  0x425B6 Kaderplatz frei: Satz 4 Platz 0 (Pool 14)
0x2758b  Schleife 1  0x42CB1 neuer Kaderplatz: Satz 0 Platz 4 (Pool 15)
0x275d2  Schleife 1  0x105C4 Kopie 0x34 Byte (Rückkehr zum Besitzer)
0x27628  Schleife 1  0x425B6 Kaderplatz frei: Satz 1 Platz 1 (Pool 15)
0x2768e  Schleife 1  0x06CDF Meldung
0x27897  Schleife 2  random(37, 42) Pool 10 (Kaderplatz Satz 0)
0x27897  Schleife 2  random(37, 42) Pool 11 (Kaderplatz Satz 0)
0x2790b  Schleife 2  0x4B2F6 Nachricht Art 3 Pool 11
0x2791b  Schleife 2  0x4B270
0x2792c  Schleife 2  0x425B6 Kaderplatz frei: Satz 0 Platz 1 (Pool 11)
0x2794f  Schleife 2  random(18, 25)
0x27972  Schleife 2  random(40, 92)
0x27985  Schleife 2  random(35, 45)
0x279bf  Schleife 2  random(35, 45)
0x2790b  Schleife 2  0x4B2F6 Nachricht Art 2 Pool 12
0x2791b  Schleife 2  0x4B270
0x2792c  Schleife 2  0x425B6 Kaderplatz frei: Satz 0 Platz 1 (Pool 12)
0x2794f  Schleife 2  random(18, 25)
0x27972  Schleife 2  random(40, 92)
0x27985  Schleife 2  random(35, 45)
0x279bf  Schleife 2  random(35, 45)
0x27897  Schleife 2  random(37, 42) Pool 14 (Kaderplatz Satz 0)
0x27897  Schleife 2  random(37, 42) Pool 15 (Kaderplatz Satz 0)
0x27897  Schleife 2  random(37, 42) Pool 17
0x2794f  Schleife 2  random(18, 25)
0x27972  Schleife 2  random(40, 92)
0x27985  Schleife 2  random(35, 45)
0x279bf  Schleife 2  random(35, 45)
0x2742e              --- Zug Manager 1 (DGROUP 0xA70E = 1) ---
0x27897  Schleife 2  random(37, 42) Pool 11
0x27897  Schleife 2  random(37, 42) Pool 12
0x27897  Schleife 2  random(37, 42) Pool 13 (Kaderplatz Satz 1)
0x27897  Schleife 2  random(37, 42) Pool 17

Satz 0 danach: Pool 10 Laufzeit 1 +0x18 0x00; Pool 14 Laufzeit 1 +0x18 0x00; Pool 15 Laufzeit 0 +0x18 0x00
Satz 1 danach: Pool 13 Laufzeit 0 +0x18 0x00
Satz 4 danach: Pool 16 Laufzeit 0 +0x18 0x00
Pool 11: Alter 18, Besitzer 6
Pool 12: Alter 18, Besitzer 6
Pool 17: Alter 18, Besitzer 6
Konto Manager 0 (DGROUP 0x97ea/0x97ec): 0x1770 0x0000
Zug 0: 196 Würfe random(37, 42), davon für Pool mit Kaderplatz des Managers am Zug: 10, 11, 14, 15
Zug 1: 195 Würfe random(37, 42), davon für Pool mit Kaderplatz des Managers am Zug: 13
```

## Aufrufreihenfolge in 0x26F20 (Datei)

1. Managerschleife (Kopf 0x26FB0, Ende 0x279ED–0x279FA, bis DGROUP 0x386): Prämien und Meldungen des Managers am Zug.
2. **Schleife 1** (0x2743B–0x27674) über die Poolplätze 1–199, Rumpf nur im Zug von Manager 0 (0x2748E): Alter +1
   (0x274A7), offene Meldung des Platzes weg (Pool +0x1E ≠ 0 → 0x4B270, 0x274D6); mit Kaderplatz (beliebiger Satz, 0x4C6B6):
   Angebotsbits +0x09 &= 0x3F (0x274EB), Laufzeit − 1 (0x27500), steht der Kaderplatz nicht im Satz des Besitzers: Besitzer
   < 4 → neuer Kaderplatz beim Besitzer (0x2758B) mit Kopie (0x275D2), sonst Besitzer 6 (0x275FF); alter Platz frei (0x27628).
   Danach Meldung 0x06CDF, wenn ein Kaderplatz des Managers am Zug Laufzeit 0 mit Ruhestand oder +0x0D = 0xFF hat.
3. **Schleife 2** (0x2769E–0x279EA) über die Poolplätze 1–199 in jedem Zug: Kaderplatz in einem anderen Satz als dem des
   Managers am Zug (auch Satz 4) → nichts; Kaderplatz des Managers am Zug mit +0x0D = 0xFF → Sportinvalide (Nachricht Art 2
   mit Leistung +0x30 · 60 bzw. Art 6, 0x27735–0x27877); sonst Wurf random(37, 42) (0x27897): ohne Kaderplatz Neuanlage bei
   Alter > Wurf, mit Kaderplatz Laufbahnende nur bei Laufzeit 0 und +0x18 & 0x80 (0x278AB–0x278C2, Nachricht Art 3). Wer geht:
   Kaderplatz frei (0x2792C), Besitzer 6 (0x27942), Neuanlage (0x27947–0x279D6). Im letzten Zug Statistik +0x1B/+0x1C/+0x1F
   = 0 (0x276AD–0x276E7).
4. Nach der Managerschleife: Saisonzähler der Kaderplätze 0 (0x27A0C–0x27AA8), Verhandlungen (ab 0x27B64), dann nach 0x26F20
   die neuen Namen (0x56467/0x56470) und die Poolumverteilung (0x07C7E).

Nebenbefund (nicht umgesetzt, kein Fall im Remake bekannt): Bei der Rückkehr zu einem anderen Manager als Manager 0 schreiben
0x2764B/0x27665 +0x0C = 0 und +0x18 &= 0x7F in Satz [bp−0xC] (= 0, Manager am Zug) statt in den Satz des Besitzers – ein
erster Aufbau mit Pool 15 von Manager 1 an Manager 0 löschte so das Ruhestandsbit von Pool 11 (Satz 0 Platz 1).

## Vergleich mit dem Remake (vorher)

| Schritt im Remake (`StartSquadSeason`, `TransferMarket.StartSeason`) | Original | Klasse |
|---|---|---|
| Liste zurück (`ReturnListedPlayers`, im Saisonhaken vor dem Kaderlauf), Altern, Laufzeit − 1, Leihen zurück | Schleife 1 | X |
| Gebote gelöscht (`_bids`, vor der Poolschleife) | Schleife 1, +0x09 Bit 0x80 | X |
| unaufgefordertes Angebot (+0x09 Bit 0x40) blieb stehen | Schleife 1 löscht es (0x274EB) | **V (A1050-4)** |
| offene Meldungen zu Spielern (Pool +0x1E) | Schleife 1 löscht sie für jeden Platz (0x274D6) | X: das Remake löscht die Meldung des Angebots mit; andere Meldungen zu Spielern räumt der Tageslauf nach (`FinanceInbox.cs`) |
| Laufbahnende bei Vertragsende im Kaderlauf; Platz wurde mit den Werten des Alten umbenannt (Alter + 2) | Schleife 2 im Zug des Managers, Neuanlage | **V (A1050-1)** |
| Sportinvalide blieben im Kader (Leistung · 60 nirgends gerufen) | Schleife 2: Leistung, frei, Neuanlage | **V (A1050-2)** |
| kein Wurf random(37, 42) für Plätze mit Kaderplatz | ein Wurf je Kaderplatz im Zug des Managers | **V (A1050-3)** |
| Kader-KI der Computervereine (Verlängern, Laufbahnende, Auffüllen), Vertragslose begrenzen, `CleanLineups` (Computervereine füllen Lücken) | kein Gegenstück (keine Kaderplätze) | E |
| `CleanLineups` der Managervereine (nur Entfernen) | Freigabe entfernt den Platz samt Aufstellung | X |
| Verhandlungen nach der Poolschleife (#1134), Namen, Umverteilung | 4. | X |

## Umsetzung

**Stand Runde 34 (`saisonschleife`, #1379):** Das Remake rechnet die Schleifen jetzt am 29. April in `FinishSeason` je Manager
wie 0x26F20: Prämien und Jugend des Managers, im Zug von Manager 0 die Schleife 1 (`GameState.EndSquadSeason`), dann Schleife 2
(`TransferMarket.RunPoolTurn`). Die Jugend späterer Manager altert deshalb im ersten Jahr nicht und verliert kein Vertragsjahr.
Verhandlungen, neue Namen (`Transfer.PoolNames.cs`), Sommerpause, Auslosungen, Umverteilung und Werbung folgen in dieser Folge
(`StartNextSeasonWithRenewals`, `CompleteSeasonStart`). Nachbildung mit dem Mitschnitt FILE84 Tag 1:
`tools/reverse-engineering/abgleich/r34_saisonschleife.py` (346 Züge Nr 5964–6309, 0 verschieden). Die Methodennamen unten sind
die der Runde 29.

- `Player.Contract.cs` (`StartSquadSeason`): Laufzeit 0 mit angekündigtem Ruhestand bleibt bis zur Poolschleife im Kader
  (keine Verhandlung); Angebot des Kaderplatzes und seine Meldung weg (A1050-4). Rückfall ohne Poolplatz
  `RetireRemainingAtContractEnd` (`[APPROX]`).
- `Transfer.Squads.cs`: `RenewAgedPoolPlayer(slot, turn)` mit Weg „Kaderplatz“; `RunSquadPlace` (A1050-1 … 3).
- `Transfer.Pool.cs` (`StartPoolSeason`): Managerzug an die Schleife übergeben.
- `Transfer.SeasonEnd.cs`: Kopfkommentar, A1050-Marker ersetzt.

`[APPROX]`: Datumswurf random(0, 3) von 0x4B2F6 entfällt wie bei allen Meldungen des Remakes. Text der Nachricht Art 6
(Sportinvalide ohne Versicherung) wie im Original: „NAME ist Sportinvalide.“ / „Er verläßt Ihre Mannschaft endgültig.“ (em.exe
Meldungstexte ab Datei 0x19500, Eintrag 53 + 6; R1173 P2-1, #1175). Ausgeschiedene Manager (nur ältere Spielstände): Laufbahnende
bei Vertragsende im Rückfall `RetireRemainingAtContractEnd`, da die Managerschleife bis [0x386] auch Entlassene umfasst
(R1173 P3-1).

Tests: `A1050KaderlaufTests` (vorher rot: Alter 36 statt 18–25; Invalide im Kader; 0 statt 1 Wurf; Angebot nicht null; Fixlauf:
Text Art 6 ohne Versicherung, ausgeschiedener Manager),
Mehrsaisonprobe über vier Wechsel mit passivem (Verein 5) und aktivem Manager (Verein 6).
