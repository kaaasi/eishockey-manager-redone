# Eishockey Manager Redone

Portierung des **Eishockey Managers** (Software 2000; Amiga 1991, DOS 1993) nach C#/.NET,
mit dem Ziel, das Spiel originalgetreu nachzubauen und anschließend um neue Funktionen zu erweitern.

> **Wichtig:** Dieses Repository enthält **keine** Dateien des Originalspiels.
> Grafiken, Sounds und Daten werden zur Laufzeit aus einer eigenen Kopie des Spiels gelesen.

## Projektstruktur

| Ordner | Inhalt |
|---|---|
| `src/EishockeyManager.Desktop` | **Das Spiel** (MonoGame-Fenster) |
| `src/EishockeyManager.UI` | Bildschirme des Spiels – zeichnen in einen 320×240-Palettenpuffer, ohne Fensterabhängigkeit |
| `src/EishockeyManager.Basics` | Grundlagen des Kerns: Zufall, Aufzählungen, kleine Datentypen |
| `src/EishockeyManager.Core` | Spielzustand und Regeln (Vereine, Manager, Spielplan, …) |
| `src/EishockeyManager.Session` | Spielstände (Speichern, Laden), Sitzung und Aktionen der Oberfläche |
| `src/EishockeyManager.Formats` | Lesen/Schreiben der Originalformate (Grafiken, Paletten, Datenbank, Fonts, …) |
| `src/EishockeyManager.Tools` | `emtool` – Untersuchen, Exportieren, Bildschirme als PNG |
| `src/EishockeyManager.Viewer` | Grafik-Betrachter (MonoGame) |
| `tests/` | Unit-Tests (arbeiten nur mit synthetischen Daten) |
| `docs/` | Bestandsaufnahme, Dateiformate, Anforderungen, Reverse Engineering, Referenzvideos |

## Installation

Das fertige Paket (Windows x64, ohne .NET-Installation) steht unter
[Releases](https://github.com/kaaasi/eishockey-manager-redone/releases); Änderungen: [CHANGELOG.md](CHANGELOG.md).

1. Das `.zip`-Paket entpacken. Linux dient nur der Entwicklung (aus dem Quelltext starten, siehe „Starten“).
2. Starten: `EishockeyManager.exe`.
3. **Originaldateien:** Die Pakete enthalten **keine** Dateien des Originalspiels. Beim ersten Start fragt das Spiel nach dem Ordner einer
   eigenen Kopie der DOS-Version (mit `em.exe`, `kb` und `tore`) und merkt ihn sich. Ohne Nachfrage geht es mit einem Ordner `gamedata`
   neben dem Programm.
4. Tasten: F11 = Vollbild, F8 = Ton aus/an, F12 = Fehler melden,
   Esc/rechte Maustaste = zurück.

Aus dem Quelltext bauen: Abschnitte „Voraussetzungen“ und „Starten“ unten. Das Paket baut der Workflow
[`release.yml`](.github/workflows/release.yml) (Tag `v*` bzw. „Run workflow“).

**Fehler melden:** F12 hält das Spiel an und öffnet auf jedem Bildschirm ein Fenster für die Beschreibung (Strg+Enter = speichern, Strg+V = einfügen,
Esc = abbrechen). Der Bericht liegt danach als Ordner mit Bild, Spielständen und den letzten Eingaben unter `Fehlerberichte/` neben dem
Programm, ersatzweise im Benutzerprofil neben den Spielständen. Der Ordner heißt nach Zeit und Bildschirm, z. B.
`2026-12-25_120120_Spielvorbereitung`, nach einem Absturz `2026-12-25_120120_Absturz_Live-Spiel`. Es wird nichts verschickt. Berichte enthalten Originalgrafik und gehören
nicht in dieses Repository. Stürzt das Spiel ab, entsteht derselbe Bericht von selbst (Überschrift „Absturz“); eine Meldung nennt den Ordner.

## Voraussetzungen

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Eine eigene Kopie der DOS-Version des Spiels

## Originaldateien bereitstellen

Die bereitgestellte DOS-Version liegt im privaten Repository
[`kaaasi/eishockey-manager-referenz`](https://github.com/kaaasi/eishockey-manager-referenz):

- ZIP: `original/Eishockey-Manager_DOS_DE.zip`
- Entpackte Dateien: `original/gamedata/`

[Ablagestand und Anleitung zum Laden](docs/originaldateien.md) (Leserechte auf das private Repo erforderlich).

Den entpackten Inhalt in den Ordner `gamedata/` im Repo-Stamm kopieren oder dorthin verlinken, sodass
z. B. `gamedata/em.exe`, `gamedata/kb/0.vga` und `gamedata/tore/anzahl` existieren.
Der Ordner ist per `.gitignore` vom Einchecken ausgeschlossen.
Das Spiel sucht den Ordner in dieser Reihenfolge: Startargument, Umgebungsvariable `EM_GAMEDATA`, `gamedata` neben dem Programm
bzw. darüber, zuletzt der gemerkte Pfad (`%APPDATA%\EishockeyManagerRedone\spielordner.txt`, unter Linux `$XDG_CONFIG_HOME`);
Groß-/Kleinschreibung der DOS-Kopie (`EM.EXE`, `KB\`) ist egal. Ohne Ordner zeigt das Fenster eine Meldung mit Ordnerwahl
(oder Ordner auf das Fenster ziehen) und merkt die Wahl.

## Starten

```bash
# Das Spiel (F11 = Vollbild, F12 = Fehler melden, Esc/rechte Maustaste = zurück)
dotnet run --project src/EishockeyManager.Desktop

# Grafik-Betrachter (Pfeiltasten: Bild wechseln, 1–4: Zoom, P: Standardpalette, Esc: Ende)
dotnet run --project src/EishockeyManager.Viewer

# Übersicht, PNG-Export (Bilder, Halle, Figuren, Fonts) und Vereinsdatenbank
dotnet run --project src/EishockeyManager.Tools -- info
dotnet run --project src/EishockeyManager.Tools -- export gamedata export
dotnet run --project src/EishockeyManager.Tools -- vereine gamedata 56

# Testabläufe als PNG-Serie (für den Vergleich mit dem Original); ohne Namen: alle
dotnet run --project src/EishockeyManager.Tools -- screens gamedata screens setup spieltag tabellen
```

## Fahrplan

- [x] **v0.1 – Asset-Viewer:** Grafiken mit originalgetreuen Farben, Datenbank, Fonts, Halle, Figuren
- [x] **v0.2 – Rahmen:** Titel, Spielvorbereitung, Hauptmenü
- [x] **v0.3 – Manager & Mannschaft:** Finanzen, Werbung, Stadion, Jugend, Posteingang, Aufstellung, Taktik, Verträge, Transfer, Training (Formeln teils angenähert)
- [x] **v0.4 – Saison:** Spieltage, Tabellen, Play-Offs, Aufstiegsrunden, Auf-/Abstieg, Saisonende, Spielende, Stärken, DEB-Pokal, Europapokal, WM, Spielmodus „nur Weltkugel“, Pokaltabellen, Highscore, Paarungen Liga, Spielerstatistiken ✔ (Restpunkte: [restliste-v1.md](docs/analyse/restliste-v1.md))
- [x] **v0.5 – Laden/Sichern, Einstellungen, Sound und Musik**
- [x] **Meilenstein Live-Spiel (optional abschaltbar):** Anzeigetafel, Reporter, Torszenen – bewusst als letzter Schritt vor v1.0
- [x] **Release 0.9 – erste öffentliche Testversion (Vorabversion):** Kandidat für v1.0, Fehler aus der Nutzerprobe werden gesammelt
- [x] **Release 0.91 – zweite Testversion (Vorabversion):** Spielstände ab 0.91 laden in jeder späteren Version
- [ ] **Release 0.92 – dritte Testversion (Vorabversion):** Fehlersuche Runde 36, Vollbild ohne Umschalten der Auflösung
- [ ] **v1.0 – Parität:** verhält sich im Wesentlichen wie das Original ([CHANGELOG](CHANGELOG.md), [Abweichungen](docs/analyse/abweichungen-v1-stand-r29.md))
- [ ] **ab v1.0 – Unabhängig von Originaldateien zur Laufzeit:** eigene Grafiken, Fonts, Daten, Musik und Klänge, sodass
  das Remake ohne DOS-Kopie spielbar ist; die Originaldateien bleiben Beleg und Testgrundlage
  ([Anforderung](docs/anforderungen/zusatzfunktionen.md#6-unabhängigkeit-von-den-originaldateien-zur-laufzeit))
- [ ] **danach:** neue Funktionen nach [docs/anforderungen/zusatzfunktionen.md](docs/anforderungen/zusatzfunktionen.md)
  (moderne Grafik, weitere Sprachen, Cheatmenü, Netzwerk mit Dedicated Server, Ex-/Import)

Details zum aktuellen Analysestand: [docs/formate/dateiformate.md](docs/formate/dateiformate.md) ·
Parallele Arbeit in Paketen: [docs/arbeitspakete.md](docs/arbeitspakete.md) · Regeln für alle Agenten: [AGENTS.md](AGENTS.md)
(Claude Code zusätzlich: [CLAUDE.md](CLAUDE.md))
