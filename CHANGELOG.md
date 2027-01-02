# Changelog

Format angelehnt an [Keep a Changelog](https://keepachangelog.com/de/). Ausführlicher Verlauf je Runde: [docs/archiv/](docs/archiv/).

## [0.92]

Dritte Testversion (Vorabversion) auf dem Weg zu v1.0. Änderungen seit 0.91.

**Spielstände:** Spielstände aus 0.91 lädt 0.92. Dabei wird die Taktik einmalig umgestellt: Seit dieser Version zählt der
gewählte Block; hat er keinen Einsatz, ist nach dem Laden der erste Block gewählt. Spielstände aus 0.92 lädt 0.91 nicht,
Spielstände aus 0.9 lädt auch 0.92 nicht.

### Geändert

- **Vollbild ohne Umschalten der Auflösung:** F11 zeigt ein randloses Fenster in der Auflösung des Desktops. Windows bleibt nicht
  mehr auf 1024 × 768 hängen; das Fenster behält danach seine Größe.
- **Knöpfe wirken beim Loslassen:** Wer mit gedrückter Maustaste vom grauen Knopf wegzieht, bricht ab. Die linke Spalte und die
  oberste Zeile eines Knopfs treffen wie im Original nicht.
- **Schließen mit der rechten Maustaste:** Tabelle, Stärken, Verlauf, Totale, Ewige Tabelle, Europapokal und Jugend schließt wie
  im Original mit der Maus nur noch die rechte Taste; Escape schließt weiterhin.
- **Taktik:** Der gewählte Block zählt beim Verlassen und im Spiel, „SEMI“ beginnt mit den Werten der Automatik, gehaltene
  Zahlenpfeile zählen weiter. Änderungen im Halt wirken wie im Original.
- **Aufstellung und Training:** Lücken in den Reihen schließen sich wie im Original, ein ersetzter Verletzter der
  Nationalmannschaft behält seine Reihe. Einen Trainingsplan gibt das Spiel nur noch beim Spielstart vor.
- **Verträge, Transferliste und Spielerdaten:** Farben, Markierungen und Klickflächen wie im Original, Rechtsklick auf den
  Namen in „Verträge“ zeigt die Spielerdaten.
- **Tabellen und Wettbewerbe:** Klick auf einen Verein öffnet das Vereinsfenster (Heim, Auswärts, Gesamt), Verlauf auch mit
  Saisons vor dem Einstieg eines Managers, Play-off-Ergebnisse mit den Treffern aus dem Penaltyschießen.
- **Live-Spiel:** Der Reporter meldet jeden Schuss im Penaltyschießen; Klicks auf den WM-Seiten wie im Original.
- **Tempo des Live-Spiels:** Eine Spielminute dauert auf allen acht Stufen der Spielgeschwindigkeit und im Schnelldurchlauf so lange wie im
  Original, rund 0,2 Sekunden länger als bisher. Bei voller Geschwindigkeit war ein Spiel vorher nach einer Sekunde vorbei. Die Spieluhr
  springt wie im Original erst am Ende der Minute weiter.
- **Anzeigetafel im Live-Spiel:** Der Spielstand verrät ein Tor nicht mehr vor der Meldung: Er wechselt wie im Original erst nach „TOR!“, mit Torszenen nach
  der Szene. Auch Chancen, Strafen und die Balken für Einsatz und Angriff wechseln erst mit der nächsten Tafel; ein Klick wirkt weiter sofort.
- **Dauer-Eisfeld:** Nach einer Torszene bleibt das Eis wie im Original stehen und der Spielstand wechselt im stehenden Bild; bisher wurde es kurz schwarz.
  Im Penaltyschießen mit Torszenen gilt das nach jedem Schuss.
- **Preise, Zufall und Termine wie im Original:** Kommt ein Spieler neu auf den Transfermarkt, zählen für Preis und Gehalt seine
  Spiele und Strafen beim alten Verein nicht mehr. Play-offs und Aufstiegsrunden eines Tages laufen gleichzeitig statt
  nacheinander. Auch die Ernennung des Bundestrainers und die freien Nationalspieler beim Spielstart folgen dem Original.
- **Managernamen** dürfen bis zu 19 Zeichen lang sein (bisher 16), soweit sie in das Feld passen.
- Finanzen, Stadion, Werbung, Nachrichtenleiste, Spielvorbereitung und Laden/Sichern in vielen Einzelheiten an das Original
  angeglichen.

### Behoben

- **Training:** Bei Level 5 löschte das Spiel den eigenen Trainingsplan an jedem Trainingstag; jetzt bleibt er.
- **Laden/Sichern:** Kam eine Datei dazu oder verschwand eine, während „Der kleine Mogelguru“ offen war, konnte danach ein einzelner
  Klick die falsche Datei auslösen. Jetzt wählt er sie nur aus.
- Sehr kurze Klicks und Tastendrücke gingen teils verloren.
- **Schnelles Ziehen mit der Maus:** Im Training werden alle überstrichenen Einheiten gesetzt, auch bei schneller Bewegung. Der Regler am Kursverlauf in den
  Finanzen steht danach dort, wo die Taste losgelassen wurde. Im Original muss jede Einheit einzeln angeklickt werden, und der Regler bleibt zurück.
- **DEB-Pokal:** Ein nicht nötiges drittes Endspiel steht nach dem Laden eines Spielstands des Originals nicht mehr als „0: 0“ in der Übersicht.
- **Reporter:** Bei einem Ereignis ohne Spielernamen stand die Zeile nach dem Blinken noch einmal klein im Kasten.
- **Meldungen:** „Ihr Angebot wurde angenommen !“ und die eigenen Meldungen des Remakes in Laden/Sichern schließen auch mit Enter und Esc.
- **Knöpfe:** Wer sehr schnell vom gedrückten Knopf herunter- und wieder zurückzieht, bricht jetzt auch ab; vorher konnte etwa
  „Mach schon!“ beim Löschen trotzdem wirken. Das gilt auch kurz nach einem Bildschirmwechsel, bevor das neue Bild steht. Die rechte Maustaste
  stört einen gleichzeitigen Linksklick nicht mehr und wirkt auch unmittelbar nach dem Wegziehen.
- **Unvollständige Originaldateien:** Ein Ordner, in dem Dateien der DOS-Version fehlen oder beschädigt sind, führte zum Absturz, auch bei
  jedem weiteren Start. Jetzt prüft das Spiel den Ordner vorher, nennt die fehlenden Dateien und lässt einen anderen wählen.
- **Talent:** Die Rückfrage zur Talentsuche nennt den eigenen Managernamen statt immer „LetsShow“.
- Der Ordnerdialog beim ersten Start steht über dem Spielfenster statt abseits.
  Verdeckt ihn unter Windows ein Klick ins Spielfenster, holt der Klick ihn wieder nach vorn.
- **Anleitung im Paket:** `INSTALLATION.txt` beschreibt jetzt Ordnerwahl, Tasten und die Ablage der Spielstände und Bestenlisten; die Startmeldung
  verweist auf diese Datei.
- Meldungen zu Dateien, die sich nicht laden lassen, zeigen keine „?“ mehr statt Anführungszeichen und Gedankenstrichen.
- Im F12-Fenster fügt Strg+V ein; die Beschriftung sagt, dass der Bericht auf dem Rechner bleibt.

### Behobene Fehler des Originals

Diese Fehler des DOS-Spiels baut das Remake nicht nach, die Punkte Torhüterwert, Stadion, DEB-Pokal und Ligatabelle schon in 0.91:

- **Torhüterwert:** Im Original steigen Wert, Preis und Gehalt eines Torhüters mit jedem Gegentor. Im Remake zählen
  Gegentore nicht, wie schon in 0.91.
- **Taktik:** Wer bei „AUTOM.“ einen Blockreiter ansieht, spielt nicht mehr ungewollt mit den eigenen Werten (meist ohne
  Einsatz). Eingaben bei Minuten, Einsatz, Angriff und „2 Reihen“ überschreiben keine anderen eigenen Werte.
- **Stadion:** Mit Schulden gibt es keinen Ausbau auf unbegrenzten Kredit.
- **DEB-Pokal:** Das entscheidende dritte Endspiel bleibt in der Übersicht sichtbar.
- **Ligatabelle:** Das Gesicht in „Heim“ und „Auswärts“ zeigt die Tendenz der jeweiligen Ansicht.
- **Vertragsfenster:** Ein durch Wegziehen abgebrochener Knopf wählt kein Feld an.
- **„Nur Weltkugel“:** Der Rechtsklick in der Spielvorbereitung leert die angeklickte Zeile, nicht die erste.

## [0.91]

Zweite Testversion (Vorabversion) auf dem Weg zu v1.0. Änderungen seit 0.9.

**Spielstände:** Spielstände aus 0.91 lassen sich in jeder späteren Version laden. **Spielstände aus 0.9 lädt 0.91 nicht.**
Das Paket gibt es nur noch für Windows; Linux dient nur der Entwicklung.

### Neu

- **Fehler melden mit F12** auf jedem Bildschirm: Das Spiel hält an, die Beschreibung wird samt Bild, Spielständen und letzten
  Eingaben im Ordner `Fehlerberichte` abgelegt. Nach einem Absturz entsteht der Bericht von selbst. Nichts wird verschickt.
- Fehlt der Spielordner, erscheint statt eines stummen Endes eine Meldung mit Ordnerwahl; die Wahl wird gemerkt.
- Laden/Sichern: Laufwerksknöpfe A: bis G:, Verzeichniswechsel mit „.“ und „..“, editierbare Verzeichniszeile; ein ungültiges
  Verzeichnis führt zu einer Meldung. Auch DOS-Spielstände (`*.HOK`) lassen sich löschen.
- Ligatabellen nach dem Spieltag (Schalter „Tabelle“), WM-Tabellen nach jedem Gruppentermin, Option „Scrolling“ je Manager.
- Rollende Regler in der Spielvorbereitung, Animation beim Aufdecken der DEB-Pokal-Auslosung, im Saisonende-Fenster Symbole für
  die Teilnahme am nächsten Europapokal und für das Laufbahnende.

### Geändert

- **Zufall wie im Original:** Spielverlauf, Transfers, Saisonwechsel und Wettbewerbe würfeln in derselben Weise und Reihenfolge wie
  das DOS-Spiel. Geladene DOS-Spielstände laufen dadurch weitgehend wie dort weiter.
- Geld wird wie im Original in Dritteln einer Mark gerechnet.
- **Spiel und Live-Spiel:** Tore und Vorlagen werden auch ohne Zusehen vergeben, die Versicherung zahlt auch bei Verletzungen im Spiel,
  Torhüterstatistik, leeres Tor und Strafen folgen dem Original. Verletzt sich im Live-Spiel ein eigener Spieler, öffnet sich
  die Aufstellung; im Spiel lassen sich nur vorher eingesetzte Spieler aufstellen, „automatisch aufstellen“ ist dort aus.
- **Verträge und Transfers:** In der Verhandlung behält ein leeres Feld den bisherigen Wert, ein so unveränderter Vertrag wird immer
  angenommen; angebotene Verlängerungen sind nicht nachverhandelbar, eine gescheiterte Verhandlung nach einem Kauf vom
  Computermarkt sperrt den Spieler, „Schon 29 Mann“ kommt erst nach der Annahme, Versicherungen sind nach Monatsende wieder
  kündbar.
- **Saison und Wettbewerbe:** Europapokal auch im Modus „nur Fahne“; Meister erst am fünften Endspieltermin; mit Vereinssaison und
  WM ist nach dem ersten WM-Tag nur noch der Bundestrainer am Zug; Punkte der Bestenliste für den Europapokal, Pokalprämie vor
  der Schuldenprüfung und freie Spieler beim Spielstart wie im Original.
- **Bandenwerbung:** Vertrag schon beim Zeigen, Angebot beim Klicken, Sortierung der Banden und Klickflächen wie im Original.
- **Bedienung:** viele Klickflächen und Tasten an das Original angeglichen (Transferliste, Aufstellung, Finanzen). In der
  Spielvorbereitung entfernt ein Rechtsklick auf Kopf oder Wappen den Manager, nicht mehr auf den Namen; jeder Kopf nur einmal.
- **Darstellung:** Infoleiste, Listen, Tabellen, Knöpfe, Farben und viele Einzelheiten pixelgenauer.
- Bis zu 40 Nachrichten statt 24 (beim Export für das DOS-Spiel bleiben es 24); Nachrichten tragen das Datum wie im Original.

### Behoben

- Absturz bei „Minuten-Vorgabe“, wenn die vierte Reihe während ihres Einsatzes wegfiel (auch ein Fehler des Originals).
- Statistik-Kacheln „Totale“, „Früher“ und „Verein“ öffneten die falschen Bildschirme.
- Laden von DOS-Spielständen: Tabellen, Statistiken, Taktikwerte, Nachrichten, offene Angebote, 30. Kaderplatz, Teamwerte
  Deutschlands, Zuschauerzahlen und eingesetzte Verteidiger werden richtig übernommen; das Spiel endet nach
  der eingestellten Spieldauer.
- Saisonende: Torhüter- und Torschützenprämie konnte bei mehreren Managern durch die Jugendaufnahme verloren gehen.
- WM-Kader: Ausländer, Werte der Kandidaten und Länderspiele stimmen.
- Die Meldung zur Ablösesumme am Saisonende hängt nicht mehr an der Spracheinstellung des Rechners.
- Laden/Sichern stürzt nicht mehr ab, wenn ein Datei- oder Ordnername Emojis enthält; sie erscheinen als „?“.
- Laden: Ist der ausgewählte Spielstand inzwischen verschwunden, kommt eine Meldung, statt dass der gleichnamige DOS-Spielstand lädt.

### Fehler des Originals behoben

Eindeutige Fehler des DOS-Spiels werden nicht nachgebaut; dazu einige bewusste Abweichungen:

- Wer beim Start den Meister oder EV Landshut wählt, behält Titel, Europapokalplatz bzw. Pokaltitel.
- Der Reihenwechsel nach Energie berücksichtigt alle besetzten Reihen.
- Die Grenze von 29 Spielern gilt bei Kauf, Leihe und Rücknahme vom Markt; am Saisonende kann ein Rückkehrer der 30. sein.
- Beim Listenwechsel des Transfermarkts werden nicht versehentlich mehr Spieler ausgetauscht als vorgesehen.
- Kehrt ein Spieler vom Markt oder aus einer Leihe zum zweiten, dritten oder vierten Manager zurück, werden Leih- und
  Vertragsvermerk bei ihm gelöscht, nicht bei einem Spieler des ersten Managers.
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
- Bekannter Fehler beim Vollbild (F11): Beim Zurückschalten ins Fenster bleibt Windows manchmal auf der niedrigen Auflösung
  1024 × 768. Nochmals F11 oder das Beenden des Spiels stellt die gewohnte Auflösung wieder her.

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
