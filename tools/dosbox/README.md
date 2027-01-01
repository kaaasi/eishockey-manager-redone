# DOSBox-Abläufe im Original per Skript (Pflichtprobe und Belege)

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
- **Aus einem eigenen PowerShell-Fenster starten**, das der Nutzer selbst geöffnet hat. Aus einem Agenten (z. B. Claude Code,
  auch über dessen Terminal-Bereich) greift die Vordergrundsperre von Windows: DOSBox kommt nicht nach vorn, der Lauf bricht
  mit „Fokus verloren“ ab. Agenten geben den fertigen Befehl aus, der Nutzer startet ihn. Auf JK-OPTIPLEX (Runde 36) kam DOSBox auch aus
  Claude Code in der Desktop-App nach vorn: dort zuerst mit einem Tag ausprobieren.
- `Start-EmGame` startet `dosbox.exe` mit `--noconsole` (ohne Log-Konsole; sie läge sonst vorn oder würde als Spielfenster
  genommen) und nimmt als Spielfenster das sichtbare Fenster des Prozesses außer der Konsole, sobald es eine Client-Fläche hat
  und 0,5 s besteht. Der Debugger-Build (`-Mitschnitt`) behält die Konsole, dort läuft der Debugger.

## Aufruf

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools\dosbox\pflichtprobe.ps1 -SaveGame C:\Github-Repos\eishockey-manager-referenz\original\spielstaende\EXPORT44.HOK
```

Optionen:

| Parameter | Bedeutung |
|---|---|
| `-OutDir` | Ergebnisordner (Standard `%LOCALAPPDATA%\em-dosbox\<Zeitstempel>`) |
| `-DosDate MM/TT/JJJJ`, `-DosTime hh:mm:ss` | DOS-Datum und -Uhrzeit beim Start, Standard `09/10/1993 08:00:10` (leer: `-DosDate '' -DosTime ''` = Uhr des Rechners). Gleiche Uhrzeit → gleicher Zufallsstart des Originals (Bericht). Nur genau diese Muster; Datum, Uhrzeit und Pfade mit Anführungszeichen oder Zeilenumbruch lehnen die Skripte vor dem Start ab. |
| `-MaxAttempts` | Neustarts bei Handbuchfrage (Standard 5); jeder Neustart nimmt die DOS-Uhr 10 s später (gleiche Uhr ergäbe dieselbe Frage; über Mitternacht bricht das Skript ab, das Datum bliebe stehen) |
| `-GameData`, `-DosBox` | Pfade, falls abweichend |

Die DOS-Uhr des gelungenen Starts steht im Protokoll (`Startuhr: …`) und in `startuhr.txt` im Ergebnisordner. Vor jedem Klick und
jeder Taste prüfen die Skripte, dass DOSBox vorn ist; sonst Abbruch mit „Fokus verloren“.

**Datum nach dem Laden:** Das Hauptmenü zeigt das Datum des Spielstands (`hok dump`). Ausnahme: ein im Menü des
Markierungstags gesicherter Stand (Tagesindex DGROUP 0xA969 trägt die Markierung 0 oder 255, Prüfung Datei 0x54D5F–0x54D65, z. B. EXPORT44/FILE44 vom 15.04.1994) – dort
zählt das Original beim Laden einen Tag weiter (Datei 0x54D41 → Tageswechsel 0x55204, `Core/Originalstand/GameState.LoadQuirk.cs`), das
Hauptmenü zeigt den 16. April. Pflichtproben mit solchen Ständen erwarten also `hok dump` + 1 Tag.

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


## Abläufe nach dem Laden (`ablauf.ps1`)

Lädt den Spielstand wie die Pflichtprobe und spielt danach eine **Schrittliste** ab. Standard ist die feste DOS-Uhr
`09/10/1993 08:00:10` (gleicher Zufall des Originals in jedem Lauf; bei einer Handbuchfrage versucht das Skript die Uhr 10 s
später).

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools\dosbox\ablauf.ps1 -Ablauf statistik-kacheln -SaveGame C:\Github-Repos\eishockey-manager-referenz\original\spielstaende\FILE85.HOK
```

`-Ablauf` ist der Name einer Datei unter `tools/dosbox/ablaeufe/` (ohne `.txt`) oder ein Pfad. Weitere Parameter wie bei
`pflichtprobe.ps1` (`-OutDir`, `-DosDate`, `-DosTime`, `-MaxAttempts`, `-GameData`, `-DosBox`). Mit `-OhneLaden`
(ohne `-SaveGame`) bleibt das Skript in der Spielvorbereitung und lädt nichts.

Schritte (eine Zeile je Schritt, `#` leitet einen Kommentar ein, Koordinaten in Spielpixeln 320 × 240):

| Schritt | Wirkung |
|---|---|
| `klick X Y` / `rechts X Y` | linke bzw. rechte Maustaste an (X, Y) |
| `warte NAME [s]` | warten, bis der Bildschirm `NAME` erkannt ist (`Titel`, `Spielvorbereitung`, `Laden`, `Hauptmenue`, …) |
| `ruhe [s]` | warten, bis sich das Bild nicht mehr ändert |
| `pause MS` | feste Wartezeit |
| `taste HEX` | Taste per Scancode (z. B. `1C` = Eingabe) |
| `foto NAME` | DOSBox-Bildschirmfoto als `NAME.png` (Zeiger vorher aus dem Bild) |
| `seiten NAME MAX [links\|rechts] [X Y]` | Seitenfolge: ruhiges Bild fotografieren (`NAME_01.png` …), Klick (Standard rechts in die Mitte), bis das Hauptmenü erscheint oder `MAX` Seiten erreicht sind; eine Frage mit zwei Fragezeichen-Feldern (z. B. „DEB-Pokal-Auslosung live verfolgen?“) beantwortet sie mit dem rechten Knopf, der Verneinung („Kein Gedanke“, „Nein!“); bleibt die Frage 30 s stehen (mit `-Schreiber` verpasst das Spiel einen kurzen Klick), drückt sie bis zu zweimal länger; eine Vertragsverhandlung des Saisonwechsels (blaues Fenster mit Titelzeile, `Find-EmNegotiation`) nimmt sie mit „Mach ich!“ an (Klick wiederholt, solange das Bild 20 s gleich bleibt); nachgeklickt (bis zu zweimal, länger gedrückt) wird überall nur, wenn der Klick nachweislich verloren ging: Bild auf den Punkt gleich, Zufallszustand unverändert und Mauszeiger zu sehen; sonst wartet sie bis zu 120 s weiter (#1414); schreibt DOSBox kein Bildschirmfoto (Debugger-Build), nimmt sie das Fensterbild |
| `film NAME S` | Zwischenbildschirme ohne Eingabe (Tagesablauf, Spiele): Fensterbild bei jeder deutlichen Änderung, bis das Bild 4 s ruhig ist und der Mauszeiger zu sehen ist (ohne Zeiger rechnet das Spiel noch, z. B. am Beginn der Play-offs) oder `S` Sekunden vergangen sind; eicht danach die Maus neu |
| `zustand NAME` | Sitzungskennung DGROUP 0x2C4, rand 0x5984 und lrandom 0xE017 aus dem Speicher von DOSBox lesen (nur lesen, wie `srand-probe.ps1`), Zeile `NAME` in `zustand.txt` |
| `felder NAME ADR …` | Doppelwörter ab den DGROUP-Adressen `ADR` (hex, ohne `0x`) nur lesen wie `zustand`, Zeile `NAME` in `felder.txt` (je Adresse 4 Bytes in Speicherreihenfolge); ungültige, doppelte oder über FFFC liegende Adressen bricht das Skript vor dem Start ab |
| `sichern NAME` | im Hauptmenü „Laden/Sichern“ → Platz D → „Ach bitte!“, gesicherten Stand als `NAME.HOK` in den Ausgabeordner kopieren |
| `weiter` | Hot-Seat: Vereinslogo („Tag weiter“) des Managers am Zug klicken, bis es wirkt (Spiel rechnet, anderer Manager in der Infoleiste oder anderer Bildschirm als das Hauptmenü); verlorene Klicks bis zu viermal wiederholt |

Vorhandene Abläufe:

| Ablauf | Zweck |
|---|---|
| `statistik-kacheln` | Kachel „Statistiken“, dann die kleinen Kacheln 1–3 („Totale“, „Früher“, „Verein“) je mit Bildschirmfoto |
| `spieltag-tabelle` | Einstellungen: „Tabelle“ für alle drei Ligen an, „Tag weiter“, Seitenfolge nach dem Spieltag |
| `spieltag-ergebnisse-tabelle` | wie oben, zusätzlich „Ergebnisse“ für alle drei Ligen |
| `spieltag-tabelle-2liga` | nur „Tabelle“ der 2. Liga an |
| `spieltag-sichern` | „Tag weiter“, Tagesablauf, Seitenfolge, dann `sichern nach_spieltag` |
| `saisonwechsel-sichern` | Stand am Saisonende (Hot-Seat, Manager 0 am Zug): Saisonwechsel, Pokalfrage „Kein Gedanke“, `sichern nach_wechsel`; nur für Stände ohne Vertragsverhandlungen (Laufzeiten ≥ 2) |
| `pixel-manager`, `pixel-mannschaft`, `pixel-statistiken`, `pixel-tabellen`, `pixel-paarungen`, `pixel-staerken`, `pixel-gemischtes` | Pixelabgleich (FILE85): je große Kachel alle kleinen Kacheln, jede Seite ein Foto, zurück per Rechtsklick (Bildmitte; „Mannschaft“ unter der Liste bei 120 \| 232, „Neuer“ über „Los jetzt!“); `pixel-manager` fotografiert zuerst das Hauptmenü, `pixel-gemischtes` zuletzt die Frage von „und tschüß…“. Gegenstück im Remake: Szenario `pixel-file85`, Vergleich `tools/pixelvergleich.py`, Bericht `docs/analyse/dosbox-pixel.md` |
| `tag-sichern` | „Tag weiter“, Tagesablauf, Seiten, `sichern tag`: ein Tag von `tage-sichern.ps1` (Stände mit einem Manager) |
| `tag-saison`, `tag-saison-2m` | wie `tag-sichern`, `tag-sichern-2m`, dazu `zustand geladen` und `zustand tag`; für lange Verläufe mit `tage-sichern.ps1 -Soll` |
| `neues-spiel-2m` | mit `-OhneLaden -SaveGame <Platzhalter>.HOK`: neues Spiel mit zwei Managern anlegen und als `neu.HOK` sichern (Startstand `FILE94.HOK`) |
| `tag-zustand` | wie `tag-sichern`, aber statt zu sichern `zustand geladen` vor und `zustand tag` nach dem Tag (Gegenstück zum Zustand des Remakes in `verlauf-remake.ps1`) |
| `tag-sichern-2m`, `tag-zustand-2m`, `tag-mitschnitt-2m` | wie `tag-sichern`, `tag-zustand`, `tag-mitschnitt` für Hot-Seat mit zwei Managern (Manager 0 am Zug, z. B. FILE84): zweimal `weiter`, Vertragsverhandlungen des Saisonwechsels mit „Mach ich!“ |
| `weltkugel-felder`, `weltkugel-mitschnitt`, `weltkugel-auto` | Modus 1 ab der zweiten Saison (`file80-weltkugel/TAG07`): Felder nach dem Laden und nach zwei „Tag weiter“; Mitschnitt eines Tags mit Speicher-Haltepunkten `ablaeufe/weltkugel-schreiber.txt` (`-Mitschnitt -Schreiber … -SchreiberMitHalt`); WM-Kader „auto“, dann „Tag weiter“. Bericht `docs/analyse/dosbox-verlauf.md`, Abschnitt „Modus 1 ab der zweiten Saison“ |
| `weltkugel-auto-mitschnitt` | wie `weltkugel-auto`, dazu Zustände nach dem Laden, nach „auto“ und nach dem Tag (`-Mitschnitt`); Stand bytegleich `AUTO08.HOK` |
| `laden-zustand` | nur laden, `zustand geladen` im ersten Hauptmenü; mit `-Mitschnitt` alle Züge bis dorthin |
| `pixel-saisonende` | Saisonende-Fenster aus A706 (wie `saisonwechsel-sichern` bis zur Pokalfrage, ohne Sichern), feste Schritte mit 2,5 s Pause nach jedem Rechtsklick |

Die Spieltagsabläufe klicken das Vereinslogo **einmal**: Sie sind für Stände gedacht, in denen danach der Tag läuft (z. B.
FILE85, Manager 1 am Zug, Manager 0 schon fertig). Bei Hot-Seat-Ständen, in denen noch ein Manager abgeben muss, vor `film`
ein weiteres `klick 294 53` und `warte Hauptmenue` einfügen.

Ein Rechtsklick in die Ecke unten rechts verlässt nicht jeden Bildschirm (im Stadion schaltet er die Anzeige um), einer auf
eine Spielerzeile nicht die Aufstellung; zwischen zwei Fenstern steht manchmal kurz ein leerer Hintergrund still, ein
Rechtsklick darin schließt das nächste Fenster ungesehen (dann `pause` vor `ruhe`).

Nach Spielen und Zwischenbildschirmen geht der **erste Klick** im Hauptmenü oft verloren (Kachel oder Logo ohne Wirkung).
`sichern` wiederholt Kachel und Knopf deshalb bis zu fünfmal, bis der Dialog „Laden“ erkannt ist; eigene Abläufe klicken in
solchen Fällen doppelt oder prüfen mit `warte`.

Ergebnis im Ausgabeordner: Bilder der Schritte, `protokoll.txt`, `lauf<n>\` (Arbeitsordner). Klickziele des Hauptmenüs:
große Kacheln `x = 8 + 77 · (i mod 4)`, `y = 80 + 60 · (i div 4)`, 72 × 57; kleine Kacheln `x = 3 + 53 · i`, `y = 201`, 48 × 38;
Vereinslogo („Tag weiter“) (275 | 34), 38 × 38.

## Verlauf über N Tage (`tage-sichern.ps1`)

Lädt einen Stand mit fester DOS-Uhr, spielt einen Tag, sichert – und das N-mal. Weil das Original nach dem Sichern nicht
weiterspielen lässt, ist jeder Tag ein eigener DOSBox-Start (`ablauf.ps1 -Ablauf tag-sichern`) mit dem Stand des Vortags und
derselben DOS-Uhr; der Zufall des Originals startet also an jedem Tag gleich (Startwert aus der Uhr, Züge bis zum Laden).

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools\dosbox\tage-sichern.ps1 -Tage 7 -SaveGame C:\Github-Repos\eishockey-manager-referenz\original\spielstaende\FILE52.HOK -OutDir $env:LOCALAPPDATA\em-dosbox\verlauf-a
powershell -NoProfile -ExecutionPolicy Bypass -File tools\dosbox\tage-sichern.ps1 -Tage 7 -SaveGame C:\Github-Repos\eishockey-manager-referenz\original\spielstaende\FILE52.HOK -OutDir $env:LOCALAPPDATA\em-dosbox\verlauf-b -Vergleich $env:LOCALAPPDATA\em-dosbox\verlauf-a
```

Ergebnis: `TAG01.HOK` … `TAGnn.HOK`, `verlauf.txt` (Ausgangsstand, DOS-Uhr, je Tag Datei, SHA-256 und Startuhr), `tagNN\` mit
Protokoll und Bildern des Tages. `-Vergleich` (Ordner oder `verlauf.txt` eines früheren Laufs) prüft am Ende die Stände auf
Bytegleichheit (Rückgabe 1 bei Abweichung). Weitere Parameter wie `ablauf.ps1`; `-Ablauf` ersetzt den Tagesablauf (z. B. für
Hot-Seat-Stände, er muss mit `sichern tag` enden). Ein Tag dauert rund 1,5 min. Bericht: `docs/analyse/dosbox-verlauf.md`.

Für lange Verläufe:

| Parameter | Bedeutung |
|---|---|
| `-Soll RAND/LRANDOM` | erwarteter Zufallszustand nach dem Laden (`0xB7F391E9/3204375` bei der Standarduhr); weicht er ab, wird der Tag wiederholt, bis der Sollwert oder zweimal derselbe Wert kommt (Markierungstage laden mit eigenem Zustand). Braucht einen Ablauf mit `zustand geladen` |
| `-Versuche N` | Höchstzahl der Versuche je Tag (Standard 4), auch nach einem gescheiterten Lauf; Wiederholungen liegen in `tagNN_vK` |
| `-ErsterTag N` | Verlauf im selben Ausgabeordner ab Tag N fortsetzen, `-SaveGame` ist der Stand des Vortags |
| `-EmTool PFAD` | `emtool.exe`: Datum je Tag in `zustand.txt` |
| `-TageNachWechsel N` | N Tage nach dem Saisonwechsel aufhören (braucht `-EmTool`) |

`zustand.txt` nennt je Tag Datum und Zufallszustand nach dem Laden und nach dem Tag.

## Strafbank beobachten (`-Strafbank`)

`ablauf.ps1 -Strafbank` und `tage-sichern.ps1 -Strafbank` starten `strafbank.ps1` neben dem Lauf: Der Leser liest ohne Debugger die
Strafbanksätze DGROUP 0xD095 und je Kaderplatz +0x09, +0x0A, +0x0D und schreibt jede Änderung nach `strafbank_lauf<n>.tsv`. Der Tag
dauert dadurch nicht länger, der gesicherte Stand bleibt bytegleich (#1412).

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools\dosbox\ablauf.ps1 -Ablauf tag-sichern-2m -Strafbank -MaxAttempts 1 -DosTime 16:37:00 -SaveGame C:\Github-Repos\eishockey-manager-referenz\original\spielstaende\verlauf\file84\TAG02.HOK -OutDir $env:LOCALAPPDATA\em-dosbox\strafbank
py -3 tools\dosbox\strafbank-auswerten.py $env:LOCALAPPDATA\em-dosbox\strafbank
```

Der Leser tastet ab: Zwei Schreibzugriffe kurz nacheinander können in zwei Zeilen stehen oder zusammenfallen. Den schreibenden Befehl
zeigt nur der Mitschnitt mit einem Speicher-Haltepunkt (Abschnitt „Mitschnitt im Debugger“, Felder in
`ablaeufe/strafbank-schreiber.txt`).

## Verlaufsvergleich mit dem Remake (`verlauf-remake.ps1`)

Modus „nur Weltkugel“ mit leerem WM-Kader (`file80-weltkugel` ab TAG07): Das Szenario `verlauf-tag` wählt den Kader vorher mit „auto“
(Gegenstück `weltkugel-auto`). Für den Vergleich mit den Ständen von `tage-sichern.ps1`, in denen das Original „Tag weiter“ abweist,
vor dem Aufruf `$env:EM_VERLAUF_OHNE_AUTO = '1'` setzen.

Torhüterwert: Das Szenario zählt die Gegentore wie das Original; `$env:EM_VERLAUF_TORHUETERWERT_SPIEL = '1'` rechnet ihn wie das Spiel ohne sie.

Spielt einen Verlauf von `tage-sichern.ps1` im Remake nach (ohne DOSBox): je Tag Programmstart mit der Startuhr des Tags aus
`verlauf.txt`, Ausgangsstand laden (Szenario `verlauf-tag`, `src/EishockeyManager.Tools/Scenarios/Verlauf.cs`), einmal „Tag weiter“,
`emtool hok export`, `emtool hok diff` gegen `TAGk`. Dazu je Tag die Rundreise desselben Ausgangsstands ohne Tag: Abweichungen, die die
Rundreise an derselben Stelle mit demselben Remake-Wert zeigt, gelten nicht als Abweichung des Tags.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools\dosbox\verlauf-remake.ps1 -Verlauf C:\Github-Repos\eishockey-manager-referenz\original\spielstaende\verlauf\file52
```

| Parameter | Bedeutung |
|---|---|
| `-Modus einzeln` (Vorgabe) / `kette` | Ausgangsstand von Tag k: `TAG(k−1)` des Originals bzw. der eigene Export des Vortags |
| `-Srand n` | Sekunden von der Startuhr bis `srand` Nr. 2 (Vorgabe 2); **vorher je Sitzung mit `srand-probe.ps1` prüfen** – unter Last kippt die Sekunde (Bericht) |
| `-Nachziehen n` | Fehlersuche: rand nach dem Laden um n Schritte weiterstellen |
| `-Tage n`, `-OutDir`, `-GameData`, `-Spielstaende`, `-Ausgang` | Teilmenge, Pfade |

Ergebnis: `vergleich.txt` (je Tag Datum, Zustand der Ströme nach dem Laden und nach dem Tag, abweichende Felder, davon neu,
Rundreise, erste neue Zeile), `tagNN\` mit `diff.txt`, `neu.txt`, `rundreise.txt`, `zuege.txt` (Zugprotokoll des Remakes), `TAGNN.HOK`.
Den Zustand des Originals vor und nach jedem Tag misst `ablauf.ps1 -Ablauf tag-zustand -SaveGame TAG(k−1)`. Ein Durchlauf über
8 Tage dauert rund 2 min. Ergebnisse enthalten Namen aus den Originaldaten: nur ins Referenz-Repo.

## Zufallszustand lesen (`srand-probe.ps1`)

Lädt den Stand wie die Pflichtprobe und liest im Hauptmenü DGROUP 0x2C4, 0x5984 (rand) und 0xE017 (lrandom) aus dem Speicher
von DOSBox (`Read-EmDgroup`, nur lesen; DGROUP an der Kennung der Borland-Laufzeit bei DGROUP + 4). `-Laeufe n`,
`-TitelPausen 500,3000` (Pause zwischen erkanntem Titelbild und Klick in ms), `-OhneLaden` (Werte in der Spielvorbereitung).
Ergebnis `srand.txt`; Auswertung (Sekunde von `srand` Nr. 2) mit `tools/reverse-engineering/zufall/zufall.py`, Bericht
`docs/analyse/dosbox-verlauf.md`, Abschnitt „Uhrzeit von srand“.

## Mitschnitt im Debugger (`ablauf.ps1 -Mitschnitt`)

Schneidet jeden Aufruf von `srand`, `random` und `lrandom` (Datei 0x24CE, 0xC037, 0xBFD5) im Original mit; Bericht
`docs/analyse/dosbox-debug.md`.

- **Voraussetzung:** DOSBox Staging 0.83.1 enthält `dosbox_with_debugger.exe` (Heavy-Debug-Build) im selben Ordner;
  `-Mitschnitt` nimmt ihn statt `dosbox.exe`. Die Lage der Register im Build ist in `mitschnitt.ps1 -RegsOffset` fest
  eingetragen (0x9B3C70, nur für diesen Build).
- **Ablauf:** `ablauf.ps1` startet `mitschnitt.ps1` als eigenen Prozess. EM.EXE startet normal (nicht über `debug em.exe`:
  das lädt EM.EXE 0x4C Paragraphen höher, gesicherte Stände trügen dann 17 andere Kopfbytes). Nach dem erkannten Titelbild
  bricht Start-EmGame mit Alt+Pause in den Debugger ein; im Halt setzt der Treiber Haltepunkte auf `srand`, ab dem ersten
  gesehenen `srand` (Nr. 2, Klick aufs Titelbild) auf `random` und `lrandom`, und läuft mit F5 weiter. Im Halt steht die
  emulierte Zeit, `srand` Nr. 2 und alle Zustände bleiben wie ohne Debugger.
- **Kosten:** rund 30 Halte je Sekunde; ein Spieltag (28.000 Halte) dauert 20 min. Während des Laufs Fenster nicht
  bedienen; holt sich das Debugger-Fenster den Fokus oder legt SDL das Spielfenster neu an, übernimmt Start-EmGame das neue.
- **Ergebnis:** `mitschnitt_lauf<n>.tsv`, eine Zeile je Halt (Rücksprung, Argumente, Zustände vor dem Zug, Codebytes,
  BIOS-Uhr, Aufrufer über die BP-Kette). Ablauf für einen Tag: `ablaeufe/tag-mitschnitt.txt`.
- **Schreiber:** `-Schreiber ablaeufe/schreiber-felder.txt` beobachtet zusätzlich die aufgeführten Bytes: der Treiber liest sie
  bei laufender Emulation und schreibt bei jeder Änderung eine Zeile `schreibt_ohne_halt` mit CS:IP und Kette im Augenblick
  des Erkennens (der schreibende Code oder kurz danach). Den genauen Befehl liefert ein Speicher-Haltepunkt (`BPM`):
  `-Schreiber <datei mit einem Feld> -SchreiberMitHalt` setzt ihn erst, wenn der Ablauf nach dem Laden das Hauptmenü erreicht
  (Marke `mitschnitt_lauf<n>.tsv.watch`), beim nächsten Halt in `random`/`lrandom`. Ein früher gesetzter Haltepunkt bremst die
  Startanimation, deren Zugzahl von der Zeit abhängt, und der Stand lädt falsch (Zustand nach dem Laden ≠ 0xB7F391E9). Nur ein
  Feld je Lauf: schon sechs bremsen fast bis zum Stillstand. Mit `BPM` hält der Debugger nach F5 einen Befehl nach dem
  Haltepunkt (`push bp`) noch einmal an und gelegentlich ohne Änderung des Felds; der Treiber setzt dann selbst fort (Zeile
  „Halt ohne Änderung“). Einzelne lrandom-Halte gehen dabei verloren (Auswerter: „folgt nicht auf“); für Zugzahlen gilt nur ein
  Lauf ohne `BPM`. Zustand nach dem Laden im Lauf prüfen (`zustand.txt`), sonst wiederholen.

```powershell
.\tools\dosbox\ablauf.ps1 -Ablauf tag-mitschnitt -SaveGame C:\Github-Repos\eishockey-manager-referenz\original\spielstaende\FILE52.HOK -OutDir $env:TEMP\tag01 -Mitschnitt
py -3 tools\dosbox\mitschnitt-auswerten.py <em.exe> $env:TEMP\tag01\mitschnitt_lauf1.tsv --von-rand 0xB7F391E9 --von-lrandom 3204375 --bis-rand 0x72D4A30F --zuege zuege-original.tsv
py -3 tools\dosbox\zuege-abgleich.py zuege-original.tsv <remake>\einzeln\tag01\zuege.txt.gz
```

`mitschnitt-auswerten.py` bildet Rücksprünge auf Datei-Adressen ab (Overlays über die Codebytes), rechnet Ergebnisse nach,
prüft die Ketten beider Ströme, ordnet jeden Zug einem Schritt der Tagesfunktion 0x54C9F zu und zählt Züge je Funktion
(`--funktion`, Vorgabe 0x36B5D, 0x3F833, 0x39DEC, 0x3ED01). `zuege-abgleich.py` vergleicht je Bereich des Remakes die Folge
(Strom, Grenzen) und die Ergebnisse. Halte, deren Stapel nicht ab dem Rücksprung gelesen wurde (vor dem Rücksprung steht kein `call far` zu
`random`/`lrandom`), korrigiert der Auswerter (Rücksprung 1–3 Wörter weiter oder Stelle aus dem Nachfolger) und listet sie unter
„Halte mit verschobenem Stapel“; der Treiber prüft dasselbe schon bei der Aufnahme. Gelingt keine Korrektur, verwirft der
Auswerter die Stelle (Zeile „ohne Korrektur“, zählt als ohne Abbildung); Probe ohne Originaldaten:
`py -3 -I tools\dosbox\mitschnitt-auswerten-probe.py`. `zugkarte-spalte.py <mitschnitt-ordner>`
trägt die Züge je Stelle und Tag als Spalte `dosbox_tag1_8` in `docs/analyse/zufall-zugkarte.csv` ein (nach jedem Lauf von
`zugkarte.py`; `--pruefen` nur prüfen). Mitschnitte enthalten Spielinhalt (Codebytes, Zustände): nur ins Referenz-Repo
(`original/spielstaende/verlauf/file52/mitschnitt/`).

## Ergebnis

Im Ergebnisordner:

- `<spielstand>_hauptmenue.png` – DOSBox-Bildschirmfoto 320 × 240 des Hauptmenüs (Datum, Manager, Konto),
- `fenster_hauptmenue.png` – Fensterbild zum Vergleich,
- `protokoll.txt` – Schritte mit Zeit seit Start,
- `handbuchfrage_lauf<n>.png` bzw. `fehler_lauf<n>.png` – nur bei Neustart bzw. Fehler,
- `lauf<n>\` – Arbeitsordner (Kopie der Originaldaten; kann gelöscht werden).

**Alle Bilder und Kopien enthalten Originalinhalt:** nie ins Code-Repo (Regel 2.1). Bilder gehen nur per PR ins
Referenz-Repo (`original/spielstaende/bilder/`; Leitstelle, Nutzer oder eine lokale Session im Auftrag des Nutzers).

Spielstand vorab prüfen (unter Windows erprobt):

```powershell
dotnet run --project src/EishockeyManager.Tools -- hok dump C:\Github-Repos\eishockey-manager-referenz\original\spielstaende\EXPORT44.HOK
```
