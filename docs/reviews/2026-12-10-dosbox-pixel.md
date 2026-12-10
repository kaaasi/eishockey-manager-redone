# Review PR #1230 `dosbox-pixel` (Erstreview, 10.12.2026)

Base `71f283d`, Head `b024dd181a0c1cc6b1dc2a42014875acf840af1b` (`git rev-parse HEAD` gleich Head, `git status --porcelain` leer).
Reviewer: Claude (Sonnet 5.5), frische Sitzung ohne Mitarbeit am PR.

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Prüfung grün in allen drei Läufen, keine Originaldaten im Diff, Stichprobe stimmt auf das Pixel.
Nur P3-Korrekturen (Zählung im Bericht), nicht blockierend.

## 2. Befunde

- **P3 – „8 Bilder pixelgleich“ stimmt nicht** ([Bericht, Zusammenfassung](https://github.com/kaaasi/eishockey-manager-redone/blob/b024dd181a0c1cc6b1dc2a42014875acf840af1b/docs/analyse/dosbox-pixel.md),
  [arbeitspakete.md](https://github.com/kaaasi/eishockey-manager-redone/blob/b024dd181a0c1cc6b1dc2a42014875acf840af1b/docs/arbeitspakete.md)).
  Beleg: `tools/pixelvergleich.py … --muster 'pixel_*.png'` über alle 60 Bilder meldet nur 5 mit „pixelgleich“ (fairplay,
  tabelle_europapokal, paarungen_europapokal, saisonende_weltmeister, saisonende_frage_pokal); `paarungen_wm` hat 1 Pixel.
  Die Aufzählung im Bericht nennt selbst nur diese 5 (+1 Pixel), dazu „Kachelreihen des Hauptmenüs“ (keine Bilder).
  Zahl auf „5 (+1 mit 1 Pixel)“ korrigieren.
- **P3 (Hinweis) – `regions()`** ([pixelvergleich.py](https://github.com/kaaasi/eishockey-manager-redone/blob/b024dd181a0c1cc6b1dc2a42014875acf840af1b/tools/pixelvergleich.py))
  baut je Bereich `set(cells)` und durchläuft alle 76 800 Pixel zweimal je Bereich; läuft bei 60 Bildern in Sekunden, nur Stil.
- Sonst keine Befunde. Kein fester Pfad im Skript oder Szenario (Spielstände aus `EM_SAVEGAMES`, sonst `spielstaende` neben
  `gamedata`; der Laufwerkspfad steht nur im Beispielaufruf der Doku).

## 3. Geprüftes

**Abnahme (Spur `dosbox-pixel`):** Bericht listet alle 60 Bilder (7 Hauptmenü/Kachel-Gruppen + 36 Kachelbilder + tschüß +
2 Einstellungen vorher/nachher + 6 Spieltagsseiten + 7 Saisonende = 60, gegengezählt gegen `original/spielstaende/bilder/pixel_*`),
je mit Ergebnis, Fundstelle und K-/Issue-Zuordnung. Abnahmekriterium erfüllt.

**Stichprobe (Szenarien `pixel-file85`, `pixel-file85-spieltag`, `pixel-a706-saisonende` mit Originaldaten gerendert,
`EM_SAVEGAMES=~/referenz/original/spielstaende`, Vergleich mit den Bildern aus kaaasi/eishockey-manager-referenz#53):**
Alle verglichenen Zahlen stimmen mit dem Bericht überein: finanzen 9263, taktik 6580, aufstellung 3891, frueher 4583,
tabelle_1liga 4219, wm_statistik 828, werbung 621, hauptmenue/kachel_manager 3360, saisonende_* (3255/4572/0/3083/4397/4420/0),
spieltag_seite1–6 (2840/2570/2739/4480/4476/4283), fairplay/Europapokal 0. Bereichsfenster (z. B. taktik 151–304, 78–196;
tabelle_1liga 33–155, 69–143) decken sich mit den Fundstellen. Damit sind die Abweichungen reproduzierbar, also keine Messfehler
durch unterschiedliche Spielstände (gleicher FILE85/A706 in beiden Seiten; Zufallswerte sind im Bericht als „Zufall“ ausgenommen).
Issues #1231–#1241 existieren, sind offen, tragen Label `dosbox`, Titel passen zu den Berichtszeilen (Infoleiste, 1-px-Spalten,
Knopfreihen, Tabellenfarbe, Gleichstand, HOK-Import Verlauf/Taktik, Scorer, Zugfolge, Kontostand, Sammelbefund).
Inhaltlich nicht einzeln nachgeprüft: Kontostand 745.479 vs. 745.474 (#1240) und die Zuordnung der K-IDs (A329/A330, A870, A314/A317).

**Regel 2.1:** `git diff --name-only 71f283d..HEAD` enthält keine Bild-/Video-/Archivdateien; 14 Dateien (Doku, Skripte,
Ablauftexte, Szenario, Python). `pixelvergleich.py --maske` schreibt nur Schwarzweißmasken ohne Originalinhalt.

**`pixelvergleich.py`/Szenario:** Farben je Kanal `>> 2` (6 Bit; DOSBox-6→8-Bit-Umrechnung wird damit gleich gezählt),
Zeigerpixel (319|239) ausgenommen, Größe 320×240 erzwungen, fehlendes Remake-Bild → Rückgabe 1. Szenario beruhigt das Bild
(60 ruhige Bilder, Obergrenze `SettleLimit`), Temp-Ordner wird am Programmende gelöscht. Keine Prozesshistorie im Kommentar
(Kommentarprüfung grün).

**Erwartet offen (bestätigt):** DOSBox-Teil nur auf dem Windows-Rechner des Nutzers (beide Teile lokal, 08.12.2026) – hier nicht
nachprüfbar, die 60 Originalbilder wurden nur als Referenz genutzt; Unterseiten nur per Linksklick nicht abgedeckt (im Bericht
unter „Grenzen“); Taktung der Abläufe nicht geprüft.

**Ausgeführt:** `tools/pruefen.sh` (alle drei Läufe, SDK 10.0.402, Commit b024dd1; Build Release mit Warnungen = Fehler,
Kommentarprüfung grün):

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4339 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 2972 | 0 | 732 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2973 | 1366 | 0 |

Dazu: die drei Szenarien einzeln mit `dotnet run --project src/EishockeyManager.Tools -- screens gamedata <ziel> …` und
`python3 -I tools/pixelvergleich.py <referenz>/original/spielstaende/bilder <ziel> --muster 'pixel_*.png'`.
Akzeptierte `[APPROX]`: keine neuen im Diff (nur Werkzeuge/Doku); Annahme: Gleichheit der DOSBox-Bilder mit dem echten Original
beruht auf den Angaben im Referenz-Repo (nicht selbst erzeugt).
