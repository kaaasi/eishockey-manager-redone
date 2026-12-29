# Review PR #1539 – vorbereitung-reste (Erstreview)

Reviewer: Claude Opus 5.6 (frische Sitzung, geplanter Lauf) · Base `1dae862af5aa949967c48af5d97b22284bcb7276` · Head
`a36e794f0cdd746d9bc2b95449e340abfa3ab7ab` (gleich Übergabe und PR-Head; `git rev-parse HEAD` geprüft, `git status --porcelain` leer) ·
Referenz-Repo `6f257d9d`.

## 1. Merge-Empfehlung: **nein**

Wegen eines P2 in Teil 3: Ist beim Sichern ein `*.HOK` angeklickt und gibt es den gleichnamigen `*.ems`, überschreibt „Ach bitte !“ den `*.ems`, während
der Bildschirm nur den `*.HOK` nennt. Vor dem PR stand der richtige Name in der Rückfrage.

Der Rest hält auch in eigenen Zufallsproben: Start in allen drei Modi, genau ein Manager und kein sichtbarer Verein bei „nur Weltkugel“, feste Namen im
laufenden Spiel, AR-05 und AR-06. Die Nummernliste im PR ist vollständig (5 von 5).

## 2. Befunde

**P2-1 – Die Rückfrage verschweigt, dass eine andere als die angezeigte Datei überschrieben wird.**
[`Execute`/`AskOverwrite`](https://github.com/kaaasi/eishockey-manager-redone/blob/a36e794f0cdd746d9bc2b95449e340abfa3ab7ab/src/EishockeyManager.UI/Screens/SaveLoad/SaveLoadScreen.cs#L684-L716):
Zu einem angeklickten `SPIEL.HOK` ist das Ziel `SPIEL.ems` (gewollt, das Remake schreibt kein HOK). Das neue Fragefenster nennt keinen Dateinamen, und die
PR-Beschreibung verweist dafür auf „FILENAME“. Dort steht in diesem Fall aber `SPIEL.HOK`.
- *Probe* (UI-Test, Ordner mit `SPIEL.HOK` und `SPIEL.ems` = „wertvoll“; „Sichern“, zweimal auf `SPIEL.HOK` klicken, dann „Ach bitte !“):

  | Stand | Rückfrage | FILENAME | überschrieben |
  |---|---|---|---|
  | Base | „SPIEL.EMS“, „überschreiben ?“ | SPIEL.HOK | nicht ausgeführt |
  | Head | „File existiert“, „bereits.“, „Überschreiben ?“ | SPIEL.HOK | `SPIEL.ems` (jetzt 3 518 135 Byte), `SPIEL.HOK` unverändert |

  Mit `spiel.ems` neben `SPIEL.HOK` dasselbe. Am Bild geprüft: Auch in der Liste ist `SPIEL.HOK` als gewählt hervorgehoben.
- *Folge:* Der Spieler bestätigt für eine Datei und verliert eine andere. Im Original gibt es den Fall nicht, dort ist die angezeigte Datei immer das Ziel.
- *Vorschlag:* Beim Öffnen der Rückfrage das Namensfeld auf das Ziel setzen (`SetFile(Path.GetFileName(path))`); das Fenster selbst bleibt wie im Original.
  Test: `HokImportAccessTests` (Runde 1) zusätzlich auf `ShownFileName` prüfen.

**P3-1 – Reste der alten Rückfrage.** Der Klassenkommentar von
[`SaveLoadScreen`](https://github.com/kaaasi/eishockey-manager-redone/blob/a36e794f0cdd746d9bc2b95449e340abfa3ab7ab/src/EishockeyManager.UI/Screens/SaveLoad/SaveLoadScreen.cs#L23)
führt unter `[ORIGINAL]` weiter „Lieber nicht.“ als Text dieses Dialogs; kein Knopf trägt ihn mehr. `SaveFiles.Exists` hat keinen Aufrufer mehr
(`grep -rn "SaveFiles.Exists" src tests`: kein Treffer).

**Bestätigt, kein Befund:** „nur Weltkugel“ ohne Vereinswahl, änderbarer Name vor dem Spielstart und die Meldungen bei „Los jetzt!“ sind bewusst anders als
das Original (R35-E15, E16). Eine Zeile, in der nur ein Verein steht, zählt noch als Manager; laut Leitstelle (Kommentar im PR) ändert das der Fixlauf.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` (alle drei Läufe, SDK 10.0.402, Ergebnis „bestanden“); CI auf dem Head: `build` grün.

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 6067 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3666 | 0 | 1134 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3667 | 2400 | 0 |

**Eigene Proben** (temporärer Klon, UI-Tests mit Originaldaten):

| Probe | Umfang | Ergebnis |
|---|---|---|
| Spielvorbereitung mit Zufallsklicks (Kopf, Name, Verein, beide Modusknöpfe, Rechtsklick, „Los jetzt!“) | 1500 Läufe zu höchstens 60 Schritten; 103 Starts: 46 beide, 17 nur Fahne, 40 nur Weltkugel | Modus, Namen und Vereine wie gewählt, bei „nur Weltkugel“ immer ein Manager; keine Meldung ändert eine Zeile |
| „nur Weltkugel“ mit allen erreichbaren Reglerstellungen, mit und ohne vorher gewählten Verein | 180 Starts, je Sichern und Laden, HOK-Export und -Import | 0 Fehler |
| „nur Weltkugel“ über das Saisonende: eine Saison, drei Saisons, unbegrenzt nach Laden aus `.ems` und aus `.HOK` | bis zum Spielende bzw. drei Saisonwechsel, unterwegs Sichern, Laden, Export, Import | 0 Fehler, ein Manager |
| Verein beim Zeichnen getauscht (Name, Wappen), alle offenen Kacheln samt „Laden“ und „Sichern“ | dieselben vier Spiele, 15 Bildschirme | kein Bild anders |
| Zwei gleiche Spiele, eines mit dauerhaft anderem Verein (findet auch gemerkte Texte) | bis zum Titelbild, mit Bestenliste und Spielende | kein Bild anders |
| Kachel „Neuer“ mit Zufallsklicks | 150 Spiele, 242 hinzugefügte Manager | Spielstand bis „Los jetzt!“ gleich, vorhandene Manager unverändert |
| Überschreiben: `NAME.ems`, `name.ems`, `Name.EMS`, `name.HOK` nebeneinander; auch nach Wechsel in einen Unterordner | 72 Fälle (Klick, Enter, Rechtsklick auf die Zeile; Nein, Esc, Rechtsklick, Ja), angeklickt jeweils ein `*.ems` | Nein, Esc, Rechtsklick: Inhalt aller Dateien gleich; Ja: nur die angeklickte geändert |

**Rückmutationen** (Filter `SetupNurWeltkugelTests`, `SaveLoadDirectoryTests`, `NurWeltkugel`; ohne Mutation 98 grün): 14 von 14 rot. Meldung ohne Spielmodus;
Ziel nach Name statt Klick; Verein in Spielstand-Info und im Fehlerbericht; gewählter Verein bleibt; Verein verlangt; Links- und Rechtsklick aufs
Wappenfeld; Verein gezeichnet; Name immer Zeile 1; leere Zeile benennbar; „Nein“ schreibt; keine Rückfrage; Start mit zwei Managern.

**Original (em.exe, `ndisasm` und Zeiger aus DGROUP aufgelöst):** 0x5BA94–0x5BAEC ruft 0x4C246 mit Modus 1 und den fünf Texten in der Reihenfolge des
Remakes, bei Nein zurück ohne Schreiben. 0x295DF nimmt ohne Spielmodus keinen Klick an, 0x29617–0x29693 prüft den Modus nicht. Im Kopf aller 28 geprüften
Original-Spielstände „nur Weltkugel“ steht „DEUTSCHLAND“, wie jetzt in der Spielstand-Info.

**Bildvergleich:**
- Fragefenster gegen `pixel_saisonende_frage_pokal`: Rahmen, Symbole und Linien 0 Pixel Unterschied (Überschrift, Text und Knopffelder ausgenommen, dort
  steht anderer Text). Ein Originalbild dieser Rückfrage selbst gibt es nicht.
- Spielvorbereitung „nur Weltkugel“ gegen `file29_1` (Fensterfoto, Toleranz 12 je Kanal): Name 0, rechte Seite 2 Pixel; Vereinsname (119) und Wappen (1441)
  fehlen wie gewollt. Das Porträt zählt nicht, die Probe nahm einen anderen Kopf.

**Akzeptierte `[APPROX]`:** keine neuen. **Annahmen:** Windows (Dateisystem ohne Unterscheidung der Schreibweise, Laufwerksknöpfe) nicht ausgeführt.
