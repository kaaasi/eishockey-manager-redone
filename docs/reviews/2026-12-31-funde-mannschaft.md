# Review PR #1589 – Spur `funde-mannschaft` (Runde 36, Welle 2)

Base `556c670bb2a2eed17eba311153c50b407f0c6245` · Head `cf775303a9f618f45213ceb33af950cff4d62736` · Erstreview, unbeaufsichtigt ·
Reviewer: Claude Code (Opus 5.6), frische Sitzung ohne Mitarbeit am PR. Checkout nachgewiesen (`git rev-parse HEAD` = Head, `git status` leer).

## 1. Merge-Empfehlung: **nein**

Gilt für genau diesen Head. Ein P2: „SEMI“ überschreibt nach einem Reiterklick unter „AUTOM.“ die eigenen Werte eines anderen Blocks. Original und Base
verlieren dort nichts, und der Auftrag verlangt „ohne Verlust eigener Werte“ (R36-E1). Sonst hält der PR: alle 15 Funde (Soll 15, Ist 15) sind umgesetzt,
beide P1 (Z1-01, Z3-01) bestätigt behoben, alle drei Testläufe wie verlangt, kein Verlauf schlechter. Dazu drei P3.

## 2. Befunde

P0, P1: keine.

### P2-1 – „AUTOM.“, Reiter, „SEMI“ überschreibt die eigenen Werte des Blocks

[`Squad.Tactics.cs` Z. 314–327](https://github.com/kaaasi/eishockey-manager-redone/blob/cf775303a9f618f45213ceb33af950cff4d62736/src/EishockeyManager.Core/Kader/Squad.Tactics.cs#L314-L327)
(`SwitchMode`). Im Original lädt der Reiter auch bei „AUTOM.“ die eigenen Werte seines Blocks; „SEMI“ kopiert sie danach auf sich selbst. Das Remake
lädt dort nichts (`[ABWEICHUNG]`, richtig nach R36-E1), übernimmt bei „SEMI“ aber trotzdem die gezeigte Zeile in den neu gewählten Block. Diese
gehört zur Automatik oder zu einem **anderen Block**. Einsatz und Angriff (zwölf Werte) sind dann weg.

Block 1 = 70/1/2/3/9/20, Block 2 = 50/5/5/5/5/5; Original: 0x47F2B mit ausgeführtem Kopierbefehl 0xB830, Remake: `SquadActions` nach einem Spieltag:

| Ablauf | Original (Block 1 \| Block 2) | Base | Head |
|---|---|---|---|
| „SEMI“ → „AUTOM.“ → Reiter 2 → „SEMI“ | unverändert | unverändert | Block 2 = **70/1/2/3/9/20** (Kopie von Block 1) |
| „AUTOM.“ → Reiter 2 → „SEMI“ | unverändert | unverändert | Block 2 = **40/20/20/15/20/0** |
| „AUTOM.“ → Reiter 2 → Reiter 1 → „SEMI“ | unverändert | unverändert | Block 1 = **40/20/20/15/20/0** |

- *Probe (rot, 3 von 3; auf der Base 3 von 3 grün):* `SetEffort` für Block 0 und 1 wie oben, `Actions.Squads.SetEffortMode(false, Auto)`,
  `SetTacticsBlock(false, 1)`, ggf. `SetTacticsBlock(false, 0)`, `SetEffortMode(false, Semi)`; danach `Effort(0/1, …)` gegen die Ausgangswerte.
- *Abgrenzung:* Ohne Reiterklick ist das Überschreiben gewollt (Z3-01a, Nutzer: wie im Original).
- *Warum es die Tests nicht sehen:* `Blockreiter_GewaehlterBlockZaehlt` prüft bei „AUTOM.“ nur Anzeige und Einsatz, nicht das folgende „SEMI“.
- *Vorschlag:* Nach einem Reiterklick unter „AUTOM.“ behält „SEMI“ die eigenen Werte des Blocks wie im Original. Offen dabei: Ist der Block noch leer,
  begänne „SEMI“ dann mit 0; dort die gezeigte Zeile übernehmen (sonst kehrt der Einsatz 0 aus Z3-01 zurück). Test mit den drei Abläufen.

### P3-1 – Der gewählte Block im Spiel ist nur am Rechenschritt getestet

`Blockreiter_GiltImSpiel` setzt `LiveTeam.TacticsBlock` selbst. Die Stellen, die ihn füllen, prüft kein Test. Zugleich zurückgeschaltet:
`MatchEngine.Live.cs` Z. 437, `MatchEngine.National.cs` (`block = 0`), `MatchEngine.Intervention.cs` Z. 89, `EffectiveAttack(0, …)` in `FollowTactics`; dazu
`TrimEffort` im Halt, `OrderFormation` des Bundestrainers im Halt und nach Verletzung, `StoreShownLine` am Reiter und das Bild des gedrückten
Pfeils. Die volle Core- und UI-Suite mit Originaldaten bleibt für diese Stellen grün (rot nur `KatalogKaderTests.StepEffort`/`StepAttack`, die eine
ebenfalls entfernte Zeile in `StepEffort`/`StepAttack` treffen).

Das Verhalten stimmt am Head, eigene Proben: Block 1 = Einsatz 90, Block 2 = 60, Reiter 2 gewählt → im Spiel `TacticsBlock` 1 und Einsatz höchstens 60; im Halt
Reiter 1 und verlassen → sofort 90, danach 88. Bundestrainer (`StartWorldCup`, 90 bzw. 40): das Länderspiel rechnet mit dem gewählten Block.
*Vorschlag:* diese Proben als Test übernehmen.

### P3-2 – Stand aus der Zeit vor dem PR kann nach dem Laden ohne Einsatz spielen

Bisher zählte immer Block 1, der angesehene Reiter wurde aber schon gespeichert. *Probe:* auf der Base „SEMI“, Block 1 = 80 + 10, Reiter 2 (leer)
ansehen, verlassen, `SaveGame.Save`; laden und drei Halte spielen: Base Einsatz 90, 80, 80, Head **90, 0, 0**. Am Head neu gespielt ist das wie im
Original (der gewählte Block zählt), hier ändert es einen laufenden Stand ohne Hinweis. *Vorschlag:* Leitstelle entscheidet: beim Umstellen alter
Stände Reiter 1 wählen oder ein Satz im `CHANGELOG.md` (`version-092`).

### P3-3 – Bewusste Abweichung an den Zahlenpfeilen ohne Marke

Übergabe Nr. 2, dort nur gelesen, jetzt nachgebildet: Bei „AUTOM.“ überschreibt ein Klick auf einen Minutenpfeil (Minuten-Vorgabe) die eigenen Werte
70/1/2/3/9/20 mit 40/20/20/15/20/0, ebenso ein Angriffspfeil bei Einsatz „AUTOM.“ (0x48A9E–0x48B06). Das Remake tut das nicht, und das passt zu
R36-E1 (gleicher Verlust wie Z3-01b). `SquadActions.StepMinutes`, `StepEffort` und `StepAttack` tragen dafür aber kein `[ABWEICHUNG]` (AGENTS.md §2 Nr. 7).

### Erwartet offen, bestätigt

Die Funde der übrigen `funde`-Spuren sind nicht Teil des PR; 0x4205C (Z3-09) bleibt zu Recht `fehlt`, bis Verträge und Transferliste folgen.
Übergabe Nr. 1 („SEMI“ → „AUTOM.“ im laufenden Spiel) habe ich nicht nachgebildet; der PR ändert daran nichts, die Leitstelle ordnet es ein.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` am Head, SDK 10.0.402, Ergebnis „bestanden“; CI `build` zum Head grün:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 6358 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3856 | 0 | 1177 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3857 | 2501 | 0 |

**Besonders geprüft:**

| Punkt | Ergebnis |
|---|---|
| Trainingsplan Level 5 | 60 Trainingstage unverändert (Test des PR). Eigene Probe: 20 Tage, sichern, laden, 40 Tage; Level 5 gemischt, Level 5 und 3 mit 28-mal „Special“: bleibt, auf der Base alle drei rot. Export als HOK, Import, 60 Tage: bleibt |
| „SEMI“ vor dem Spiel und im Halt | drei Startwerte, je sechs Halte mit Wechsel „AUTOM.“/„SEMI“ im Halt: Einsatz 23 bis 60, nie 0 |
| „AUTOM.“ mit Reiter, „2 Reihen“ | „2 Reihen“ lässt die Werte stehen; Reiter: **P2-1** |
| Mehrsaisonprobe | passiv und aktiv, vier Wechsel, grün; ohne die Übernahme bei „SEMI“ rot |
| Verläufe (selbst gemessen, Base und Head) | FILE52 0 (8 Tage); FILE73 5, 24, 0, 0, 0, 2, 0, 0, 0, 0, 0, 7, 0, 7, 0; FILE84 156, 30, 23, 1, 1, 1; `file80-weltkugel` 1, Tag 7: 2; Strafbank 37 / 33 / 31. Alle 42 Tage: Diff und Zugprotokoll gleich der Base |
| `zweige.py pruefen` | Rückgabe 0, keine Meldung; 27 Zeilen der CSV geändert, Fundstellen vorhanden |

**Funde am Original (Emulator über die Bytes von em.exe) und Rückschaltprobe:**

| Fund | Original | ohne Fix |
|---|---|---|
| Z1-01 | vorhandener Beleg (nachgebildet, `zweigabdeckung-36-1.md`) | rot |
| Z3-01, Z3-02, Z3-20 | eigene Nachbildung (Kennwert 0 und 1, je 16 Abläufe) und `r36_funde_mannschaft.py`: gleich | rot |
| Z3-03, Z3-14, `RowAt` | `r36_funde_mannschaft.py` ausgeführt: Pausen 15, 12, 9, 6, 3; Flächen wie im PR | Halten und y < 14 rot; Flächen und `RowAt` nur gegen die Nachbildung verglichen |
| Z1-12, Z1-13 | `pixel_training`: 29 → 0 Pixel; Balken: vorhandener Beleg | rot |
| Z3-09 | eigene Nachbildung 0x41DCD: +0x0C ≠ 0 färbt nur ART in 0x13; Nationalteam am DOSBox-Bild `file19_07` bestätigt | nicht zurückgeschaltet |
| P3-1, P3-2 | Beleg im Review `aufstellung-reste` | P3-1 beide Wege rot; P3-2 nicht zurückgeschaltet |
| P3-4 | Zugriffszahlen 19 und 8 eingetragen, `ModulzugriffeTests` grün | – |
| Ordnen, Halt | **300 zufällige Aufstellungen** (geleert, umgestellt, je ein Drittel mit zwei Verletzten) durch das Gitter von 0x40364: 300 gleich, auch der sechste Feldspieler | rot |

- **Rückschaltproben:** 27 einzeln, 17 rot; die zehn grünen zugleich gegen die volle Suite, siehe P3-1 (ohne Wirkung darunter: Klick auf den schon gewählten Reiter).
- **Bildvergleich `pixel-file85`:** `pixel_taktik` 3.871 und `pixel_aufstellung` 271 Pixel auf Base und Head gleich, wie in der Übergabe.
- **Fremde Tests:** Die geänderten Erwartungen folgen aus dem lückenlosen Ordnen (Gittervergleich oben) bzw. aus Z3-01.

**Akzeptierte `[APPROX]`:** `Tactics.TrimEffort` (kürzt auch den eigenen Wert; der gekürzte Teil könnte erst wirken, wenn der Grundwert später sinkt) und `Lineup.OrderCells` (Torhüter in einer Feldreihe).
**Hinweis für den Fixlauf:** Seit dem Merge von #1590 hat der PR gegen `main` (db1854a0) einen Konflikt in `ModulzugriffeTests.cs` (`git merge-tree`); die
Zugriffszahlen dort neu messen. Geprüft ist der Head, nicht das Merge-Ergebnis.
