## 1. Merge-Empfehlung

**Ja für `7677ccf` im Prüfteil 7 (Bedienung und Entscheidungen).** Die drei Gegenbeispiele bestätigen die vorgesehenen Eingaben und Saisonergebnisse. Die Prüfung des bloßen Öffnens ergab keine Änderung am Spielzustand. Zwei falsche Angaben in der Abweichungsliste und ein sichtbarer Farbfehler am Saisonende gehören in Runde 29. Keiner der Befunde verändert eine Entscheidung des Spielers oder das Ergebnis eines Spielzugs.

## 2. Befunde

- **P3 · A449 und A292 beschreiben bereits umgesetzte Bedienung als fehlend.** Die Leertaste öffnet im Live-Spiel die Spielmodus-Optionen. Beim Schließen läuft das Spiel weiter, die betreffende Minute bleibt für alle Paarungen ohne Ereignis. Nach R26-D2 = A bleibt an A449 das Vorspulen mit Enter/Escape. Bei eingeschalteter WM-Ergebnisanzeige wählt der Spielkern zur Minute 60 die WM-Endrundenseite, der Live-Aufrufer übergibt die Minute und der Bildschirm zeichnet sie. Das entspricht S04/S05. Die Zeilen für den Nutzer und die zugrunde liegenden CSV-Texte sollten diesen Stand wiedergeben. [A449](https://github.com/kaaasi/eishockey-manager-redone/blob/7677ccf/docs/analyse/abweichungen-v1-stand-r28.md#L375) · [A292](https://github.com/kaaasi/eishockey-manager-redone/blob/7677ccf/docs/analyse/abweichungen-v1-stand-r28.md#L417) · [Live-Aufruf](https://github.com/kaaasi/eishockey-manager-redone/blob/7677ccf/src/EishockeyManager.UI/Screens/Live/LivePageScreens.cs#L149) · [Zeichnung](https://github.com/kaaasi/eishockey-manager-redone/blob/7677ccf/src/EishockeyManager.UI/Screens/Competitions/WorldCupKnockoutScreen.cs#L191)

  Ausführbare Gegenproben mit `dotnet test tests/EishockeyManager.UI.Tests --filter FullyQualifiedName~Space_OpensGameOptions_MinuteNotComputed` und `dotnet test tests/EishockeyManager.Core.Tests --filter FullyQualifiedName~EuropeanAndWorldCup_SwitchPlusIntermission`. Beide grün. Letztere prüft ausdrücklich `60:WorldCupKnockout`.
- **P3 · Weiße statt hellgrüner Zwischenüberschriften am Saisonende.** Der Bildschirm verwendet Farbe 7 für Fenstertitel, Wettbewerbsnamen und Ligaköpfe. In `file85_01` ist der Fenstertitel weiß, die beiden anderen Gruppen haben Farbe 30. Das lässt sich ohne identische Sieger oder Zufallssaat messen. [Wettbewerbsnamen](https://github.com/kaaasi/eishockey-manager-redone/blob/7677ccf/src/EishockeyManager.UI/Screens/SeasonEndScreen.cs#L88) · [Ligaköpfe](https://github.com/kaaasi/eishockey-manager-redone/blob/7677ccf/src/EishockeyManager.UI/Screens/SeasonEndScreen.cs#L105)

  Nach dem Ablauf `saison` den folgenden Befehl für `saison/06_saisonende.png` sowie für `file85_01.png` ausführen. Im Ausschnitt „Weltmeister“ liefert das Remake 136 Pixel in Farbe 7 (RGB 243/243/243), die Referenz 137 in Farbe 30 (195/243/227). Der jeweilige andere Farbindex kommt dort keinmal vor.

  ```sh
  python3 -c 'from PIL import Image; import sys; h=Image.open(sys.argv[1]).crop((20,46,63,54)).histogram(); print(h[7],h[30])' "$bild"
  ```

## 3. Ausgeführte Prüfungen

Frische Sitzung, eigener sauberer Worktree. `git rev-parse HEAD` ergab `7677ccf6d38efc1a2ecbeca942c7f356db0ec592`, `git status --porcelain` war leer. Vergleichsbasis `b2705c569664a665fc378b263cb4395b2b2ad13b`. SDK 10.0.402. Originaldaten aus `original/gamedata`, Spielstände und Bilder aus dem Referenz-Repo auf `7a9dfd3`. `EM_SAVEGAMES` zeigte auf dessen `original/spielstaende`.

**Bildvergleiche** mit `dotnet run --no-build --project src/EishockeyManager.Tools -- screens gamedata "$ziel" "$ablauf"` nach eigenem Build.

| Ablauf | Vergleich mit der DOSBox-Aufnahme |
|---|---|
| `mogelguru` | Roter Rahmen in Bild 01, ausgeschalteter in 02. Gegen `kaputt_2` bzw. `kaputt_1` unterscheiden sich je 57 von 76.800 RGB-Pixeln, alle im Mauszeiger-Rechteck (181,197)–(191,207). Die ältere Fensteraufnahme `kaputt_mogelguru` zeigt dieselbe rahmenlose Phase. Klick/Taste zurück entspricht A599 = C / A1043. |
| `live-rechtsklick` | FILE89, HEISS ausgesetzt. Gegen `file90_1` und `file90_3` stimmen die entscheidenden Anzeigen: erst leere Torzelle, dann „TW 4“ und MAYR „IM TEAM“. Gegner und Spielverlauf sind szenariobedingt anders. Zusatzprobe mit demselben Aufbau und Linksklick auf MAYR ergibt „Der darf da / nicht rein !“ wie `file90_2` (Textzeilen im Remake ab y=141/149, DOSBox 135/142, bekannter Kurzmeldungsaufbau A747). Nach Import von FILE90 ist die Torzelle beim erneuten Öffnen leer wie in `file90_4`. |
| `saison`, ergänzend `pixel-saisonende-symbole` | Beide liefen bis zur Bildausgabe. Für den Doppelabstieg zusätzlich FILE84 bis Saisonende gerechnet und vor dem Saisonwechsel mit `ScreenDriver` und `SeasonEndScreen` gezeichnet. Gegen `file85_01` sind die ersten beiden Ligaspalten im RGB-Ausschnitt (0,152)–(219,187) pixelgleich: ES WEIßWASSER zweimal grün, EC BAD NAUHEIM rot und grün. In der Oberliga unterscheiden sich die ausgelosten Neulinge. |

Den Sonderfall reproduziert `python3 -I tools/reverse-engineering/abgleich/a667_saisonwechsel.py --spielstaende "$EM_SAVEGAMES" --exe "$PWD/gamedata/em.exe" --gamedata "$PWD/gamedata"`. Ergebnis „Ligen ohne Zufallsneulinge gleich: ja“.

**Entscheidungsabgleich.** Alle 490 IDs der R28-Liste mit der Entscheidungsvorlage und den Belegen der Klassen-CSV zusammengeführt. 482 stehen in §3–4 von `docs/analyse/abweichungen-v1.md` (einschließlich der Nachträge). Für die acht späteren IDs A1036–A1043 führen die Belege zu Spieltagsmerker, Startordnung, Torzellen-Grenzfällen, Poolgruppen, Patcher und Mogelguru. Für alle 482 A-Zeilen der R28-Liste steht am angegebenen Quellort der Restliste ein `[APPROX]`-Marker. Die acht F-Zeilen beschreiben Funktionen. Diese Zuordnung prüft die Herkunft jeder Zeile. Die Verhaltensprüfung folgte Anhang C an den geänderten und widersprüchlichen Stellen.

| Entscheidungen | Abgleich mit dem Head |
|---|---|
| R20–23 | N2 = B (u. a. A775), N6 = A (eigener Darstellungszufall) bleiben. R22-E1 legt den Angebotswurf in die Kernaktion beim Anklicken. Der Transferbildschirm öffnet passiv. A876/A917 bleiben wie in R23 eingeordnet. |
| R24–26 | Maßgeblich sind §0 der Entscheidungsvorlage und die späteren Beschlüsse. Die 15 Änderungsthemen sowie B11/B31, K07, S01/S05/S07, T03 und die Prüfaufträge B16/F06/F08 mit den Ergebniszeilen und verbleibenden IDs abgeglichen. Die aktiven Eingabepfade für Leertaste und WM-Seite belegen den ersten Befund. B31 koppelt das Schreiben an das Verlassen der Aufstellung/Taktik. |
| R27–28 | Der Lader begrenzt Remake-Stände auf Schema 65 (R27-D2 = B). Bereits migrierte 65er-Stände können ältere Daten mitführen. A599 = C und der Rechtsklick im Live-Spiel sind im Bildvergleich nachvollziehbar. A1038–A1040 beschreiben die bekannten Grenzen bei belegten Plätzen, A1037 die abgeleitete Startordnung. |

**§4 / bloßes Öffnen.** Der Fokuslauf über `BildschirmeOeffnenZustandTests`, `BildschirmeFreipruefungTests`, `ScreensOpenNoRandomTests` und `LiveTastenUiTests` ergab 12/12 grün. Die Freiprüfung vergleicht Speicherbytes und Feldabdruck vor Konstruktion und nach Öffnen, Zeichnen und drei Frames ohne Eingabe in Start-, Saison- und Bundestrainerzustand. Die Gegenprobe erkennt einen Tageswechsel. Der Hauptmenüaufbau ruft das vorgesehene Kernereignis `OnMainMenu` auf. Laufende Live-Sitzungen und Torszenen brauchen eigene Einstiege und sind von der Reflexionsprobe ausgenommen.

**`tools/pruefen.sh --schnell`**, Release-Build mit Warnungen als Fehler:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4212 | 0 | 0 |

**Akzeptierte Abweichungen und offene Punkte.** Die bekannten K/E gelten gemäß R28-Liste und Beschlüssen, mit den Textkorrekturen im ersten Befund. #1100, #1120 und #1121 per GitHub als offen bestätigt. Nach R28-D3 = B bleiben A095, A128, A131, A132, A625, A629, A630 und A706 „offen nach v1.0“.

**Prüfgrenze.** Für die beiden Rahmenphasen und die Doppelabstiegszeilen liegen RGB-Vergleiche vor. Eine eigene DOSBox-Neuaufnahme und ein individueller Laufzeitbeweis für jede K/E-Zeile waren nicht Teil der Prüfung.
