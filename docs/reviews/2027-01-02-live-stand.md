# Erstreview `live-stand` (#1627): Spielstand und Tafel erst nach der Meldung

Claude Code (Opus 5.6), frische Sitzung ohne Implementierungskontext, unbeaufsichtigt, 02.01.2027.
Head `69949d70a1ed6fcde928856751aad24832e57f35`, Base `89eed81a1309fc27fa24a0dff0bc15f8f512242d` (Merge-Basis mit `main`), eigener Checkout, Arbeitsbaum sauber.

## 1. Merge-Empfehlung: **ja** für diesen Head

O10-1 und O9-1 sind behoben, und zwar an den Stellen, an denen em.exe die Tafel zeichnet. In keinem geprüften Ablauf stand ein Tor zu früh oder dauerhaft falsch im Kopf.
Spielverlauf, gespeicherter Stand, beide Zufallszustände, Bilderzahl und Meldungen sind gleich der Base. Kein P0, P1 oder P2, zwei P3.

**Zu entscheiden (Leitstelle):** O12-1 sollte laut PR-Kommentar von 07:00 Uhr UTC hier mitbehoben werden. Die Spur hat es nicht getan und als offen gemeldet
(`ScreenTransition.cs`, außerhalb der Dateigrenzen). Der Fehler steht auch auf der Base. Die Empfehlung gilt nur für O10-1 und O9-1.

## 2. Befunde

### P3-1 Stumme Chance auf leerem Kaderplatz: Tafel und Uhr wechseln nicht
[`LiveBoard.cs`, `DrawAfterChance`](https://github.com/kaaasi/eishockey-manager-redone/blob/69949d70a1ed6fcde928856751aad24832e57f35/src/EishockeyManager.UI/Screens/Live/LiveBoard.cs),
[`LiveMatchScreen.cs` 794–797](https://github.com/kaaasi/eishockey-manager-redone/blob/69949d70a1ed6fcde928856751aad24832e57f35/src/EishockeyManager.UI/Screens/Live/LiveMatchScreen.cs#L794-L797).
`ScoreboardChance.Silent` steht für zwei Fälle, die das Original verschieden behandelt:

- niemand eingesetzt: 0x53C57 kehrt vorher zurück (Datei 0x53D87), nur 0xABAA zeichnet den Stand. So rechnet der PR, richtig.
- ein bis drei Eingesetzte, letzter Schützenplatz leer (`SilenceLastChance`): nur der Reporter entfällt (Datei 0x540F7 → 0x541A2), die Tafel der Reihe samt Uhr wird gezeichnet (Datei 0x541CB).

Der PR behandelt den zweiten Fall wie den ersten. Chancen, Tore je Drittel und Uhr folgen dann erst mit der nächsten Tafel, spätestens am Ende der Minute; der Stand selbst stimmt.
Sichtbar nur, wenn in derselben Minute noch eine Meldung folgt. Für die Uhr ist das neu: Die Base stellte sie nach jeder Chance.

- **Beleg Original:** `tafel.py`, Funktion `shot(0, True, 0)`, mit 2 Eingesetzten und 0xFF auf dem Platz `[0xE2A7]`: `Tafel 0x52BD6(0x5); Stand 2:2; Stand 2:2`, gezeichnet
  Lampen, Energie, Uhr, Balken, Zahlen. Mit 0 Eingesetzten: nur `Stand 2:2`.
- **Beleg Remake:** Aufbau wie `LiveTastenUiTests.ThreeDressed_ReporterNamesLastChosenPlaces(29, 14)`, Startwerte 5–8; während der folgenden Meldung derselben Minute
  gezeichnete gegen gezählte Chancen: 7 von 7 falsch, z. B. Startwert 7, Minute 22: gezeichnet 0, gezählt 1, Uhr 21.
- **Vorschlag:** die beiden Fälle unterscheiden; nur „niemand eingesetzt“ lässt Tafel und Uhr stehen.

### P3-2 Drei Stellen ohne Test
Diese Rückmutationen lassen `LiveStandUiTests`, `LiveTastenUiTests`, `PenaltyDarstellung0UiTests` und die `InjuryLineupUiTests` grün (37 Fälle):

- `LiveBoards.Reported` ohne Wirkung: Nach einer Torszene fehlten bei den Paarungen davor Strafen, Energie und Balken dieser Minute.
- `RebuildAfterIntervention` ohne den Zweig `atInjury`: Aufbau nach der Aufstellung bei Verletzung.
- `DrawAfterChance` mit `silent` wie eine gemeldete Chance (siehe P3-1).

Der Code ist an der ersten Stelle richtig: Eigene Probe mit drei Managern in Darstellung 1, erstes Bild nach jeder Szene: 343-mal Paarung davor fertig gerechnet, 317-mal Paarung danach
unverändert, 0 falsch. Für die zweite Stelle gibt es nur den Lesebefund, keinen Fehler.

### Erwartet offen, bestätigt
**O12-1:** Ursache wie von der Spur vermutet, jetzt nachgestellt: `ScreenTransition.ForDesktop()` neben dem Ablauf mitgeführt, Darstellung 2, Stufe 40: nach 15 von 15 Szenen deckt das
Zwischenbild (150 ms) das stehende Eis ab. Das Original kehrt mit Modus 2 vor 0x0C5CE zurück (Datei 0x56E37–0x56E3F), es gibt dort also kein Zwischenbild. Nicht durch diesen PR entstanden.

## 3. Ausgeführte Prüfungen

### em.exe selbst nachgelesen (`disasm.py`, `tafel.py` ausgeführt)
| Punkt | Fundstelle | Ergebnis |
|---|---|---|
| Aufrufer der Tafel 0x52BD6 | 0x37A62 (0x3854A), 0x53C57 (0x541CB), 0x5353C (0x53BC0) | genau diese drei |
| Stand allein 0x51FEA | 0xA484 (0xABAA), 0x3901B (0x394E3) | bestätigt |
| Tor gezählt vor Szene und Meldung | 0xAB24/0xAB43 vor 0xAB90 | bestätigt |
| Ohne Szene | Reporter (0x54115), dann Tafel | Stand nach der Meldung |
| Mit Szene | 0x56EB4 baut nach der Szene alles neu auf, dann Reporter | Stand mit dem ersten Bild danach, vor der Meldung |
| Dauer-Eisfeld | 0x52BEB kehrt zurück; Kopfzeile 0x56DD9–0x56E11 | keine Tafel |
| Aufbau 0x5353C | 0x37A62, 0x3901B, 0x5434C, 0x567C8 | Drittelanfang, Penaltyschießen, Eingriff, Szene; Optionen in 0x37A62 |
| Einsatz, Angriff, Reihe | 0x38D96 schreibt nur Felder | zeichnet nichts; nur Lampe (10 \| 228) sofort (0x38DEB) |
| Strafe | 0x35C73 ruft nur den Reporter | Tafel erst am Ende der Minute |
| Drittelpause | 0x37A86 vor 0x37B42 | Energie vor dem Aufbau |
| Beide treffen in derselben Minute der Verlängerung | 0xAB43 je Tor, 0x36AAA danach | Kopie zählt beide bis zum Ende der Minute, wie das Original |

Die Messung „Auftrag Optiplex 12“ (#1588, Konto `kaaasi`) passt in allen drei Darstellungen dazu. Verlängerung und Penaltyschießen kamen dort nicht vor; belegt sind sie nur durch em.exe.

### Kein falscher Stand
Probe mit Zufallseingaben (Regler, Reihen, Aufstellung, Taktik, Leertaste, Lampe, Enter, Wiederholung „r“): 36 Abläufe (Darstellung 0/1/2 × Stufe 0/50/70 × Startwert 5/11 × 1 oder 3 Manager),
je Ablauf 14 Aufrufe des Hauptmenüs. In jedem Bild der Darstellungen 0 und 1 gilt: gezeichnete Tore = fertig gemeldete Tore, nach einer Torszene zusätzlich deren Tor; am Ende der Minute = Spielstand.
Kein Verstoß. Erlaubt war je Reihe ein einzelnes Bild Abstand am Ende einer Meldung. Meine erste Fassung der Regel meldete Verstöße in sechs Abläufen der Darstellung 1: Sie zählte
Szenen und Meldungen falsch zusammen, wenn die Lampe Torszenen mitten im Spiel abschaltet. Mit berichtigter Regel liefen die 12 Abläufe der Darstellung 1 erneut, ohne Verstoß.
Nicht einzeln hergestellt: Eingriffe während der Verlängerung.

### Gleichheit mit der Base
Dieselben 36 Abläufe mit denselben Eingaben auf Base und Head: 504 Vergleichspunkte, 317 Live-Bildschirme. SHA-256 des gespeicherten Stands, `rand`, `lrandom`, Zahl der Bilder, Folge der
Meldungen, Zahl der Szenen, Eingriffe und ausgelassenen Minuten: **alle gleich**. Damit ist auch die Dauer je geprüfter Stufe (0, 50, 70) unverändert. In `src/` ändert der PR nur `Screens/Live/`.

### `tools/pruefen.sh`, alle drei Läufe
| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 6983 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 4148 | 0 | 1294 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 4149 | 2834 | 0 |

Ergebnis des Skripts: bestanden (Commit = Head, SDK 10.0.402).

`python3 tools/reverse-engineering/markerliste.py`: Rückgabe 0. `tools/kommentarpruefung.py`: Rückgabe 0. CI auf dem Head: `build` grün.

### Gegenproben (Mutation in eigenem Arbeitsbaum)
| Mutation | rot |
|---|---:|
| Tafel wieder aus dem laufenden Spielstand | 13 |
| keine Tafel nach der Chance | 2 |
| kein Neuaufbau nach der Szene | 2 |
| Endstand nach Enter fehlt | 2 |
| Energie ohne Drittelpause | 1 |
| Aufbau nach Eingriff zeigt alles | 1 |
| Gegentor ohne Feldspieler / falsches Drittel | 1 / 1 |
| Optionen ohne Aufbau | 1 |
| Ende der Minute mit späteren Klicks | 1 |
| Tafel der Chance mit dem Stand der ganzen Minute | 3 |
| Penaltyschießen ohne Aufbau | 0 (wirkungsgleich: das Ende der Minute 70 hat schon gezeichnet) |
| drei weitere | 0, siehe P3-2 |

`Score_PermanentRink_ChangesAtEndOfScene` prüft unverändertes Verhalten und war schon vorher grün; das sagt auch der PR.

### Akzeptierte `[APPROX]`
- **A1437** (Feldspieler nach Gegentor in Unterzahl, höchstens um eins bis zum Ende der Minute): genau nur mit Änderung im Spielkern.
- **A1438** (Aufstellung oder Taktik während der Meldungen zeigt eigene Werte sofort): Tore und Chancen warten weiter. Probe mit einem Klick auf das Wappen in der ersten Meldung jeder Minute,
  24 Spiele: keine unmögliche Spielerzahl.

### Annahmen
Kein Lauf im Fenster unter Windows; die Windows-Probe steht laut Übergabe noch aus. Die Zeiten des Originals stammen aus #1588 und sind nicht selbst gemessen.
