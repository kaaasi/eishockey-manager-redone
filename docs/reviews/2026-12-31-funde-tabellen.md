# Review PR #1592 – Spur `funde-tabellen`

Base `556c670bb2a2eed17eba311153c50b407f0c6245` · Head `cdd3bc36451b4c1836a6bd8d8989b9abc93c0ec9` · Erstreview, Checkout nachgewiesen (`git rev-parse HEAD` = Head,
Arbeitsbaum leer) · Reviewer: Claude Code (Opus 5.6), frische Sitzung ohne Mitarbeit am PR.

## 1. Merge-Empfehlung: **ja**

Soll 14, Ist 14 Funde. Die Nachbildungen am em.exe laufen und stimmen mit dem Head überein, das alte Verhalten macht je Fund mindestens einen Test rot (Ausnahme: die reinen
Marken Z2-07 und Z3-15). Kein Bildschirm lässt sich nicht mehr verlassen, Öffnen und Zeichnen ändern keinen Spielzustand. Offen sind drei P3; keiner ist durch den PR
schlechter geworden als auf der Base, bis auf ein Bildschirmfoto (P3-3).

## 2. Befunde

P0, P1, P2: keine.

### P3-1 – Vereinsfenster, Seite „Gesamt“: Zusatz „ (H)“ / „ (A)“ hinter den Rekorden fehlt

[`TeamInfoWindow.cs` Z. 258](https://github.com/kaaasi/eishockey-manager-redone/blob/cdd3bc36451b4c1836a6bd8d8989b9abc93c0ec9/src/EishockeyManager.UI/Screens/Competitions/TeamInfoWindow.cs#L247-L259),
gerufen aus [`ClubInfoWindow.cs` Z. 313](https://github.com/kaaasi/eishockey-manager-redone/blob/cdd3bc36451b4c1836a6bd8d8989b9abc93c0ec9/src/EishockeyManager.UI/Screens/Competitions/ClubInfoWindow.cs#L306-L317).
Schon auf der Base so, nur Anzeige, deshalb P3. Bei Vereinen hängt das Original an den größeren der beiden Rekorde an, ob er zu Hause oder auswärts entstand
(0x4E003/0x4E028, Texte DGROUP 0xFC5/0xFC9; bei Ländern nicht, bei zwei leeren Rekorden auch nicht).
*Beleg Original:* `python3 tools/reverse-engineering/abweichungen/r36_tabellen.py`, Teil 6, Seite 2: `'%5:%1 (T24) (A)'`, `'%2:%6 (T21) (H)'`, `'%6 (T26) (A)'`. Die eigene
Nachbildung des PR zeigt die Abweichung also schon.
*Beleg Remake* (Probe, rot): neues Spiel, acht Spieltage, `ClubInfoWindow.Lines(game, eigener Verein)` → „ 5: 1 (TSV ERDING)“, erwartet Ende auf „ (H)“ oder „ (A)“. Codesuche nach
`(H)`, `(A)`, `0xFC5`, `0xFC9` in `src/` und `docs/`: kein Treffer.
*Vorschlag:* im Vereinszweig ergänzen und mit Test absichern. Die Zweige 0x4E003 und 0x4E028 stehen in `zweigabdeckung.csv` seit der Base zu Unrecht auf `umgesetzt`.

### P3-2 – Fünf Rückmutationen bleiben grün: Es fehlen Tests für das, was der Spieler sieht

Zusammen in einer Kopie eingesetzt, läuft das ganze UI-Testprojekt mit Originaldaten durch (1.814 bestanden, 0 fehlgeschlagen):

| Mutation | Folge für den Spieler |
|---|---|
| [`ClubInfoWindow.Draw`](https://github.com/kaaasi/eishockey-manager-redone/blob/cdd3bc36451b4c1836a6bd8d8989b9abc93c0ec9/src/EishockeyManager.UI/Screens/Competitions/ClubInfoWindow.cs#L375): `Lines(game, club)` ohne `Page` | Z3-05 unsichtbar: immer „Gesamt“ |
| [`StrengthScreen`](https://github.com/kaaasi/eishockey-manager-redone/blob/cdd3bc36451b4c1836a6bd8d8989b9abc93c0ec9/src/EishockeyManager.UI/Screens/Statistics/StrengthScreen.cs#L76): `currentCoachLineup: false` | Z3-19 unwirksam |
| [`TableScreen.Draw`](https://github.com/kaaasi/eishockey-manager-redone/blob/cdd3bc36451b4c1836a6bd8d8989b9abc93c0ec9/src/EishockeyManager.UI/Screens/TableScreen.cs#L128) ohne `InfoWindows.Draw` | offenes Fenster unsichtbar, Bildschirm wirkt eingefroren |
| [`EuropeanCupScreen.Draw`](https://github.com/kaaasi/eishockey-manager-redone/blob/cdd3bc36451b4c1836a6bd8d8989b9abc93c0ec9/src/EishockeyManager.UI/Screens/Competitions/EuropeanCupScreen.cs#L214) ohne `InfoWindows.Draw` | ebenso |
| [`LeaguePairingsScreen`](https://github.com/kaaasi/eishockey-manager-redone/blob/cdd3bc36451b4c1836a6bd8d8989b9abc93c0ec9/src/EishockeyManager.UI/Screens/Competitions/LeaguePairingsScreen.cs#L156): Spielablauf ohne `PageAt` | falsche Seite aus den Paarungen im Spielablauf |

Der Code selbst ist richtig. *Vorschlag:* je ein Test über das gezeichnete Bild bzw. `StrengthScreen.Rows`.

### P3-3 – Bildschirmfoto-Ablauf `statistik` hält die Ewige Tabelle mitten im Rollen fest

[`Wettbewerbe.cs` Z. 165–167](https://github.com/kaaasi/eishockey-manager-redone/blob/cdd3bc36451b4c1836a6bd8d8989b9abc93c0ec9/src/EishockeyManager.Tools/Scenarios/Wettbewerbe.cs#L165-L167):
Eine Zeile braucht jetzt drei Bilder, nach dem letzten Tastendruck folgt nur eines. *Beleg:* `emtool screens gamedata <ziel> statistik`, Bild `02_ewige_tabelle_unten`: erste und letzte Zeile
angeschnitten, auf der Base ganz. *Vorschlag:* vor `Save` zwei Bilder mehr laufen lassen.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` (alle drei Läufe, `dotnet --version` 10.0.402):

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 6369 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3884 | 0 | 1171 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3885 | 2484 | 0 |

**Je Fund** (Nachbildung `r36_tabellen.py`, wenn nicht anders genannt; Rückmutation in einer Kopie, Filter auf die Tests der Spur; 32 Mutationen, 27 rot, 5 siehe P3-2):

| Fund | Original | Test rot ohne Fix |
|---|---|---|
| Z1-09 | 0xA9A3 hat in em.exe nur den Lesezugriff 0x5DA2F (Bytesuche); `pixel_highscore` | ja, 2 |
| Z2-02 | unten 1996 → 1995 → 1994 → 1993, oben zurück, gehalten weiter | ja, Richtung 2, Halten 1 |
| Z2-03 | Text und Ligabalken 101–172 in Farbe 30; Pokale: Füllhöhe 0, 0x11C67 zeichnet nicht | ja, Kern, Balken, Text je 1 |
| Z2-04 | Linksklick bleibt, rechts verlässt (Verlauf, Totale, Früher; Europapokal 0x32A73 gelesen) | ja, alle vier |
| Z2-05 | Quellzeile +2 je Schritt, drei je Zeile; Zonen y 58–67 und 118–128; Ende bei 30 = 42 − 12 Zeilen | ja, 2 bis 4 |
| Z2-06 | eigener Lauf mit unterscheidbaren Vereinen, x 60 und 200, jedes y von 46 bis 179: Trefferflächen gleich `ClubAt` | ja, 1 |
| Z2-07 | nur Marke (R36-E1), Verhalten unverändert | – |
| Z2-17 | Schwelle 0xFFDA9DB0 = −2.450.000 | ja, 4 |
| Z3-04 | Zeile (y − 66) / 7, Klick wirkt auch bei x 160, nicht bei 1 und 319, auch nach dem Spieltag; Berichtigung „keine Grenze bei x 160“ stimmt (0x5014D/0x50154 lesen y) | ja, Seite 3, Zeile 1 |
| Z3-05 | Seiten 0/1/2; Aufrufe gezählt: 7 Fernaufrufe, 3 Nahaufrufe von 0x4D385. Seite aus der Lage nur bei 0x33B2B und 0x4F138, aus der Ansicht bei 0x501B0, sonst 2 | ja (Liga, Pokal, Play-offs, Rekorde); Lücken P3-2 |
| Z3-10 | 3 × 144 Platzpaare; dieselben 432 Werte gegen `RankCurve.NumberY` in C#: alle gleich | ja, je 2 |
| Z3-14 | Tabelle 0x501B6, Stärken 0x51A64: nur Ereignis 3 | ja, je 1 |
| Z3-15 | nur Marke (R36-E1), Verhalten unverändert | – |
| Z3-19 | `b29_staerken.py`: 0x952C für Manager 0, 1 und 5 beim Öffnen | ja im Kern; Bildschirm P3-2 |

**Besonders geprüft:**

- **Verlauf, später hinzugekommener Manager** (Probe über echte Saisons, nicht über gesetzte Felder): zwei Saisons, `AddManager`, dritte Saison: neuer Manager „1993 –, 1994 –, 1995 +“,
  alter Manager drei Einträge; nach Speichern und Laden gleich. Beginn bei der letzten Saison.
- **Verlassen im Menü** (Probe): 18 Kacheln der betroffenen Bildschirme, bis zu 99 Fenster je Bildschirm geöffnet, samt Spielplan und Rundenwechsel. Rechts schließt erst das
  Fenster, dann den Bildschirm; Fingerabdruck des Spielzustands je Kachel unverändert.
- **Verlassen im Spielablauf** (Probe): 25 Tage mit Tabellen aller Ligen, 84 Bedienschritte auf Tabellenseiten, 21-mal das Fenster geöffnet; jeder Tag endet im Hauptmenü.
- **Z3-19** (Probe, 25 Startwerte, alle Ansichten): gezeigte Werte = Werte, die das Verlassen der Aufstellung speichert; Spielstand vor und nach dem Zeigen bytegleich.
- **`zweige.py em.exe pruefen`:** ohne Meldung. 70 Zeilen geändert, 63 `umgesetzt`, 7 `bewusst anders`, keine andere Zeile berührt.
- **Bildvergleich `pixel-file85`** (`tools/pixelvergleich.py`, Base gegen Head): `pixel_highscore` 542 → 34 (nur Punktzahl); Verlauf, Früher, drei Ligatabellen, Europapokal, DEB-Pokal, Stärken,
  Hauptmenü pixelgleich; Totale 60 wie bisher. Laden/Sichern unterscheiden sich nur in der Pfadzeile (anderer Ordner der Probe).
- **Alle 93 Bildschirmfoto-Abläufe**, Base gegen Head: 478 Bilder, 36 verschieden, alle eingeordnet: Hauptmenü und Vereinsfenster nur an den
  Platzzahlen, Bestenliste an der Farbe, Laden/Sichern an Pfad und Zeitangaben, dazu P3-3.

**Erwartet offen, bestätigt:** Z2-04 Jugend (0x3A861) und Z3-14 Verträge/Taktik (11 Zweige) stehen auf `fehlt`; Z2-07 und Z3-15 wie im Remake mit `[ABWEICHUNG]`.
Linienrundung und Zeichenfolge der Kurve sind vom PR gemeldet; die Folge ist bestätigt (Farben 24, dann 7), die Rundung habe ich nicht nachgebildet.

**Akzeptiert:** `[APPROX]` Takt beim Blättern im Verlauf und beim Rollen der Ewigen Tabelle; `[APPROX]` Kennung der Bestenliste (ohne Wirkung auf die Anzeige); `[ABWEICHUNG]` Z3-19 zeigt,
ohne zu speichern (Architekturregel), das Fenster „Info über DEUTSCHLAND“ nennt weiter den gespeicherten Wert. Die Änderung an `BedienungTastenTests` ist durch 0x2E2AA–0x2E2AF gedeckt.

**Annahme:** Das Verhalten im Spielablauf des Europapokals ist am Code und über denselben `Update` geprüft, nicht an einem laufenden Europapokalabend.
