# Review PR #1573 – Spur aufstellung-reste (Runde 36)

Base `c7fe2fb0ed17dace91f981fa6a03161dd3ff79e1` · Head `0f90ae6ea12e648995f6743c7442e8fe3c899e01` · Erstreview, unbeaufsichtigt ·
Reviewer: Claude Code (Opus 5.6), frische Sitzung ohne Mitarbeit am PR. Checkout nachgewiesen (`git rev-parse HEAD` = Head, `git status` leer).

## 1. Merge-Empfehlung: **ja**

Gilt für genau diesen Head. Alle sechs Teile stimmen mit eigenen Nachbildungen am em.exe überein, die Verläufe sind nirgends schlechter und an
zwei Stellen besser, alle drei Testläufe sind wie verlangt. Kein P0, P1 oder P2; vier P3.

**Besonders geprüft:**

- **Teil 6 (0x952C): bestätigt.** 400 zufällige Kader durch 0x952C im em.exe und durch `WriteRecount`: 390 vergleichbare Fälle, 0 Unterschiede in 0x32,
  0x2E, 0x30, 0x2C Bit 3, DGROUP 0xCC37/0xCC38 und 0x18–0x1D (10 Fälle ausgelassen: Überlauf von 0xCC38 bei
  überbesetzten Reihen). Die Reihenfolge stimmt: 0x54FBF → 0x952C läuft vor 0x36C4F → 0x84D7(0), das Bit 3 erst bei 0x855D liest. Zusätzlicher Beleg aus dem
  Original: FILE84A geladen und exportiert hat bei Verein 3 +0x32 = 3 wie FILE84B (im Original geladen und gesichert); die Base schrieb 5.
- **Die zwei Abdrücke: bestätigt.** Schreibt `RecordRecount` das alte Bit 3 zurück, kommen genau die alten Werte heraus: `RngTwinProbeTests` aktiv
  Saat 3 `45A898F36E0921EC`, und `GameModeTests` der Base ist mit der ganzen alten Zeichenkette grün (14 von 14).
- **Teil 1, Angriffsbits: bestätigt.** 0x47F2B mit Kennwert 1, je ein Klick auf jeden Punkt eines 8-Pixel-Rasters, beide Tasten, AUTOM./SEMI/MANUELL
  (7.200 Läufe): 0x2C bleibt immer 0x52, 0x26 ist beim Verlassen immer 0x2D + 0x29. Auch ein Klick auf einen Blockreiter (mit ausgeführtem
  Kopierbefehl 0xB830) ändert 0x2C nicht. Nach der Rückkehr zählt 0x5434C nur die Feldspieler neu (0x543D8).
- **`ModulzugriffeTests`: in Ordnung.** Die sechs geänderten Grenzen sind gleich dem gemessenen Stand. Spiel → Spielstand 7 → 8 ist der eine
  Aufruf der neuen Aktion, Nationalmannschaft → Kader 95 → 98 kommt von +0x15 im Satz 5; Schreibstellen unverändert. Zwei weitere Grenzen: P3-4.

**Erwartet offen, bestätigt (Umsetzung in Welle 2):** (1) `ContractsScreen.cs` Z. 337 zeichnet den Status in der Zeilenfarbe; 0x422E3 setzt 0x10 ohne
Abfrage des Aufrufers (gelesen). (2) Blockreiter: nachgebildet, Reiter 2–4 kopieren ihre Werte nach 0x26–0x2B und 0x35–0x3A, auch bei AUTOM.
(3) Lückenloses Ordnen: `k07_sechster.py`, Abschnitt d. (4) Im Halt verletzter Verteidiger der Reihe 3: nachgebildet, beim Aufbau stehen die Plätze 4
und 5 in den beiden gezeichneten Zellen, der Verletzte in keiner.

## 2. Befunde

### P3-1 – Nationalteam: alte Reihe bleibt nach Verletzung, Heilung und Herausnehmen stehen

[`CupsNational.Lineup.cs` Z. 143–155](https://github.com/kaaasi/eishockey-manager-redone/blob/0f90ae6ea12e648995f6743c7442e8fe3c899e01/src/EishockeyManager.Core/Nationalmannschaft/CupsNational.Lineup.cs#L143-L155)
(ebenso Z. 271). `ApplyKeepingLines` lässt `LastLine` eines wieder Ausgewählten stehen, `ClearSlot` setzt es nicht auf 0. Beim Verein erledigt das
`ForgetLastLinesOfLineup`; dieselbe Probe ist dort grün.

- *Probe:* Bundestrainer im Modus „nur Weltkugel“ (`GameModeTests.Create(7, flag: false, globe: true, 5)`, `Continue`, `AutoNominate`), dann
  `AutoFormation()`; Verteidiger Reihe 3 Platz 1: `SetInjuredGames(4)`, `AutoFormation()`, `SetInjuredGames(0)`, `AutoFormation()`,
  `ClearSlot(seine Zelle)`, `OriginalExport.Export`, Kaderplatz im Satz 5 lesen.
- *Ergebnis:* `+0x0A = 0, +0x15 = 3`, im Original +0x15 = 0 (Datei 0x40B69–0x40C98; Nachbildung Abschnitt 5: `[0, 3, 3]`).

| Ausgang | Base | Head |
|---|---|---|
| neues Spiel, mit Verletzung | 0 | **3** |
| FILE18 importiert, mit Verletzung | 3 | 3 |
| FILE18 importiert, ohne Verletzung | 3 | 0 (durch den PR behoben) |

- *Folge:* nur ein falsches Byte im HOK-Export; im Spiel des Remakes liest es niemand (`NationalCoach.SlotLine` nutzt nur der Export).
- *Vorschlag:* in `ClearSlot` und im Klickweg Z. 271 `player.SetLastLine(0)`. Mit der Zeile in `ClearSlot` sind alle vier Fälle der Probe grün.

### P3-2 – Zwei neue Wege ohne Test, ein Testfall ohne Wirkung

Beide Wege zugleich zurückgeschaltet, lief die ganze Testsuite mit Originaldaten; von den Tests des PR wurde nur `ModulzugriffeTests` rot, und zwar wegen
der Zahl der Zugriffe, nicht wegen des Verhaltens.

- [`MatchEngine.Intervention.cs`](https://github.com/kaaasi/eishockey-manager-redone/blob/0f90ae6ea12e648995f6743c7442e8fe3c899e01/src/EishockeyManager.Core/Spiel/MatchEngine.Intervention.cs#L93-L107),
  `OnScreenLeft`: `club.MoveFieldedIntoFreeCells()` entfernt (Nachrücken im Halt).
- [`CupsNational.GameState.cs` Z. 107](https://github.com/kaaasi/eishockey-manager-redone/blob/0f90ae6ea12e648995f6743c7442e8fe3c899e01/src/EishockeyManager.Core/Nationalmannschaft/CupsNational.GameState.cs#L107):
  `new Tactics()` statt `NationFieldTactics(coach.Nation)` (Neuzählung im Satz des Landes).

Das Verhalten selbst stimmt am Head. Eigene Proben, am Head grün und mit der Mutation rot: FILE73, Verteidiger im Halt mit
`ClearLineupSlotInMatch(Defender(2, 0))` herausgenommen, `LeaveScreen` → T.STERFLING steht in der Zelle; Land mit `RecordGoaliePulled(true)`,
`OnNationalLineupLeft()` → 0x32 = 5, Abwehrreihe bleibt 1, Bit 3 gelöscht. *Vorschlag:* beide als Test übernehmen.

Dazu bleibt `KatalogSpielTests.LeaveScreen(Lineup)` grün, wenn `MatchActions.LeaveScreen` gar nichts tut (`_ = game`; der Fall `Tactics` wird rot):
`EndIntervention` zählt danach ohnehin neu. Den Weg selbst sichert `AufstellungImHalt_VereinsfelderOhneBestraften`.

### P3-3 – Datei außerhalb der Dateigrenzen nicht genannt

`docs/arbeitspakete.md` nimmt `CupsNational.GameState.cs` für diese Spur ausdrücklich aus (sie gehört `regel-reste`). Der PR ändert dort Z. 107, die
Beschreibung nennt sie unter „Gemeinsame Dateien und Dateigrenzen“ nicht. Beleg: `git diff --stat c7fe2fb0 0f90ae6e -- '*CupsNational.GameState.cs'` → 1 Zeile.
Die Änderung ist nötig und klein; es genügt, sie im PR zu nennen.

### P3-4 – Zwei gesunkene Zugriffszahlen nicht eingetragen

`ModulzugriffeTests` verlangt: „Wer sie senkt, trägt den neuen Wert ein.“ Gemessen (`--filter ZugriffeJeModulpaar`, Ausgabe je Paar, Base → Head): Ablauf →
Spiel 20 → **19**, Saison → Spiel 9 → **8**; die Grenzen stehen weiter auf 20 und 9. Alle anderen 142 Paare: Soll = Ist.

**Hinweis für den Merge (kein Befund):** #1574 (`regel-reste`) ändert ebenfalls `CupsNational.GameState.cs` (andere Stelle), `RngTwinProbeTests` (andere
Fälle) und den Sollabdruck in `LiveSessionUmbauTests`. Dieser Abdruck muss beim zweiten Merge neu gerechnet werden; keiner der beiden Werte wird stimmen.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` am Head, SDK 10.0.402, Ergebnis „bestanden“:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 6260 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3787 | 0 | 1162 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3788 | 2472 | 0 |

- **Nachbildung** `r36_aufstellung_reste.py`: alle sechs Abschnitte wie im PR beschrieben.
- **Verläufe** (Szenario `verlauf-tag`, `emtool hok diff`, Base und Head selbst gemessen, Zugprotokolle an allen 42 Tagen gleich):

| Verlauf | Base | Head |
|---|---|---|
| FILE73 Tag 6 | 3 | **2** |
| FILE73, übrige 14 Tage | 5, 24, 0, 0, 0, 0, 0, 0, 0, 0, 7, 0, 7, 0 | gleich |
| FILE52 Tag 1–8 | 0 | 0 |
| FILE84 Tag 1–6 | 156, 30, 23, 1, 1, 1 | gleich |
| `file80-weltkugel` Tag 1–10 | 1, an Tag 7: 2 | gleich |
| Strafbank 12:00:00 / 16:37:00 / 18:26:00 | 37 / 34 / 31 | 37 / **33** / 31 |

- **Rundreise** aller 112 Stände (Import → Export, dazu Stand der Base im Head geladen): Zahl der Felder gleich, außer FILE84A 123 → 124; das ist
  die Neuzählung beim Laden und entspricht dem Original (oben).
- **Halt ohne Änderung:** `InjuryLineupHaltTests.OhneAenderungVerlassen…` (3) und `VerlaufFile73Tests.EingriffOhneAenderung…` (Tag 1, 3, 7, 9) um
  `LeaveScreen(…, Lineup)` ergänzt: Spielstand bytegleich mit dem Zwilling ohne Halt, Züge gleich dem Mitschnitt, Blöcke gleich dem Original.
- **Mutationen** (17, je Teil mindestens eine): 14 rot, darunter jeder neue Test des PR außer dem passiven Fall der Mehrsaisonprobe und dem Fall aus
  P3-2. Drei blieben grün: die zwei aus P3-2 und die Sortierung nach Kaderfolge in `TryPlaceByLine` (ohne Unterschied, solange der Überzählige der letzte seiner Reihe ist).
- **CI** zum Head: `build` grün.

**Akzeptierte `[APPROX]`:** keine neuen; das bisherige in `TacticsScreen` entfällt zu Recht.
**Nur gelesen, nicht nachgerechnet:** „215 von 223 Managersätzen“. Eigene Zählung über alle Stände (ohne Satz 5, mit abgelegten Remake-Ständen): 183 von 226
gleich; alle 43 ungleichen tragen 0x32 = 0, sind also nie gezählt worden. Kein Widerspruch.
