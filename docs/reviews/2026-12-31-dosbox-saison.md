# Review PR #1578 – Spur `dosbox-saison` (Runde 36: ganze Saison und „nur Fahne“ im Original) – Erstreview

Base `d8547227d260379647ba9ead2d323c30d5f12fee` · Head `70378783a97685dd1ccb39535bf6187963036ddf` · Checkout nachgewiesen (`git rev-parse HEAD` = Head, Arbeitsbaum leer) ·
Daten: `eishockey-manager-referenz` `756ed73a` (Merge von #72) · Reviewer: Claude Code (Sitzung auf Opus 5.6 eingestellt, im Aufruf stand Sonnet 5.6), frische Sitzung ohne Mitarbeit am PR.

## 1. Merge-Empfehlung: **ja**

Die Daten sind vollständig und in sich stimmig, und kein Tag ist durch die Mauseichung verfälscht. Der stärkste Beleg: Das Remake spielt jeden der 71 Tage aus dem Stand des
Vortags nach und verlässt dabei jede Verletzungsaufstellung ohne Änderung. An 64 Tagen endet es mit demselben rand- und lrandom-Zustand wie das Original. Offen sind drei P3 in der Doku.
Die PowerShell-Skripte sind **nur gelesen**, DOSBox ist hier nicht ausführbar.

## 2. Befunde

P0, P1, P2: keine.

### P3-1 – Play-offs: Auch Tag 57 hat ein Managerspiel

[`dosbox-verlauf.md` Zeile 40](https://github.com/kaaasi/eishockey-manager-redone/blob/70378783a97685dd1ccb39535bf6187963036ddf/docs/analyse/dosbox-verlauf.md?plain=1#L40)
nennt „55 und 56 mit Managerspiel, danach sind beide im Viertelfinale ausgeschieden“. Beide Manager spielen aber auch das dritte Spiel an Tag 57 und scheiden erst damit aus.
*Beleg:* `emtool hok diff TAG56.HOK TAG57.HOK`: Kaderplatz `+0x6` (Ligaspiele samt Play-offs) steigt bei je 16 Spielern in Satz 0 und Satz 1 um 1, z. B. Satz 0 Platz 1 `2E → 2F`. An Tag 58 und 59
steigt `+0x6` bei keinem Managerspieler mehr. Der Satz „Ohne Manager in den Play-offs rechnet das Original sie durch“ gilt also erst nach diesem Spiel.
*Wirkung:* `verlauf-saison` würde Tag 57 als Tag ohne Managerspiel einordnen. *Vorschlag:* „55, 56 und 57 mit Managerspiel“.

### P3-2 – DEB-Pokal: Zählregel in beiden Verläufen verschieden angewandt

Der Bericht zählt Pokaltage an „Block D075 ändert sich“. Für die Saison stimmt das (14 Tage), bei „nur Fahne“ fehlt Tag 7.
*Beleg:* `emtool hok diff TAG06.HOK TAG07.HOK` in `file10-fahne`: `D075` ändert sich, `D074` geht `02 → 00`, `D014` wird geleert (Rundenende mit Auslosung). Gleichartige Tage der Saison
(18 und 47: Rundenende, die Manager haben ein Ligaspiel) sind mitgezählt.
*Vorschlag:* Fahne „3 (Tag 5, 6, 7)“ in Bericht, PR-Tabelle und README des Referenz-Repos, oder überall nur Spieltage zählen und die Regel so nennen.

### P3-3 – Plan nennt weiter den Ordner `file73-saison/`

`docs/arbeitspakete.md` Zeile 167 („Dateien“ der Spur) nennt `verlauf/file73-saison/`, abgelegt ist `verlauf/file94-saison/`. Nur der Status in Zeile 169 ist richtig.
*Beleg:* `git grep -n file73-saison` trifft nur diese Zeile, im Referenz-Repo gibt es den Ordner nicht.

## 3. Ausgeführte Prüfungen

### Gegenbeispiele

| Prüfung | Saison (`file94-saison`) | „nur Fahne“ (`file10-fahne`) |
|---|---|---|
| Stände vorhanden | 61 von 61 | 10 von 10 |
| SHA-256 gleich `verlauf.txt` (`sha256sum -c`), dazu der Ausgangsstand | 61 von 61, FILE94 gleich | 10 von 10, FILE10 gleich |
| Beide HOK-Prüfsummen gültig (`emtool hok dump`) | 61 von 61, dazu FILE94 | 10 von 10, dazu FILE10 |
| Startuhr | 61 × 09/10/1993 08:00:10 | 10 × 09/10/1993 08:00:10 |
| Datum streng aufsteigend, gleich `zustand.txt` | ja, 13.09.1993 – 13.09.1994 | ja, 13.09.1993 – 08.10.1993 |
| Saisonzähler | 0 → 1 an Tag 60, Tag 61 danach | bleibt 0 |
| Spielmodus `0xD0B9` | 4 an allen Tagen | 2 an allen Tagen |

### Abnahme nach Plan

| Punkt | Ergebnis |
|---|---|
| Prüfsumme und Startuhr je Tag, höchstens 95 bzw. 10 Tage | erfüllt (61, 10) |
| Tage je Wettbewerb, aus den Blöcken nachgezählt | Play-off 55–59, DEB-Pokal 14, Europacup 21–26, WM/Wechsel 60, Monatswechsel 8 und 1: gleich dem Bericht; Fahne-Pokal siehe P3-2 |
| Zufallszustand je Tag | `zustand.txt` vollständig; das Remake lädt alle 71 Tage mit demselben Zustand, auch Tag 60 mit `0xEE68B8C3`. Der abweichende Wert gehört also zum Markierungstag und ist kein Startfehler |
| Fünf Tage zweimal gespielt | laut Bericht elf; die zweiten Stände sind nicht abgelegt, hier **nicht nachprüfbar** (siehe Annahmen) |
| Teil 5, nie doppelt klicken (#1414) | gelesen: `Test-ClickLost` verlangt gleiches Bild und gleichen Zufallszustand; ist der Zustand nicht lesbar, wird nicht nachgeklickt |

### FILE94 statt FILE73: Begründung trägt

`emtool hok dump`: FILE73 und `file73/TAG15` haben Dauer 0 und Spielende 1994, FILE94 hat 22222. Der Bericht stützt sich nur auf den Spielstand; `em.exe` bestätigt ihn. Die Bytes ab Datei 0x5641A
(`A1 14 5A 33 D2 3B 16 1A 5A 75 20 3B 06 18 5A 75 1A`) vergleichen das Endjahr `0x5A14` mit dem Jahr `0x5A18`. Bei Gleichheit folgt der Zweig, der laut `re-livespiel.md` („Spielende“) Bestenliste,
Schlussbild und Programmende bringt. Ein erster Spieltag nach dem Wechsel ist ab FILE73 also nicht erreichbar. FILE94 behält Hot-Seat und Modus 4 bei (Level 3 statt 5) und erfüllt R36-D1 = A.

### Mauseichung bei offener Aufstellung: kein Tag verfälscht

Betroffen laut Bericht: Saison 14, 15, 26 (zweimal), 29, 40, 41, 54, 56, 61; Fahne 3, 7.

1. **Nachspiel aller 71 Tage** (Szenario `verlauf-tag` des Head, +2 s, dann `hok export` und roher `hok diff`). Der Endzustand beider Ströme ist an 64 Tagen gleich. Anders ist er an 39, 44, 54, 55, 57, 58, 59.
2. **Die Liste ist vollständig, soweit das Remake dem Original folgt:** In einer Wegwerfkopie, die das Live-Spiel Bild für Bild abspielt, öffnet sich die Aufstellung genau an den genannten Tagen, an Tag 26 zweimal.
   Für 55 und 57–59 ist das schwächer belegt, weil das Remake dort abweicht.
3. **Kader und Reihen vor und nach den Tagen:** An allen elf Tagen verliert der neu Verletzte „eingesetzt“; die übrigen Wechsel macht auch das Remake mit „automatisch aufstellen“. Einzige Ausnahme ist
   Tag 29: Manager 1, Platz 16 und 19 tauschen Reihe 2 und 3. Verletzt war dort ein Spieler von Manager 0, und bei Manager 1 weichen zugleich Trainingswerte ab, aber kein Spielwert.
4. **Tag 54** (Zustand anders): 35 Felder, keines in Kader, Reihen, Toren oder Tabelle. Betroffen sind Börse, Gruppenplätze und Werbung nach dem Spiel.
5. **Gegenprobe, ob eine Änderung auffiele:** In der Kopie einen Stürmerplatz in der offenen Aufstellung geleert (je Tag bis zu drei Plätze versucht). Jeder betroffene Tag weicht dann stärker ab:

   | Tag | 14 | 15 | 26 | 29 | 40 | 41 | 54 | 56 | 61 | F3 | F7 |
   |---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
   | Felder ohne Änderung | 5 | 0 | 10 | 34 | 0 | 0 | 35 | 4 | 1 | 0 | 12 |
   | Felder mit geleertem Platz (größter Wert) | 725 | 499 | 772 | 755 | 399 | 523 | 322 | 335 | 846 | 611 | 13 |

   An F7 ist die Probe schwach (ein Feld, Vereinssatz 1), der Unterschied fehlt im echten Stand aber ebenfalls.
6. **Rechtsklick auf eine Spielerzeile** (Bildmitte, keine Reihe gewählt) statt in die Ecke: An zehn Tagen gleiche Felderzahl wie ohne Klick, Tag 56 lief in dieser Probe nicht durch (Penalty-Bildschirm).
   Auch mit richtiger Eichung bliebe die Aufstellung im Remake also gleich; nur das Fenster bliebe offen.

### Originaldaten, Dateigrenzen, CI

- Diff Base…Head: zehn Dateien, nur `docs/` und `tools/dosbox/`, alles Text. `git ls-files` ohne `.hok`, `.vga`, `.png`, `.jpg`, `.zip`, `.exe`, `.bmp`, `.ems`; auch die drei Commits des Zweigs enthalten keine solche Datei.
- Dateigrenzen der Spur eingehalten. CI auf dem Head: `build` erfolgreich. `git merge-tree` gegen `main` `a84b9c1`: kein Konflikt.
- `tools/pruefen.sh` entfällt laut Aufruf (kein `src/**`); die Testtabelle im PR ist nicht nachgeprüft.

### Erwartet offen: bestätigt

- Kein Mitschnitt der Zufallszüge in beiden Ordnern.
- „Bekannte Schwäche“ der Mauseichung steht im Bericht, ohne Wirkung auf die abgelegten Tage.

### Annahmen, nicht geprüft

- Laufzeiten und Halte je Sekunde beider Rechner, Probe FILE73 Tag 1 und FILE84 Tag 1, die elf Wiederholungen, Eichwerte 28,6 × 4,4: nur aus dem Bericht.
- Neue `[APPROX]`: keine.

### Hinweis für `verlauf-saison` (kein Befund an diesem PR)

Roher `hok diff` auf dem Head, ohne `EM_VERLAUF_MEISTERREST`: 28 der 61 Saisontage und 9 der 10 Fahne-Tage ohne Abweichung. Am größten sind 57 (797 Felder), 55 (321) und 58 (297). Die sieben Tage mit anderem
Endzustand (39, 44, 54, 55, 57, 58, 59) sind die ersten Kandidaten für den Mitschnitt.
