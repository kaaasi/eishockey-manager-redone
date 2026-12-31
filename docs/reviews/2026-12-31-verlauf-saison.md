# Review PR #1596 – Spur `verlauf-saison`

Base `556c670bb2a2eed17eba311153c50b407f0c6245` · Head `7c57091932beaf26e736e6183266946c8718ddf3` · Erstreview, Checkout nachgewiesen (`git rev-parse HEAD` = Head,
Arbeitsbaum leer) · Reviewer: Claude Code (Opus 5.6), frische Sitzung ohne Mitarbeit am PR. Der Head steht im Nachtrag zur Übergabe; gegenüber `51a2cfff` nur Doku und ein Testkommentar.

## 1. Merge-Empfehlung: **ja**

Die Angaben halten der eigenen Messung stand: Der Zufallszustand ist nach allen 71 Tagen gleich dem Original, kein Tag und kein älterer Verlauf ist schlechter als auf der Base.
Die Regeländerungen folgen em.exe und nicht nur dem Vergleich; das zeigt die Nachbildung aus den Bytes. Offen sind vier P3.

**Vor dem Merge nötig, kein Befund dieses Reviews:** Der Nutzer hat während des Reviews entschieden, dass Gegentore im Torhüterwert nicht zählen (R36-E5, Kommentar im PR). Der Head rechnet
noch wie das Original. Seit dem Merge von #1590 gibt es außerdem einen Konflikt mit `main`, nur in `ModulzugriffeTests.cs` (`git merge-tree`). Beides gehört in den Fixlauf, danach folgt die Nachprüfung.

## 2. Befunde

P0, P1, P2: keine.

### P3-1 – Rest „Strafbank“ an Tag 48 ist falsch begründet

[`dosbox-verlauf.md` Z. 68](https://github.com/kaaasi/eishockey-manager-redone/blob/7c57091932beaf26e736e6183266946c8718ddf3/docs/analyse/dosbox-verlauf.md?plain=1#L68), Testkommentar
[`VerlaufFile94Tests.cs` Z. 39](https://github.com/kaaasi/eishockey-manager-redone/blob/7c57091932beaf26e736e6183266946c8718ddf3/tests/EishockeyManager.Core.Tests/Random/VerlaufFile94Tests.cs#L39)
und PR-Text nennen die Tore auf freie Plätze einen Fehler des Originals, den das Remake nicht nachbaut. Es ist umgekehrt: Das Remake schreibt sie gut, und zwar nur mit dem Vergleichsschalter.
*Beleg:* `emtool hok diff TAG48.HOK out.HOK` (Original → Remake): Pool 0 +0x1B `0E → 12`, Satz 2 Platz 4, 18 und 24 +0x03 `00 → 01`, `00 → 01`, `01 → 03`. Im Original bleiben die drei
Plätze von TAG47 zu TAG48 gleich. Der Abschnitt zu FILE73 derselben Datei (Tag 1 und 12) beschreibt es richtig. Im Spiel wirkt der Schalter nicht.
*Vorschlag:* Begründung von dort übernehmen.

### P3-2 – Zwei Angaben der Tabellen sind mit verschiedenen Schaltern gemessen

[`dosbox-verlauf.md` Z. 72](https://github.com/kaaasi/eishockey-manager-redone/blob/7c57091932beaf26e736e6183266946c8718ddf3/docs/analyse/dosbox-verlauf.md?plain=1#L72): `file80-weltkugel`
Tag 9 und 10 stehen mit 910 Feldern. Die Aufnahme lässt den WM-Kader an Tag 8, 9 und 10 leer; der Schalter wurde nur für Tag 8 gesetzt.
*Beleg:* Szenario `verlauf-tag` am Head, Tag 8, 9, 10: mit `EM_VERLAUF_OHNE_AUTO=1` 1, 1, 1 Felder, ohne 910, 910, 910; die Base hat mit dem Schalter ebenfalls 1, 1, 1.
FILE94 Tag 60 und 61 (27 → 4, 1 → 0): „vorher“ ohne, „nachher“ mit `EM_VERLAUF_MEISTERREST=1`. Mit gleichem Schalter sind es 6 → 4 und 0 → 0, ohne ihn 27 → 25 und 1 → 1.
*Vorschlag:* „1, 1, 1 (Tag 8–10 mit `OHNE_AUTO=1`)“ und Tag 60, 61 mit gleichem Schalter angeben.

### P3-3 – Leihgehalt rechnet mit den Zählern des Markt-Platzes (schon auf der Base, im PR genannt)

[`Contracts.cs` Z. 111](https://github.com/kaaasi/eishockey-manager-redone/blob/7c57091932beaf26e736e6183266946c8718ddf3/src/EishockeyManager.Core/Kader/Contracts.cs#L106-L114). Dieselbe Ursache,
die der PR für den Listenwechsel behebt.
*Beleg em.exe* (0x42CB1 mit Art 99 aus den Bytes, Würfe ersetzt, Faktor 100, gleiche Tendenz, Stände TAG20, TAG40, TAG52): Das Gehalt ist bei allen 22 Markt-Plätzen der Wert am **neuen** Platz.
Bei zwei Torhütern weicht der Wert am Markt-Platz ab (48.600 statt 46.200 und 121.800 statt 117.900 Drittel-DM).
*Beleg Remake* (roter Test): Markt-Spieler mit 40 Vereinsspielen und Strafen 3/4, Saat 1: `Contracts.LoanSalary` = 14.400 DM, mit `PlayerValue.NewSlotValues` und demselben Wurf 9.900 DM.
*Vorschlag:* `NewSlotValues` mit dem gezogenen `SlotStart` verwenden.

### P3-4 – Drei Änderungen ohne Test

Zusammen zurückgenommen bleiben alle 6335 Tests grün:
[`TurnManager.cs` Z. 20](https://github.com/kaaasi/eishockey-manager-redone/blob/7c57091932beaf26e736e6183266946c8718ddf3/src/EishockeyManager.Core/Spiel/MatchEngine.TurnManager.cs#L20) und
[`Scoreboard.cs` Z. 177](https://github.com/kaaasi/eishockey-manager-redone/blob/7c57091932beaf26e736e6183266946c8718ddf3/src/EishockeyManager.Core/Spiel/MatchEngine.Scoreboard.cs#L177) (`SameRun` → Vergleich des
Wettbewerbs), [`Contracts.cs` Z. 94](https://github.com/kaaasi/eishockey-manager-redone/blob/7c57091932beaf26e736e6183266946c8718ddf3/src/EishockeyManager.Core/Kader/Contracts.cs#L94) (`fromManager` → `false`).
*Vorschlag:* ein Tag mit einem Manager in den Play-offs und einem in der Aufstiegsrunde (eine Liste, zwei Reihen, ein Merker); Kauf eines Torhüters von einem Manager. Der zweite Test hängt an R36-E5.

### Erwartet offen – bestätigt

- **Mitschnitte:** Es fehlt keiner; alle sieben liegen vor und sind gleich.
- **`funde`-Spuren:** nicht geprüft, keine Überschneidung mit den neun Ursachen gesehen.

## 3. Ausgeführte Prüfungen

### Felder je Tag (Szenario `verlauf-tag` aus dem Stand des Vortags, `emtool hok diff`; FILE94 mit `EM_VERLAUF_MEISTERREST=1`)

| Verlauf | Base | Head |
|---|---|---|
| FILE94, 61 Tage | 32 Tage ungleich, höchstens 797 Felder; Zustand an 39, 44, 54, 55, 57, 58, 59 anders | 17 Tage, 1–22 Felder, Zustand immer gleich |
| davon Tag 1, 2, 3, 6, 8, 14, 18, 25, 26 | 22, 19, 14, 7, 1, 5, 3, 12, 10 | 22, 19, 14, 7, 1, 5, 1, 10, 7 |
| davon Tag 30, 36, 46, 48, 55, 57, 59, 60 | 10, 4, 6, 13, 321, 797, 46, 6 | 8, 4, 6, 13, 4, 13, 3, 4 |
| davon Tag 5, 7, 9, 21–24, 29, 39, 42, 44, 45, 54, 56, 58 | 1, 3, 1, 1, 1, 1, 9, 34, 41, 2, 23, 2, 35, 2, 297 | alle 0 |
| FILE94 Tag 60, 61 ohne `MEISTERREST` | 27, 1 | 25, 1 |
| FILE10 „nur Fahne“, 10 Tage | Tag 7: 12, sonst 0 | Tag 7: 11, sonst 0; Zustand immer gleich |
| FILE52 / FILE84 (`MEISTERREST=1`) | alle 0 / 6, 29, 0, 0, 0, 0 | gleich |
| FILE73 | 5, 24, 0, 0, 0, 2, 0, 0, 0, 0, 0, 7, 0, 7, 0 | gleich |
| `file80-weltkugel` | 1, 1, 1, 1, 1, 1, 2, 1, 1, 1 | gleich |

Die übrigen 28 Tage von FILE94 haben auf beiden Ständen 0 Felder. **Mitschnitte:** 143.002 Züge, Strom und Ergebnis am Head alle gleich; andere Grenzen nur an 0x3A0E4 (je sechs, Tag 39 und 54).
**Reste:** D294 weicht in allen 19 Sätzen erst hinter dem ersten Nullbyte ab. AB7B (Tag 8, 18) ist das 0:0 aus 0x34B3E, Tag 60 sind die vier Gegnerfelder der bekannten `[ABWEICHUNG]`, Tag 48 siehe P3-1.

### Ursachen: Nachbildung am em.exe (`emu16.py`, Speicher aus den Ständen des Originals) und Rückschaltung

Rot = von 22 Fällen in `VerlaufFile94Tests`, eine Änderung zurückgenommen.

| Ursache | em.exe | rot |
|---|---|---|
| Torhüterwert | 0x49D36 liest +0x03 ohne Abfrage der Rolle; Pool 19 an Tag 30: 117.900, mit +0x03 = 0 87.900 | 10 |
| Neuer Markt-Platz / Klasse nach Satz | alle neuen Plätze der zehn Tage: 0x49D36 = gespeicherter Preis und Gehalt, Spiele und Strafen 0; 0x34FD5: Satz 52 → 4, 53–63 → 1 | 4 / 1 |
| Play-offs und Aufstiegsrunden | 0x31A0A ruft 0x36B5D bei 0xCCA3 = 0 und 2 mit Maske 0xC, sonst 4 | 2 |
| Auslosung ohne Zufall | 0x30427(1) und (3): kein Aufruf von `random` | 1 |
| Gruppenplätze, drittes Paar, Platzliste, Termine, Zeile 0x5D7B | 0x30427: 0x5D5B alle 0xFF, drittes Paar = 0x5D7B + 4/5, 0xCD88 = 0…5; 0x31A61 gelesen | 2 / 2 / 2 / 3 und 2 / 1 |
| Anzeigereihe Penaltyschießen | 0x3929E–0x39349: 0xA88D alle 0xFF | 1 |
| Play-off-Felder: Marke, Siege, 0x5C4B, nächstes Spiel, Platz 23, 0xD0E5, Setzung | 0x37761, 0x317E8–0x31833, 0x31BED–0x31C46, 0x3194D–0x3197A gelesen | 1 / 3 / 1 / 1 / 3 / 4 / 1 |
| Ernennung und Würfe nach den Menüs | ab 0x55399: Menü 0, Menü 1, 0x34769(0x7F), dann sechs Würfe, dann 0x55570 | 3 |
| Endspiel 0:0 | 0x34B3E überschreibt 0x64 mit 0 | 1 |
| Satznummern: 0x38B / Oberliga-Austausch | nur an TAG59 → TAG60 geprüft | 4 / 2 |

### Besonders geprüft

- **Abdrücke:** Alle Ursachen zusammen zurückgenommen, bestehen `RngTwinProbeTests`, `GameModeTests`, `JugendTeamsTests`, `SpielberechnungAnschlussTests` und `DebCupDrawFlowTests` mit den **alten** Werten
  der Base (52 von 52). Eine weitere, ungenannte Ursache gibt es also nicht.
- **Andere Saaten:** Mit den alten Saaten sind alle sechs Dateien rot. Bei fünf nennt die Meldung den Grund aus dem Kommentar (z. B. WM-Spiel 33:0, Stadionschaden, kein Angebot in der
  WM-Schleife), `PixelWettbewerbeTests` meldet nur ungleiche Pixel; dort habe ich die Ursache nicht einzeln geprüft.
- **`ModulzugriffeTests`:** elf Paare gestiegen, jede Grenze ohne Reserve gleich dem Istwert, Schreibstellen nirgends mehr. Ich halte das für vertretbar: Der größte Anstieg (+14) sind Exportfelder.
- **Saisonwechsel, Mehrsaisonprobe:** `VierSaisonwechsel_…` und `RngTwinProbeTests`, je passiv und aktiv, grün.
- **Spielstände der Base** (nach Tag 54, 55, 57 und 59 gesichert, `tag.ems`): Der Head lädt sie und spielt bis zum Saisonende, mit Meister und je zwölf Gruppenspielen.

### `tools/pruefen.sh` (alle drei Läufe, eigener Build des Heads)

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 6335 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3834 | 0 | 1171 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3835 | 2500 | 0 |

Ergebnis: bestanden (SDK 10.0.402). CI auf dem Head grün. Kein Pixelvergleich: Geändert ist nur, welche Live-Seiten ein Termin zeigt.
**Akzeptierte `[APPROX]`:** Torhüter eines Managers am neuen Platz mit 0 Gegentoren (die Rangliste 0x25E6E fehlt); Europapokalgruppen nacheinander.
