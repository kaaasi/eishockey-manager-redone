# DOSBox-Pflichtprobe automatisieren – Prototyp (Runde 30, Spur `dosbox-probe`, P9 Teil 1)

Stand 07.12.2026, lokale Claude-Code-Session (Opus 5.5) auf JK-NUC6CAY, Windows 11 Pro. Frage aus
[arbeitspakete.md](../arbeitspakete.md): Kann eine lokale Session die Pflichtprobe (Laden einer `*.HOK`, Datum, Konto) per Skript
ohne Klicken durchführen? **Antwort: ja.** Skript und Anleitung: [tools/dosbox/](../../tools/dosbox/README.md). Bilder liegen nur
lokal (Regel 2.1), Ablage im Referenz-Repo durch Nutzer oder Leitstelle.

## Ergebnis der Probe mit `EXPORT44.HOK`

| Lauf | Aufruf | Ergebnis | Laufzeit |
|---|---|---|---|
| 1 | Uhr des Rechners | Hauptmenü, Bild 320 × 240 | 54,6 s (langsame Mausschritte, danach beschleunigt) |
| 2, 3 | Uhr des Rechners | Hauptmenü | je 31,0 s |
| 4 | `-DosDate 09/10/1993 -DosTime 08:00:00` | Handbuchfrage beim Start, Skript bricht ab (damals noch ohne Neustart vor dem Titel) | 43,4 s |
| 5 | wie 4, `-MaxAttempts 3` | dreimal dieselbe Handbuchfrage → gescheitert (erwartet, s. u.) | 13,7 s |
| 6 | `-DosTime 08:00:20` | Handbuchfrage | 4,8 s |
| 7–10 | `-DosTime 08:00:10` (viermal) | Hauptmenü | 30,8–31,2 s (Wanduhr mit PowerShell-Start 33,5–33,9 s) |

Bild des Hauptmenüs (gelesen am Bildschirmfoto): **„Montag, 16. April 1994“, „Joerg“, „KÖLNER EC“, „Saisonende“, Konto
18.027.183 DM** – wie die Handprobe des Nutzers vom 01.12.2026 (`export44_1`, Referenz-Repo `original/spielstaende/README.md`).
Die Bilder der Läufe 2, 3 und 7–10 sind bytegleich (SHA-256 `0e75a884…6e37`).

Laufbeleg (Lauf 7, `protokoll.txt` unverändert bis auf gekürzte Pfade; Wanduhr 33,9 s, Rückgabe 0):

```
> powershell -NoProfile -ExecutionPolicy Bypass -File tools\dosbox\pflichtprobe.ps1 `
    -SaveGame C:\Github-Repos\eishockey-manager-referenz\original\spielstaende\EXPORT44.HOK -DosDate 09/10/1993 -DosTime 08:00:10
   0,0 s  Spielstand …\original\spielstaende\EXPORT44.HOK, Spielordner …\original\gamedata, DOSBox …\DOSBox Staging\dosbox.exe
   0,9 s  Lauf 1: DOSBox starten
   4,8 s  Titelbild
   9,6 s  Spielvorbereitung
  14,0 s  Laden-Dialog
  20,5 s  Spielstand in Spalte 0, Zeile 2
  26,0 s  Hauptmenü
  31,1 s  Bildschirmfoto: …\export44_hauptmenue.png
  31,2 s  Fertig in 31,2 s
```

## Was ging

- **DOSBox Staging 0.83.1** (Installation per `winget` nach Rückfrage, Nutzer 07.12.2026) startet `EM.EXE` mit eigener
  Konfiguration (`--noprimaryconf --nolocalconf`), Autoexec bindet `C:` = Kopie des Spielordners und `D:` = Spielstand-Ordner
  ein. Je Lauf neuer Start, Ende per Prozessabbruch (es wird nichts gesichert).
- **Bildschirmfoto:** `Strg+F5` mit `default_image_capture_formats = raw` liefert das Spielbild 320 × 240 als PNG
  (ohne Skalierung, ohne Fensterrahmen) – direkt vergleichbar mit Remake-Bildern.
- **Bildschirme erkennen** ohne feste Wartezeiten: wenige Farbpunkte je Bildschirm (Titel, Handbuchfrage, Spielvorbereitung,
  Laden, Hauptmenü) aus dem Fensterbild (`PrintWindow`, funktioniert auch bei überdecktem Fenster).
- **Maus:** gefangen (`mouse_capture = onstart`, Rohdaten), relative `SendInput`-Bewegungen. Das Original liest Mickeys; ein
  Schritt in die Ecke oben links klemmt den Zeiger auf (0|0), danach trifft eine Bewegung mit geeichtem Maßstab
  (2 Zähler je Pixel, bei jedem Lauf gleich) das Ziel pixelgenau.
- **Spielstand wählen:** Laufwerk `D:` enthält nur den Spielstand; das Skript sucht die gelbe Zeile der Liste und klickt sie
  zweimal (erster Klick übernimmt den Namen, zweiter lädt).
- **`emtool hok dump` unter Windows:** `dotnet run --project src/EishockeyManager.Tools -- hok dump <datei>` läuft (Build 102 s
  beim ersten Mal, Dump 12,9 s mit `dotnet run --no-build`); Ausgabe für EXPORT44: Kennung KRON_0.99, beide Prüfsummen gültig,
  Datum 15.04.1994, Spielstand-ID −16066. Damit lassen sich vom Original geschriebene Stände im selben Ablauf prüfen.

## Was nicht ging bzw. Grenzen

- **AUTOTYPE (gewählt vom Nutzer vor der Probe) wird nicht gebraucht:** Titel, Spielvorbereitung und Laden-Dialog reagieren nur
  auf die Maus (der Dialog liest laut Remake-Analyse nur Mausereignisse, em.exe 0x38:0x878), und das Bildschirmfoto ist eine
  Taste von DOSBox selbst, die AUTOTYPE nicht senden kann. Deshalb PowerShell mit `SendInput` für Maus und `Strg+F5`;
  keine weitere Software (kein AutoHotkey).
- **Fokus:** `SendInput` geht an das Fenster im Vordergrund. Während eines Laufs (~31 s) dürfen Maus und Tastatur nicht benutzt
  werden; verliert DOSBox den Fokus, bricht das Skript mit Meldung ab. Ein unbeaufsichtigter Lauf braucht eine angemeldete,
  nicht gesperrte Windows-Sitzung.
- **Absolute Maus („seamless“) ist unbrauchbar:** Mit `mouse_capture = seamless` folgt der Zeiger des Originals dem Host-Zeiger
  nur ungefähr und driftet (das Original rechnet relativ); Klicks landen daneben. Erst die gefangene Maus mit Eckpunkt ist
  zuverlässig.
- **Handbuchfrage:** erscheint beim Programmstart (vor oder nach dem Titelbild) zu 1/3 (`docs/reverse-engineering.md`,
  „Kopierschutz“). Das Skript beantwortet sie nicht, sondern startet DOSBox neu (`-MaxAttempts`). Eine Antwort per Skript wäre
  möglich (Tabelle Seite/Zeile/Wort → Wort ist bekannt), bräuchte aber Ziffernerkennung im Bild; mit fester Uhrzeit (unten) ist sie
  überflüssig. Gegenprobe am Handbuch (Scan vom Nutzer, 07.12.2026, nur lokal): Seite 10 Zeile 9 Wort 4 = „Regel“, Zeile 12 Wort 7 =
  „Bereiche“ – wie Einträge 2 und 15 der Tabelle; Überschriften zählen als Zeilen.
- **Erster Versuch über das Notizbuch scheiterte** – siehe Befund unten.
- Die Erkennungspunkte und Klickziele sind an DOSBox Staging 0.83.1 mit Standardfenster gemessen (4:3, eingepasst). Andere
  Shader oder Seitenverhältnisse können die Farbpunkte verschieben (Toleranz ±16 je Kanal).

## DOS-Uhrzeit beim Start (für P1, Runde 31)

- `date MM/TT/JJJJ` und `time hh:mm:ss` im Autoexec setzen die DOS-Uhr; `date`/`time` zeigen danach den gesetzten Wert
  (Probe: „Fri 09/10/1993“, „7:59:59.91am“ – die Uhr läuft über BIOS-Takte und rundet).
- **Der Zufall des Originals hängt an dieser Uhr:** Mit 08:00:00 kam in vier Starts jedes Mal dieselbe Handbuchfrage („SEITE: 10 –
  ZEILE: 9 – WORT: 4“) mit denselben acht Wörtern in derselben Reihenfolge; mit 08:00:10 kam in fünf Starts keine Frage, mit 08:00:20
  wieder eine. Ohne feste Uhr wechseln Frage und Wörter. Das spricht dafür, dass `EM.EXE` den Zufall aus der DOS-Uhrzeit startet
  und der Lauf bis zur ersten Eingabe deterministisch ist ([APPROX] Schluss aus dem Verhalten, nicht aus dem Disassembly; die
  Fundstelle des Startwerts klärt P1).
- **Folge:** DOSBox Staging reicht; ein Wechsel ist nicht nötig. Für differentielle Läufe (P2) Uhrzeit und Datum je Lauf festlegen;
  ob der Zufall auch nach Eingaben gleich bleibt, hängt vom Zeitpunkt der Eingaben in emulierter Zeit ab (eigene Probe in Runde 31).

## Befund (P3, Remake): Laden in der Spielvorbereitung

Im Original öffnet in der Spielvorbereitung der **Klick aufs Logo oben** („EISHOCKEY MANAGER“) den Dialog „Laden“ (Hinweis Nutzer
07.12.2026, in der Probe bestätigt; Handbuch S. 10 „Kopfzeile“: über die Kopfzeile direkt die Funktion LADEN, rechte Maustaste
zurück ins Vormenü). Ein Klick aufs **Notizbuch** unten bleibt ohne Wirkung (zweimal geprüft, auch mit geeichter
Maus: Bildschirm bleibt „Spielvorbereitung“). Das Remake macht es umgekehrt (`SetupScreen.LoadButton`, Doku
`docs/anforderungen/bildschirme.md` „Notizbuch = Spielstand laden“). Kein P0/P1; nach den Regeln der Runde als P3-Issue an den
letzten Lauf der Runde. Offen: welche Wirkung das Notizbuch im Original hat (evtl. erst mit Manager oder mit Rechtsklick) –
Klickfläche aus dem Disassembly klären.

## Vorschlag für den Ausbau (P9, ab Runde 31)

1. **Feste Uhrzeit als Standard** (`-DosDate`/`-DosTime`), bei Handbuchfrage automatisch die nächste Uhrzeit (+10 s) statt Neustart
   mit gleicher Uhr; die gefundene Uhrzeit im Protokoll festhalten.
2. **Schrittliste statt fester Abfolge:** Ablauf als Datei (Klick x y, Taste, Warten auf Bildschirm, Bildschirmfoto), damit
   Pflichtproben aus `docs/vorlagen/dosbox-aufnahme.md` (Spieltag weiter, Sichern als FILEnn) ohne Codeänderung laufen.
3. **Sichern und prüfen:** Dialog „Sichern“ mit Namenseingabe (Tasten per `SendInput`), danach `emtool hok dump` auf die
   geschriebene Datei; Ergebnis als Text neben dem Bild.
4. **Bildvergleich:** Bildschirmfoto des Originals gegen das Remake-Bildschirmfoto desselben Stands (`emtool screens`), Abweichung
   als Pixelzahl.
5. **Ablage:** Bilder und Spielstände weiterhin nur lokal bzw. per Daten-PR im Referenz-Repo (Leitstelle oder Nutzer).

## Laufbedingungen

DOSBox Staging 0.83.1 (`winget DOSBoxStaging.DOSBoxStaging`), Fenster 4:3 mit Standardgröße, 3000 Zyklen/ms (Standard), Windows
PowerShell 5.1, .NET SDK 10.0.404 (für `emtool`). Originaldaten aus `eishockey-manager-referenz` `original/gamedata` (main
`fede6d8e`), Spielstand `original/spielstaende/EXPORT44.HOK`.
