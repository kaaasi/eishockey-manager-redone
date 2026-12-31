# Review PR #1594 – Spur `funde-bedienung`

Base `556c670bb2a2eed17eba311153c50b407f0c6245` · Head `efb52fcc68fcbee95ff3683c7a507d4dc47672b7` · Erstreview, Checkout nachgewiesen (`git rev-parse HEAD` = Head,
Arbeitsbaum leer) · Reviewer: Claude Code (Opus 5.6), frische Sitzung ohne Mitarbeit am PR.

## 1. Merge-Empfehlung: **ja**

Alle acht Nummern sind umgesetzt (Soll 8, Ist 8) und stimmen mit dem Original überein, außer an den vom Nutzer entschiedenen Stellen (R36-E2, R36-E4) und dem
schon vorher bewusst gesperrten Wappenfeld bei „nur Weltkugel“. In Laden/Sichern trifft jeder Klick die markierte Datei; „LÖSCHEN“ und Überschreiben trafen
in 4.704 Rückfragen nie eine andere. Offen sind zwei P3, die den Merge nicht aufhalten.

## 2. Befunde

P0, P1, P2: keine.

### P3-1 – HOK-Export kürzt den Namen des Bundestrainers um das 19. Zeichen

[`OriginalExport.National.cs:39`](https://github.com/kaaasi/eishockey-manager-redone/blob/efb52fcc68fcbee95ff3683c7a507d4dc47672b7/src/EishockeyManager.Core/Originalstand/OriginalExport.National.cs#L39)
schreibt den Namen in Satz 5 weiter mit `OriginalSaveWriter.Name` (höchstens 18 Zeichen). Der PR hat nur die beiden anderen Stellen auf `ManagerName` umgestellt.
Erst die neue Länge von 19 Zeichen macht das sichtbar.

*Beleg Remake* (Wegwerftest: „nur Weltkugel“, Name „Willi Fillilli Jill“ mit 19 Zeichen, „Los jetzt!“, `OriginalExport.Export`, dann `OriginalSaveGame.Read(hok).Block("965B")`,
je 19 Byte ab Satz 0 und Satz 5): Der Test ist rot, erwartet `("Willi Fillilli Jill", "Willi Fillilli Jill")`, erhalten `("Willi Fillilli Jill", "Willi Fillilli Jil")`.
*Beleg Original:* 0x5546B bis 0x55482 (Ernennung) in `emu16.py` mit demselben Namen in Satz 0: Satz 5 enthält alle 19 Zeichen.
*Folge:* nur im exportierten Original-Spielstand; der Remake-Spielstand und der Import (Name aus dem Managersatz) sind nicht betroffen.
*Vorschlag:* dort ebenfalls `ManagerName`; `Name_19ZeichenBleibenErhalten` um den Fall „nur Weltkugel“ ergänzen.

### P3-2 – Kein Test hält das Wappenfeld bei „nur Weltkugel“ und offener Kopfwahl gesperrt

[`SetupScreen.cs:451`](https://github.com/kaaasi/eishockey-manager-redone/blob/efb52fcc68fcbee95ff3683c7a507d4dc47672b7/src/EishockeyManager.UI/Screens/SetupScreen.cs#L451)
ist richtig, aber ungeschützt: `NurWeltkugel_OffeneKopfwahl` prüft nach dem Klick aufs Wappenfeld nur, dass **ein** Fenster offen ist; die Vereinswahl gilt dort auch.

*Beleg:* Mutation `if (crest && WithoutClub)` → `if (crest && x < 0)`: Alle 100 Fälle der fünf Testklassen bleiben grün.
*Vorschlag:* nach dem Klick aufs Wappenfeld direkt einen Kopf wählen und prüfen, dass er gilt.

### Erwartet offen (bestätigt)

- Funde der übrigen `funde`-Spuren: 172 Zweige stehen auf `fehlt`, darunter 0x0BCBA (Gehalt, `funde-vertrag-markt`).
- Laden/Sichern bleibt nach „Bloß nicht !“ und nach Fehlern offen (`[ABWEICHUNG]`), die gewählte Datei ist weiß (`[REMAKE]`): beides nach R36-E2 markiert.
- Die drei „weiteren Unterschiede“ der Übergabe (Höhe der Nachrichtenleiste, Lücke zwischen den Kopffeldern ohne offenes Fenster, andere Dateien nicht wählbar)
  sind keine Funde dieser Spur. Die Leitstelle muss entscheiden, ob sie als Issue geführt werden.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` (alle drei Läufe), SDK 10.0.402, Ergebnis „bestanden“:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 6367 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3838 | 0 | 1183 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3839 | 2528 | 0 |

**Gegenbeispiele je Fund.** Neue Tests auf altem `src` (Base): 46 von 100 Fällen rot, auf dem Head 0. „Emulator“ = Bytes von `em.exe` in `emu16.py`, eigenes Skript.

| Fund | Original | Remake auf dem Head | rot ohne Fix |
|---|---|---|---|
| Z1-05 | Emulator 0x5E221–0x5E269, x 30–299, y 48–174: Zelle überall gleich `EntryRect` | siehe unten | `Klick_…`, `Rechtsklick_GiltDerMarkiertenZeile` |
| Z1-06 (Name) | `r36_bedienung.py` erneut: W 12, A 15, i 19, Zeichenliste | gleiche Längen und Zeichen | `Name_…` (3 Tests) |
| Z1-07 | 0x5BAEA, 0x5C489: vorhandener Beleg (`2026-12-31-zweige-1.md`) | nur Marke, kein Verhalten geändert | entfällt (nur Marke) |
| Z1-11 | Bild `a338_1`: alle 46 Einträge samt `EM.EXE` und `INFOFILE` mit 0 abweichenden Pixeln | gleich | `Farben_JeArtDesEintrags` |
| Z-57 | Emulator 0x28A6D–0x28FD2, 24.720 Klicks | siehe unten | 6 Tests in `SetupAuswahlOffenTests` |
| R36-E4 | Emulator: leert immer Zeile 1 | leert die angeklickte Zeile | `…LeertDieAngeklickteZeile`, `…LeertDieseZeile` |
| Z3-12 | `r36_bedienung.py` erneut: x 301–319, y 209–219 und 220–229; Bild `file37a_1`: Pfeile 0 von 416 Pixeln abweichend | gleich | alle 3 Tests in `NachrichtenPfeileTests` |
| Z3-22 | Emulator 0x433AE–0x4353C: „A#“ 1, „#“ 1, „A##“ 2, „A##B“ 3, „A#\n“ 2, 27 Zeilen 1, 27 Zeilen + „B“ 2 Seiten | gleich | `Layout_…` (2 Tests) |

**Besonders geprüft (Wegwerftests in einer Kopie):**

- **Laden/Sichern:** 120 Dateien (`.ems` und `.HOK`), zwei Punkteinträge, ein Ordner, eine andere Datei; drei Seiten, je Seite x 41–267 und y 52–167 pixelweise: 77.316 Klicks,
  0 Abweichungen bei Auswahl, „FILENAME“ und Marker. Rückfrage „LÖSCHEN“ und Überschreiben an x 43, 122, 123, 202, 203, 265 in jeder Pixelzeile jeder Seite:
  1.680 (Laden) und 3.024 (Sichern), 0 falsche Dateien. Bestätigtes Löschen auf Seite 3 (erste und letzte Pixelzeile zweier Zeilen) entfernt genau diese
  Datei, bestätigtes Überschreiben ändert genau eine.
- **Z-57 und R36-E4:** Kopf- und Vereinswahl offen, Zeilen 1 und 3 gefüllt, beide Tasten, 15 x-Werte an den Grenzen, jedes y 34–239, beide Modi. Mit Fahne: 0 Unterschiede zum
  Original (Fenster, Zeile, geleerte Zeile). Bei „nur Weltkugel“ nur die gewollten: Rechtsklick leert die angeklickte statt der ersten Zeile, Linksklick aufs Wappenfeld ohne Wirkung.
- **Managername:** Ein Name aus 19 Zeichen, „ÄÖÜäöüß“, „Jörg Müßig-Ä“ und 16-mal „W“ (96 Pixel, bisher erlaubt) überstehen Sichern, Laden, HOK-Export (Kopf und Managersatz) und Import;
  der Kopf an +0x13 bleibt richtig. 25 Zeichen bleiben im Remake-Spielstand und werden im HOK auf 19 gekürzt. Hauptmenü und „Neuer“ öffnen mit allen fünf.
- **Zweige:** `zweige.py gamedata/em.exe pruefen`: 5.935 von 5.935 zugeordnet, keine Meldung, Rückgabe 0. Die 41 geänderten Zeilen gehören alle zu den Funden der Spur.

**Mutationen** (20, je einzeln, fünf Testklassen mit 100 Fällen): 19 rot – Zeilen- und Spaltengrenze, Farbe 1, Breite ohne Folgezeichen, Zeichen „-“, Länge 18, HOK-Name
18 Zeichen, Rechtsklick bei „nur Weltkugel“ (Fenster zu und offen), Seite der Vereinswahl, Namensfeld y 44 und x 136, vorhandene Manager, Datumsfarbe, Wechsel schon beim
Drücken, Herausziehen, Pfeilfläche, gedrückter Pfeil, leere Schlussseite. Eine grün: P3-2.

**Nur gelesen:** `SeasonEndSummaryScreen.cs` (gleiche Leiste), Ablauf im Hauptmenü bei gehaltenem Pfeil, angepasste vorhandene Tests (Begründungen im PR treffen zu).
Das rote Datum über schwarzem Text ist in `karriere_01739` am Bild zu sehen.

**Akzeptierte `[APPROX]`:** keine neuen. **Annahme:** Der Emulator übergeht Zeichenaufrufe; verglichen sind Zustände und Trefferflächen, nicht das Neuzeichnen der Fenster.
