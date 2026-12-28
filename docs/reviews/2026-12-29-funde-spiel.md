# Review PR #1512 – Funde der Zweigabdeckung in der Spielrechnung (Erstreview)

Reviewer: Claude Opus 5.6 (frische Sitzung) · Base `f46e2ed3f8ae78e7279c4552ddabd32c6bfa4a71` · Head `b2e06cb30c4daf9ecc3dee7f6ad897c31af4afd4` · Checkout nachgewiesen
(`git rev-parse HEAD`, `git status --porcelain` leer).

## 1. Merge-Empfehlung: **ja**

Keine P0, P1 oder P2. Der Absturz Z-04 ist behoben, die Tore der Spieler stimmen bei allen drei Stufen des Zusehens mit denen des Vereins überein, die
Versicherung zahlt genau einmal, und der neue Halt ohne Anzeigereihe ändert weder Zufall noch Spielstand. Offen sind eine Lücke bei Z-37 und fünf ungetestete Stellen, beides P3.

**Gegenbeispiele**

| Fall | Base | Head |
|---|---|---|
| Z-04, Startwerte 1–6 über normale Spieltage | 6 von 6 `IndexOutOfRangeException` | 6 von 6 laufen durch |
| Z-04, eigene Probe: echte Kader, zwei Manager, Startwerte 1–6, Stufen 0/1/2, je 80 Schritte, Vorgabe zufällig 0–5 | – | kein Absturz, Reihe 4 an allen 160 Vereinstagen je Lauf besetzt |
| Z-02, 8 Ligaspieltage, Stufen 0/1/2 | Stufe 0 und 1: 0 statt 34 Tore; Stufe 2 grün | alle drei gleich |
| Z-02, eigene Probe: eine Saison, zwei Manager, Liga/DEB-Pokal/Europapokal getrennt | – | siehe unten, 8 von 8 Läufen gleich |

Tore Verein = Tore Spieler (Liga/Pokal/Europa), Startwert 1: Stufe 0 352/37/11, Stufe 1 352/37/11, Stufe 2 320/53/15. Kein Tor ohne Schütze oder Vorlage; Penaltytreffer zählen nicht als Tor.

**Besonders geprüft**

- **Unabhängig vom Zusehen:** Stufe 0 und 1 haben über 59 bis 69 Schritte (drei Startwerte) nach jedem Schritt denselben Zufallsstand und bis auf die Markierung denselben
  Spielstand. Stufe 2 weicht ab, wie im Original: Mit Reihe wählt es Schützen nach jedem Abschluss und nur vom Eis (0x387C2, 0xA9F1; Nachbildung Teil 3 und 4).
- **Live-Tag gegen `Continue`:** mit der echten Halteregel `LivePageScreens.Any` nach jedem Schritt bytegleicher Spielstand; sieben Läufe über zwei Saisons, alle Stufen, Darstellung 0/1/2.
- **Versicherung (Z-03):** je Verletzung im Spiel genau eine Meldung (acht Saisonläufe). Den Betrag prüft `InMatchInsuranceTests` an je 400 Spielen; doppelte Zahlung färbt ihn rot.
- **Speichern, Laden, Rücksprung:** Abbruch in zufälliger Minute (180 Abbrüche, 6 nach einer Verletzung, alle versichert): Stand bytegleich wie vor dem Tag. Danach derselbe Tag wie aus dem
  geladenen Spielstand.
- **Abdrücke:** Modus 4: ohne die Züge im Penaltyschießen gilt der Abdruck der Base unverändert. FILE09 (3:3 → 5:4): ohne Z-02 sind die vier Tests der Base grün. Beide Begründungen im PR stimmen.
- **Nummernliste:** Soll 12 = Ist 12, deckungsgleich mit `docs/arbeitspakete.md`; Z-42 nur 0A473h und 54217h, wie dort aufgeteilt.

**Erwartet offen, bestätigt:** Z-12 (`LinesByEnergy`) und Z-53 (`ClickPlayer`) bleiben bewusst anders, beide mit `[ABWEICHUNG]`, Fundstelle und Begründung.

## 2. Befunde

**P3-1 – Z-37: Ist der zum Zusehen markierte Verein nicht spielfähig, fehlen die Seiten des Tages.**
[LivePageScreens.cs:76–88](https://github.com/kaaasi/eishockey-manager-redone/blob/b2e06cb30c4daf9ecc3dee7f6ad897c31af4afd4/src/EishockeyManager.UI/Screens/Live/LivePageScreens.cs#L76-L88) (`RowInOtherPart`) erwartet eine Anzeigereihe, sobald ein markierter
Verein in einer Gruppe steht. Bei einer Spielwertung entsteht keine Reihe. Dann hält der Tag bei keinem Teil, und alle Seiten entfallen. Ohne Markierung erscheinen sie.
Beleg (Probe: Verein 2, Startwert 1, alle Meldungsschalter an; an Gruppentagen des Europapokals alle Spieler verletzt; gezählt werden die Seiten nach 20/40/60, die der Live-Tag zeigt;
ein Schritt kann mehrere Termine enthalten):

| | Schritte | Reihen | Seiten |
|---|---:|---:|---:|
| nicht markiert, Spielwertung | 6 | 0 | 21 |
| **markiert, Spielwertung** | 6 | 0 | **3** |
| markiert, spielfähig | 12 | 12 | 36 |

Dasselbe in der Aufstiegsrunde: passive Manager, dritte Saison, Startwert 1, Tag 149: Verein 2 steht in Gruppe 10/2/12/23, nur 12–23 läuft, weder „Play-Off Spiele“ noch Aufstiegsseiten.
Im Original läuft der Seitenwähler am Schleifenende ohne Blick auf die Reihen (Datei 0x38616–0x386CD, selbst disassembliert). Selten und nur Anzeige; vor dem PR fehlten die Seiten ohne Reihe immer.
Vorschlag: in `RowInOtherPart` nur Vereine zählen, die an diesem Tag antreten (`ForfeitsMatch` ausschließen, auch beim Gegner), mit diesem Fall als Test.

**P3-2 – Fünf neue Regeln ohne Test.** Diese Mutationen bleiben in der ganzen UI-Testreihe grün (1492 von 1492), die ersten zwei auch in der ganzen Core-Testreihe (4019 von 4019):

| Stelle | Mutation |
|---|---|
| [MatchEngine.National.cs:61](https://github.com/kaaasi/eishockey-manager-redone/blob/b2e06cb30c4daf9ecc3dee7f6ad897c31af4afd4/src/EishockeyManager.Core/Spiel/MatchEngine.National.cs#L61) leeres Tor des Landes ohne Reihe (Z-20) | `OpenNet = false` |
| [MatchEngine.National.cs:259](https://github.com/kaaasi/eishockey-manager-redone/blob/b2e06cb30c4daf9ecc3dee7f6ad897c31af4afd4/src/EishockeyManager.Core/Spiel/MatchEngine.National.cs#L259) Vorlage des Landes im Penaltyschießen | Zählung entfernt |
| [LivePageScreens.cs:58](https://github.com/kaaasi/eishockey-manager-redone/blob/b2e06cb30c4daf9ecc3dee7f6ad897c31af4afd4/src/EishockeyManager.UI/Screens/Live/LivePageScreens.cs#L58) jeder Teil zeigt ohne Reihe nur seine Seite | jeder Teil zeigt alle |
| [LivePageScreens.cs:130](https://github.com/kaaasi/eishockey-manager-redone/blob/b2e06cb30c4daf9ecc3dee7f6ad897c31af4afd4/src/EishockeyManager.UI/Screens/Live/LivePageScreens.cs#L130) Zusatztore des schnellen Wegs im Stand der Seite | Zweig aus |
| [MatchDayScreen.cs:146](https://github.com/kaaasi/eishockey-manager-redone/blob/b2e06cb30c4daf9ecc3dee7f6ad897c31af4afd4/src/EishockeyManager.UI/Screens/MatchDayScreen.cs#L146) ein Banner je Ablauf | Banner je Teil |

Die dritte Regel arbeitet am Head richtig: ohne Markierung an 135 Pokal- und Play-off-Schritten (Startwerte 1 und 2, drei Saisons) fehlt keine Seite. Die übrigen vier sind nur gelesen.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` (alle drei Läufe), SDK 10.0.402, Ergebnis bestanden:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 5752 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3509 | 0 | 1047 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3510 | 2242 | 0 |

- **CI** auf dem Head: `build` grün. `main` steht inzwischen auf `03490098` (nur Doku und `tools/dosbox`), `git merge-tree` meldet keinen Konflikt.
- **Original:** `python3 tools/reverse-engineering/live/funde_spiel.py gamedata/em.exe` ausgeführt, alle neun Teile zeigen die im PR genannten Werte. Selbst mit `ndisasm` gelesen: 0x41287–0x4129E
  (im Spiel nur Eingesetzte), 0x41208/0x4120D (Genesener), 0xA9A5–0xAA01 (Gegentor, Schütze ohne Reihe), 0x5406C–0x5407F und 0x392A7–0x392D8 (Penaltyschießen), 0x3858C–0x386CD
  (Seitenwähler), 0x377C2–0x377DE (schneller Weg). Kein Widerspruch.
- **Mutationen:** 26 gezielte Mutationen gegen die betroffenen Tests. 21 rot, fünf grün (P3-2). Rot sind unter anderem Ring der Minuten-Vorgabe, Schützen nur mit Reihe, Versicherung entfernt und doppelt,
  Torhüterminute, Grenze 255, Schranke 8, Belastung, leeres Tor des Vereins, Verlängerung, Nichteingesetzte aufstellbar (Verein und Land), Torindex.
- **Eigene Proben** (nicht eingecheckt): sechs Testmethoden mit Originaldaten für die Punkte in Teil 1 und zwei für P3-1.
- **Nicht ausgeführt:** kein eigener Vergleich mit Videobildern. Der PR führt kein neues Bild ein, „Spiele laufen“ nutzt die vorhandene Zeichenroutine.

**Akzeptierte `[APPROX]`:** Teile eines Tages (Play-off, Aufstiegsrunde, Europapokal) nacheinander statt in einer Minutenschleife; Dauer je Minute und Klick zum Vorspulen bei „Spiele laufen“.
Ebenso die im PR genannten Restlücken (Europapokalseite ohne Stand auf „Gruppe 2“, Torindex der Freundschaftsspiele nach einem DEB-Pokaltag ohne offene Paarung); hier nicht nachgestellt.

**Annahme:** Stufe 2 zieht anders als 0 und 1, weil das Original dort mehr Züge macht; das ist aus Nachbildung und Disassembly geschlossen, nicht gegen einen Mitschnitt mit beiden Stufen geprüft.
