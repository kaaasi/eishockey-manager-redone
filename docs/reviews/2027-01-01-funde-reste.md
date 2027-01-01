# Review PR #1614 – Spur `funde-reste` (Runde 36)

Base `3f8b6867cbdcf6fde003ed4baf99d398c1daae12` · Head `05dc87662759ae7cb15f56bd5e9da09411472efb` · Erstreview, unbeaufsichtigt ·
Reviewer: Claude Code (Opus 5.6), frische Sitzung ohne Mitarbeit am PR. Checkout nachgewiesen (`git rev-parse HEAD` = Head, `git status` leer).

## 1. Merge-Empfehlung: **ja**

Gilt für genau diesen Head. Kein P0, P1 oder P2. Soll 18 Punkte aus #1604, Ist 18: 14 behoben, 1 auf `main` schon erledigt, 1 bewusst wie bisher
(Zahlenpfeile, R36-E1), 1 Frage an den Nutzer, 1 erwartet offen (Ziehen im Vertragsfenster). Alle drei Testläufe wie verlangt, 110 von 110 Verlaufstagen
bytegleich mit der Base, kein Bild schlechter. Die Taktik stimmt in 1.624 Zufallsabläufen mit em.exe überein. Zwei P3 betreffen nur Tests.

## 2. Befunde

P0, P1, P2: keine.

### P3-1 – Angriff nach „SEMI“ → „AUTOM.“ im laufenden Spiel: Der Anschluss ist ungetestet

[`MatchEngine.Minutes.cs` Z. 263](https://github.com/kaaasi/eishockey-manager-redone/blob/05dc87662759ae7cb15f56bd5e9da09411472efb/src/EishockeyManager.Core/Spiel/MatchEngine.Minutes.cs#L263)
(`FollowTactics`). Die Rechnung `Tactics.FollowedAttack` ist geprüft, ihr Aufruf im Spiel nicht.

- *Probe:* dort `FollowedAttack` durch `EffectiveAttack` ersetzt (Stand der Base), dann `dotnet test` mit Originaldaten: Core 4.433 und UI 2.125 Tests, **0 rot**.
  Beim Einsatz wird dieselbe Rückschaltung rot (`Automatik_ImHalt_WirktErstImNaechstenSpiel`).
- *Verhalten am Head:* richtig, siehe Abschnitt 3.
- *Vorschlag:* in `Automatik_ImHalt_WirktErstImNaechstenSpiel` auch den Angriff umschalten und `team.AttackLevel` je Minute prüfen.

### P3-2 – Ein Fall des Tests zu „Angriff 0“ ist auch ohne Fix grün

[`MannschaftFundeTests.cs` Z. 213–231](https://github.com/kaaasi/eishockey-manager-redone/blob/05dc87662759ae7cb15f56bd5e9da09411472efb/tests/EishockeyManager.Core.Tests/Lineup/MannschaftFundeTests.cs#L213-L231)
(`Blockreiter_DannSemi_BehaeltAngriffNull`).

- *Probe:* in `Squad.Tactics.cs` bei `keepAttack` das `keepEffort ||` entfernt (Stand der Base): `matchBetween: true` rot, **`matchBetween: false` grün**.
- *Ursache:* Auch Block 1 hat dort Angriff 0. Nach „AUTOM.“ stehen deshalb Nullen in der gezeigten Zeile, und die falsche Übernahme ändert nichts.
- *Vorschlag:* Block 1 vorher einen Angriff ungleich 0 geben. Der Fix selbst ist durch den anderen Fall und den Vergleich mit em.exe belegt.

### Erwartet offen, bestätigt

- **Ziehen vom Knopf auf ein Feld im Vertragsfenster:** `ContractDialog.cs` Z. 106 trägt weiter `[APPROX]`. R36-E6 (Nutzer, 01.01.2027) verlangt `[ABWEICHUNG]`, einen Test
  und die Zuordnung „bewusst anders“. Die Leitstelle hat das um 06:20 Uhr (UTC) im PR beauftragt; die Spur hat es wegen ihres Startaufrufs nicht umgesetzt. Kleiner Folgeauftrag.
- **Frage Laden/Sichern (Nr. 5):** In 0x5E5ED–0x5E6AA gelesen: Der Linksklick übernimmt den Namen ohne Blick auf die Endung. Der Code ist unverändert; entscheiden muss der Nutzer.
- **`zweige.py liste --write`:** bleibt bei `version-092`.

### Hinweise ohne Befund

- **Nr. 10, für den Nutzer:** Die unsichtbaren Pfeilflächen der WM-Gruppenseite im Spielablauf sind wie im Original (N4 bestätigt); der PR nennt sie selbst als möglichen Fehler.
- **„Übrige Bilder unverändert“** in der Beschreibung stimmt nicht ganz: Auch `05_finanzen_folge01_00508`, `06_aufstellung_folge01_00528` und `07_taktik_folge10_00300` aus
  `pixel-verein` ändern sich (191, 267 und 3.825 Pixel). Es sind dieselben drei Bildschirme, die gegen die DOSBox-Bilder besser werden.
- **Eigene Werte und „AUTOM.“:** Wer nach einem Spieltag mit „AUTOM.“ ohne Reiterklick auf „SEMI“ stellt, bekommt die Zeile der Automatik. Das ist wie im Original,
  bestand schon vorher und gilt seit dem Review zu #1589 als gewollt (Z3-01a); der PR ändert daran nichts.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` am Head, SDK 10.0.402, Ergebnis „bestanden“ (samt Kommentarprüfung); CI `build` zum Head grün:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 6799 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 4033 | 0 | 1259 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 4034 | 2765 | 0 |

**Punkte aus #1604** (Nummern der PR-Tabelle). `r36_funde_reste.py` habe ich ausgeführt, die Ausgabe trägt N1 bis N5. „Rot“ heißt: Änderung zurückgenommen, Test schlägt fehl.

| Nr. | Original | Test ohne Fix |
|---:|---|---|
| 1 | 0x41742–0x417CB gelesen: Linien gelöscht, dann Rückgabe | rot (Transferliste, Aufstellung) |
| 2 | N1, 400 von 400 Linien; DOSBox-Bilder | rot (Linie, Reihenfolge) |
| 3 | 0x4B6C6: Höhe 0x26; DOSBox-Bilder | rot |
| 4 | 0x28A7E–0x28ACF gelesen: 38 < y < 235, x < 45 oder 136 < x < 178, Teiler 51 | rot (4 Links-, 2 Rechtsklicks) |
| 6 | N1, `pixel_finanzen`; Firmen-Info: Video `oberflaeche_0745`, Kanten und Schatten an denselben Spalten und Zeilen | rot |
| 7 | N2; drei DOSBox-Läufe (#1588, Auftrag NUC 7) | rot (Einsatz; Angriff nur die Rechnung, P3-1) |
| 8 | N2; DOSBox | entfällt, Marke vorhanden |
| 9 | `pixel_taktik`, `pixel_aufstellung`: 0 Pixel | rot (4 Tests) |
| 10 | N3, N4 | rot (3 Fälle; WM-Seite) |
| 11 | N5; 0x4BEF9–0x4BFD8 gelesen | rot (19 von 19 Dateien) |
| 13, 15 | Remake | rot (`ListPrice` und `PriceWithOffer` je einzeln; `managers[0]` 2 Fälle) |
| 14 | Zufallsabläufe unten | rot (1 von 2 Fällen, P3-2) |
| 16 | – | `ModulzugriffeTests` grün im Gesamtlauf |
| 17 | nur Kommentar, gelesen | – |
| 18 | Remake | gelesen, Test grün; nicht zurückgeschaltet, kein Windows |

**Besonders geprüft:**

| Punkt | Ergebnis |
|---|---|
| Eigene Taktikwerte | 2.000 Zufallsabläufe im Halt (1 bis 7 Schritte: Modus Einsatz/Angriff vor und zurück, Reiter 1–4; rund ein Drittel der Blöcke mit Angriff 0) gegen 0x47F2B. Ohne Klick auf den schon gewählten Reiter (die Oberfläche übergeht ihn) bleiben 1.624: eigene Werte aller vier Blöcke **0 Abweichungen** |
| Nachführen im Spiel 0x939A | danach je fünf Spielstände, Einsatz und Angriff: **0 von 1.192** Abläufen abweichend. Nicht gezählt sind 432 mit Reiterklick bei „AUTOM.“ (237 anders, bekannte Abweichung Z3-02) |
| Zahlenpfeile | `StepEffort`, `StepAttack` und `StepMinutes` unverändert, kopieren nichts; Original kopiert (N2) |
| Tote Stellen zwischen Knöpfen | kein Knopfpaar der 19 Dateien grenzt direkt aneinander, Lücken 1 bis 4 Pixel. Linke Spalte und oberste Zeile wirken bei allen Knöpfen wie der Punkt direkt daneben (Bildschirm, Ergebnis, Bild, Spielstand) |
| Bilder vorher/nachher | 135 Bilder aus 16 Abläufen mit Base und Head erzeugt: 32 geändert, keines schlechter gegen das Original; `pixel_taktik` 3.871 → 0, `pixel_aufstellung` 271 → 0, `pixel_finanzen` 448 → 288, `hauptmenue_vorher` 16 → 0, `zug_spieler2` 765 → 106 |
| Verläufe | FILE52 (8), FILE73 (15), FILE84 (6), `file80-weltkugel` (10), FILE94 (61), FILE10 (10): HOK und Zugprotokoll an allen 110 Tagen gleich mit der Base; Abweichungen zum Original je Verlauf gleich viele |
| Abdrücke | eingefrorene Stände der Stufe 82 entpackt verglichen: nur `AssistSlot` und Prüfsumme neu. Sollabdruck der Live-Sitzung: ohne Schreiben des Felds rot |
| Fremde Tests | `FollowTactics_…` und `WholeDay_…`: gelesen, Begründung trifft zu (0x939A liest die Zeile aus 0x8365; neuer Merker) |
| Länder ohne Bundestrainer | `LegacyStart()` in `MatchEngine.National.cs` nötig: mit `new Tactics()` 8 Tests rot |
| Öffnen und Zeichnen | Taktik, Aufstellung, Verträge, Transfer, Finanzen, Werbung nach einem Spieltag geöffnet, 40 Bilder mit Mausbewegung: Spielstand bytegleich |
| `zweige.py pruefen` | Rückgabe 0, 5.935 von 5.935 zugeordnet, `fehlt` 0, `offen` 0 |

**Akzeptierte `[APPROX]`:** keine neuen; der Eintrag zur Kurslinie entfällt zu Recht.

**Annahmen, nicht geprüft:** Ordnerdialog unter Windows, Prüfschritte (a) bis (c) der Übergabe; der Bundestrainer beim Umschalten im Halt (gleicher Code, in DOSBox nicht
gemessen). Bei den Zufallsabläufen habe ich die Zeile der Spielvorbereitung gesetzt, nicht ausgeführt; 0x8365 selbst zeigt N2. Unzuverlässige Tests sind nicht aufgefallen.
