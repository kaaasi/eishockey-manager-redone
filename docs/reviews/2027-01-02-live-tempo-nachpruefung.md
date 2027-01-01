# Nachprüfung Spur `live-tempo` (#1623)

Agent **Claude Code (Modell laut Auftrag Claude Opus 5.6)** · 02.01.2027 · frische Sitzung ohne Implementierungskontext

Base `3c9a1c638f414cf4775b32251477d84131589218` · Head `a816fa7ce78b21b92d6d4d95ab793d5fefa13fce` · bisher geprüfter Head
`c54063d5ae530aaf935e4f70c2cc72834b8afe01` ([Erstreview](2027-01-02-live-tempo.md)). Umfang: Delta, LT-1, LT-2 und die Vorgaben der Leitstelle im PR.

## 1. Merge-Empfehlung

**Ja für diesen Head.** LT-1 und LT-2 sind behoben. Spielverlauf, Spielstand und beide Zufallszustände sind gleich wie auf der Base und, wo ein Mitschnitt
vorliegt, gleich wie im Original. `git range-diff`: Die fünf geprüften Commits sind unverändert, neu ist nur `a816fa7c`. Seit der Base kam auf `main` nur
das Erstreview dazu (#1625), die Zusammenführung ist ohne Konflikt.

## 2. Befunde

Keine neuen. Stand der bisherigen:

- **LT-1 (P3): behoben.** Nach einer einzelnen Torszene zeigt schon das erste Bild die laufende Minute, ebenso nach den Optionen der Leertaste. Auf dem
  stehenden Eis (Modus 2) bleibt es richtigerweise ohne Neuaufbau.
- **LT-2 (P3): behoben.** Die Tests lesen die Minute aus den Bildpunkten. Alle fünf Rückmutationen des Erstreviews werden rot (Abschnitt 3).

**Hinweis, kein Befund:** Kein Test hält fest, dass die Uhr in der Pause **vor** der Torszene noch n − 1 zeigt. Setzt man sie in `GoalScene` schon davor auf die
laufende Minute, bleiben alle 58 Tests grün. Der Code ist dort richtig.

## 3. Ausgeführte Prüfungen

Checkout nachgewiesen (`git rev-parse HEAD` = Head, Arbeitsbaum leer). `tools/pruefen.sh --schnell`, Ergebnis bestanden:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 6965 | 0 | 0 |

`markerliste.py` und `zweige.py <em.exe> pruefen`: Rückgabe 0. CI-Build auf dem Head grün.

**em.exe, selbst gelesen und mit eigenen Skripten nachgebildet (`emu16.py`)**

- **Wer die Uhr zeichnet:** Aufrufer in der ganzen Datei gesucht. Uhr 0x51E90: 0x52C08, 0x53055, 0x37C56. Tafel 0x52BD6: 0x53BC0, 0x541CB und aus der
  Minutenschleife 0x3854A. Aufbau 0x5353C: 0x37B42, 0x37D54 (Optionen), 0x393F3, 0x39421 (Penaltyschießen), 0x543E6 (Eingriff), 0x56844, 0x56EB4 (Torszene). Das
  Remake zieht die Uhr an jeder Stelle nach, die auf seinem Live-Bildschirm vorkommt. 0x52C08 („Spiele laufen“) ist als offen eingetragen.
- **Optionen:** Minutenschleife 0x37A62 mit Leertaste in Minute 5: `Tafel(4), Pause 45, OPTIONEN, Aufbau(5), Pause 45, Rechnung 6, Tafel(6)`. Minute 5 wird
  nicht gerechnet, die Uhr steht nach dem Aufbau auf 5.
- **Eingriff:** 0x5434C in Minute 5: `Aufbau, Uhr 5`.
- **Torszene:** Ende von 0x567C8 ab 0x56E37 in den Minuten 17 und 20: Modus 0 `Aufbau, Uhr 17` bzw. `Uhr 20`; Modus 2 und 3 ohne Aufbau und Uhr.
- **Minute 20 und 40:** `Aufbau mit Uhr 20; Uhr 21; Pause 45; Rechnung; Tafel mit Uhr 21`, auf Stufe 70 ebenso ohne Pause. Bestätigt.
- **O8-1:** 0x52ACB springt ohne Namen (`[bp-0x38]` = 0) nach 0x52B23, also an der Ausgabe vorbei, aber vor die Pause. Nachbildung: Kasten leer und Pause 45
  bzw. 35, auf Stufe 60 bleibt der Ereignistext. Bestätigt.

**Gegen die Mitschnitte des Originals (FILE94)**

- `VerlaufFile94Tests` und die übrigen Verlaufstests: grün im Lauf oben. Sie rechnen ohne Bildschirm.
- Zusätzlich 20 Tage (1–5, 7, 14, 15, 18, 21, 24, 26, 29, 39, 41, 44, 54–57) **über die Oberfläche mit ganz gezeigtem Live-Spiel** aus dem Stand des Originals vom
  Vortag. Mit Stufe 70, wie aufgenommen, sind `rand` und `lrandom` an 20 von 20 Tagen gleich `zustand.txt`, auch an Tag 56 (Verlängerung bis 70 und
  Penaltyschießen) und 57 (Verlängerung).
- Mit Stufe 0 und 40 zieht das Zwinkern zusätzliche Zahlen, der Vergleich mit dem Mitschnitt ist dort nicht möglich; Base und Head sind auch dort gleich.

**Base gegen Head:** je Tag SHA-256 des Spielstands, `rand`, `lrandom`, dazu Meldungen, Torszenen, ausgefallene Minuten und Eingriffe je Spiel. Eingriffe an
derselben gerechneten Minute ausgelöst. **Kein Unterschied.**

| Lauf | Umfang |
|---|---|
| 10 Abläufe mit zwei Managern | alle acht Stufen, Darstellung 0, 1 und 2, 45 bis 320 Tage, zusammen 1030 Tage; acht davon mit Eingriffen: Leertaste, Lampe, Einsatz, Angriff, Aufstellung |
| 3 Abläufe mit Taktikwechsel | Stufe 0, 40, 70, zusammen 120 Tage; 119-mal hat der Klick in der Taktik den Wert nachweislich geändert |
| 18 Abläufe ab FILE94 Tag 15 und 56 | je 4 Tage, Darstellung 0 bis 2; mit Darstellung 0 und 1 auch Eingriffe und Taktikwechsel (Darstellung 2 lässt keine zu) |

Darin Verlängerungen und Penaltyschießen mit Darstellung 0, 1 und 2. Die Lücke des Erstreviews (Wirkung des Klicks in der Taktik nicht nachgewiesen) ist damit geschlossen.

**Dauer je Stufe** (Bilder zu 1/60 s, gezählt an den Bildpunkten der Uhr, ohne Minuten mit Ereignis) gegen „Auftrag Optiplex 8“ in #1588, Median in Sekunden:

| Stufe | Head | Original | Abstand | Zwinkern: Head | Original | Abstand |
|---:|---:|---:|---:|---:|---:|---:|
| 0 | 1,05 | 1,00 | +0,05 | 0,85 | 0,80 | +0,05 |
| 10 | 0,95 | 0,91 | +0,04 | 0,73 | 0,71 | +0,02 |
| 20 | 0,83 | 0,78 | +0,05 | 0,63 | 0,59 | +0,04 |
| 30 | 0,78 | 0,73 | +0,05 | 0,57 | 0,55 | +0,02 |
| 40 | 0,67 | 0,65 | +0,02 | 0,47 | 0,44 | +0,03 |
| 50 | 0,57 | 0,54 | +0,03 | 0,35 | 0,35 | 0,00 |
| 60 | 0,50 | 0,48 | +0,02 | 0,30 | 0,30 | 0,00 |
| 70 | 0,23 | 0,22 | +0,01 | – | – | – |
| Lampe | 0,23 | 0,23 | 0,00 | – | – | – |

Minute 20 steht auf jeder Stufe 0,30 s, Minute 40 bei 70 ebenso (auf den anderen Stufen fiel in der Messung ein Ereignis hinein). Ein Spiel bei 70 dauert 14,6 s (Vorgabe 14 bis 16 s). Der Aufschlag ist ein fester Wert, die
Reporter-Meldungen haben keinen.

**Gegenproben** (Mutation in einer Kopie, `dotnet test tests/EishockeyManager.UI.Tests -c Release --filter …`, unverändert alles grün):

| Mutation | rot |
|---|---:|
| `DisplayMinute` statt `ClockMinute` gezeichnet | 6 |
| Zeile für Torszene / Optionen / Eingriff / Chance einzeln entfernt | je 1, der passende Test |
| Optionen wie in `c54063d5` (Uhr erst nach der Rückkehr) | 1 |
| Alter Reporter der Base (O8-1) | 6 |
| Rechenzeit und Drittelwechsel auf ein Bild | 24 |
| Transfer-Bildschirm und Laden/Sichern der Base (O6-2) | 4 |

**Akzeptierte `[APPROX]`:** unverändert A1429 (fester Wert 0,235 s) und A1434 (Drittelwechsel 0,3 s ohne Überblendung). Das Delta bringt keine neuen.

**Annahmen, nicht geprüft:** Messwerte des Originals aus #1588 übernommen. Dieser Head lief nicht unter Windows; die Windows-Probe gilt für `c54063d5`. Dauer-Eisfeld und
Verlängerung sind am Original nicht gemessen. Dass Einsatz und Angriff am Minutenende zurückspringen (Windows-Probe), ist am Original nicht geprüft und nicht Teil des Deltas.
