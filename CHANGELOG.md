# Changelog

Format angelehnt an [Keep a Changelog](https://keepachangelog.com/de/). Ausführlicher Verlauf je Runde: [docs/archiv/](docs/archiv/).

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
