# Erstreview `eisfeld-liste` (#1630): Ergebnisliste am Spielende im Dauer-Eisfeld

Claude Code (Opus 5.6), frische Sitzung ohne Implementierungskontext, unbeaufsichtigt, 02.01.2027.
Head `301dbdf51508483e215e0c78a7f18d1431587a06`, Base `9066c79b0e08d91e7358800d27f274f203cc1c65` (Merge-Basis und aktueller `main`), eigener Checkout, Arbeitsbaum sauber.

## 1. Merge-Empfehlung: **ja** für diesen Head

R36-E9 = B ist umgesetzt: In Darstellung 2 erscheint nach dem Abbau des Eises jede Ergebnisseite einmal, in jedem Wettbewerb und nach jedem Spielende. Wo das
Spiel in Darstellung 1 und 2 gleich verlief, sind die Seiten pixelgleich. Darstellung 0 und 1, Spielverlauf, gespeicherter Stand und beide Zufallszustände
sind gleich der Base. Kein P0, P1 oder P2, ein P3 (Testlücke).

**Auslegung Play-offs mit Verlängerung (Frage im PR):** richtig, so lassen. Die Aufstiegsgruppen sind ein eigener Wettbewerb und enden nach 60 Minuten. Mit
„Drittelpause“ zeigt Darstellung 1 ihre Seiten zwar auch nach 65 und 70, dort aber ohne den laufenden Spieltag. Nur die Fassung nach Minute 60 enthält das Ergebnis.

**Zu entscheiden (Nutzer, kein Befund dieses PR):** In der WM-Endrunde fehlen in der Liste die Spiele ohne eigenes Land, in allen drei Darstellungen (A1015).

## 2. Befunde

### P3-1 „Keine Seite auf stehendem Eis“ ist für Liga, Europapokal und WM nicht geprüft
`League_ListsAtEnd`, `EuropeanCup_OneListAtEnd` und `WorldCup_ListAtEnd` in
[`EisfeldListeUiTests.cs`](https://github.com/kaaasi/eishockey-manager-redone/blob/301dbdf51508483e215e0c78a7f18d1431587a06/tests/EishockeyManager.UI.Tests/EisfeldListeUiTests.cs)
werten `Page.RinkStands` nicht aus.

- **Beleg:** Mutation M5 (unten: Abbau vor der Liste entfernt) macht 10 Fälle rot, alle in DEB-Pokal, Play-offs und beim Schließen; die drei genannten Tests bleiben grün.
- **Wirkung:** derzeit keine. Der Code ist für alle Wettbewerbe derselbe, und in der eigenen Probe stand bei keiner Seite das Eis.
- **Vorschlag:** in den drei Tests `Assert.All(run.Pages, p => Assert.False(p.RinkStands))` ergänzen.

## 3. Ausgeführte Prüfungen

### `tools/pruefen.sh`, alle drei Läufe, Rückgabe 0

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 7029 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 4148 | 0 | 1307 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 4149 | 2880 | 0 |

`tools/reverse-engineering/markerliste.py`: Rückgabe 0. CI auf dem Head: grün.

### Eigene Proben (nicht im Repo, Testklassen in temporären Checkouts von Base und Head)

1. **Base gegen Head, ganze Saison.** Vier Abläufe je Darstellung 0, 1 und 2: ein Manager mit Stufe 70; zwei Manager mit Klicks auf Regler und Wappen; ein Manager mit
   Abbruch durch Enter oder Esc in jedem zweiten Spiel; drei Manager mit „Drittelpause“. Alle Ergebnisschalter an, in Europapokal, Play-offs und WM-Gruppen mehrere Spiele gezeigt.
   - SHA-256 des Spielstands (enthält beide Zufallszustände) an jedem Hauptmenü: **0 Unterschiede** in allen 12 Abläufen, zusammen 1401 Stände.
   - Darstellung 0 und 1: auch Folge, Minute und Pixel aller Seiten ohne Unterschied.
   - Darstellung 2: bei keiner Seite stand das Eis, keine Seite doppelt, kein Hänger. Nach Abbruch keine Liste, wie in Darstellung 0 und 1.
2. **Darstellung 1 gegen 2 vom selben Spielstand**, Tag für Tag, Seiten als Pixel verglichen; in einem Teil der Läufe Gleichstand in allen K.-o.-Spielen gesetzt.
   Gewertet sind Termine mit gleichen Ergebnissen in beiden Darstellungen:

   | Wettbewerb | nach 60 Minuten gleich | Verlängerung oder Penaltyschießen: letzte Seite gleich |
   |---|---:|---:|
   | Liga | 38 | – |
   | DEB-Pokal | 3 | 6 |
   | Play-offs | 1 | 13 |
   | Europapokal | 12 | – |
   | WM | 18 | 5 |

   - Play-offs mit Verlängerung: Die Aufstiegsseiten sind pixelgleich zu denen nach Minute 60 in Darstellung 1.
   - Europapokal mit gezeigten Spielen in beiden Gruppen: nach der ersten Gruppe keine Seite, nach der zweiten genau die letzte von Darstellung 1 (12 Termine).
   - Fünf weitere Termine (4 Liga, 1 WM) endeten in Darstellung 1 und 2 verschieden und sind nicht verglichen. Dass beide verschieden ziehen können, ist auf der Base genauso.
3. **Bildfolge mit Zwischenbild** (`ScreenTransition.ForDesktop`, zehn Pokaltage, jedes Bild gezeichnet, davon zwei mit gezeigtem Penaltyschießen): kein ganz schwarzes Bild. Das Eis steht bis zum Ende,
   dann Hintergrund (9 Bilder), dann die Liste. Nicht geprüft: nach dem Laden eines Spielstands; dort ist das Zwischenbild nach A748 und A749 für 150 ms dunkel, wie auf der Base.
4. **Eingaben:** Die Liste prüft Eingaben erst im Bild nach ihrem Erscheinen; ein Klick im letzten Bild auf dem Eis schließt sie nicht (`List_ClosesLikeInOtherModes` klickt in jedem Bild).
   Enter oder Esc im letzten Bild auf dem Eis ist ein Abbruch ohne Liste, wie in §12 beschrieben. Tasten zählen nur beim Drücken.
5. **em.exe** (`disasm.py`): Seitenwähler 0x3A9D8–0x3A9FE kehrt bei `[0x5A55]` ≠ 0 außer für Seite 1, 2 und 9 zurück; Abbau mit Modus 3 und Rücksetzen von `[0x5A55]` erst in
   0x372C2–0x372F9. Die Begründung der `[ABWEICHUNG]` stimmt.

### Mutationen (`EisfeldListeUiTests` und `TorszeneDauerUiTests`, 49 Fälle)

| Nr. | Änderung | rot |
|---|---|---:|
| M0 | `src/` der Base | 21 (20 neue Fälle, 1 geänderter Test) |
| M1 | `RowInLaterGroup` ohne Wirkung | 1 |
| M2 | Aufstiegsseiten nach Verlängerung weggelassen | 2 |
| M3 | Penaltyschießen in der Liste nicht berücksichtigt | 4 |
| M4 | `_backgroundOnly` nach dem Abbau entfernt | 3 |
| M5 | Abbau vor der Liste entfernt | 10 |
| M6 | Kopfzeile der zweiten und dritten Liga ohne `permanentRink: false` | 1 |
| M7 | immer die Fassung nach Minute 60 | 8 |

### Akzeptiert

- Keine neue `[APPROX]`. Neue `[ABWEICHUNG]` A1439, belegt und vom Nutzer entschieden (R36-E9 = B).
- Grenzen wie in Darstellung 0 und 1: A1015 (WM-Endrunde) und die zweite Europapokalgruppe, wenn nur in der ersten ein Spiel gezeigt wird.

### Annahmen, nicht geprüft

- Kein Lauf im echten Programm unter Windows; die Prüfschritte stehen in der Übergabe des PR.
- WM-Endrunde mit eigenem Land: gegen die Base nur über den unveränderten Spielkern und Probe 2, nicht über Probe 1.
