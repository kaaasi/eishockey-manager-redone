# Umbau-Nachweis – „Verhalten unverändert“

Baut zwei Stände (Base, Head), lässt beide dasselbe tun und vergleicht jedes Ergebnis. Jeder Unterschied endet mit Fehler. Linux,
braucht .NET-SDK, Python 3 und die Originaldaten samt Spielständen (`AGENTS.md` §3); keine weiteren Pakete.

```bash
source ~/claude-tools/env.sh
tools/umbau-nachweis/nachweis.py origin/main HEAD --struktur            # reines Verschieben und Zusammenlegen
tools/umbau-nachweis/nachweis.py origin/main HEAD                       # Umbau ohne Schemawechsel
tools/umbau-nachweis/nachweis.py origin/main HEAD --schemaunabhaengig   # Umbau, der Zustand umzieht (neues Schema)
```

Rückgabe: 0 kein Unterschied, 1 Unterschied, 2 gescheitert oder unvollständig, 3 kein Unterschied, aber mit `--nur` nur Teile
gelaufen (kein Nachweis). Geprüft werden eingecheckte Stände; offene Änderungen unter `src/` brechen den Lauf ab. Base ist der Stand,
auf dem der Branch aufbaut (nach dem Rebase `origin/main`). Die Ausgabe gehört in den PR. Dauer rund 2 Minuten auf 2 Kernen.
Mit `--ablage <ordner>` bleiben alle Ergebnisse liegen, bei Unterschieden immer.

## Was verglichen wird

| Teil | Inhalt | `--schemaunabhaengig` |
|---|---|---|
| Schema | `SaveGame.SchemaVersion` und `SchemaDescription()` | nur berichtet |
| Verlauf | FILE52 Tag 1–8 und FILE84 Tag 1–6, je Tag vom Original-Stand des Vortags (Modus „einzeln“), dazu die Rundreise jedes Ausgangsstands ohne Tag: `zuege.txt` (jeder Zufallszug), `tag.ems`, exportiertes HOK, Bild des Hauptmenüs, alle bytegleich | `tag.ems` nur berichtet |
| Bilder | alle Bildschirmfoto-Abläufe von `emtool screens`; Soll = Liste von `emtool` und gemeldete Bilder, Ist = Dateien | gleich |
| Struktur (`--struktur`) | Formats, Core, UI und `emtool`: Typen, Mitglieder, Sichtbarkeit, Attribute, Signaturen, Konstanten, IL-Rümpfe | nicht kombinierbar |

**Benannte Ausnahme (Bilder):** Die Dialoge „Laden/Speichern“ zeigen den Temp-Ordner des Ablaufs mit zufälligem Namen. In 13 Bildern
(Liste `AUSNAHMEN` in `nachweis.py`) zählt nur diese Textzeile nicht. Eine Uhrzeit steht in keinem Bild und in keiner verglichenen Datei
(sie kommt nur in `vergleich.txt` von `tools/dosbox/verlauf-remake.ps1` vor, das hier nicht läuft).

## Strukturvergleich

Unabhängig von Dateizuordnung und Mitgliederreihenfolge: Token stehen als Namen, vom Compiler durchnummerierte Namen (Lambdas, Closures,
Iteratoren) werden an der Verwendungsstelle neu benannt und mit ihrem Inhalt verglichen.

Feld-Anfangswerte stehen im Konstruktor in der Folge der Quelldateien. Sie werden deshalb je Feld einzeln verglichen, bei
statischen und bei Instanzkonstruktoren:

- `ANFANGSWERT` – Wert fehlt, ist neu oder anders. Immer ein Unterschied.
- `REIHENFOLGE` – gleiche Werte in anderer Folge, mit den umgestellten Feldern und den statischen Feldern, die sie gemeinsam benutzen
  (`VERBUNDEN`). Auch ein Unterschied, bis er begründet ist: Datei mit Zeilen `Schlüssel⇥Begründung` (Schlüssel = Ausgabe von `Methode` bis vor
  dem Tabulator) über `--begruendet <datei>`. Begründungen gelten nur für Core und nur für reine Reihenfolgen; eine Begründung ohne
  Anlass ist ein Fehler. Die Angabe „keine gemeinsamen statischen Felder“ ist ein Anhaltspunkt, kein Beweis.

Bei ausgeschriebenem statischem Konstruktor und bei Strukturen gilt der ganze Rumpf in fester Folge.

## Grenzen

- Was die 28 Verlaufsläufe und die Abläufe nicht berühren, belegt nur der Strukturvergleich oder die Testreihe.
- `--schemaunabhaengig` sieht Zustand nur, soweit er in Zufallszüge, HOK oder Bilder eingeht. Remake-eigene Felder, die beim Umzug
  verloren gehen und dort nicht auftauchen, findet es nicht; dafür braucht die Spur eigene Tests (Rundreise `*.ems`).
- Der Strukturvergleich wertet die Reihenfolge der Mitglieder bewusst nicht (Ausnahme: Felder von Strukturen). Code, der sie über
  Reflexion liest, zeigt sich nur in den Läufen.

## Gegenproben

`tools/umbau-nachweis/gegenproben.py [<stand>]` baut je Probe eine Änderung in eine Kopie ein und prüft, dass der erwartete Teil rot wird
und der Rest grün bleibt: Unverändertes, Konstante, zusätzlicher Zufallszug, statischer Anfangswert und Feldfolge, Bildpunkt (auch
direkt neben der Ausnahme), Sichtbarkeit, umbenanntes Zustandsfeld (voll rot, schemaunabhängig grün), reiner Umzug (nur `REIHENFOLGE`, begründet grün).
Rund 13 Minuten. Nach jeder Änderung an diesem Ordner ausführen; meldet eine Probe „Anker … gefunden“, die Fundstelle nachziehen.
