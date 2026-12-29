# Review PR #1535 – verlauf-reste (Erstreview)

Reviewer: Claude Opus 5.6 (frische Sitzung, geplanter Lauf) · Base `8b1c482873b630c96001d76e122777bf3c5174e8` · Head
`58d647c0fdc83a53f2e3cab655ea4541bbaf4abf` (gleich Übergabe und PR-Head; `git rev-parse HEAD` geprüft, `git status --porcelain` leer) ·
Referenz-Repo `6f257d9d`.

## 1. Merge-Empfehlung: **nein**

Wegen zweier P2 in Teil 3. Verletzt sich ein Spieler eines Managervereins ohne eigene Reihe, öffnet sich die Aufstellung zwar, der Ersatz gilt aber
im laufenden Spiel nicht. Beim Bundestrainer ist der Platz eines Verletzten außerhalb des Spiels leer gezeichnet, nimmt aber niemanden an.

Der Rest hält: Ohne Änderung verlassen, sind Ergebnis, Zufallsfolge und Spielstand bytegleich, auch in eigenen Zufallsproben. Der Ersatz gilt bei Vereinen
mit Reihe und beim Nationalteam ab derselben Stelle wie im Original. Teile 1, 2 und 4 stimmen, die Felderzahlen der Spur auch.

## 2. Befunde

**P2-1 – Managerverein ohne Reihe: Die geänderte Aufstellung wirkt im laufenden Spiel nicht.**
[`LiveLineup.Apply`](https://github.com/kaaasi/eishockey-manager-redone/blob/58d647c0fdc83a53f2e3cab655ea4541bbaf4abf/src/EishockeyManager.Core/Spiel/MatchEngine.Intervention.cs#L119-L122)
kehrt ohne `team.Squad` sofort zurück. Ohne Reihe steht der Kader in `PenaltySquad`; aus ihm wählen Strafen, Verletzungen und Torschützen. Bisher war das
folgenlos, weil ein Eingriff eine Reihe brauchte. Der neue Halt öffnet die Aufstellung auch ohne Reihe, und die PR-Beschreibung nennt den Fall ausdrücklich.
- *Probe* (Core-Test, synthetische Daten, Manager 2, 5, 14; `Clubs[5]` und `Clubs[14]` mit `SetWatchMode(0)`; Verletzung wie in
  `InjuryLineupHaltTests.ForceInjury` in einer ersten Paarung mit `Row is null`; `BeginIntervention`, Ersatz mit `ClickPlayerInMatch` → `Assigned`,
  `EndIntervention`). Rot für Torhüter und Feldspieler:

  | Verletzt | Platz des Ersatzes in `club.Lineup` | in `PenaltyPlayers` | Spiele vorher → nach dem Tag |
  |---|---:|---:|---|
  | Torhüter | 1 | 0 | 0 → 0 |
  | Feldspieler | 131 | 0 | 0 → 0 |

- *Original* (Nachbildung von 0x38B8F über die Bytes von em.exe, Verein nicht in der Liste 0x233): 0x5434C läuft ebenso. Danach wählt 0x378C5 den Ersatz
  auf Platz 7 (ohne Ersatz: nicht gewählt), denn beide lesen dieselben Kaderplätze. Das Spiel zählt 0x41533 sofort (0x415B7–0x41622, nur gelesen).
- *Folge:* Der Ersatz kann in diesem Spiel weder bestraft noch verletzt werden (`PenalizedPlayer` verlangt einen Platz), und ihm fehlt ein Spiel im Zähler.
- *Vorschlag:* `PenaltyPlayers` statt `Squad` in `LiveLineup.Apply`, `MatchEngine.ApplyNationalLineup` (gleiche Bedingung, `MatchEngine.National.cs`,
  nicht nachgestellt) und beim Zählen (`CountPlacedInMatch`; `LiveCredits` wird für Vereine ohne Reihe gar nicht angelegt).

**P2-2 – Bundestrainer außerhalb des Spiels: Der Platz des Verletzten ist leer, meldet aber „Kein Platz mehr“.** `LineupGrid.Shown` blendet Verletzte jetzt
überall aus. Frei werden ihre Plätze aber nur in `ClickPlayerInMatch`;
[`NationalCoach.ClickPlayer`](https://github.com/kaaasi/eishockey-manager-redone/blob/58d647c0fdc83a53f2e3cab655ea4541bbaf4abf/src/EishockeyManager.Core/Nationalmannschaft/CupsNational.Lineup.cs#L286-L289)
prüft weiter `Formation[slot] is not null`.
- *Probe 1* (`GameModeTests.Create(7, false, true, 2)`, `Continue`, `AutoNominate`, `AutoFormation`, `SetAutoLineup(false)`, Torhüter `InjuredGames = 5`,
  Klick auf den Ersatztorhüter in die Torreihe): Head „Gitter leer, `NoRoom`“, Base „Gitter POOLSPIELER 1, `NoRoom`“.
- *Probe 2* (WM-Tag, „nur Weltkugel“, Verletzung erzwungen, Aufstellung ohne Änderung verlassen; Saat 7 und 19): Nach dem Spiel steht der verletzte Torhüter
  noch in `Formation`, das Gitter ist leer, der Klick auf den Ersatz ergibt `NoRoom`. Ein Klick auf den leeren Platz bewirkt ebenfalls nichts.
- *Original* (Nachbildung von 0x40364 bis 0x404E8, dann Aufstellweg ab 0x41273): Bei Kennwert 0 (außerhalb) und 5 (im Spiel) ist die Torzelle bei Status 2
  leer, und der Ersatz bekommt `+0x15` = 1 ohne Meldung. Bei Status 1 oder gesund kommt „Kein Platz mehr !“.
- *Folge:* Ohne „automatisch aufstellen“ bleibt der Platz bis zur Heilung leer, das Nationalteam spielt also weiter ohne Torhüter. Die Sperre gab es schon
  vorher; neu sind die falsche Anzeige und die Aussage im PR, der Ersatz gelte jetzt auch für das Nationalteam. Beim Verein tritt es nicht auf, weil
  `PlayerInjuries.AfterMatch` Verletzte nach dem Spiel herausnimmt.

**P3-1 – Drei Wege von Teil 3 ohne Test.** Diese Rückmutationen bleiben grün (Filter siehe Teil 3): `TakeInjuredOut` beim Nationalteam entfernt; `Resume` vor
dem Vorspulen mit Enter entfernt (`LiveMatchScreen`; der folgende `Step` wirft dann); `Resume` in `LiveRun.Release` entfernt. Der Code selbst ist in
meinen Proben für die ersten beiden richtig.

**P3-2 – Reihenfolge der Meldungen bei einer Verletzung in einer späteren Paarung ohne Test.** Mutation `_pairingsReported = 0` in `MinuteMessages`: 0 rot,
weil alle Tests die erste Paarung nehmen. Eigene Probe über 3 × 60 Tage: 6 solche Verletzungen, keine Meldung doppelt. Der Fall „Tor einer früheren Paarung
in derselben Minute“ kam dabei nicht vor.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` (alle drei Läufe, SDK 10.0.402, Ergebnis „bestanden“); CI auf dem Head: `build` grün.

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 6004 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3676 | 0 | 1107 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3677 | 2327 | 0 |

**Nachbildung am em.exe** (eigenes Skript mit `abweichungen/emu16.py`; 0x38B8F, 0x38A36, 0x378C5, 0x05B1A, 0x53C57, 0x5434C, 0x48E28 laufen aus den Bytes,
Zufall, Zeichnen und Aufstellung sind ersetzt):

| Fall | Ablauf ab der Verletzung 0x05B1A | Zählung danach (Verteidiger + Stürmer) |
|---|---|---|
| ohne Live-Anzeige (0x5A56 = 0) | 0x426BC → Versicherung; [0xA70E] bleibt auf dem Manager | 2 + 3 (nicht neu gezählt) |
| live, ohne Änderung | Reporter → 0x5434C (Modus 1) → 0x38A36 → 0x5353C → Versicherung; [0xA70E] zurück | 1 + 3 |
| live, Ersatz | ebenso | 2 + 3, schon in dieser Minute |
| zwei Manager in einer Paarung | beide nacheinander, jeder mit eigener Aufstellung | je 1 + 3 |
| Bundestrainer (Satz 5, Verein 54) | wie live, Manager 5 | 1 + 3 |
| Dauerlauf (0x1DB = 1) | wie ohne Live-Anzeige | 2 + 3 |

Die Zugfolge ist ohne Live-Anzeige und live ohne Änderung gleich. Beim Halt hat der Verletzte Status 2, `+0x0A` = 0 und behält `+0x15`. Das Remake folgt dem in
allen Fällen außer P2-1; den Dauerlauf hat es nicht.

**Eigene Proben am Remake** (temporäre Kopie des Heads):

| Probe | Ergebnis |
|---|---|
| 6 Saaten, 4 Manager (einer ohne Reihe), 260 Halte ohne Änderung verlassen, je Minute gegen den Zwilling ohne Halt | Zufallsströme je Minute und Spielstand je Tag gleich |
| Bundestrainer, WM-Tage, Torhüter und Feldspieler, bis 3 Verletzungen in einem Spiel | ohne Änderung bytegleich; Ersatz eingesetzt, 5 Feldspieler |
| Oberfläche mit Zufallsklicks, Geschwindigkeit 40 bis 70, Verein und „nur Weltkugel“ | 92 Aufstellungen, 13-mal Enter im Halt: kein Hänger, keine Ausnahme |

**Felder gegen das Original** (`verlauf-tag`, `hok export`, roher `hok diff`, `srand` +2 s; Base und Head selbst gebaut), Base → Head:

| Lauf | ohne Schalter | `EM_VERLAUF_MEISTERREST=1` |
|---|---:|---:|
| 12:00:00 | 38 → 37 | 19 → 18 |
| 16:37:00 | 38 → 34 | 15 → 11 |
| 18:26:00 | 35 → 31 | 8 → 4 |
| FILE84 Tag 1 | 156 → 156 | 6 → 6 |
| FILE84 Tag 2–6 | 30, 23, 1, 1, 1, unverändert | 29, 0, 0, 0, 0, unverändert |

FILE52 Tag 1–8 auf dem Head: je 0. FILE73 und `file80-weltkugel` habe ich nicht nachgemessen.

**Teile 1, 2, 4:** 0x42E93–0x42E9A kopiert Pool `+0x1B` ohne Blick auf die Rolle nach `+0x03`. DGROUP 0x4855 = „ (“, 0x4858 = „)“, 0x490F = Leerzeichen, also zwei
Leerzeichen. `zweige.py pruefen`: Rückgabe 0 (Base: 3 Fehler), `liste` bytegleich mit der CSV; von 456 geänderten Zeilen ändern nur 0x07353, 0x46BE2 und
0x46C0C die Zuordnung, alle drei stimmen mit Listing und Code überein.

**Rückmutationen** (`InjuryLineup*`, `SlotValues`, `PoolSlot`, `LineupShortMessages`, `NationalCoach*`, `NationalLineup*`, `MatchInjury`, `LiveIntervention*`,
`LiveSessionUmbau`): 17 Mutationen, davon 13 rot und 4 grün (P3-1, P3-2). Rot: Gegentore 0 (3), alter Text (1), kein Halt (11), Neuzählung entfernt (3),
`EndIntervention` übernimmt nicht (5), Platz bleibt belegt (5), `TakeInjuredOut` beim Verein entfernt (4), Ereignis erst nach dem Halt (3), Zwinkerzüge nicht
nachgeholt (1), Zwinkern aus dem gemeinsamen Strom (1), Bildschirm hält nicht (2), Meldung doppelt (1), Manager am Zug nicht zurückgestellt (3).

**Akzeptierte `[APPROX]`:** Torhüter vom Manager beginnt mit 0 Gegentoren; Vorspulen mit Enter/Escape öffnet keine Aufstellung mehr; Zwinkerzüge der
unterbrochenen Minute fallen erst an deren Ende (`LiveReporter.AttachWink`, vom Plan so verlangt).

**Annahmen, nicht geprüft:** die vier „weiteren Unterschiede“ der Übergabe, kein Pixelvergleich.

---

# Nachprüfung PR #1535 – verlauf-reste

Reviewer: Claude Opus 5.6 (frische Sitzung, geplanter Lauf) · Base `9828d592402005c5a12cbd22c2795c56d18679e2` · Head
`a8535906214be84d8aa2266bcfc96d0d78966af4` (gleich Übergabe und PR-Head; `git rev-parse HEAD` geprüft, `git status --porcelain` leer) ·
bisher geprüft `58d647c0fdc83a53f2e3cab655ea4541bbaf4abf`. `git range-diff`: Die neun alten Commits sind unverändert (`=`), geprüft sind die acht neuen
`3763fc59` bis `a8535906`.

## 1. Merge-Empfehlung: **nein**

P2-1, P2-2, P3-1 und P3-2 sind behoben, die vier „weiteren Unterschiede“ geklärt. Der Fixlauf bringt aber einen neuen Fehler mit (N-P2-1): Nach einer Heilung
können mehr als 22 Spieler eingesetzt sein. Vorher ging das nicht, und das Original verhindert es. Die Korrektur ist klein.

## 2. Befunde

**N-P2-1 – Mehr als 22 Eingesetzte nach der Heilung.** `DressedCount` lässt Verletzte jetzt weg
([Verein](https://github.com/kaaasi/eishockey-manager-redone/blob/a8535906214be84d8aa2266bcfc96d0d78966af4/src/EishockeyManager.Core/Kader/Squad.Lineup.Club.cs#L52-L70),
[Nationalteam](https://github.com/kaaasi/eishockey-manager-redone/blob/a8535906214be84d8aa2266bcfc96d0d78966af4/src/EishockeyManager.Core/Nationalmannschaft/CupsNational.Lineup.cs#L107-L111)),
der Verletzte bleibt aber in `_dressed`. Der Manager setzt auf den freien Platz einen anderen ein, nach der Heilung zählen beide.
- *Probe* (Core-Test): Aufstellung von Hand, 22 eingesetzt, Verletzung, Rechtsklick auf einen freien Spieler (`ClickPlayer(p, ref line, right: true)`),
  `PlayerInjuries.Heal`:

  | Fall | `58d647c0` | Head |
  |---|---|---|
  | Verein, verletzter Reservist | `RosterFull`, 22 | 22 → 21 → `Dressed` 22 → **23**; `LiveSquad.Create`: 23 eingesetzt |
  | Verein, verletzter Aufgestellter | 22 → 21 → `Dressed` 22 → 22 | ebenso (richtig, `RefillLineup` nimmt ihn heraus) |
  | Nationalteam, Reservist | `RosterFull`, 22 | 22 → 21 → `Dressed` 22 → **23** |
  | Nationalteam, Aufgestellter | `RosterFull`, 22 | 22 → 21 → `Dressed` 22 → **23** |

- *Probe ohne gesetzte Verletzung* (Manager mit Verein 2, `SetAutoLineup(false)`, bis zu 250-mal `Continue()`, davor je Tag Rechtsklick auf jeden freien, nicht
  eingesetzten Spieler; Saaten 1–4): `58d647c0` höchstens 22 in allen vier; Head mit Saat 2 ab Tag 32 **23**, sonst 22.
- *Original* (Nachbildung aus den Bytes, Reservist auf Platz 21): Zählung 0x4BE17(0, 3) vorher 22, nach 0x05B1A 21, ein anderer eingesetzt 22, nach der Heilung
  0x07C12 weiter **22**. Die Heilung setzt nur +0x09 und +0x0D zurück, +0x0A bleibt 0.
- *Abgrenzung:* Punkt (b) der Übergabe nennt, dass der Geheilte wieder eingesetzt ist, aber nicht die Folge für die Grenze 22. Diese Folge ist neu.
- *Folge:* Ein Mann zu viel im Spielkader; Anzeige „Eingesetzt: n“ und +0x0A im Export lesen denselben Wert (nur gelesen). Jeder weitere solche Fall kann noch
  einen hinzufügen (nicht nachgestellt).
- *Vorschlag:* Den Verletzten aus `_dressed` nehmen, sobald er sich verletzt, spätestens beim Neuaufstellen bzw. beim Einsetzen eines anderen: im Verein in
  `RefillLineup` auch die Reservisten, im Nationalteam entsprechend (Platz +0x15 bleibt davon unberührt). Das behebt auch Punkt (b).

**N-P3-1 – Vereinsfelder nach einem Eingriff per Klick auf Kopf oder Logo nicht neu.** Das Original ruft 0x952C am gemeinsamen Ende von 0x40364 (Datei
0x41513–0x4151A), also bei jedem Verlassen der Aufstellung. Das Remake ruft `OnLineupLeftInMatch` nur nach einer Verletzung, nicht in
[`EndIntervention`](https://github.com/kaaasi/eishockey-manager-redone/blob/a8535906214be84d8aa2266bcfc96d0d78966af4/src/EishockeyManager.Core/Spielstand/GameSession.Live.cs#L216).
- *Probe:* Verein mit Reihe, Torhüter im Eingriff vom Platz genommen, `EndIntervention`: `ClubFieldValues` Abwehr bleibt 80/80/48, `ManagedTeamValues` ergibt
  53/8/33; auch am Tagesende noch 80/80/48.
- *Einordnung:* Das war schon vor dem PR so. Das laufende Spiel rechnet mit den Spielern und stimmt; betroffen sind nur die gespeicherten Felder 0x18–0x1D. Dass sie
  im Original am Tagesende noch so stehen, habe ich nicht nachgebildet. Kein Hindernis für den Merge.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh --schnell` (SDK 10.0.402, „bestanden“); CI auf dem Head: `build` grün.

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 6073 | 0 | 0 |

**Gegenbeispiele aus dem Erstreview** (eigene Tests in temporärer Kopie):

| Befund | Ergebnis auf dem Head |
|---|---|
| P2-1, Torhüter und Feldspieler, Verein ohne Reihe, Saaten 1, 6, 11 | Ersatz auf dem Platz und eingesetzt in `PenaltyPlayers`, von `PenalizedPlayer` wählbar, Tor nicht offen. Spiele: Ersatz sofort + 1 und am Tagesende weiter nur + 1, Verletzter nicht erneut gezählt |
| P2-2, Probe 1 | `Assigned` für Torhüter, Verteidiger, Stürmer |
| P2-2, Probe 2 (WM-Tag, Saaten 7 und 19) | verletzter Torhüter steht nach dem Spiel noch in `Formation`, der Klick auf den Ersatz ergibt `Assigned` |

**Halt ohne Änderung:** 6 Saaten (21–26), 4 Manager, davon 1 oder 2 ohne Reihe, 61 Halte (16 ohne Reihe), 23.207 Minuten gegen den Zwilling ohne Halt:
Zufallsstrom je Minute und Spielstand je Tag bytegleich.

**Vereinsfelder gegen 0x952C** (Nachbildung mit echter Neuzählung 0x38A36; nur die Strafbankzählung 0x35540 ersetzt, 0): 400 zufällige Aufstellungen, auch ohne
Torhüter und mit sechstem Feldspieler. Felder 0x18–0x1D, Merker 0xDE16 und 0xCC37/0xCC38 stimmen in allen 400 mit `OnLineupLeftInMatch` überein.

**Zwinkerzüge gegen 0x52520:** Geschwindigkeit 50, 60, 70, beide Darstellungen, sieben Ereignisse, mit und ohne Vorlage: 78 von 78 gleich. Verletzung 3 Züge
(Darstellung 0) bzw. 1 (Darstellung 1); die Art der Verletzung erscheint im Original nicht, wie die Übergabe sagt. Geschwindigkeit bis 40 nur im Listing gelesen
(0x524D9: der Zug fällt vor der Verzweigung).

**Weitere Unterschiede der ersten Übergabe:** 1 (Reporter) siehe oben. 2 (Versicherungsmeldung) und 3 („Eingesetzt“ 22 → 21 → 20) stimmen mit
`r35_verletzung.py` überein, das ich selbst ausgeführt habe. 4 (Zweigliste): `zweige.py pruefen` Rückgabe 0; die zehn Zweige zu Z-51 habe ich nicht einzeln geprüft.

**Felder gegen das Original** (`verlauf-tag`, `hok export`, roher `hok diff`, `srand` +2 s; `58d647c0` und Head selbst gebaut), auf beiden Ständen gleich:

| Lauf | ohne Schalter | `EM_VERLAUF_MEISTERREST=1` |
|---|---:|---:|
| 12:00:00 / 16:37:00 / 18:26:00 | 37 / 34 / 31 | 18 / 11 / 4 |
| FILE84 Tag 1 | 156 | 6 |
| FILE52 Tag 1–8 | je 0 | – |

FILE84 Tag 2–6, FILE73 und `file80-weltkugel` habe ich nicht nachgemessen.

**Rückmutationen** (`InjuryLineup`, `NationalInMatch`, `NationalCoach`, `PoolSlot`, `MatchInjury`, `LiveIntervention` in Core und UI; unverändert 136 und 21 grün):
14 Mutationen, alle rot. P2-1: Übernahme (2), Zählung beim Anpfiff (2), Zählung beim Einwechseln (4), Nationalteam (2), nur Neuzählung (3). P2-2 (2). P3-1: Nationalteam im
Spiel (4), `Resume` vor Enter (1), `Resume` in `Release` (1). P3-2 (1). Dazu Zwinkerzug vor dem Ereignistext (1), Versicherungstext (1), Bestrafte mitgezählt (1),
Verletzte mitgezählt (2).

**Akzeptierte `[ABWEICHUNG]`:** „Verletzt:“ statt des nicht gefüllten Puffers mit Darstellung 1. Neue `[APPROX]` bringt das Delta nicht.

**Nicht geprüft:** die Punkte (a), (c) und (d) der zweiten Übergabe, kein Pixelvergleich.
