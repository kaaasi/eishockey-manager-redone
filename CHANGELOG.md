# Changelog

Format angelehnt an [Keep a Changelog](https://keepachangelog.com/de/). Ausführlicher Verlauf je Runde: [docs/archiv/](docs/archiv/).

## [0.91]

Zweite Testversion (Vorabversion) auf dem Weg zu v1.0. Änderungen seit 0.9.

**Spielstände:** Spielstände aus 0.91 lassen sich in jeder späteren Version laden. **Spielstände aus 0.9 lädt 0.91 nicht.**
Das Paket gibt es nur noch für Windows; Linux dient nur der Entwicklung.

### Neu

- **Fehler melden mit F12** auf jedem Bildschirm: Das Spiel hält an, die Beschreibung wird samt Bild, Spielständen und letzten
  Eingaben im Ordner `Fehlerberichte` abgelegt. Nach einem Absturz entsteht der Bericht von selbst. Nichts wird verschickt.
- Fehlt der Spielordner, erscheint statt eines stummen Endes eine Meldung mit Ordnerwahl; die Wahl wird gemerkt. Groß- und
  Kleinschreibung der DOS-Dateien spielt keine Rolle.
- Laden/Sichern: Laufwerksknöpfe A: bis G:, Verzeichniswechsel mit „.“ und „..“, editierbare Verzeichniszeile, Rückfrage vor dem
  Überschreiben. Auch DOS-Spielstände (`*.HOK`) lassen sich löschen.
- Ligatabellen nach dem Spieltag (Schalter „Tabelle“), WM-Tabellen nach jedem Gruppentermin, Option „Scrolling“ je Manager.
- Rollende Regler in der Spielvorbereitung, Animation der DEB-Pokal-Auslosung, im Saisonende-Fenster Symbole für Europapokal
  und Laufbahnende.

### Geändert

- **Zufall wie im Original:** Spielverlauf, Transfers, Saisonwechsel und Wettbewerbe würfeln in derselben Weise und Reihenfolge wie
  das DOS-Spiel. Geladene DOS-Spielstände laufen dadurch weitgehend wie dort weiter.
- Geld wird wie im Original in Dritteln einer Mark gerechnet.
- **Spiel und Live-Spiel:** Tore und Vorlagen werden auch ohne Zusehen vergeben, die Versicherung zahlt auch bei Verletzungen im Spiel,
  Torhüterstatistik, leeres Tor und Strafen folgen dem Original. Nach der Verletzung eines eigenen Spielers öffnet sich die
  Aufstellung; im Spiel lassen sich nur vorher eingesetzte Spieler aufstellen, „automatisch aufstellen“ ist dort aus.
- **Verträge und Transfers:** Unveränderte Verträge werden ohne Zufall angenommen, angebotene Verlängerungen sind nicht
  nachverhandelbar, eine gescheiterte Verhandlung nach einem Kauf vom Computermarkt sperrt den Spieler, „Schon 29 Mann“ kommt erst
  nach der Annahme, Versicherungen sind nach Monatsende wieder kündbar.
- **Saison und Wettbewerbe:** Europapokal auch im Modus „nur Fahne“; Meister erst am fünften Endspieltermin; Europapokalwertung,
  Pokalprämie vor der Schuldenprüfung, Spielende und freie Spieler beim Spielstart wie im Original.
- **Bandenwerbung:** Angebot und Vertrag beim Zeigen bzw. Klicken, Sortierung der Banden und Klickflächen wie im Original.
- **Modus „nur Weltkugel“:** Kein Verein mehr nötig; „Tag weiter“ verlangt mindestens 10 Spieler im WM-Kader; WM-Tage nach dem ersten
  nur für den Bundestrainer.
- **Bedienung:** viele Klickflächen und Tasten an das Original angeglichen (Transferliste, Aufstellung, Finanzen, Spielvorbereitung:
  Manager per Rechtsklick entfernen, jeder Kopf nur einmal). Namen lassen sich vor Spielstart ändern.
- **Darstellung:** Infoleiste, Listen, Tabellen, Knöpfe, Farben und viele Einzelheiten pixelgenauer.
- Bis zu 40 Nachrichten statt 24 (beim Export für das DOS-Spiel bleiben es 24); Nachrichten tragen das Datum wie im Original.

### Behoben

- Absturz bei „Minuten-Vorgabe“, wenn die vierte Reihe während ihres Einsatzes wegfiel (auch ein Fehler des Originals).
- Statistik-Kacheln „Totale“, „Früher“ und „Verein“ öffneten die falschen Bildschirme.
- Laden von DOS-Spielständen: Tabellen, Statistiken, Taktikwerte, Nachrichten, offene Angebote, 30. Kaderplatz, Teamwerte
  Deutschlands, Zuschauerzahlen und eingesetzte Verteidiger werden richtig übernommen.
- Saisonende: Torhüter- und Torschützenprämie ging bei mehreren Managern durch die Jugendaufnahme verloren.
- WM-Kader: Ausländer, Werte der Kandidaten und Länderspiele stimmen.
- Spielordner-Meldung unter Windows mit normaler Ordnerauswahl; Ablösesummen und Spielstände hängen nicht mehr an der
  Spracheinstellung.
- Ungültige Verzeichnisse, fehlende Schreibrechte und Sonderzeichen in Ordnernamen führen zu einer Meldung statt zum Absturz.

### Fehler des Originals behoben

Eindeutige Fehler des DOS-Spiels werden nicht nachgebaut; dazu einige bewusste Abweichungen:

- Wer beim Start den Meister oder EV Landshut wählt, behält Titel, Europapokalplatz bzw. Pokaltitel.
- Der Reihenwechsel nach Energie berücksichtigt alle besetzten Reihen.
- Die Grenze von 29 Spielern gilt immer.
- Im Modus „nur Weltkugel“ zeigt der Verlauf weder Play-offs noch Pokal, die nicht gespielt wurden; auch Ewige Tabelle und
  Titel werden nicht für ungespielte Saisons fortgeschrieben.
- Neue Spieler erben keine Länderspiele oder WM-Tore ihres Vorgängers, vergebene Namen werden nicht noch einmal gezogen.
- Ein genesener Torhüter gerät nicht mehr in eine Feldreihe.
- Der Etat des Bundestrainers wird nicht bei jedem Laden erneut gebucht.
- Werbung: Eine Verlängerung läuft nicht versehentlich 140 statt 12 Monate, die zweite Eistafel nutzt ihre eigenen Angebote. Vor
  dem Verfall abgelaufener Verträge mit Option kommt ein Hinweis.
- Strafbank: Keine verschwundenen Verletzungen durch wieder eingesetzte Spieler, keine überschriebenen Oberliga-Paarungen.
- Ligaspiele mit 30 Heimtoren zählen, große Stadien laufen nicht über, „Wer weiß...“ erscheint ohne Managerkopf.
- Versteckte Klicks (Dauerlauf, Schnellstart, Verhandeln trotz Sperre) gibt es nicht.
- Der gewählte Kopf ist rundum gelb umrandet.

### Hinweise

- Noch nicht vollständig mit dem Original verglichen sind vor allem reine Anzeigebildschirme; weitere Unterschiede sind möglich.
- Bekannte offene Punkte (nach einem Eingriff im Live-Spiel): Eine Taktikänderung eines Vereins ohne Reihe und neu berechnete
  Vereinswerte wirken womöglich nicht wie im Original; ein ersetzter Verletzter im Nationalteam behält womöglich nicht seine Reihe.

## [0.9]

Erste öffentliche Testversion (Vorabversion; Nutzer 02.12.2026: aus dem Kandidaten für v1.0 umbenannt, weil die Nutzerprobe
noch Fehler zeigte – Fehler werden gesammelt und vor v1.0 behoben). Fassung, die sich im Wesentlichen wie das Original (Eishockey Manager, Software 2000, DOS 1993) verhält;
Abweichungen siehe [Hinweise](#hinweise).

### Enthalten

- Vollständiger Spielablauf: Spielvorbereitung, Hauptmenü, Manager und Mannschaft (Finanzen, Werbung, Stadion, Jugend,
  Aufstellung, Taktik, Verträge, Transfer, Training), Saison mit Spieltagen, Tabellen, Play-Offs, Auf- und Abstieg,
  Saisonende, DEB-Pokal, Europapokal, WM, Highscore, Spielerstatistiken.
- Live-Spiel mit Anzeigetafel, Reporter und Torszenen (abschaltbar), Sound und Musik.
- Sichern und Laden; Laden von Original-Spielständen (`*.HOK`).
- Werkzeug `emtool` (Export von Grafiken, Datenbank, Bildschirmfotos).

### Hinweise

- **Originaldateien** gehören nicht zum Paket; sie werden zur Laufzeit aus einer eigenen Kopie der DOS-Version im Ordner
  `gamedata` gelesen ([Installation](README.md#installation)).
- **Abweichungen vom Original** (Komfortfunktionen des Remakes, nicht belegte oder angenäherte Stellen) sind mit Klasse und ID
  aufgeführt in [docs/analyse/abweichungen-v1-stand-r29.md](docs/analyse/abweichungen-v1-stand-r29.md); Restliste:
  [docs/analyse/restliste-v1.md](docs/analyse/restliste-v1.md).
- Nicht belegte Formeln sind im Code mit `[APPROX]` markiert, belegte mit `[ORIGINAL]` und Fundstelle.
