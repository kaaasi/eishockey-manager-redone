# Nachprüfung PR #1589 – Spur `funde-mannschaft` (Runde 36, Welle 2)

Base `c113cea0bbd657fa8e4e769572a7dce00b2ae948` · Head `aca14cc2aa5524dc0a161e6d4e88bbd013b2b364` · zuvor geprüft `cf775303a9f618f45213ceb33af950cff4d62736`
(Base `556c670b`) · Review `2026-12-31-funde-mannschaft.md` · Auftrag: #1588, „Auftrag Prüflauf D“, unbeaufsichtigt.
Reviewer: Claude Code (Opus 5.6), Prüflauf D, ohne Mitarbeit am PR. Checkout nachgewiesen (`git rev-parse HEAD` = Head, `git status` leer).

## 1. Merge-Empfehlung: **ja**

Gilt für genau diesen Head. P2-1, P3-1, P3-2 und P3-3 sind behoben, die Umstellung 81 → 82 hält auch an Ständen, die ich mit dem Code der Base erzeugt
habe. Zwei neue P3, keiner hält den Merge auf. **Nicht geprüft:** der neue Head `9899f0b6` (Rebase durch Arbeitslauf A); den Vergleich macht die
Leitstelle. Für `aca14cc2` gibt es keinen CI-Lauf (0 Check-Runs, Konflikt mit `main`), die CI muss am neuen Head grün sein.

## 2. Befunde

P0, P1, P2: keine.

### Befunde des Erstreviews

| Befund | Stand | Beleg |
|---|---|---|
| P2-1 „SEMI“ nach Reiterklick überschreibt eigene Werte | behoben | 1.500 Zufallsabläufe gegen em.exe gleich (Abschnitt 3); die drei Abläufe des Reviews grün; ohne die Bedingung für Einsatz bzw. Angriff je 5 Tests rot |
| P3-1 gewählter Block im Spiel nur am Rechenschritt getestet | behoben | `Live.cs`, `National.cs`, `Intervention.cs`, `FollowTactics` (Einsatz, Angriff) einzeln zurückgeschaltet: jetzt alle fünf rot |
| P3-2 alter Stand spielt ohne Einsatz | behoben | Stände der Base, siehe Abschnitt 3; vier Rückschaltungen der Umrechnung rot, eine grün (P3-2 unten) |
| P3-3 Marken an den Zahlenpfeilen | behoben | `[ABWEICHUNG]` mit Fundstelle an `StepMinutes`, `StepEffort`, `StepAttack` |

### P3-1 (neu) – Ein Block mit Angriff 0 in allen Zeilen verliert ihn weiterhin

[`Squad.Tactics.cs` Z. 327–332](https://github.com/kaaasi/eishockey-manager-redone/blob/aca14cc2aa5524dc0a161e6d4e88bbd013b2b364/src/EishockeyManager.Core/Kader/Squad.Tactics.cs#L327-L332).
„Leer“ wird für Einsatz und Angriff getrennt entschieden. Beim Einsatz ist das begründet (sonst spielt das Team mit 0). Angriff 0 ist dagegen ein gültiger Wert: Hat
der Block einen eigenen Einsatz und stehen alle sechs Angriffswerte auf 0, ersetzt „SEMI“ nach dem Reiterklick sie durch die gezeigte Zeile.

- *Probe (Head 2 von 2 rot, Base 2 von 2 grün):* über `Actions.Squads` beide Modi „SEMI“, Reiter 2, Einsatz-Grundwert 50, alle Angriffswerte mit
  `StepAttack(…, −1)` auf 0; dann Reiter 1, Angriff „AUTOM.“ (Variante: „AUTOM.“, ein Spieltag, Reiter 1), Reiter 2, Angriff „SEMI“.
  Erwartet Angriff `0,0,0,0,0,0`, am Head **`0,4,5,6,7,4`**; wirksam bei „Unentschieden“ 6 statt 0.
- *Original:* 0x47F2B lässt die Nullen stehen. In 1.500 Abläufen mit solchen Blöcken weichen 71 ab.
- *Warum P3:* Betroffen ist nur ein Block mit sechs Nullen, und der PR nennt die Regel für leere Blöcke als `[ABWEICHUNG]`. Ihre Begründung („Einsatz 0“) trägt aber nur
  den Einsatz, und kein Test hält die Regel beim Angriff fest: ohne sie bleiben die Taktiktests grün.
- *Vorschlag:* „leer“ für den Block entscheiden (kein Einsatz **und** kein Angriff) oder die Regel nur auf den Einsatz anwenden; ein Test dazu.

### P3-2 (neu) – Zuordnung Manager → Verein in der Umstellung ist ungetestet

[`SaveGame.TacticsTab.cs` Z. 28](https://github.com/kaaasi/eishockey-manager-redone/blob/aca14cc2aa5524dc0a161e6d4e88bbd013b2b364/src/EishockeyManager.Session/Spielstand/SaveGame.TacticsTab.cs#L28):
Mit `managers[0]` statt `managers[turn]` bleiben alle `StufenTests` grün, weil `StandMitReiter2` beide Manager gleich belegt. Das Verhalten stimmt (eigene Stände mit
„leer/belegt“ und „belegt/leer“, Abschnitt 3). *Vorschlag:* in `Stufe81_LeererReiter_WirdReiter1` die beiden Manager verschieden belegen.

### Hinweise ohne Befund

- Weiter ohne Test, schon im Erstreview genannt (Verhalten dort bestätigt): `TrimEffort` und `OrderFormation` im Halt, `OrderFormation` nach Verletzung, `StoreShownLine` am
  Reiter. Einzeln zurückgeschaltet bleiben die 138 Tests aus `MannschaftFunde`, `Stufen`, `KatalogKader` und `AufstellungReste` grün.
- Umstellung nach der Entscheidung der Leitstelle: Ein **belegter** Reiter 2 bleibt gewählt, der Einsatz eines alten Stands springt dann von 80 auf 50. „Leer“ heißt alle
  sechs Einsatzwerte 0; hat Block 2 nur einen Zuschlag (Grundwert 0, „hoher Rückstand“ 5), bleibt er gewählt, und das Team spielt mit 0. Das ist sehr konstruiert.
- Ein Stand der Stufe 81 weiß nicht, ob unter „AUTOM.“ schon ein Reiter geklickt war (`_tabLoaded` = falsch). Das erste „SEMI“ übernimmt dort die gezeigte Zeile, bis ein
  Reiter geklickt wird. Aus der Datei lässt es sich nicht ableiten (gelesen, nicht geprobt).

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh --schnell` am Head, SDK 10.0.402, Ergebnis „bestanden“ (samt Kommentarprüfung):

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 6585 | 0 | 0 |

**Taktik gegen em.exe:** 4.500 Zufallsabläufe (je 2 bis 7 Schritte: Modus Einsatz/Angriff vor und zurück, Reiter 1–4, Verlassen und Öffnen; in 3.000 davon auch Spielvorbereitung und
Zahlenpfeil), das Original mit den Bytes von 0x47F2B (Aufbau aus `r36_funde_mannschaft.py`), das Remake mit den Methoden, die `SquadActions` ruft. Verglichen: eigene Werte aller vier Blöcke,
Modi, Reiter. Die Zeilen der Spielvorbereitung 0x8365 habe ich gesetzt, nicht ausgeführt; der Zahlenpfeil kam nur bei zweimal „SEMI“ vor (sonst bekannte Abweichung P3-3).

| Blöcke | Abläufe | abweichend |
|---|---:|---|
| alle belegt | 1.500 | **0** |
| zwei Blöcke mit Angriff 0 | 1.500 | 71, alle P3-1 (neu) |
| zwei Blöcke leer | 1.500 | 115, alle die `[ABWEICHUNG]` „leerer Block“ |

**Mischfälle über `Actions` (eigene Proben, alle grün):**

| Fall | Ergebnis |
|---|---|
| Alle Linienwechsel samt „2 Reihen“, dazu Minuten- und Einsatzpfeil, zwischen Reiter und „SEMI“ | eigene Werte bleiben |
| Zwei Manager nacheinander, beide mit Reiter 2 | beide Vereine unverändert |
| Bundestrainer, mit und ohne Freundschaftsspiel, Einsatz und Angriff | eigene Werte bleiben |
| Im Halt: Reiter 2 (und zurück), „SEMI“, verlassen | Werte bleiben, Einsatz sofort 55 bzw. 73 |

**Stände der Stufe 81:** 18 Stände mit dem Code der Base erzeugt und dort weitergespielt, dann am Head geladen, gespielt, gesichert und erneut geladen. Alle laden; das zweite Sichern
ist bytegleich, und der gesicherte Stand spielt mit demselben Einsatz.

| Stand (Block 1 = 80 + 10, Reiter 2) | Reiter danach | Einsatz an den Halten (Base → Head) |
|---|---|---|
| zwei Manager, „SEMI“, beide leer | 1, 1 | gleich (90, 80, 80, 80, 51 bei Verein 30) |
| „SEMI“, leer / belegt (50) und umgekehrt | nur der leere wird 1 | leer: wie Block 1; belegt: 80 → 50 |
| „AUTOM.“ und „MANUELL“, je vier Belegungen | ebenso | gleich |
| neues Spiel, „AUTOM.“, Reiter 3 | 1 | gleich |
| mitten im Spiel gesichert (Halt, wie der F12-Bericht) | leer 1, belegt 2 | leer: 55 am ersten Halt wie auf der Base, danach 80 bis 90, nie 0 |
| Bundestrainer, leer / belegt (40) | 1 / 2 | 90 → 90 / 90 → 40 |
| dritte Saison, Amt des Bundestrainers, alle Züge Reiter 3 | bei Managern und Bundestrainer bleibt nur der belegte | gleich |

- **Andere Stufen:** 65 und 80 werden wie vorgesehen abgelehnt („können nicht mehr geladen werden“), 83 als neuere Version. Die Dateien `stufe-81-*` sind unverändert.
- **Neue Stände:** `Stufe81_LeererReiter_WirdReiter1` sichert und lädt auch einen Stand der Stufe 82 mit leerem Reiter; der Reiter bleibt (grün).
- **Mehrsaisonprobe:** vier Saisonwechsel nach dem Laden zweier alter Stände, passiv und aktiv, danach Sichern und Laden: grün; dazu `Mehrsaison_PlanUndTaktikBleiben`.
- **Rückschaltproben:** 20 einzeln, 13 rot. Grün: Regel „leer“ beim Angriff (P3-1), `managers[0]` (P3-2), die vier Hinweise oben und das Löschen des Merkers auch bei zweimal
  „SEMI“ (ohne Wirkung, weil die Felder dort schon die eigenen Werte sind).
- **Delta außerhalb der Befunde:** `git range-diff 556c670b..cf775303 c113cea0..aca14cc2`: Die sieben Commits des Erstreviews unterscheiden sich nur in `ModulzugriffeTests` und in
  Doku-Kontext. Neu in `src` sind nur `Squad.Tactics.cs`, `SquadActions.cs`, `SaveGame.cs`, `SaveGame.TacticsTab.cs` und eine Zeile in `HokCompareClasses.cs`.
- **Sollabdruck in `LiveSessionUmbauTests`:** Aussage des PR bestätigt. Ohne gespeichertes Feld und mit Schema 81 ergibt der Ablauf wieder `788AA99AD4FE9FF1`.
- **`zweige.py pruefen`:** Rückgabe 0, 0 „fehlt“ ohne Eintrag; 0x4205C zu Recht `umgesetzt`.

**Akzeptierte `[APPROX]`:** unverändert die beiden aus dem Erstreview (`Tactics.TrimEffort`, `Lineup.OrderCells`); das Delta bringt keine neuen.
