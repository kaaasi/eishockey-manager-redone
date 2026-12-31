# Review `funde-verein` (PR #1593, Erstreview)

- **PR:** #1593 · **Base:** `556c670bb2a2eed17eba311153c50b407f0c6245` · **Head:** `85865cd3ec120b9016f0ed1b327a2ebdadfd2cb4`
- **Reviewer:** Claude Code (Opus 5.6), eigene Sitzung ohne Anteil an der Spur, 31.12.2026

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Soll 11 Funde, Ist 11: zehn umgesetzt, Z2-10 bleibt gesperrt und trägt die Marken (R36-E1). Jeder Fund ist am em.exe nachgebildet oder durch ein
Originalbild belegt. Eine gewählte Stufe wird genau einmal gebucht, die rechte Taste beendet nur die Auswahl, das Meisterfoto hält keinen Ablauf an. Offen sind nur drei P3; zwei davon bestanden schon vorher.

## 2. Befunde

Kein P0, P1 oder P2.

**P3-1 – Stadion, Tabelle „Bau“: Restwochen ohne Mindestbreite 2; Aussage im PR dazu falsch** (bestand schon vorher).
Das Original hängt die Wochen mit der Zahlenausgabe 0x0BAB2 an (Datei 0x3D582–0x3D5A3, Plätze 0x3D6FC–0x3D71D), Mindestbreite DGROUP 0x374 = 2. Remake:
[`StadiumScreen.FeatureValue`](https://github.com/kaaasi/eishockey-manager-redone/blob/85865cd3ec120b9016f0ed1b327a2ebdadfd2cb4/src/EishockeyManager.UI/Screens/Manager/StadiumScreen.cs#L45-L67)
und `PlacesValue` ohne Auffüllung. Sichtbar bei 1 bis 9 Restwochen.

| Beleg | Original | Remake |
|---|---|---|
| Nachbildung 0x3D45F, Modus 1, 8 Wochen („%“ = Füllzeichen der Schrift) | `(Noch %8 Wochen)`, `3.500 (%8)` | `(Noch 8 Wochen)`, Plätze laut Code ebenso |
| Nachbildung, 12 Wochen | `(Noch 12 Wochen)` | gleich |
| Bild `file43_6`, Ablauf `pixel-vereinskasse` | – | 86 Pixel bei x 147–190, y 194–198 |

Der PR nennt für die 17 Nutzerbilder nur Mauszeiger, Fensterecken und Hinweiszeile als Rest. Das stimmt für `file43_6` nicht. Auch `file43_7` hat 5 weitere Pixel (x 189–190): Dort bleibt im
Original die Klammer der Bau-Tabelle stehen, weil 0x3D46A nur bis x 188 löscht. Das ist eine Folge derselben Breite.

**P3-2 – WM-Vorbereitung: Nach der Kurzmeldung ist das Land abgewählt** (bestand schon vorher, angrenzend an Z2-11).
Datei 0x3C2CD springt nach der Meldung zu 0x3C346, ohne die Auswahl zu löschen; das geschieht nur nach einem Spiel (0x3C298–0x3C29D). Remake:
[`FriendliesScreen.Update`](https://github.com/kaaasi/eishockey-manager-redone/blob/85865cd3ec120b9016f0ed1b327a2ebdadfd2cb4/src/EishockeyManager.UI/Screens/Competitions/FriendliesScreen.cs#L119)
setzt `Selected = null` in jedem Fall. Kein Einfluss auf Geld oder Spiele.

| Klicks auf dasselbe Land, Konto 0 | 2 | 3 | 4 |
|---|---:|---:|---:|
| em.exe 0x3B8F7, Kurzmeldungen | 1 | 2 | 3 |
| Remake, Kurzmeldungen (Probe-Test, 3 und 4 rot) | 1 | **1** | **2** |

**P3-3 – Lücken in den neuen Tests.** Das Verhalten ist am Head richtig (eigene Proben, Pixelvergleich), aber diese Rückbauten in einer Kopie lassen `VereinsbildschirmeOriginalTests`,
`StadiumScreenTests`, `YouthInboxScreenTests` und `SammelbefundDarstellungTests` grün:

- Z2-10: `Step` bzw. die Kostenfarbe behandelt ein negatives Konto als ausreichend. Nur das Angebot ist im Minus getestet, zwei der drei Marken sind ungeschützt.
- Z2-13: `_hint = null` in `EndSelection` entfernt, oder der Hinweis erscheint nach dem Abbruch sofort wieder (0x3E490, 0x3DCBA).
- Z2-09: helle Linie auch unter der vierten roten Linie; Fensterhöhe 115; Titel ohne Schatten; Liga ohne Mindestbreite.
- Z1-08: Kopf 37 Pixel breit; Grenzen der Kästen für Mitspieler (`CaptionBounds`); Grundlinie des Monatszinses.

## 3. Ausgeführte Prüfungen

`git rev-parse HEAD` = Head, `git status --porcelain` leer, `main` = Base. `tools/pruefen.sh` (alle drei Läufe, SDK 10.0.402):

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 6342 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3836 | 0 | 1180 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3837 | 2505 | 0 |

Der erste Start dieser Prüfung wurde durch einen Neustart der Umgebung abgebrochen; die Tabelle stammt vollständig aus dem zweiten. CI auf dem Head: `build` erfolgreich.

**Je Fund** (`r36_funde_verein.py` erneut ausgeführt; neue Tests auf dem Code der Base):

| Fund | Beleg am Original | Test auf altem Code |
|---|---|---|
| Z1-08 | Bilder `pixel_finanzen`, `file08_2`, `file41_2` bis `_8`; DGROUP 0x5520 = 0, 112, 181, 253, 315; 0x374 = 9 (0x57D35) | 6 rot |
| Z2-01 | Kopien nur bei Stufe 2, Lage und Maske gleich | 3 rot, Gegenprobe grün |
| Z2-04 (Jugend) | Linksklicks: wartet weiter; rechte Taste: beendet | rot |
| Z2-09 | alle Linien und 36 Teilstriche gleich | rot |
| Z2-10 | Konto −1 Drittel-DM: Original fragt und bucht; Remake gesperrt, drei Marken vorhanden | – (nur Marke) |
| Z2-11 | Kurzmeldung 0x0C0B8 | rot |
| Z2-12 | alle 76.800 Mauspunkte: 5 Flächen im Bild, 11 Zeilen, Grenzen gleich | rot |
| Z2-13 | beide Fälle der rechten Taste, andere Klicks ohne Wirkung | 5 rot |
| Z2-14 | Farben gleich | 2 rot (mit Z2-16) |
| Z2-15 | 2.000 Abfragen ohne Taste: wartet weiter | 2 rot |
| Z2-16 | Rahmen und Klickgrenzen gleich | 2 rot, 2 Gegenproben grün |

Neue Klasse auf altem Code: 24 von 27 rot; die drei angepassten fremden Tests ebenfalls rot. Die Anpassungen folgen aus 0x3A85C, 0x3E080 und 0x3D4E4.

**Stadion, eigene Proben** (Kino 520.000 DM = 1.560.000 Drittel-DM, Antwort „Ja“; Original über 0x3D7F8):

| Konto (Drittel-DM) | 1.559.999 | 1.560.000 | 1.560.001 | 0 | −1 | −3 |
|---|---|---|---|---|---|---|
| em.exe: Frage | nein | ja | ja | nein | ja | ja |
| Remake: Frage | nein | ja | ja | nein | nein (`[ABWEICHUNG]`) | nein (`[ABWEICHUNG]`) |

- „Ja“ und danach fünfmal Klick auf „Ja“, Feld und Kino: Konto genau einmal um die Kosten nach Rabatt kleiner. Rechte Taste bei offener Frage: ohne Wirkung.
- Viermal wählen, Stufe erhöhen, mit rechter Taste oben bzw. unten abbrechen: kein Zufallszug, keine Buchung, Bildschirm bleibt offen, Baufirma nicht beleidigt. „Nein“: keine Buchung, Baufirma beleidigt.
- Hinweiszeile nach dem Abbruch leer, bis die Maus einen anderen Bereich erreicht: Original und Remake gleich.

**Bildvergleich** (selbst gerendert, abweichende Pixel Base → Head): `pixel_stadion` 1488 → 0, `pixel_jugend` 4528 → 0, `pixel_werbung` 0 → 0, `pixel_finanzen` 2569 → 448 (288 Knopf „Buch“, 160 Kurslinien).
Die 17 Nutzerbilder: Mauszeiger 57 Pixel, Fensterecken 7, Hinweiszeile unter der Maus, bei den Finanzen Knopf und Kurslinien, sonst nur P3-1. Die übrigen Bilder aus `pixel-file85` sind nicht schlechter.

**Abläufe:** 91 weitere Bildschirmfoto-Abläufe auf Base und Head, alle mit Rückgabe 0, darunter alle mit Saisonende (`saison`, `saison_aufstieg`, `saisonende-titel`, `pixel-a706-saisonende`). Anders sind nur Bilder
von Finanzen, Jugend, Stadion, Firmen-Info und WM-Vorbereitung sowie die Dateilisten von Laden/Sichern (abhängig vom Lauf). `verlauf-tag` nicht ausgeführt; er schaltet mit Enter weiter, das schließt das Foto.

**Mutationen:** 32, davon 21 rot, 11 grün (P3-3). **Zweigliste:** `zweige.py gamedata/em.exe pruefen` Rückgabe 0, keine Meldung; 180 `fehlt`, 4951 umgesetzt, 156 bewusst anders wie im PR.

**Akzeptierte `[APPROX]`:** Kurslinien der Finanzen (Bresenham), unverändert. **Erwartet offen, bestätigt:** Funde der übrigen `funde`-Spuren; Rand und Schatten der Firmen-Info (0x43C38), vom PR gemeldet.
**Annahme:** Beträge und Köpfe der Mitspieler in den Finanzen sind nur an den Werten von em.exe geprüft, nicht an einem Bild mit mehreren Managern.
