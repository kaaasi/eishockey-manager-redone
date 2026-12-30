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
auf dem der Branch aufbaut (nach dem Rebase `origin/main`). Die Ausgabe gehört in den PR. Dauer rund 3 Minuten auf 2 Kernen.
Mit `--ablage <ordner>` bleiben alle Ergebnisse liegen, bei Unterschieden immer.

**Originaldaten:** Alle 166 Dateien unter `gamedata/` werden gegen `original/SHA256SUMS` des Referenz-Repos geprüft (erwartet neben `gamedata/` oder
neben `spielstaende/`), die Verlaufsstände gegen ihre `verlauf.txt`, die elf Spielstände der Bildschirmfoto-Abläufe gegen die Liste
`SPIELSTAENDE` in `nachweis.py` (`SHA256SUMS` führt keine Spielstände). Fehlt eine Datei oder weicht sie ab: Rückgabe 2. Die Läufe sehen nur
Kopien der geprüften Dateien; braucht ein neuer Ablauf einen weiteren Spielstand, ist er in `SPIELSTAENDE` einzutragen.

## Was verglichen wird

| Teil | Inhalt | `--schemaunabhaengig` |
|---|---|---|
| Schema | `SaveGame.SchemaVersion` und `SchemaDescription()` | nur berichtet |
| Verlauf | FILE52 Tag 1–8 und FILE84 Tag 1–6, je Tag vom Original-Stand des Vortags (Modus „einzeln“), dazu die Rundreise jedes Ausgangsstands ohne Tag: `zuege.txt` (jeder Zufallszug), `tag.ems`, exportiertes HOK, Bild des Hauptmenüs, alle bytegleich | `tag.ems` nur berichtet |
| Bilder | alle Bildschirmfoto-Abläufe von `emtool screens`; Soll = Liste von `emtool` und gemeldete Bilder, Ist = Dateien | gleich |
| Struktur (`--struktur`) | Formats, Spielkern (Basics, Core und Session zusammen), Audio, UI und `emtool`: Typen, Mitglieder, Sichtbarkeit, Attribute, Signaturen, `MarshalAs`, Konstanten, IL-Rümpfe, Inhalt eingebetteter Ressourcen | nicht kombinierbar |

**Benannte Ausnahme (Bilder):** Die Dialoge „Laden/Speichern“ zeigen den Temp-Ordner des Ablaufs, dessen Name aus 32 Hexziffern bei jedem Lauf
neu gewürfelt wird. In 13 Bildern (Liste `AUSNAHMEN` in `nachweis.py`) liest der Vergleich diesen Namen mit dem Zeichensatz des Spiels; nur
seine Ziffern dürfen abweichen. Fester Text, Lage, Farbe von Text und Schatten und alles übrige müssen stimmen, und die Zeile muss in beiden Ständen
dastehen. Ändert ein Umbau eine dieser Zeilen gewollt, sind die festen Texte in `Bild.temp_zeilen` nachzuziehen. Eine Uhrzeit steht in keinem
Bild und in keiner verglichenen Datei (sie kommt nur in `vergleich.txt` von `tools/dosbox/verlauf-remake.ps1` vor, das hier nicht läuft).

## Strukturvergleich

Die Projekte des Spielkerns (`KERN` in `nachweis.py`) gelten als eine Assembly: Ein Typ, der von Core nach Basics oder Session zieht, ist kein
Unterschied, jede Änderung an ihm schon. Die Ausgabe nennt sie unter `EishockeyManager.Core`. Nicht gewertet sind nur der Name der Assembly und
`InternalsVisibleTo` zwischen diesen Projekten. Ein neues Projekt des Kerns ist dort und in `ASSEMBLIES` einzutragen.

Unabhängig von Dateizuordnung und Mitgliederreihenfolge: Token stehen als Namen, vom Compiler durchnummerierte Namen (Lambdas, Closures,
Iteratoren) werden an der Verwendungsstelle neu benannt und mit ihrem Inhalt verglichen. Die Kennung der Typen zu `[GeneratedRegex]` (`<RegexGenerator_g>F…__`)
hängt am Dateipfad und steht deshalb als fester Text.

Feld-Anfangswerte stehen im Konstruktor in der Folge der Quelldateien. Sie werden deshalb je Feld einzeln verglichen, bei
statischen und bei Instanzkonstruktoren:

- `ANFANGSWERT` – Wert fehlt, ist neu oder anders. Immer ein Unterschied.
- `REIHENFOLGE` – gleiche Werte in anderer Folge, mit den umgestellten Feldern und den statischen Feldern, die sie gemeinsam benutzen
  (`VERBUNDEN`). Auch ein Unterschied, bis er begründet ist: Datei mit Zeilen `Schlüssel⇥Begründung` (Schlüssel = Ausgabe von `Methode` bis vor
  dem Tabulator, samt Abdruck `#…`) über `--begruendet <datei>`. Der Abdruck
  steht für die Folge der Anfangswerte in Base und Head, ihren Inhalt und die benutzten statischen Felder: Ändert sich davon etwas (weiterer Umzug,
  Rebase), ist der Eintrag wieder rot und neu zu begründen. Begründungen gelten nur für den Spielkern und nur für reine Reihenfolgen; eine Begründung ohne
  Anlass ist ein Fehler. Die Angabe „keine gemeinsamen statischen Felder“ ist ein Anhaltspunkt, kein Beweis: Aufrufe
  und statische Konstruktoren anderer Typen sind mitverfolgt, virtuelle Aufrufe und Wirkungen außerhalb der Assembly nicht.

Bei ausgeschriebenem statischem Konstruktor und bei Strukturen gilt der ganze Rumpf in fester Folge.

## Grenzen

- Desktop und Viewer werden nicht verglichen. Unterscheiden sich dort Dateien, nennt das Ergebnis sie als Hinweis („nicht verglichen: …“); die
  Rückgabe bleibt davon unberührt.
- Was die 28 Verlaufsläufe und die Abläufe nicht berühren, belegt nur der Strukturvergleich oder die Testreihe.
- `--schemaunabhaengig` sieht Zustand nur, soweit er in Zufallszüge, HOK oder Bilder eingeht. Remake-eigene Felder, die beim Umzug
  verloren gehen und dort nicht auftauchen, findet es nicht; dafür braucht die Spur eigene Tests (Rundreise `*.ems`).
- Der Strukturvergleich wertet die Reihenfolge der Mitglieder bewusst nicht (Ausnahme: Felder von Strukturen). Code, der sie über
  Reflexion liest, zeigt sich nur in den Läufen.

## Gegenproben

`tools/umbau-nachweis/gegenproben.py [<stand>]` baut je Probe eine Änderung in eine Kopie ein und prüft, dass der erwartete Teil rot wird
und der Rest grün bleibt: Unverändertes, Konstante, zusätzlicher Zufallszug, statischer Anfangswert und Feldfolge, Bildpunkt (auch
direkt neben der Ausnahme), Sichtbarkeit, umbenanntes Zustandsfeld (voll rot, schemaunabhängig grün), reiner Umzug (nur `REIHENFOLGE`, begründet grün).
Dazu Einzelproben ohne ganzen Lauf: `originaldaten` (Datei fehlt oder ist verändert), `begruendung` (geänderte Folge mit alter Begründung),
`temp-zeile` (Farbe, Text, Lage, fehlende Zeile), `metadaten` (Ressource, `MarshalAs`, statischer Konstruktor eines anderen Typs) und `umfang` (Audio, Basics
und Session, Hinweis auf Desktop). Auswahl mit `--probe <name>`.
Rund 21 Minuten, die Einzelproben allein 2 Minuten. Nach jeder Änderung an diesem Ordner ausführen; meldet eine Probe „Anker … gefunden“, die Fundstelle nachziehen.
