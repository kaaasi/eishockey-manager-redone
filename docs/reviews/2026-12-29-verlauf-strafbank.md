# Review PR #1524 – Abweichung beim Strafbank-Vergleich (Erstreview)

Reviewer: Claude Opus 5.6 (frische Sitzung, geplanter Lauf) · Base `e8291c088a0b6976d46240de18a75bb17d9c55e3` · Head
`dc08b9bae7a404651b6039fa93a1d79007d2062a` (gleich Übergabe und PR-Head; `git rev-parse HEAD` geprüft, `git status --porcelain` leer) ·
Referenz-Repo `95ecd367`.

## 1. Merge-Empfehlung: **ja**

Die Ursache ist ein Regelunterschied und am em.exe wie am Mitschnitt nachvollzogen. Mit der Korrektur sind zu 16:37:00 alle 2.930 rand- und
28.231 lrandom-Züge in Strom, Grenzen und Ergebnis gleich dem Original. Die Felderzahlen der Spur stimmen. Alle geänderten Abdrücke und Startwerte
sind je Testdatei begründet. Offen sind nur P3 an Texten und Testaufbau.

FILE84 Tag 1 steigt um ein Feld (26 → 27). Die Leitstelle hat das im PR angenommen; die genannte Ursache (Rest in `Club._dressed` beim Import)
ist in einer eigenen Probe bestätigt.

## 2. Befunde (nur P3)

**P3-1 – Erster abweichender Zug ist Nr 27923, nicht 27889.** Die PR-Beschreibung sagt „Ab Zug 27889 laufen die Zufallsfolgen auseinander“; der
[Bericht](https://github.com/kaaasi/eishockey-manager-redone/blob/dc08b9bae7a404651b6039fa93a1d79007d2062a/docs/analyse/dosbox-verlauf.md)
nennt unter „Erster abweichender Zug“ nur den Bereich der Verletzung. Beleg: `zuege.txt` der Base (`verlauf-tag`, 16:37:00, +2 s) gegen
`163700/mitschnitt/zuege-original.tsv.gz`: Nr 27889–27922 sind gleich. Zu Nr 27923 zieht das Original `lrandom(1, 20)` (zweite Heimchance), das
Remake schon `lrandom(0, 60)`. Inhaltlich ändert das nichts.

**P3-2 – „FILE84 Tag 1: 27 statt 26 Felder“ ohne Messbedingung.** Die Zahlen gelten nur mit `EM_VERLAUF_MEISTERREST=1`; das steht weder in diesem
Absatz des Berichts noch bei „Übrige Verläufe“ im PR. Ohne den Schalter sind es 176 → 177, und FILE84 Tag 3–6 stehen auf 23, 1, 1, 1 statt 0
(vorher wie nachher).

**P3-3 – `SeasonEndEventsAccountTests` hängt an einer seltenen Saat.** Laut Kommentar erfüllen unter 1–70 nur 38, 45 und 59 die Voraussetzung (vorher 8
unter 1–11). Die nächste Änderung am Zufallsverlauf bricht den Test wieder. Vorschlag: die Prämie des zweiten Managers im Testaufbau herstellen.
Die Zahl 1–70 ist aus dem Kommentar übernommen, nicht nachgerechnet.

## Hinweis an die Leitstelle (kein Befund gegen diesen PR)

FILE73 ist mit dem heutigen Aufbau kein brauchbarer Vergleich, weder für noch gegen eine Änderung. TAG05 weicht bei `srand` +0 bis +14 s in 339 bis 492 Feldern
ab, bei +2 s mit 1 bis 14 zusätzlich verworfenen rand-Zügen (`EM_VERLAUF_NACHZIEHEN`) in 334 bis 471; TAG15 bei +0 bis +8 s in 292 bis 432.
Kein Startwert hebt sich ab, und schon Kursverlauf und Kurstendenz weichen ab. TAG13 752 → 771 liegt in dieser Streuung und belegt keine
Verschlechterung. Die Ursache ist nicht untersucht; für sie bräuchte es einen Zustand von rand nach dem Laden oder einen Mitschnitt ab FILE73.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` (alle drei Läufe, SDK 10.0.402, Head wie oben, Ergebnis „bestanden“):

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 5963 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3652 | 0 | 1094 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3653 | 2310 | 0 |

CI auf dem Head: `build` grün.

**Felder je Startuhr** (`emtool screens … verlauf-tag`, `hok export`, roher `hok diff`; FILE84 TAG02, `srand` +2 s; Base und Head selbst gebaut):

| Startuhr | Base | Head | Base mit `MEISTERREST=1` | Head mit `MEISTERREST=1` |
|---|---:|---:|---:|---:|
| 12:00:00 | 681 | 68 | 677 | 49 |
| 16:37:00 | 617 | 38 | 609 | 15 |
| 18:26:00 | 35 | 35 | 8 | 8 |

**Übrige Verläufe, Base → Head** (39 Tage: FILE52 1–8, FILE84 1–6, FILE73 1–15, `file80-weltkugel` 1–10; ohne `MEISTERREST`): FILE52 überall 0; geändert
nur FILE84 Tag 1 176 → 177 und FILE73 TAG03 732 → 731, TAG13 752 → 771, TAG14 316 → 315, TAG15 300 → 299. FILE84 mit `MEISTERREST=1`: 26 → 27,
29 → 29, Tag 3–6 0 → 0. Einziges neues Feld an Tag 1: Satz 0 Platz 10 `+0x0A` 00 → 01. Probe mit geleertem `_dressed` in `ApplySquad`:
wieder 176.

**Ursache am em.exe** (`disasm.py`):

- 0x38B8F zählt am Anfang der Minute beide Vereine (0x38BAE, 0x38BB7) und ruft bei einer Verletzung die Szene 0x53C57 mit Ereignis 4 (0x38D10).
- Dort folgt auf 0x05B1A bei `[0x5A56]` ≠ 0 und `[0x1DB]` = 0 der Aufruf 0x5418F → 0x5434C; dieses ruft 0x38A36 für den Verein des Managers
  (0x543C8–0x543D8). Ohne Live-Anzeige folgt nur `[0xA70E]` und 0x426BC (0x54197–0x5419D), keine Neuzählung.
- 0x37F06 (Verletzungen) läuft vor 0x37F26 (Torchancen 0x09F5C) derselben Paarung und Minute. Bei weniger Feldspielern teilt 0xA305–0xA31B das Budget
  durch 4. Der Mitschnitt zeigt nach der Verletzung (Nr 27889–27911) drei Heimchancen und eine Gastchance (Nr 27922–27925), also ungeteilt.
- `[0x1DB]` ist nur im versteckten Dauerlauf gesetzt, den das Remake nicht hat (`re-d-reste.md`); die fehlende Bedingung ist folgenlos.
- Der Startwert ist nicht die Ursache: Schon auf der Base sind die ersten 27.407 Züge ab dem Hauptmenü gleich.
- Strafbank der freien Sätze: 0x377F7–0x37831 läuft über alle sechs Managersätze; 0x35540 weist nur Vereine über 0x95 ab. Vereinssatz 0 wird also auch
  ohne Manager geleert.

**Mutationen** (temporäre Kopie des Heads):

| Mutation | Ergebnis |
|---|---|
| Neuzählung entfernt | 3 rot (`liveDisplay: True`, 12:00:00, 16:37:00) |
| Neuzählung immer | 1 rot (`liveDisplay: False`) |
| `OnVacantRecord` entfernt | 1 rot (12:00:00) |
| `LiveDisplay \|= liveDisplay` entfernt | 5 rot (`LivespielKernLiveStepTests.WholeDay_SeveralManagers_KnockOutAndDisplay_EqualsSequential`) |

**Geänderte Abdrücke und Saaten** (`src` der Base mit den Tests des Heads, nur die geänderten Testdateien): 22 rot – die 3 neuen Fälle und genau die elf
Testdateien der PR-Tabelle „Rückschaltprobe rot“. Die acht Dateien der zweiten Tabelle sind grün, wie der PR angibt. Der Testdiff ändert dort nur
Startwerte, Sollwerte und Kommentare, keine Prüfung. Stichprobe `SaisonwechselZwangsabstiegTests` mit Saat 49: Der Manager gewinnt in Saison 1
den Pokal (Ereignis `CupWinner`), der erwartete Zwangsabstieg bleibt aus; vermutlich hebt die Prämie das Konto über die Grenze (Annahme).

**Akzeptierte `[APPROX]`:** Das Remake öffnet nach einer Verletzung mit Live-Anzeige die Aufstellung nicht von selbst und rechnet wie nach dem Verlassen ohne
Änderung (`MatchEngine.Injuries.cs`); laut Übergabe Folgearbeit.

**Nur gelesen, nicht nachgestellt:** die Zuordnung der verbleibenden Felder zu #1412 und zum Nachrichtentext. Die Kopie der Gegentore ist am Code
bestätigt (0x42E93–0x42E9A: Pool `+0x1B` → Kaderplatz `+0x03`).
