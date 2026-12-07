# DOSBox-Pflichtprobe per Skript (Prototyp, Runde 30, Spur `dosbox-probe`)

Lädt einen Original-Spielstand `*.HOK` in `EM.EXE` (DOSBox Staging) und legt ein Bildschirmfoto des Hauptmenüs ab – ohne
Klicken von Hand. Bericht mit Laufzeiten und Grenzen: [docs/analyse/dosbox-probe.md](../../docs/analyse/dosbox-probe.md).

## Voraussetzungen

- Windows 10/11 mit Windows PowerShell 5.1 (vorinstalliert).
- **DOSBox Staging** (erprobt 0.83.1): `winget install DOSBoxStaging.DOSBoxStaging` (Benutzerinstallation nach
  `%LOCALAPPDATA%\Programs\DOSBox Staging`; anderer Ort: Parameter `-DosBox`).
- Originaldaten: Spielordner mit `em.exe`, `kb\`, `tore\`, `high\`, `infofile` (Standard:
  `C:\Github-Repos\eishockey-manager-referenz\original\gamedata`, sonst `-GameData`). Das Skript kopiert ihn je Lauf, der
  Ordner selbst bleibt unverändert.
- Spielstand mit DOS-Namen 8.3 (z. B. `EXPORT44.HOK`).
- **Während des Laufs Maus und Tastatur nicht anfassen** und kein Fenster in den Vordergrund holen: Das Skript spielt Maus
  und Tasten per `SendInput` ein, das DOSBox-Fenster muss vorn bleiben (verliert es den Fokus, bricht der Lauf mit Meldung ab).

## Aufruf

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools\dosbox\pflichtprobe.ps1 -SaveGame C:\Github-Repos\eishockey-manager-referenz\original\spielstaende\EXPORT44.HOK
```

Optionen:

| Parameter | Bedeutung |
|---|---|
| `-OutDir` | Ergebnisordner (Standard `%LOCALAPPDATA%\em-dosbox\<Zeitstempel>`) |
| `-DosDate MM/TT/JJJJ`, `-DosTime hh:mm:ss` | DOS-Datum und -Uhrzeit beim Start festlegen (sonst Uhr des Rechners). Gleiche Uhrzeit → gleicher Zufallsstart des Originals (Bericht). |
| `-MaxAttempts` | Neustarts bei Handbuchfrage (Standard 5) |
| `-GameData`, `-DosBox` | Pfade, falls abweichend |

Rückgabe 0 = Bildschirmfoto liegt vor, 1 = gescheitert (Grund im Protokoll, Fensterbild `fehler_lauf<n>.png`).

## Ablauf

1. Je Lauf neuer Ordner `lauf<n>`: `C\` = Kopie des Spielordners, `D\` = nur der Spielstand, `em.conf` (DOSBox-Konfiguration
   mit Autoexec: optional `date`/`time`, `mount c`, `mount d`, `em.exe`, `exit`), `bilder\` (Aufnahmen von DOSBox).
2. DOSBox starten (`--noprimaryconf --nolocalconf`, eigene Einstellungen bleiben unberührt), Maus gefangen (`mouse_capture =
   onstart`, Rohdaten).
3. Titelbild anklicken. Erscheint die Handbuchfrage (beim Programmstart zu 1/3), DOSBox beenden und neu starten.
4. Spielvorbereitung: Maus eichen, Klick aufs Logo oben → Dialog „Laden“, Knopf `D:`, Spielstand (gelbe Zeile) zweimal anklicken.
5. Hauptmenü erkannt → Zeiger in die Ecke, `Strg+F5` (DOSBox-Bildschirmfoto, roh 320 × 240) → DOSBox beenden.

Bildschirme erkennt `EmDosBox.psm1` an wenigen Farbpunkten des Fensterbilds; die Maus wird relativ bewegt (das Original liest
Mickeys, absolute Sprünge kommen verschoben an): erst in die Ecke oben links, dann mit geeichtem Maßstab ans Ziel.

## Ergebnis

Im Ergebnisordner:

- `<spielstand>_hauptmenue.png` – DOSBox-Bildschirmfoto 320 × 240 des Hauptmenüs (Datum, Manager, Konto),
- `fenster_hauptmenue.png` – Fensterbild zum Vergleich,
- `protokoll.txt` – Schritte mit Zeit seit Start,
- `handbuchfrage_lauf<n>.png` bzw. `fehler_lauf<n>.png` – nur bei Neustart bzw. Fehler,
- `lauf<n>\` – Arbeitsordner (Kopie der Originaldaten; kann gelöscht werden).

**Alle Bilder und Kopien enthalten Originalinhalt:** nie ins Code-Repo (Regel 2.1). Bilder gehen nur über die Leitstelle oder den
Nutzer per PR ins Referenz-Repo (`original/spielstaende/bilder/`).

Spielstand vorab prüfen (unter Windows erprobt):

```powershell
dotnet run --project src/EishockeyManager.Tools -- hok dump C:\Github-Repos\eishockey-manager-referenz\original\spielstaende\EXPORT44.HOK
```
