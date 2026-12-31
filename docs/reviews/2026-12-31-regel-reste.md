# Review PR #1574 – Spur `regel-reste`

Base `c7fe2fb0ed17dace91f981fa6a03161dd3ff79e1` · Head `597699c6c44fae962a4a93ed328c820c79a10820` · Erstreview, Checkout nachgewiesen (`git rev-parse HEAD` = Head,
Arbeitsbaum leer) · Reviewer: Claude Code (Opus 5.6), frische Sitzung ohne Mitarbeit am PR.

## 1. Merge-Empfehlung: **ja**

Alle Teile halten der Nachprüfung am Original stand. Der stärkste Beleg: 0x5ACA0 aus den Bytes von em.exe ergibt für 60 Spielstarts dieselben Namen, Länder und
denselben Zufallszustand wie der Head, auf der Base für keinen. Der Verlauf ab den vier Originalständen ist gegenüber der Base bytegleich. Offen sind zwei P3, die den
Merge nicht aufhalten.

## 2. Befunde

P0, P1, P2: keine.

### P3-1 – Laden: ein Klick lädt eine andere Datei, wenn der gezeigte Ordner verschwindet

[`SaveLoadScreen.cs`](https://github.com/kaaasi/eishockey-manager-redone/blob/597699c6c44fae962a4a93ed328c820c79a10820/src/EishockeyManager.UI/Screens/SaveLoad/SaveLoadScreen.cs#L223-L245)
(`Enter`, `Refresh`), schon auf der Base so. Verschwindet der gezeigte Unterordner, während „Der kleine Mogelguru“ steht, springt `Enter` auf den Spielstandordner zurück.
Liegt dort eine Datei gleichen Namens, gilt sie als markiert, und der erste Klick lädt sie. Der Plan verlangt „ein Klick führt nie eine andere Datei aus“.
*Beleg* (Probe O, rot auf Head und Base): `SUB/KAPUTT.HOK` zweimal anklicken, `SUB` löschen, Mogelguru schließen, einmal auf `KAPUTT.HOK` (ein gültiger Stand im
Spielstandordner) klicken → `Assert.Same`: erwartet `SaveLoadScreen`, ist `MainMenuScreen`.
*Ursache:* Markierung und Namensfeld merken nur den Dateinamen, nicht den Ordner. Der Vergleich mit dem Namensfeld in `ClickEntry` stammt aus dem Original (0x5E66A), deshalb
genügt es nicht, `_selected` zu leeren.
*Vorschlag:* in `Enter` beim Rücksprung auch das Namensfeld leeren (`SetFile("")`).

### P3-2 – Drei Texte beschreiben noch den Stand vor diesem PR oder widersprechen dem Code

- [`OriginalExport.Cups.cs` Z. 321](https://github.com/kaaasi/eishockey-manager-redone/blob/597699c6c44fae962a4a93ed328c820c79a10820/src/EishockeyManager.Core/Originalstand/OriginalExport.Cups.cs#L319-L325):
  `[APPROX]` „Gewinnt der Heimverein ein Remake-Spiel mit Gleichstand im Penaltyschießen …“. Neue Spiele erzeugen das nicht mehr, der Zweig gilt nur noch für Stände bis 0.91.
- `docs/formate/spielstand-original.md` Z. 1389 sagt dasselbe ohne diese Einschränkung.
- [`Playoffs.cs` Z. 103–105](https://github.com/kaaasi/eishockey-manager-redone/blob/597699c6c44fae962a4a93ed328c820c79a10820/src/EishockeyManager.Core/Wettbewerbe/Playoffs.cs#L103-L105)
  (`MarksFromReport`, schon vorher so): Die Zusatztore des Zusatzwurfs rechne das Remake „nur bei eigenem Gleichstand“. `FastCupResultWithTie` rechnet sie mit
  `playoffExtraRoll` auch bei ungleichem Ergebnis (`MatchRulesTests.cs` Z. 236); es fehlt nur die Marke, wie die PR-Beschreibung richtig sagt.

*Beleg* zu den ersten beiden (Probe S): In den Fortsetzungen von 36 Ständen über den Saisonwechsel hinaus entstanden 134 Gleichstände, alle mit Sieg des Gastes, keiner mit Sieg des Heimvereins.

### Erwartet offen – bestätigt

- **Teil 5, Frage an den Nutzer:** Im Original leert der Rechtsklick auf Kopf oder Wappen in Zeile 3 bei „nur Weltkugel“ Zeile 1 (Kopf, Verein, Name), mit Fahne und
  Weltkugel Zeile 3; das Namensfeld leert nichts. Das Remake leert ebenso die erste Zeile. Ob es eine dort unsichtbare Vereinszeile verschonen soll, entscheidet der Nutzer.

## 3. Ausgeführte Prüfungen

### Gegenbeispiele

| Probe | Ergebnis am Head |
|---|---|
| `r36_regeln.py em.exe <spielstaende>` | läuft durch, alle Werte wie im PR; 92 Stände, 1.711 freie Nationalspieler, 0 Deutsche |
| eigene Zählung über die Plätze 179–199 (das Skript zählt ab 180) | 1.776 freie Länderspieler, 0 Deutsche; Deutschland in FILE05 = Satz 62 |
| `ScorersMultiSeasonTests`, Saat 1–50, passiv und aktiv | 100 von 100 grün |
| dieselben 100 Läufe ohne die Ausnahme bei 255 | 7 rot: aktiv, Saat 6, 7, 9, 22, 29, 42, 44 |
| Play-off 3:3, Penaltyschießen 3:2 | 6:5, zwei Marken; em.exe: 0x50283(20, 21, 6, 5) |
| Mogelguru, Datei kommt dazu, verschwindet oder ist selbst weg | Markierung folgt der Datei, ein Klick wählt nur |

### Besonders geprüft

- **Teil 1, keine Aufweichung:** Die Ausnahme greift nur, wenn ein Torhüter bei 255 steht: aktiv mit Saat 1, 9, 42 an 0, 5 und 1 von rund 350 Spielen, passiv nie. Fehler am Zähler
  findet der Test weiter (Mutationen unten), auch eine Kappung bei 254 statt 255.
- **Teil 2, Stände der Stufe 81** (Probe S): 36 Stände auf der Base erzeugt (Originaldatenbank, 30 Saaten, jede zweite mit „Ganzer Tag“, Play-off-Runden 1 bis 3, 70 Gleichstände; jeder Stand mit
  mindestens einem Heimsieg). Der Head lädt alle; Ergebnisse, Sieger, Marken, „Play-Off Spiele“ und Begegnungstabelle sind gleich wie auf der Base. HOK-Export und erneuter Import: 36 von 36 mit
  denselben Siegern. Alle Stände laufen 330 Schritte weiter über den Saisonwechsel. Kein Umstellungsschritt nötig, Stufe bleibt 81.
- **Teil 3:** 0x3ACBB–0x3ACC1 und 0x4EA48–0x4EA66 gelesen, Bildschirmfoto nach dem Klick auf „Liga“ angesehen: „1.Spieltag  20.MINUTE“, sechs Ergebnisse, keine Knöpfe.
- **Teil 4, Zufallsfolge gegen em.exe** (Probe E): Spielstart mit Originaldatenbank, Saat 1–60, ein und zwei Manager, mit und ohne „nur Weltkugel“. Zustand vor 0x2A0B5 in die Nachbildung
  übernommen, 0x5ACA0(0) samt `random` (0x0C037, 0x024DF) aus den Bytes gerechnet. Verglichen: Name und Land je Platz 179–199 und Zustand danach.

  | | gleich | ungleich | Deutsche im Pool |
  |---|---:|---:|---:|
  | Head | 60 | 0 | 0 |
  | Base | 0 | 60 | 107 |

- **Zeile in `Saison/NewGame.cs`:** gibt nur `startMix.CountryDraws` weiter, kein zusätzlicher Zug; die WM mischt später dieselben Züge (gleiche Folge, `CheckStart` und Probe E).
- **Fünf neue Abdrücke:** Mit Teil 4 auf dem Stand der Base und allen übrigen Änderungen bleiben die alten Werte grün (`RngTwinProbeTests`, `SpielberechnungAnschlussTests`,
  `LiveSessionUmbauTests`). Ursache ist also allein Teil 4.
- **Verlauf** (Ablauf `verlauf-remake.ps1`, Modus einzeln, in Python nachgebaut; abweichende Felder gesamt / davon neu):

  | Verlauf | Tage | Base | Head |
  |---|---:|---:|---:|
  | FILE52 | 8 | 0 / 0 | 0 / 0 |
  | FILE73 | 15 | 46 / 46 | 46 / 46 |
  | FILE84 | 6 | 212 / 211 | 212 / 211 |
  | `file80-weltkugel` | 10 | 11 / 11 | 11 / 11 |

  Alle 39 exportierten HOK sind auf Head und Base bytegleich. `file80-weltkugel` lief mit `EM_VERLAUF_OHNE_AUTO=1`, wie die Aufnahme TAG07 → TAG08.

### Mutationen (Kopie des Heads, Release, mit Originaldaten; ohne Mutation 15 von 15 grün)

| Mutation | rot |
|---|---|
| Gegentorzähler: bis 254 / ohne Kappung / bis 200 / zählt nur teilweise | 2 / 2 / 3 / 4 von 4 |
| Play-off-Endstand ohne Treffer | 6 von 8 |
| Gleichstand des schnellen Wegs an den Heimverein | 2 von 6 |
| keine Ausnahme bei Gleichstand ohne Penaltyschießen | 1 von 6 |
| Deutschland nicht neu gezogen | 3 von 3 |
| Indexfolge statt gemischter Länderfolge | 7 von 19 |
| „Liga“ ohne Minute / merkt die Seite | 2 von 2 / 2 von 2 |
| Markierung nach Nummer statt Datei | 3 von 3 |
| Rechtsklick leert die eigene Zeile | 1 von 26 |

### `tools/pruefen.sh` (alle drei Läufe, eigener Build des Heads)

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 6249 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3783 | 0 | 1160 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3784 | 2465 | 0 |

Ergebnis: bestanden (SDK 10.0.402).

CI auf dem Head grün. Zusammenführung mit `main` (`8dfb178`) ohne Konflikt (`git merge-tree`).

### Akzeptierte `[APPROX]`

Keine neuen. Bestehend und unverändert: die fehlende Marke nach dem Zusatzwurf der ersten Play-off-Paarung ohne Manager (`Playoffs.cs`).

### Annahmen, nicht selbst belegt

- Probe E ersetzt die Namenssuche 0x5AA34 durch die Namen der Datenbank und setzt +0x1D der Plätze 179–199 vorher auf 0xFF.
- Zu den Kommentaren aus Teil 7 nur 0x55B91–0x55BFA und 0x46DEF im Listing gelesen, nicht nachgebildet.
