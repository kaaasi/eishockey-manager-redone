# Nachprüfung `live-stand` (#1627): Eis bleibt stehen, verschwiegene Chance, drei Tests

Claude Code (Opus 5.6), frische Sitzung ohne Implementierungskontext, unbeaufsichtigt, 02.01.2027.
Head `051735577166e8e868abc0c69d214cbcd18d155f`, Base `c3b3bba6d6145c83df0fc50ff258e9f0d7025546` (= `main`), eigener Checkout, Arbeitsbaum sauber.
Erstreview `docs/reviews/2027-01-02-live-stand.md`, dort geprüft `69949d70a1ed6fcde928856751aad24832e57f35`. `git range-diff`: die drei geprüften Commits sind gleich; neu ist nur
`05173557`. Geprüft ist das Delta `c11dba10..05173557` mit O12-1, P3-1 und P3-2.

## 1. Merge-Empfehlung: **ja** für diesen Head

O12-1, P3-1 und P3-2 sind behoben. Im Dauer-Eisfeld liegt nach keiner von 4347 Szenen mehr ein Zwischenbild, alle anderen Bildschirmwechsel behalten ihres.
Spielverlauf, gespeicherter Stand, beide Zufallszustände, Zahl der Bilder und Meldungen sind gleich der Base. Jeder neue Test wird ohne seine Behebung rot.

## 2. Befunde

Keine neuen Befunde (P0–P3).

### Erledigt
- **O12-1:** [`ScreenTransition.cs`, `KeepsRink`](https://github.com/kaaasi/eishockey-manager-redone/blob/051735577166e8e868abc0c69d214cbcd18d155f/src/EishockeyManager.UI/ScreenTransition.cs#L46-L57).
  Die Ausnahme gilt nur für den Wechsel von einer Szene in Modus 2 zum Live-Bildschirm des Dauer-Eisfelds.
- **P3-1:** Mit ein bis drei Eingesetzten und leerem Platz des Schützen folgen Tafel und Uhr, ohne Eingesetzte nicht. Das neue Kennzeichen `NobodyDressed` ändert keine Rechnung.
- **P3-2:** Alle drei Rückmutationen des Erstreviews sind jetzt rot.

### Erwartet offen, bestätigt
- **Penaltyschießen mit Darstellung 1:** Das Zwischenbild nach jedem Schuss bleibt (Probe: 115 von 115 Wechseln), im Original liefe auch dort Modus 2. Der Auftrag nimmt Darstellung 1
  aus; Entscheidung der Leitstelle. Soll es wie im Original sein, genügt es, in `KeepsRink` die Bedingung `PermanentRink: true` zu streichen. Diese Bedingung sichert kein Test:
  Ohne sie bleiben alle 47 Fälle der betroffenen Testklassen grün.
- **A1437, A1438:** vom Delta nicht berührt.

## 3. Ausgeführte Prüfungen

### em.exe selbst nachgelesen (`disasm.py` 0x567C8–0x56ED0, `tafel.py` ausgeführt)
| Punkt | Fundstelle | Ergebnis |
|---|---|---|
| Aufrufe von 0x0C5CE im Abspieler | 0x56AD0, 0x56B3F, 0x56BDB, 0x56CD2, 0x56E8D, 0x56EC4 | genau diese sechs |
| Ende der Szene in Modus 2 | 0x56E37 vergleicht mit 2, 0x56E3F springt ans Ende 0x56ED7 | kein Aus- und Einschalten, das Bild bleibt |
| Anfang der Szene in Modus 2 | 0x56804 springt nach 0x56B4D, also vor 0x56BDB und 0x56CD2 | Zwischenbild am Anfang ist richtig |
| Zwei Eingesetzte, Platz des Schützen leer | `tafel.py`, Abschnitt 1 | Tafel 0x52BD6 mit Uhr, Balken, Zahlen; keine Meldung |
| Niemand eingesetzt | `tafel.py`, Abschnitt 1 | nur der Stand |

### Bildschirmwechsel und Gleichheit mit der Base
Eigene Probe mit `ScreenTransition.ForDesktop()` wie in `DesktopGame`, dieselben Eingaben auf Base und Head:

- 36 Abläufe (Darstellung 0/1/2 × Stufe 0/50/70 × zwei Startwerte × 1 oder 2 Manager, je neun Spieltage) mit zufälligen Klicks, Leertaste, Wiederholung „r“ und seltenem Enter;
  in der Hälfte der Abläufe Gleichstand im DEB-Pokal erzwungen, also mit Verlängerung und Penaltyschießen.
- 24 Abläufe mit gezieltem Abbruch (Enter oder Escape) vor der ersten Szene, nach der 1., 3. oder 5. Szene und, ohne Szenen, mitten im Spiel; dazu Enter während der Szenen.

| Wechsel (Base → Head) | Anzahl | mit Zwischenbild Base | mit Zwischenbild Head |
|---|---:|---:|---:|
| Szene → Eis, Dauer-Eisfeld | 4347 | 4347 | **0** |
| Eis → Szene, Dauer-Eisfeld | 4347 | 4347 | 4347 |
| erster Wechsel auf das Eis | 173 | 173 | 173 |
| Eis → nächster Bildschirm am Spielende oder nach Abbruch | 173 | 173 | 173 |
| Darstellung 1: Live → Szene und zurück | 2 × 3362 | alle | alle |
| Penaltyschießen Darstellung 1: Eis → Schuss und zurück | 2 × 115 | alle | alle |
| Optionen, Aufstellung und Taktik, Penalty-Bildschirm, DEB-Pokal, Spieltag, Hauptmenü | – | alle | alle, gleiche Anzahl |

**540 Vergleichspunkte (Ende jedes Spieltags):** SHA-256 des gespeicherten Stands, `rand`, `lrandom`, Nummer des Bilds, Szenen, Folge der Meldungen, Eingriffe und ausgelassene
Minuten **alle gleich**. Damit ist auch die Dauer je geprüfter Stufe gleich.

In Darstellung 2 ist zusätzlich jedes gezeichnete Bild gleich, mit einer Ausnahme ohne Wirkung: In fünf Abläufen weicht die Bildfolge ab. In den vier einzeln nachgesehenen Abläufen (Stufe 0
und 50) ist es je genau ein Bild, nach den Pokalseiten des Penaltyschießens und vor dem nächsten Bildschirm. Darüber liegt das Zwischenbild, der Spieler sieht es nicht.

**Fenster schließen:** In `src/EishockeyManager.Desktop` ändert der PR nichts, und `ScreenTransition` hat dort keinen Anteil am Beenden. Nur gelesen, nicht im Fenster ausgeführt.

### Gegenbeispiel P3-1
Probe mit leerem Platz des Schützen, Startwerte 5–14, Stufe 60; verglichen wird die Tafel während der nächsten Meldung derselben Minute:

| Darstellung 0 | Fälle | Chancen und Uhr folgen |
|---|---:|---:|
| drei Eingesetzte | 23 | 23 |
| zwei Eingesetzte | 23 | 23 |
| ein Eingesetzter | 9 | 9 |
| niemand eingesetzt | 25 | 0 (wie das Original) |

Mit der alten Bedingung (`Silent` statt `NobodyDressed`) folgten die Chancen bei drei und zwei Eingesetzten in 0 von 46 Fällen. In Darstellung 1 stimmte die Tafel in allen 26 Fällen
mit drei Eingesetzten.

### Gegenproben (Mutation in eigenem Arbeitsbaum)
`LiveStandUiTests`, `LiveTastenUiTests`, `PenaltyDarstellung0UiTests`, `InjuryLineupUiTests`, `ScreenTransitionTests`; ohne Mutation 47 von 47 grün.

| Mutation | rot |
|---|---|
| `KeepsRink` entfernt | `PermanentRink_StaysVisibleAfterScene` (2) |
| Ausnahme für jeden Wechsel auf das Eis | `PermanentRink_StaysVisibleAfterScene` (2) |
| Ausnahme auch für den Anfang der Szene | `PermanentRink_StaysVisibleAfterScene` (2) |
| Ausnahme auch am Spielende | `PermanentRink_StaysVisibleAfterScene` (2) |
| Ausnahme auch für Darstellung 1 | `SingleScenes_KeepTransition` |
| Tafel wieder nach `Silent` / Uhr wieder nach `Silent` | je `SilentChance_…(3, True)` |
| `NobodyDressed` ohne Wirkung auf Tafel / auf Uhr / im Kern nie gesetzt | je `SilentChance_…(0, False)` |
| `Reported` ohne Wirkung | `Rebuild_AfterGoalScene_ShowsOnlyComputedPairings` |
| `atInjury` ohne Wirkung | `Rebuild_AfterInjuryLineup_ShowsAllPairingsAtHalt` |
| `KeepsRink` ohne `PermanentRink: true` | keiner, siehe „Erwartet offen“ |

### `tools/pruefen.sh --schnell`
| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 6990 | 0 | 0 |

Ergebnis des Skripts: bestanden (Commit = Head, SDK 10.0.402). `markerliste.py` und `kommentarpruefung.py`: Rückgabe 0. CI auf dem Head: `build` grün.

### Akzeptierte `[APPROX]`
Keine neuen.

### Annahmen
Kein Lauf im Fenster unter Windows; die Windows-Probe steht laut Übergabe noch aus.
