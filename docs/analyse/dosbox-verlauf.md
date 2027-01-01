# Verlaufsvergleich Original/Remake mit fester DOS-Uhr (Runden 31–33, Spuren `dosbox-verlauf` und `dosbox-saison`, P9-Ausbau)

Stand 16.12.2026, lokale Claude-Code-Sessions auf JK-NUC6CAY (Windows 11 Pro, DOSBox Staging 0.83.1). **Teil 1** (Runde 31,
11.12.): Verlauf im Original per Skript sichern und Wiederholbarkeit belegen. **Teil 2** (Runde 31, 14.12.): Remake gegen Original,
je Tag `emtool hok diff`. **Teil 3** (Runde 32, 16.12.): Nachmessung gegen `main` nach den Verlaufs-Spuren, #1296. Skripte und Anleitung: [tools/dosbox/README.md](../../tools/dosbox/README.md).

## Verlauf ab FILE94 und FILE10 geklärt (Runde 36, Spur `verlauf-saison`)

Stand 31.12.2026. **Ergebnis: Der Zustand beider Ströme (rand, lrandom) nach dem Tag ist an allen 71 Tagen gleich dem Original.** Die Mitschnitte der
Tage 39, 44, 54, 55, 57, 58 und 59 (Referenz-Repo, `file94-saison/mitschnitt/`) bestätigen es Zug für Zug: 143.002 Züge, Strom, Reihenfolge und Ergebnis alle gleich.
Nur an je sechs Zügen der Tage 39 und 54 übergibt das Original die Grenzen als random(1, 0), das Remake als random(0, 1); das Ergebnis ist gleich. Messung: Szenario `verlauf-tag` je Tag aus dem Stand des Originals vom Vortag, `emtool hok diff` (ohne `--alle`), Zustand gegen `zustand.txt`;
vorher und nachher mit `EM_VERLAUF_MEISTERREST=1` (ohne den Schalter hat Tag 60 27 → 25 und Tag 61 1 → 1 Felder: Werbebewertung von Manager 1 nach dem
Saisonwechsel, bekannte `[ABWEICHUNG]`). Der Torhüterwert zählt im Vergleich die Gegentore wie das Original, im Spiel nicht (unten). Test: `VerlaufFile94Tests`.

| Tag (FILE94) | Felder vorher | nachher | Rest |
|---:|---:|---:|---|
| 1 | 22 | 22 | D294 |
| 2 | 19 | 19 | D294 |
| 3 | 14 | 14 | D294 |
| 5 | 1 | 0 | – |
| 6 | 7 | 7 | D294 |
| 7 | 3 | 0 | – |
| 8 | 1 | 1 | AB7B |
| 9 | 1 | 0 | – |
| 14 | 5 | 5 | D294 |
| 18 | 3 | 1 | AB7B |
| 21 | 1 | 0 | – |
| 22 | 1 | 0 | – |
| 23 | 1 | 0 | – |
| 24 | 9 | 0 | – |
| 25 | 12 | 10 | D294 |
| 26 | 10 | 7 | D294 |
| 29 | 34 | 0 | – |
| 30 | 10 | 8 | D294 |
| 36 | 4 | 4 | D294 |
| 39 | 41 (Zustand anders) | 0 | – |
| 42 | 2 | 0 | – |
| 44 | 23 (Zustand anders) | 0 | – |
| 45 | 2 | 0 | – |
| 46 | 6 | 6 | D294 |
| 48 | 13 | 13 | D294 (6), Strafbank (7) |
| 54 | 35 (Zustand anders) | 0 | – |
| 55 | 321 (Zustand anders) | 4 | D294 |
| 56 | 2 | 0 | – |
| 57 | 797 (Zustand anders) | 13 | D294 |
| 58 | 297 (Zustand anders) | 0 | – |
| 59 | 46 (Zustand anders) | 3 | D294 |
| 60 | 6 | 4 | Zuschauerstatistik (4) |

Die übrigen 29 Tage der Saison (4, 10, 11, 12, 13, 15, 16, 17, 19, 20, 27, 28, 31, 32, 33, 34, 35, 37, 38, 40, 41, 43, 47, 49, 50, 51, 52, 53, 61) hatten vorher und nachher 0 Felder. FILE10 „nur Fahne“: Tag 7 12 → 11 (Rest D294), die anderen neun Tage 0 → 0.

**Ursachen:**

| Ursache im Remake | em.exe | Tage |
|---|---|---|
| Preis und Gehalt eines neuen Markt-Platzes kamen vom alten Kaderplatz statt vom neuen: Zähler aus dem Pool +0x1B (beim Torhüter Gegentore), Spiele beim Verein und Strafen 0; Spielklasse nach der Satznummer (erst über 52 Klasse 1, das Land im ersten Ländersatz also Klasse 4) | 0x42CB1 → 0x4975C, 0x497A1; 0x34FD5 | 5, 7, 9, 18, 24, 26, 29, 30, 42, 45; Fahne 7 |
| Der Wert eines Torhüters rechnete mit 0 Toren; 0x49DA9 liest +0x03 für jede Rolle, beim Torhüter stehen dort die Gegentore. Fehler des Originals, nur im Vergleich nachgebildet | 0x49DA9 | 29, 39, 44, 54, 56–59 |
| Play-offs und Aufstiegsrunden liefen nacheinander statt in einer Minutenschleife; die Auslosung der Aufstiegsrunden zog Zufall, das Original keinen | 0x31A3C, 0x31ACC (Maske 0xC); 0x30427 | 54, 55, 57 |
| Plätze und Füllpaare von Gruppen und K.-o.-Runden im Export | 0x3043E, 0x306D4–0x30717, 0x30831, 0x3144F, 0x31A61 | 21–26, 54–58 |
| Das angezeigte Penaltyschießen legt die Anzeigereihen DGROUP 0xA88D neu an | 0x392A7–0x392D6, 0x39345 | 56 |
| Play-off-Felder: eine Marke für den Zusatzwurf des schnellen Wegs, Siege beendeter Runden, Füllwerte, nur das nächste Spiel als offen | 0x37761; DGROUP 0x5C4B, 0x5D3B, 0xD0E5 | 54, 57, 58 |
| Ernennung des Bundestrainers und Würfe Deutschlands kamen am 13. April vor den Menüs statt danach | 0x55332–0x553A2 → 0x554D9 | 59 |
| Das nicht nötige dritte Spiel des DEB-Pokal-Endspiels fehlte als 0:0 im Export | 0x34B3E | 59 |
| Satznummern am Saisonwechsel: Kaderplatz +0x16 und DGROUP 0x38B behalten die Nummer; der Oberliga-Austausch zählte schon in der Folge davor | 0x56238 | 60 |

**Reste:** D294 = Speicherreste hinter dem Text im Nachrichtenblock, auch zwischen zwei Läufen des Originals verschieden. AB7B = 0:0 einer schon entschiedenen
Pokalpaarung am dritten Termin (0x34B3E; Fehler des Originals, nicht nachgebaut). Strafbank = Tore in der überschriebenen Oberliga-Paarung:
Der Vergleichsschalter `OriginalPairOverwrite` schreibt sie wie in einer Managerpaarung auf freie Kaderplätze (Satz 2) und Pool 0 gut, das Original nicht (wie bei
FILE73, Tag 1 und 12); im Spiel wirkt der Schalter nicht. Zuschauerstatistik = Managersatz +0x114/+0x115, Gegner nach dem Satztausch (bekannte `[ABWEICHUNG]`).

**Ältere Verläufe** vorher und nachher gleich: FILE73 (Tag 1–15) 5, 24, 0, 0, 0, 2, 0, 0, 0, 0, 0, 7, 0, 7, 0; FILE52 alle 0; FILE84 (mit `MEISTERREST=1`) 6, 29, 0, 0, 0, 0;
`file80-weltkugel` 1, 1, 1, 1, 1, 1, 2, 1, 1, 1 (Tag 8–10 mit `OHNE_AUTO=1`, die Aufnahme lässt den WM-Kader dort leer).

**Leihgehalt:** 0x42CB1 rechnet es am neuen Kaderplatz (Spiele beim Verein und Strafen 0, gewürfelte Tendenz), `Contracts.LoanSalary` ebenso; in den Verläufen kommt keine
Leihe vor (Nachbildung mit Art 99 im Review `2026-12-31-verlauf-saison.md`, P3-3).

**Torhüterwert im Spiel** (`[ABWEICHUNG]`, `PlayerValueRule`): Gegentore zählen bei Preis und Gehalt weder als Plus noch als Minus. Die Formel des Originals rechnet nur ein Import mit
`originalValue` (Szenario `verlauf-tag`, `emtool abgleich`, Tests); mit `EM_VERLAUF_TORHUETERWERT_SPIEL=1` rechnet das Szenario wie das Spiel. Dann weichen in FILE94 zusätzlich
die Tage 7, 9, 18, 26, 29, 30, 39, 42, 44, 54, 56, 57 und 58 ab, an 39, 44 und 58 auch der Zufallszustand (dort hängen Züge am Wert).

## Ganze Saison ab FILE94 (Runde 36, Spur `dosbox-saison`, R36-D1 = A)

Stand 31.12.2026, lokale Claude-Code-Session auf JK-OPTIPLEX (Windows 11 Pro, DOSBox Staging 0.83.1).

**Teil 1, Rechnerwahl:** je Rechner FILE73 Tag 1 ohne Debugger (`tage-sichern.ps1 -Tage 1 -Ablauf tag-sichern-2m`) und derselbe Tag mit
Mitschnitt (`ablauf.ps1 -Ablauf tag-mitschnitt-2m -Mitschnitt`), Halte der letzten 120 s vor dem Abbruch. Startuhr 09/10/1993 08:00:10.

| Rechner | Prozessor | Sekunden je Tag | Halte je Sekunde (120 / 60 / 30 s) |
|---|---|---:|---:|
| JK-OPTIPLEX | Core i5-10500T | 102,1 | 42,4 / 42,5 / 42,2 |
| JK-NUC6CAY | Celeron J3455 | 117,5 | 24,6 / 24,6 / – |

Sekunden je Tag = Gesamtzeit von `tage-sichern.ps1`; Tag 1 ist auf beiden Rechnern bytegleich mit dem abgelegten Stand. **Gewählt: JK-OPTIPLEX.**
Der Mitschnitt lief auf dem Optiplex 420 s statt der geplanten Dauer (Abbruch von Hand, Tag nicht zu Ende gespielt); er dient nur der Messung.
Zustand nach dem Laden: rand `0xB7F391E9`, lrandom 3.204.375, wie an allen Tagen des Verlaufs FILE73.

**Teil 2, Probe (JK-OPTIPLEX):** FILE73 Tag 1 bytegleich mit dem abgelegten `verlauf/file73/TAG01.HOK` (SHA-256 `be5249ad…07fb`), vor und nach
den Änderungen am Werkzeug; mit dem geänderten Werkzeug auch FILE84 Tag 1 (Saisonwechsel mit Vertragsverhandlungen).

**Startstand FILE94 statt FILE73:** FILE73 hat Dauer 0 und Spielende 1994, also nur eine Saison; einen Saisonwechsel hätte der Verlauf nicht erreicht
(aus dem Spielstand gelesen, im Original nicht ausprobiert). Deshalb ein neues Spiel per Skript (`neues-spiel-2m`): zwei Manager, „anna“ EHC Freiburg und
„otto“ Eisbären Berlin, Modus 4, Level 3, endlos, Bundesliga, Mittelfeld, 10.09.1993 vor dem 1. Spieltag.

**Ergebnis:** Daten im Referenz-Repo `original/spielstaende/verlauf/file94-saison/` und `file10-fahne/` (kaaasi/eishockey-manager-referenz#72),
je Tag Prüfsumme und Startuhr in `verlauf.txt`, Datum und Zufallszustand in `zustand.txt`. Startuhr an allen 71 Tagen 09/10/1993 08:00:10.

| Verlauf | Tage | von – bis | Play-off | DEB-Pokal | Europacup | WM | Monatswechsel |
|---|---:|---|---:|---:|---:|---:|---:|
| FILE94 Saison | 61 | 13.09.1993 – 13.09.1994 | 5 | 14 | 6 | 1 | 8 |
| FILE10 „nur Fahne“ | 10 | 13.09.1993 – 08.10.1993 | 0 | 3 | 0 | 0 | 1 |

| Wettbewerb | Tage der Saison | gezählt an |
|---|---|---|
| Play-off | 55–59 | Blöcke CCB2 und CCA4 ändern sich; 55, 56 und 57 mit Managerspiel, mit dem dritten Spiel an Tag 57 scheiden beide im Viertelfinale aus |
| DEB-Pokal | 5, 6, 8, 16, 17, 18, 32, 35, 38, 44, 45, 47, 58, 59 | Block D075 ändert sich |
| Europacup | 21–26 | Pokalplätze 5CFB ab +0x60 und Gruppentore; Titel „Europacup“ an 21–25 fotografiert, Sieger an 26 |
| WM | 60 | Titel „Weltmeisterschaft“; derselbe Tag bringt den Saisonwechsel |
| Monatswechsel | 8, 19, 26, 39, 52, 57, 59, 60 | Monat des Datums anders als am Vortag; Tag 60 überspringt mehrere Monate |

Die Fahne-Tage: Pokal 5, 6 und 7 (Tag 7: Rundenende mit Auslosung, wie Tag 18 und 47 der Saison), Monatswechsel 7. Tag 57 springt vom 10.02. auf den 27.03.1994:
Nach dem dritten Spiel ist kein Manager mehr in den Play-offs, das Original rechnet sie durch.
Ende an Tag 61, dem ersten Spieltag nach dem Wechsel (höchstens 95 Tage waren vorgesehen).

**Antworten auf Fragen:** Pokalauslosung live verfolgen: „Kein Gedanke“ (Saison Tag 8, 18, 38, 60; Fahne Tag 7). Aufstellung nach einer Verletzung im Spiel: per
Rechtsklick geschlossen, ohne Änderung (Saison Tag 14, 15, 26 zweimal, 29, 40, 41, 54, 56, 61; Fahne Tag 3, 7). Eine WM-Frage kam nicht, Vertragsverhandlungen auch nicht.

**Zufallszustand nach dem Laden:** an 60 von 61 Tagen und allen zehn Fahne-Tagen rand `0xB7F391E9`, lrandom 3.204.375. Tag 60 lädt den Markierungstag 14.04.1994 mit
rand `0xEE68B8C3`, in zwei Läufen gleich; der Tag gilt nach der Regel „Sollwert oder zweimal derselbe Wert“. Eine abweichende Startsekunde kam nicht vor.

**Wiederholbarkeit** (`emtool hok diff --alle`): elf Tage der Saison zweimal gespielt, gefordert waren fünf.

| Tage | Ergebnis |
|---|---|
| 5, 17, 31, 45, 56, 59, 60, 61 | bytegleich |
| 26, 55, 57 | nur Speicherreste hinter dem Text im Nachrichtenblock D294 anders (18, 9, 26 Byte), dadurch die Prüfsumme |

**Werkzeug:** Der erste Lauf brach an Tag 57 in allen vier Versuchen ab: Zu Beginn der Play-offs steht mehrere Sekunden ein leeres Bild ohne Mauszeiger, die Eichung der Maus fand
keinen Zeiger. `film` wartet jetzt weiter, bis der Zeiger da ist; ab Tag 57 lief der Verlauf damit durch. Die Tage 1–56 entstanden mit dem Stand davor (Tag 26 und 56
danach wiederholt, siehe Tabelle). Nachgeklickt wird nur noch, wenn das Bild auf den Punkt gleich ist, der Zufallszustand unverändert und der Zeiger zu sehen ist
(#1414); in beiden Verläufen kam das einmal vor (Fahne Tag 7, Pokalfrage).

**Bekannte Schwäche:** Bei offener Aufstellung findet die Eichung statt des Zeigers eine Änderung in der Liste (28,6 × 4,4 statt 2,0 × 2,0 Zähler je Pixel). Der Rechtsklick landet dadurch in
der Ecke unten rechts und schließt das Fenster; mit richtiger Eichung träfe er eine Spielerzeile. Wer die Eichung ändert, muss die Aufstellung eigens schließen.

## Verlauf ab FILE73 geklärt (Runde 35, Spur `verlauf-file73`)

Stand 29.12.2026. **Ergebnis: Alle rand- und lrandom-Züge der 15 Tage sind gleich dem Mitschnitt** (Grenzen und Ergebnis; Tag 1 Nr 26180 und Tag 15
Nr 7205 haben unlesbare Grenzen und zählen nur als Zug). Der Zustand nach dem Laden war schon vorher an allen Tagen gleich
(rand `0xB7F391E9`, lrandom 3.204.375). Messung: Szenario `verlauf-tag` je Tag aus dem Stand des Originals vom Vortag, `emtool hok diff`.

| Tag | Felder vorher | nachher | erste Abweichung vorher (Zug des Tags) |
|---:|---:|---:|---:|
| 1 | 1.065 | 5 | 406 |
| 2 | 974 | 24 | 409 |
| 3 | 731 | 0 | 368 |
| 4 | 358 | 0 | 551 |
| 5 | 351 | 0 | 589 |
| 6 | 905 | 3 (seit Runde 36: 2) | 519 |
| 7 | 1.027 | 0 | 442 |
| 8 | 785 | 0 | 489 |
| 9 | 1.031 | 0 | 432 |
| 10 | 820 | 0 | 435 |
| 11 | 1.041 | 0 | 437 |
| 12 | 814 | 7 | 346 |
| 13 | 771 | 0 | 417 |
| 14 | 310 | 7 | 264 |
| 15 | 299 | 0 | 251 |

**Ursachen:**

| Ursache im Remake | em.exe | Tage |
|---|---|---|
| Der dritte Verteidiger der Reihe 3 (Manager 1: T.STERFLING, +0x15 = 3, eingesetzt) fiel beim Import aus der Reihe: Managerwert 21 statt 22, andere Strafen, Verletzungen und Teamwerte | 0x952C, 0x98F8 (lesen nur +0x0A und +0x15) | alle |
| Dieselbe Reihe fehlte in den Teamwerten der Zuschauerformel | 0x545AB → 0x3F185 | 4, 5, 6, 8, 11, 12, 15 |
| Vergangene Platzfelder wurden aus den Ergebnissen neu gerechnet; bei Gleichstand kam ein anderer Platz heraus als am Spieltag | 0x51049 (Schreiber), 0x43BED (Leser) | 3–5 (Werbebewertung) |
| Bietender Verein beim unaufgeforderten Angebot: Das Original misst den Pooleintrag mit der Nummer des Kaderplatzes | 0x07A81 → 0x059B8 | 2 |
| Betrag der Fernsehangebote 5–9 blieb beim Erneuern stehen | 0x3FBDA → 0x3FDB5 | 6, 11 |

**Dritter Verteidiger beim Eingriff im Spiel und beim Klick:** Das Gitter der Aufstellung führt ihn in Zelle 5 seiner Reihe (0x40478–0x404D7), gezeichnet
wird sie nicht. Ein Eingriff ohne Änderung lässt ihn mitspielen: mit einem solchen Eingriff an Tag 1, 3, 7 und 9 bleiben alle Züge gleich dem Mitschnitt. Ein
Klick auf seine Zeile der Kaderliste nimmt ihn aus der Reihe und wählt sie: links ist er danach nicht eingesetzt, rechts Ersatz; im Spiel bleibt er nach dem
Linksklick eingesetzt, der Rechtsklick ändert nichts (0x40F1E–0x41210, 0x41287–0x4129E; Nachbildung `r35_dritter_verteidiger.py`).
Nimmt man einen der beiden gezeichneten Verteidiger heraus, bleibt dessen Zelle bis zum Verlassen leer; beim nächsten Öffnen steht der dritte darin
(Nachbildung `r36_aufstellung_reste.py`, Abschnitt 5; `Club.MoveFieldedIntoFreeCells`).

**Fehler des Originals, im Spiel nicht nachgebaut:**

- **Strafbank überschreibt Paarungen (Tag 1, 6, 12):** Sitzt bei Manager 0 eine Strafe ohne Eintrag ab (Torhüter), schreibt 0x35691 vor den ersten
  Kadersatz, also in die Paarungen der Oberliga (DGROUP 0x5D98, 0x5D99, 0x5D9C). Die vierte Paarung spielt dann mit Vereinssatz 0 oder 1 als Heim weiter,
  die fünfte mit Satz 0 als Gast. Für den Vergleich schaltet `PenaltyBoxRecord.OriginalPairOverwrite` das ein (`verlauf-tag`: an; aus mit
  `EM_VERLAUF_PAARUNGSLISTE_SPIEL=1`). Ohne Schalter bleiben an diesen Tagen rund 800, 750 und 800 Felder.
- **0:0 im Pokal (Tag 6):** Am dritten Termin überschreibt 0x34B3E die Marke 0x64 der schon entschiedenen Paarungen; 0x34C5C trägt dafür ein 0:0 in
  die Begegnungstabelle ein.

**Verbleibende Felder:**

| Tag | Felder | Grund |
|---:|---:|---|
| 1, 12 | 5, 3 | Tore in den überschriebenen Paarungen: Der Schalter schreibt sie wie in einer Managerpaarung auf freie Kaderplätze (Satz 2) und Pool 0 gut, das Original nicht. Nur Vergleichsschalter |
| 6 | 2 | 0:0 der Pokalpaarung München gegen Berlin (Fehler des Originals, oben) |
| 2, 12, 14 | 24, 4, 7 | Speicherreste hinter dem Text im Nachrichtenblock D294; sie sind in jedem Lauf des Originals andere |

Seit Runde 36 (Spur `aufstellung-reste`) ist auch Verein 3 +0x32 an Tag 6 gleich: 0x952C zählt die Feldspieler außerhalb des Spiels neu (0x9567 → 0x38A36).

FILE52 (0), FILE84 (156, 30, 23, 1, 1, 1) und `file80-weltkugel` haben an jedem Tag gleich viele Felder wie vorher.

## Mitschnitte FILE73 (Runde 35, Spur `dosbox-file73`, R35-E14)

Stand 29.12.2026. Jeder der 15 Tage ab FILE73 hat jetzt Zugliste, Zufallszustand nach dem Laden und nach dem Tag und Prüfsumme. Soll 15,
Ist 15. Bytegleich mit dem abgelegten Stand sind 12; Tag 2, 12 und 14 weichen nur in Speicherresten ab (unten). Ablage: Referenz-Repo
`original/spielstaende/verlauf/file73/mitschnitt/tag<NN>/` (kaaasi/eishockey-manager-referenz#70, kaaasi/eishockey-manager-referenz#71).

Startuhr an allen Tagen 09/10/1993 08:00:10; Zustand nach dem Laden an allen Tagen rand `0xB7F391E9`, lrandom 3.204.375.

| Tag | Ausgang | rand | lrandom | Zustand nach dem Tag (rand / lrandom) | bytegleich | Läufe |
|---:|---|---:|---:|---|---|---|
| 1 | FILE73 | 3.568 | 28.834 | `0xFCE14CB9` / 2.191.383 | ja | 1 |
| 2 | TAG01 | 3.357 | 27.299 | `0x268A4B02` / 1.795.863 | nein (nur Reste) | 3, alle ungleich |
| 3 | TAG02 | 2.274 | 28.316 | `0xB777EB77` / 2.260.247 | ja | 1 |
| 4 | TAG03 | 2.693 | 23.951 | `0x58D82D1A` / 2.636.567 | ja | 1 |
| 5 | TAG04 | 2.933 | 25.091 | `0xF25BFA2A` / 2.337.047 | ja | 1 |
| 6 | TAG05 | 3.388 | 31.179 | `0xD3D3FB7D` / 2.419.223 | ja | 4 (3 abgebrochen) |
| 7 | TAG06 | 3.014 | 28.685 | `0xA02F1023` / 2.729.495 | ja | 1 |
| 8 | TAG07 | 2.799 | 27.940 | `0x919E5BD8` / 159.255 | ja | 1 |
| 9 | TAG08 | 2.986 | 28.929 | `0x71A82A0F` / 3.507.223 | ja | 1 |
| 10 | TAG09 | 2.894 | 28.389 | `0x9BCEAB7B` / 2.552.343 | ja | 1 |
| 11 | TAG10 | 3.446 | 28.447 | `0x4A2C2CB3` / 2.182.679 | ja | 1 |
| 12 | TAG11 | 3.254 | 28.968 | `0xC3599473` / 430.871 | nein (nur Reste) | 3, alle ungleich |
| 13 | TAG12 | 2.598 | 27.744 | `0xAE6C1643` / 2.810.903 | ja | 2 (1. mit anderer Startzahl) |
| 14 | TAG13 | 1.309 | 13.657 | `0x8DDD5302` / 3.250.199 | nein (nur Reste) | 3, alle ungleich |
| 15 | TAG14 | 1.928 | 13.418 | `0x047D8981` / 3.285.271 | ja | 1 |

Gezählt sind die Züge ab dem Hauptmenü nach dem Laden bis zum Hauptmenü nach dem Tag.

- **Tag 2, 12, 14 nicht bytegleich:** je drei Läufe, entschlüsselt verglichen. Anders sind nur Bytes hinter dem Textende im
  Nachrichtenblock D294 (Tag 2: Satz 0 und 1, sonst Satz 0) und dadurch die Prüfsumme. Diese Bytes sind in jedem Lauf andere, der
  Zufallszustand nach dem Tag ist in allen drei gleich. Das sind dieselben Speicherreste wie bei FILE84 (Abschnitt „Verlauf
  Saisonwechsel“). Beim jeweiligen Tag liegen `abweichung.txt` und der eigene Stand `tag.HOK`.
- **Tag 6, drei Abbrüche:** Das Spielfenster war nicht mehr vorn (gemeldet: Debugger- bzw. Spielfenster von DOSBox). Ursache nicht
  geklärt; der vierte Lauf lief durch. Die Frage nach der Pokalauslosung wurde verneint.
- **Tag 13, erster Lauf:** nach dem Laden rand `0x6139600E` statt `0xB7F391E9` (andere Startzeit von `srand`), der Stand wich deshalb
  ab. Der zweite Lauf ist bytegleich.
- **Einschränkung Tag 15, Nr 7205 (lrandom):** Der Stapel wurde verschoben gelesen; Stelle und Grenzen sind ungültig, der Zustand
  stimmt. An Tag 14 traf das Lauf 1 und 2 an je einem Zug; abgelegt ist Lauf 3 ohne diesen Fehler, sonst mit gleicher Zugfolge.
- **Zustand:** Er stammt aus dem Mitschnittlauf selbst; einen getrennten Lauf `tag-zustand` gab es nicht.
- **Handbuchfrage:** an keinem Tag. **Laufzeit:** 13–30 min je Tag.

## Strafbank: stehengebliebener Eintrag (Runde 35, Spur `dosbox-strafbank`, #1412 Punkt 1)

Stand 28.12.2026. **Ergebnis: ja.** Nach zwei gleichzeitigen Strafen bleibt der zweite Spieler eingetragen, und das Tagesende setzt ihn
noch einmal ein. Verletzt er sich danach im selben Spiel, ist die Verletzung noch am selben Tag gelöscht. Gespielt: 18 Spieltage
(erlaubt 30), davon 16 verschiedene; die drei Läufe ab FILE84 spielen denselben Tag mit drei Startuhren. Pfade im Referenz-Repo unter `original/spielstaende/verlauf/`.

| Verlauf | Tage | Strafen | zwei gleichzeitig | Tagesende leert stehengebliebenen Eintrag | mit Folge | Ablage |
|---|---:|---:|---:|---:|---:|---|
| ab FILE73, Startuhr 08:00:10 | 15 | 136 | 16 | 7 (an 7 Tagen) | 0 | `file73/` |
| ab FILE84 TAG02, drei andere Startuhren | 3 | 31 | 7 | 4 | 3 | `file84/strafbank/` |

**Die drei Fälle mit Folge** (Kaderplatz ab 0, Restdauer = `+0x0D`):

| Startuhr | Manager, Kaderplatz | verletzt mit Restdauer | Tagesende | Tagesprüfung rund 1 s später |
|---|---|---:|---|---|
| 12:00:00 | 1, Platz 8 | 2 | `+0x0A` 0 → 1, `+0x0D` 2 → 0, `+0x09` bleibt 02 | `+0x09` 02 → 00 |
| 16:37:00 | 1, Platz 16 | 14 | `+0x0A` 0 → 1, `+0x0D` 14 → 0, `+0x09` bleibt 02 | `+0x09` 02 → 00 |
| 18:26:00 | 0, Platz 3 | 8 | `+0x0A` 0 → 1, `+0x0D` 8 → 0, `+0x09` bleibt 02 | `+0x09` 02 → 00 |

- **Die Folge geht weiter als in #1412 vermutet:** Das Tagesende löscht nur Restdauer und Bit 0. Weil die Restdauer 0 ist, nimmt die
  Tagesprüfung (Datei 0x7C12) dann auch das Verletzungsbit weg. Im gesicherten Stand ist der Spieler gesund und eingesetzt.
- **Schreibende Befehle** (16:37:00, Speicher-Haltepunkte, Datei-Adressen):

| Feld | Befehl | Wirkung |
|---|---|---|
| Satz Manager 1 Platz 1 `+2` (0xD0A0) | 0x35BB0 | 00 → 11h, Eintrag der zweiten Strafe |
| Satz Manager 1 Platz 1 `+2` (0xD0A0) | 0x55186 | 11h → 00, erst am Tagesende; dazwischen kein Schreibzugriff |
| Kaderplatz 16 `+0x0D` | 0x35C0C | 0 → 2, Strafe |
| Kaderplatz 16 `+0x0D` | 0x3579A | 2 → 0, Strafe abgelaufen |
| Kaderplatz 16 `+0x0D` | 0x5BE5 | 0 → 14, Verletzung |
| Kaderplatz 16 `+0x0D` | 0x55168 | 14 → 0, Tagesende |

- **Remake zum Vergleich** (18:26:00, Stand `baf2dc40`, 35 abweichende Felder einschließlich der drei dieses Falls): Kaderplatz 3 bleibt verletzt, nicht eingesetzt, Restdauer 7.
- **Herausgenommene Spieler:** nicht gespielt. Die Schleife schreibt `+0x0A` = 1 ohne Prüfung (0x550DE–0x55194); die drei Fälle zeigen
  denselben Schreibzugriff von 0 auf 1. Dass es bei einem herausgenommenen Spieler ebenso ist, folgt nur aus dem Code.
- **Gleicher Stand ohne Debugger:** Zu 16:37:00 sind sechs Läufe bytegleich: zwei ohne alles, einer mit Beobachter, einer mit Mitschnitt,
  zwei mit Speicher-Haltepunkt. Ein siebter Lauf ohne Beobachter wich ab: Das Titelbild kam erst nach 7,4 s (sonst 4,6–5,0 s), `srand`
  Nr. 2 lag bei +3 s statt +2 s. Beleg: Das Remake weicht mit +3 s in 39 Feldern ab, mit +1, +2 und +4 s in 958 bis 1.046.
- **Suche der drei Fälle:** Ab FILE73 kam in 15 Tagen keiner vor. Deshalb hat eine Wegwerfkopie des Remakes (nicht im Repo) 2.100
  Startuhren ab FILE84 TAG02, TAG04 und TAG05 durchgerechnet: 1.323 stehengebliebene Einträge, 3 mit Folge, alle ab TAG02. Alle drei
  traten im Original ein. Das ist keine Häufigkeit je Spieltag, nur 3 von 2.100 Läufen.
- **Grenze:** rand und lrandom sind nur für 16:37:00 mitgeschnitten (2.930 und 28.231 Züge ab dem Laden). An allen 18 Tagen lief der
  Beobachter `strafbank.ps1`, der nur die Strafbank und die Kaderplätze liest.
  Er tastet ab, mit Lücken bis 160,6 ms: Kurze Zustände können fehlen, die Zahlen zu Strafen und gleichzeitigen Strafen sind Untergrenzen.
- **Nicht abgelegt:** die zwei Läufe ohne Beobachter und Debugger, der siebte Lauf und die Wegwerfkopie der Suche.

Werkzeug: `ablauf.ps1 -Strafbank`, `tage-sichern.ps1 -Strafbank`, `strafbank-auswerten.py`, Feldliste `ablaeufe/strafbank-schreiber.txt`.
`seiten` eicht die Maus vor dem zweiten Versuch an einer Frage neu: Ab FILE73 brach Tag 6 an der Pokalfrage einmal ab.

## Vergleich der drei Strafbank-Tage mit dem Remake (Runde 35, Spur `verlauf-strafbank`)

Stand 29.12.2026, FILE84 TAG02 → `strafbank/<Startuhr>/tag.HOK`, `srand` +2 s, Szenario `verlauf-tag`, roher `emtool hok diff`.

**Ergebnis: Regelunterschied, kein Fehler am Vergleich.** Der Startwert stimmt (Zustand nach dem Laden gleich, rand `0x31A86FD3`, lrandom
1.866.263). Verletzt sich mit Live-Anzeige ein Spieler eines Managers, öffnet das Original dessen Aufstellung (Datei 0x5416D–0x54192 →
0x5434C) und zählt danach die Feldspieler neu (0x38A36, Datei 0x543D8), noch vor den Torchancen derselben Minute. Das Remake zählte
erst in der nächsten Minute neu.

| Startuhr | vorher | nachher | nachher mit `EM_VERLAUF_MEISTERREST=1` |
|---|---:|---:|---:|
| 12:00:00 | 681 | 38 | 19 |
| 16:37:00 | 617 | 38 | 15 |
| 18:26:00 | 35 | 35 | 8 |

„Nachher“ ist auf dem Stand mit `export-reste` (#1526) gemessen. Ohne `export-reste` blieben um 12:00:00 68 bzw. 49 Felder; der Unterschied ist die Satzfolge
der Nachrichten zweier Manager. Die beiden anderen Startuhren ändert `export-reste` nicht.

- **Erster abweichender Zug (16:37:00): Nr 27923** (Nummer in `mitschnitt/zuege-original.tsv.gz`). Minute 58, Heim in Unterzahl (4), Verletzung beim
  Gast (Nr 27889–27911); bis Nr 27922, der ersten Heimchance, sind alle Züge gleich. Zu Nr 27923 zieht das Original die zweite Heimchance
  `lrandom(1, 20)`, das Remake schon `lrandom(0, 60)`. Das Original zieht insgesamt drei Heimchancen und eine Gastchance (Nr 27922–27925, Datei
  0xA39D/0xA3D1): vier gegen vier, das Torbudget 3 : 1 wird nicht geviertelt (Datei 0xA305–0xA31B). Das Remake rechnete vier gegen fünf und
  zog nur eine Heimchance. Im Beobachterlauf vergehen nach der Verletzung rund 27 s bis zur nächsten Änderung in derselben Spielminute
  (`strafbank.tsv.gz`), passend zur offenen Aufstellung.
- **Nachher (mit `EM_VERLAUF_MEISTERREST=1`):** alle 2.930 rand- und 28.231 lrandom-Züge gleich in Grenzen und Ergebnis.
- **12:00:00:** dieselbe Ursache (Verletzung in Minute 51). Dazu ein zweiter Unterschied ohne Wirkung im Spiel: Der Spieltagsablauf leert
  am Ende die Strafbank der Vereine aller sechs Managersätze (Datei 0x377F7–0x37831), also über die freien Sätze auch die von
  Vereinssatz 0 (0x32/0x33 = 5/0 statt 4/0D). Ebenfalls behoben.
- **18:26:00:** andere Ursachen. 27 der 35 Felder sind Werbewerte aus der Meisterrunde der Vorsaison (`EM_VERLAUF_MEISTERREST=1`).

**Verbleibende Felder** (mit `EM_VERLAUF_MEISTERREST=1`):

| Ursache | 12:00:00 | 16:37:00 | 18:26:00 |
|---|---:|---:|---:|
| Stehengebliebener Strafbankeintrag (#1412 Punkt 1, im Remake behoben): Verletzter, Aufstellung, Teamwerte | 5 | 8 | 4 |
| Torhüter auf der Transferliste verliert seine Gegentore (`Player.ApplyNewSlot` setzt 0; 0x42CB1 kopiert Pool +0x1B, Datei 0x42E93) | 0 | 0 | 4 |
| Nachrichtenblock D294: Art der Verletzung ohne Klammern (0x05B1A hängt „ (“ Art „)“ an, DGROUP 0x4855/0x4858), dazu Stapelreste hinter dem Text | 14 | 7 | 0 |

Proben mit geändertem Code (nicht im PR): Heilt das Remake den Verletzten nach dem Spiel wie das Original, entfallen 5, 7 und 2 Felder der ersten
Zeile. Es bleiben Verein 8 `+0x32` (16:37:00) sowie Teamwerte und „eingesetzt“ des Spielers (18:26:00), weil die Probe ihn nicht wieder
einsetzt; dass das Original das tut, steht im Abschnitt „Strafbank“. Behält der Torhüter seine Gegentore, entfallen alle 4 Felder der zweiten
Zeile. Die dritte Zeile ist nur gelesen.

**Nachtrag (Spur `verlauf-reste`, 29.12.2026):** Ein Torhüter vom Pool behält auf der Transferliste seine Gegentore, und die Meldung zur Verletzung
außerhalb des Spieles lautet „NAME  (Art)“. Felder danach, ohne und mit `EM_VERLAUF_MEISTERREST=1`: 12:00:00 37 und 18, 16:37:00 34 und 11, 18:26:00 31 und 4;
FILE84 Tag 1–6 und FILE52 unverändert. Im Spiel öffnet sich nach der Verletzung jetzt auch die Aufstellung; `verlauf-tag` spult mit Enter vor und
rechnet wie nach dem Verlassen ohne Änderung. Nach dem Review (Vereine ohne Reihe, Vereinsfelder beim Verlassen der Aufstellung) sind alle Zahlen
gleich geblieben, auch FILE73 Tag 1–15, FILE52 Tag 1–8 und `file80-weltkugel` Tag 1–10.

**Damals nicht erklärt:** `file73/` TAG01–TAG15 mit rund 300 bis 1.065 Feldern; geklärt im Abschnitt „Verlauf ab FILE73 geklärt“.

**FILE84 Tag 1: 6 Felder mit `EM_VERLAUF_MEISTERREST=1`, 156 ohne** (Stand mit `export-reste`). Die 6 Felder sind dieselben wie dort (Abschnitt „Nachrechnung
`export-reste`“): Rekordgegner +0x114/+0x115 und vier Zeilen Stapelreste. Ohne `export-reste` stieg die Zahl durch die Neuzählung um ein Feld (mit Schalter
26 → 27, ohne 176 → 177): Kaderplatz Satz 0 Platz 10 „eingesetzt“ stand auf 1 statt 0, weil der Import die eingesetzten Spieler seines Hilfsaufbaus stehen ließ
(`Club._dressed`). `export-reste` hat das behoben (`Club.ForgetDressed`). Tag 2–6: mit Schalter 29, 0, 0, 0, 0, ohne
30, 23, 1, 1, 1, wie auf `main` ohne diese Spur.

## Mitschnitte FILE84 und Modus 1 vollständig (Runde 34, Spur `dosbox-mitschnitt`, #1382, #1392)

Stand 22.12.2026. Jeder Tag beider Verläufe hat jetzt einen Mitschnitt von rand und lrandom. Soll 14 Tage, Ist 14; jeder nach dem
Mitschnitt gesicherte Stand ist bytegleich mit dem abgelegten. Pfade im Referenz-Repo unter `original/spielstaende/verlauf/`.

| Tag | Ausgang | rand | lrandom | Ablage |
|---|---|---:|---:|---|
| FILE84 Tag 3 | TAG02 | 3.136 | 28.125 | `file84/mitschnitt/tag03/` |
| FILE84 Tag 4 | TAG03 | 3.196 | 27.661 | `file84/mitschnitt/tag04/` |
| FILE84 Tag 5 | TAG04 | 2.041 | 27.376 | `file84/mitschnitt/tag05/` |
| FILE84 Tag 6 | TAG05 | 1.775 | 25.781 | `file84/mitschnitt/tag06/` |
| Modus 1 AUTO08 | TAG07, „auto“ | 1.848 | 11.260 | `file80-weltkugel/zweite-saison/mitschnitt-auto08/` |
| Modus 1 TAG00 | FILE80 | 1.594 | 11.514 | `file80-weltkugel/mitschnitt/tag00/` |
| Modus 1 TAG01 | TAG00 | 1.360 | 11.493 | `file80-weltkugel/mitschnitt/tag01/` |
| Modus 1 TAG02 | TAG01 | 1.518 | 11.431 | `file80-weltkugel/mitschnitt/tag02/` |
| Modus 1 TAG03 | TAG02 | 1.387 | 11.520 | `file80-weltkugel/mitschnitt/tag03/` |
| Modus 1 TAG04 | TAG03 | 870 | 11.541 | `file80-weltkugel/mitschnitt/tag04/` |
| Modus 1 TAG05 | TAG04 | 1.154 | 8.675 | `file80-weltkugel/mitschnitt/tag05/` |
| Modus 1 TAG06 | TAG05 | 742 | 8.841 | `file80-weltkugel/mitschnitt/tag06/` |
| Modus 1 TAG07 (Saisonwechsel) | TAG06 | 8.284 | 9.698 | `file80-weltkugel/mitschnitt/tag07/` |
| Modus 1 TAG10 (abgewiesen) | TAG09 | 0 | 0 | `file80-weltkugel/zweite-saison/mitschnitt-tag10/` |

Schon vorher lagen FILE84 Tag 1 und 2 (Runde 33) sowie TAG08 und TAG09 (Abschnitt „Modus 1 ab der zweiten Saison“). Gezählt sind die
Züge ab dem Hauptmenü nach dem Laden bis zum Hauptmenü nach dem Tag, bei AUTO08 samt „auto“.

- **„auto“ im WM-Kader zieht rand:** 174 Züge vor dem „Tag weiter“, je Platz (29) sechs: 0x49085, 0x4909B, 0x490B1, 0x490CA
  (Funktion 0x4907A) und 0x42E54, 0x42F34 (Funktion 0x42CB1). rand danach `0x0F524B72`, lrandom unverändert 3.204.375. Erster Zug
  des WM-Tags: 0x3F408.
- **Einschränkung FILE84 Tag 4, Zug 8807 (lrandom):** Der Stapel wurde verschoben gelesen; Stelle und Grenzen sind ungültig, der
  Zustand stimmt. Vermutlich 0x09FB9 mit Obergrenze 7 (vor 0x0A000 steht an diesem Tag sonst immer 0x09FB9). Alle anderen
  Aufrufstellen sind zugeordnet.
- **Wiederholte Läufe:** Drei Läufe brachen an der Bedienung ab und liefen beim zweiten Versuch vollständig (FILE84 Tag 6: Mauszeiger
  nach dem Spieltag nicht gefunden; AUTO08 und TAG00: Klick auf der WM-Tabelle verloren). `seiten` klickt deshalb jetzt nach, wenn
  das Bild 30 s gleich bleibt; das griff danach in vier Läufen (TAG00, TAG01, TAG04, TAG07).
- **Laufzeit:** FILE84 rund 22–25 min je Tag, Modus 1 9–16 min, abgewiesener Tag unter 2 min.

Werkzeug: Ablauf `weltkugel-auto-mitschnitt`; `felder` prüft die Adressen vor dem Start (Hexziffern, Doppelwort innerhalb von DGROUP,
keine doppelten).

## Modus 1 ab der zweiten Saison (Runde 33, Spur `dosbox-weltkugel`, #1360, R33-E3 = D)

Frage: Wo kehrt die WM-Schleife im Modus 1 („nur Weltkugel“) ab der zweiten Saison zurück, und ernennt das Original bei jedem
„Tag weiter“ ohne Fortschritt neu (Etat +500.000 DM)? Grundlage: `file80-weltkugel/TAG07`–`TAG10` (14.04.1995, Tageszähler und
Index 217, je Stand Konto Satz 5 +1.500.000 Drittel). Daten: Referenz-Repo `original/spielstaende/verlauf/file80-weltkugel/zweite-saison/`
(kaaasi/eishockey-manager-referenz#63).

**Ergebnis: Das Original hängt nicht. „Tag weiter“ wird abgewiesen, weil der WM-Kader leer ist; den Etat bucht das Laden.**

| Lauf (Ablauf) | Ausgang | nach dem Laden | nach „Tag weiter“ | gesichert |
|---|---|---|---|---|
| `weltkugel-felder` (zweimal „Tag weiter“ in einem Lauf) | TAG07 | Konto 19.200.000 (Datei 17.700.000), Index 217 | beide Male kein Feld geändert | = TAG08 (SHA-256) |
| `weltkugel-mitschnitt` mit Speicher-Haltepunkten | TAG07 | wie oben | keine Schreibzugriffe auf 0xA70E, 0xD0BA, 0xA055, 0xA969; rand/lrandom gleich | = TAG08 |
| dasselbe (Wiederholbarkeit) | TAG08 | Konto 20.700.000 | wie oben | = TAG09 |
| `weltkugel-auto` (Mannschaft → „Spieler in WM-Kader“ → „auto“, dann „Tag weiter“) | TAG07 | wie oben | Index und Tageszähler 219, Konto unverändert | Montag 16.04.1995 |

- **Laden:** em.exe ruft den Tageslauf genau einmal auf (Datei 0x43B09, Argument „geladen“); auch jeder fertige Tag springt
  an seinen Anfang zurück (0x56672 → 0x54CEE). Im Modus 1 sucht 0x54CEE–0x54D0E den nächsten Tag mit Tagesbyte 0x10 (Index
  217 hat 0x10, also kein Weiterzählen), setzt die Ernennung (DGROUP 0xD0BA = 1, Datei 0x54D19), bucht in der
  Ernennungsschleife ab 0x553FF den Etat auf Satz 5 (0x554A6) und betritt über 0x554CF die WM-Schleife (0x55570, Manager 5 ab
  0x55584). Die Schreibzugriffe beim Laden (`mitschnitt.tsv.gz`, Zeilen `schreibt_ohne_halt`) folgen genau dieser Reihenfolge.
  Daher kommt die +500.000-DM-Stufe der Kette TAG07 → TAG10: jeder Stand ist ein neuer Start mit Laden, nicht ein „Tag weiter“.
  Die Würfe 0x554FD–0x55557 entfallen (DGROUP 0x9EDA = 0x3E ≠ 0xFD).
- **Rücksprungstelle:** Die WM-Schleife kehrt nicht zurück. Sie steht im Hauptmenü von Manager 5 (Aufruf Datei 0x555A3). Das
  Menü prüft beim Klick aufs Vereinslogo (Datei 0x454B4–0x454F2) für DGROUP 0xA70E = 5 die Zahl der Spieler im WM-Kader
  (0x4BE17(5, 0): Plätze ab DGROUP 0x5DC3 + 5 · 0x618 mit Byte +0xF ≠ 0). Bei weniger als 10 zeigt es nur die Kurzmeldung
  0x0C0B8 („Wollen Sie die WM wirklich / mit SO wenigen Spielern bestreiten ?“, ≈ 1,4 s) und springt in die Menüschleife
  (0x4535B) zurück. Der WM-Kader von Satz 5 hat in TAG06 29 Plätze, ab TAG07 (nach dem Saisonwechsel) 0.
- **Gegenprobe:** Mit „auto“ (29 Plätze) läuft der Tag wie in der ersten Saison: zwei Kalendertage weiter, Konto unverändert, also keine neue
  Ernennung (Weg laut Code 0x555B7 → 0x55670 → 0x55724 → 0x55570, nicht mitgeschnitten).
- **Kurzmeldung:** In diesen Läufen nicht beobachtet, nur aus dem Code abgeleitet (0x454B4 ff.; das erste Bild kommt 1,9 s nach dem
  Klick). Dieselbe Meldung zeigt das Original am leeren WM-Kader der ersten Saison (Bild `file11_11`, 14.04.1994).
- **Offen:** wo der Saisonwechsel den WM-Kader von Satz 5 leert (nicht gesucht).

**Remake (Spur `weltkugel-kader`, R33-E3 neu = A):** Der Saisonwechsel beendet das Amt und leert damit den Kader (vorher schon so).
`GameSession.RequestDay` weist „Tag weiter“ mit weniger als 10 Spielern ab. Jedes Laden (HOK und Remake-Spielstand) ernennt im
Modus 1 erneut (Schalter „WM-Spiele“, Markierung Deutschlands; `GameState.ReappointNationalCoachAfterLoad`), bucht aber **keinen** Etat.

**Erwartete Abweichung (Nutzer 22.12.2026):** Dass das Original den Etat bei jedem Laden erneut gutschreibt, ist ein Fehler und bleibt im
Remake korrigiert (`[ABWEICHUNG]`); der Etat wird genau einmal je Ernennung gebucht. In TAG07 → TAG08, TAG08 → TAG09 und TAG09 → TAG10
liegt deshalb das Konto von Satz 5 (965B Satz 5 +0x18F) um 1.500.000 Drittel-DM unter dem Original. Nur dieses Feld ist
ausgenommen, alle übrigen sind im Export gleich (0 Abweichungen; `EM_VERLAUF_OHNE_AUTO=1`, `WeltkugelZweiteSaisonTests`). Für
`emtool hok diff --toleranz` lautet die Zeile `965B +0x18F-0x192 satz=5 # Etat je Laden`. Dasselbe gilt für jeden anderen Tag dieses
Verlaufs, denn jeder beginnt mit einem Laden.

„auto“ summiert die Poolwerte (0x3CC01) statt der Werte des Kaderplatzes: 28 von 29 Spielern wie in AUTO08, in derselben Folge.
**Nicht feldgleich** ist der gespielte WM-Tag TAG07 → AUTO08 (449 Felder ohne das Konto, #1392); auch TAG00 → TAG06 weichen je Tag
in 133–277 Feldern ohne das Konto ab, ohne neue Regel dieser Spur. Bekannte Ursachen: das Gehalt am Kaderplatz des Satzes 5
(`[APPROX]` in `NewNationalSlot`) und PURVES, den der Import nach dem Namen der Datenbank für einen Ausländer hält, während Pool
+0x13 im Stand 0 ist. Die Zugfolge des WM-Tags nach „auto“ steht im Abschnitt „Mitschnitte FILE84 und Modus 1 vollständig“.

Werkzeug: Schritt `felder` in `ablauf.ps1` (DGROUP-Doppelwörter nur lesen), Abläufe `weltkugel-felder`, `weltkugel-mitschnitt`,
`weltkugel-auto`, Speicher-Haltepunkte `ablaeufe/weltkugel-schreiber.txt` (vier Felder mit Halt ab dem Hauptmenü liefen
ohne Bremsen, weil der Tag nichts rechnet). Feste Code-Haltepunkte an 0x54CEE, 0x553FF, 0x554CF sind nicht gesetzt: der
Tageslauf liegt im Overlay 0x130, dessen Lage im Overlay-Puffer wechselt; die Felder oben werden genau an diesen Stellen
geschrieben. Laufzeit je Lauf 1,5–2,5 min, aus der Claude-Sitzung gestartet.

## Verlauf Saisonwechsel (Runde 33, Spur `dosbox-saison`, R33-D4 = A)

Stand 21.12.2026, lokale Claude-Code-Session auf JK-NUC6CAY, Läufe direkt aus der Sitzung (`--noconsole`, #1335). Ablage:
Referenz-Repo `original/spielstaende/verlauf/file84/` und `verlauf/file80-weltkugel/` (kaaasi/eishockey-manager-referenz#62).

**Ausgangsstand FILE84:** Hot-Seat, zwei Manager, Modus 4, Manager 0 am Zug, 15.04.1994 (Markierungstag: das Original zählt beim
Laden auf den 16.04. weiter und rechnet dabei einen Tag samt Tagesabschluss). Ablauf je Tag `tag-sichern-2m`: zweimal
`weiter` (Vereinslogo des Managers am Zug, bis es wirkt), Tagesablauf, Seiten; die Vertragsverhandlungen des Saisonwechsels
(Kölner 1, Weißwasser 22) nimmt `seiten` mit „Mach ich!“ an. Tag 1 ist der Saisonwechsel (16.04. → So 10.09.1994: WM-Schleife,
Saisonende, Saisonwechsel), Tag 2–6 die ersten Tage der Saison 1994/95 bis zum 24.09. (mehr als 3 Spieltage).

**Wiederholbarkeit:** Lauf B: TAG01 bytegleich, TAG02–TAG06 nur in Satz-Enden des Nachrichtenblocks D294 anders (Bytes hinter
dem Text, „ungedeutet“, +0x4E–0x56). Ein dritter Lauf von Tag 2 ergab dort einen dritten Wert: Speicherreste des Originals,
die von der Laufzeit abhängen. Alle gedeuteten Felder und alle Zustände der Zufallsströme sind in allen Läufen gleich; die
Stände des Originals sind damit inhaltlich reproduzierbar, aber nicht bytegleich.

**Abgleich mit dem Remake** (`verlauf-remake.ps1 -Modus einzeln`, Spielcode `main` `9185f5e8`), Zustände des Originals aus
`original-zustand/zustand.txt`, Zugzahlen des Originals aus den Mitschnitten (Tag 1 und 2). Der Ablageordner `remake-90602ebf/` im
Referenz-Repo ist nach einem lokalen Commit vor dem Rebase benannt; der Spielcode ist `9185f5e8` plus das Szenario
`verlauf-tag` aus diesem PR (der Head erzeugt die Zugprotokolle Tag 1 und 2 zeilengleich):

| Tag | Datum | rand-Züge Original / Remake | lrandom-Züge Original / Remake | rand nach dem Laden O / R | rand nach dem Tag O / R | lrandom nach dem Tag O / R | Felder | neu | Rundreise |
|---:|---|---:|---:|---|---|---|---:|---:|---:|
| 1 | 10.09.1994 | 15.838 / 14.477 | 2.425 / 2.192 | `0x8B8C5DB3` / `0xB577B4DE` | `0x0311BF45` / `0x0A03D756` | 1.277.975 / 1.188.119 | 2.005 | 2.001 | 111 |
| 2 | 13.09. | 3.377 / 3.272 | 27.914 / 27.914 | `0xB7F391E9` / gleich | `0x976F9D0E` / `0xDEC0F541` | 1.413.143 / gleich | 260 | 260 | 0 |
| 3 | 17.09. | – / 3.070 | – / 28.125 | gleich | `0x5675DAA9` / `0x9B41830B` | 1.604.375 / gleich | 356 | 356 | 0 |
| 4 | 20.09. | – / 3.126 | – / 27.661 | gleich | `0x37C5793D` / `0xFC906EF3` | 1.419.287 / gleich | 253 | 253 | 0 |
| 5 | 22.09. | – / 1.850 | – / 27.376 | gleich | `0x63CAFE46` / `0xFB49D43F` | 646.167 / gleich | 203 | 203 | 0 |
| 6 | 24.09. | – / 2.535 | – / 8.907 | gleich | `0x614EBFD8` / `0x6E34D420` | 2.191.127 / 2.418.199 | 534 | 533 | 1 |

lrandom nach dem Laden an allen Tagen beidseitig 3.204.375. Rundreise Tag 1 (FILE84 laden, ohne Tag exportieren): 111 Felder,
erwartet, weil das Laden am Markierungstag schon einen Tag rechnet (Kursverlauf, Tageszähler, Tag, Zinskonto, Nachrichten). Rundreise
Tag 6 (TAG05 vom 22.09. laden, ohne Tag exportieren): 1 Byte, Europapokal-Kopf 0x7B0 (Runden +0x4, ungedeutet) 00 → 01;
Import/Export des Remake ändern es, TAG04 hat keine Abweichung. Deshalb ist es an Tag 6 nicht „neu“ (534 → 533); Befund #1362
an Spur `verlauf-saison-fix`.

**Erste Abweichungen (Ursachen, die Felder dahinter sind Folgen):**

- **Börsentag je Manager (#1355, P3):** Das Original rechnet den Börsentag 0x5784A im Tagesabschluss **jedes** Managers, das
  Remake nach der Entscheidung #188 nur einmal je Kalendertag. Tag 2: die ersten 2.459 rand-Züge (Jugend, Spieltag, Baufirmen
  von Manager 0) und alle 27.914 lrandom-Züge sind nach Strom, Grenzen und Ergebnis gleich; Zug 2.460 ist im Original
  `rand(0, 400)` an 0x579B2 (Börse bei Manager 0), im Remake schon die Werbebewertung. Beim Laden von FILE84 fehlen dem Remake
  dadurch 21 rand-Züge (Zustand nach dem Laden = Original vor Nr 729). An Tag 3–6 ist es dasselbe Muster (Kursverlauf D0F4,
  Basiswert 01FD und Kurstendenz A891/A895 an jedem Tag vorn). Mit zwei Managern belegt ein Verlauf deshalb nur den Tag bis
  zum ersten Tagesabschluss; Optionen in #1355.
- **Würfe Deutschland nach dem Laden am Markierungstag (#1354, P2):** Tag 1 zieht das Original nach dem Menü der WM-Schleife
  (0x44E3F) sofort die sechs Würfe 0x554FD/0x5552A/0x55557 und spielt danach die WM; das Remake würfelt erst nach den
  WM-Spielen (29.04.). Die lrandom-Folge der WM ist bis Zug 155 gleich, dann andere Grenzen (Folge der Länderwerte). Hängt mit
  #1331 (WM-Schleife nach dem Laden) zusammen.
- Feldgruppen Tag 1 (neu): Spielerpool 541, Vereinssätze 456, Kopf-an-Kopf 393, Tabellensätze 194, Werbeangebote 183,
  Kursverlauf 79, Kaderplätze 62, Nachrichten 32, Gruppenpaarungen 14, sonst ≤ 11. Tag 2–6 vor allem Kursverlauf, Nachrichten,
  Kaderplätze (Tendenz, Stärken, Marktwerte), an Tag 6 zusätzlich Vereinssätze und DEB-Pokal. Einzeln bewertbar sind sie erst,
  wenn die beiden Ursachen oben behoben oder für den Vergleich ausgeschaltet sind; keine eigenen Issues je Feld.

**Vom Vergleich ausgenommen (R33-E4 = B, #1366):** Nach dem Saisonwechsel findet die Werbebewertung des Originals (0x44A48,
Meisterrunde über die Play-off-Liste DGROUP 0x5D3B mit [0xCFFA] = 0xFF, 8-Bit-Umlauf über DGROUP 0x5E3A) Reste der Vorsaison
und wertet deren Vereine als „in der Meisterrunde“ (FILE84 Tag 1: Platz 7 = Satz 8 WEIßWASSER). Das Remake korrigiert das
(`[ABWEICHUNG]` an `GameState.CurrentParticipation`). Ausgenommen sind deshalb ab Tag 1: Managersatz +0x173 Werbebewertung,
Block C313 Werbeangebote (Beträge) und die Felder, die daraus
folgen (Block C15B Werbeflächen und Werbeeinnahmen im Konto, sobald ein solches Angebot angenommen wird); im Zugvergleich
zählen bei diesen Würfen Strom und Zugstelle, nicht die Grenzen. Tag 1 Zug 2.285 (Werbeangebot 0x3FC4A am 16.04.) gehört nicht
dazu: Dort zählte das Remake die beendete Aufstiegsrunde noch als Meisterrunde; das Original findet sie nach ihrem letzten Termin
nicht mehr (behoben in Fortsetzung 3, siehe unten).

**Nachrechnung `verlauf-saison-fix` (21.12.2026, Cloud, Bash-Nachbau von `verlauf-remake.ps1 -Modus einzeln`, Head von #1365
mit Teil 3):** Zustand nach dem Laden an allen Tagen gleich dem Original. Nach dem Tag: Tag 2–5 rand und lrandom gleich
(`0x976F9D0E`/1.413.143, `0x5675DAA9`/1.604.375, `0x37C5793D`/1.419.287, `0x63CAFE46`/646.167); Tag 1 lrandom gleich, rand
`0x9BDE8308` statt `0x0311BF45` (17.102 statt 15.838 rand-Züge); Tag 6 rand `0xB082EE03`, lrandom 2.418.199 statt 2.191.127.
Felder Tag 1–6: 1.101, 84, 109, 60, 60, 318 (Rundreise Tag 1: 128, sonst 0). Übrig an Tag 2–5 außer den ausgenommenen Werbefeldern:
D294 Nachrichten in anderen Sätzen (das Original legt die neuen Meldungen hinter zwei ältere Sätze, das Remake ab Satz 0) mit
den Meldungsnummern Pool +0x1E als Folge; Tag 4 Kaderplatz Satz 0 Platz 29 „eingesetzt“; Tag 5 Markt-Platz 0 (Satz 4) und
Besitzer Pool 117/187.

**Nachrechnung Fortsetzung 3 (21.12.2026, Cloud, Head von #1365):** Zwei Befunde behoben. (1) Werbebewertung: Die
Aufstiegsrunde zählt nach ihrem letzten Termin nicht mehr als Meisterrunde (0x44A48 über 0x31CD5 ohne Treffer); Tag 1 rand-Folge
damit gleich bis Nr 5965 (rand-Zug 2.790, vorher 2.284). (2) Nachrichtenspeicher D294: Die Restlaufzeit zählt einmal nach den
Managermenüs eines Tages (Datei 0x54EF7–0x54F94), nicht je Kalendertag; der Export führt die Sätze des importierten Stands weiter
(erster freier Satz 0x4B101, Freigabe +0 bis +2 = 0, Tausch nach Schlüssel +1 0x4B127, Text „Datum^Zeilen^“). Felder Tag 1–6:
1.015, 30, 23, 2, 60, 318. Übrig an Tag 2–4 nur ausgenommene Werbefelder (Managersatz +0x173, C313) und die Speicherreste hinter
dem Text neuer Meldungen (Tag 2, „ungedeutet“ +0x45–0x70, wie in Lauf B von Lauf zu Lauf verschieden); Tag 3 nur Werbefelder.
Offen als Befunde: Tag 1 ab Nr 5966 Saisonschleife 0x26F20 je Manager (#1379, behoben in Runde 34, unten), Tag 4 Kaderplatz 29 „eingesetzt“ (#1380), Tag 5
Marktnachschub (#1381), Tag 6 rand/lrandom (#1382, Mitschnitt seit Runde 34). Verlauf FILE52 Tag 1–8 weiter 0 Felder.

**Nachrechnung `saisonschleife` (Runde 34, #1379, Cloud):** Tag 1 rand nach dem Tag `0x0311BF45`, alle 15.838 rand- und 2.425
lrandom-Züge gleich in Grenzen und Ergebnis – mit dem Vergleichsschalter `EM_VERLAUF_MEISTERREST=1` (`GameState.ChampionshipRemnant`),
der für Manager 1 den in R33-E4 = B ausgenommenen Fehler der Werbebewertung nachrechnet; ohne Schalter läuft die Folge gleich bis
rand-Zug 15.585 (Nr 18760, erstes Werbeangebot von Manager 1). Ursachen außer der Saisonschleife 0x26F20: neue Namen 0x5ACA0 (Vereinssatz
statt Index, Deutschland neu gezogen, nur Namen der Plätze davor sperren; Platz 179 in beiden Runden, hier verdeckt, weil er dem
Managerverein 3 gehört), kein Zug für den Spielplan, kein Hauptmenü-Zug zwischen
Saisonende und Saisonwechsel, Verhandlungen vor der Sommerpause, Auslosung des DEB-Pokals und Poolverteilung nach Vereinssatz,
Umverteilung 0x07C7E nach den Auslosungen (Datei 0x56631), Werbebewertung der Bestenliste für den Manager des Eintrags (0x5D4C2 stellt
0xA70E um). Felder Tag 1: 1.015 → 62 (mit Schalter; 212 ohne; zusammen mit den Ländersätzen und der Ausländerkennung aus `wm-kader`), Reste: Teamwerte
Deutschlands (#1407, 1), Managersatz +0x1A/+0xF3 (#1408, 4), Satznummern und Tabellen (#1409, 23), Kaderplatz +0x1B (#1410, 24),
Nachrichten Satz 2 (#1411, 10). Tag 2–6 mit Schalter
29, 0, 0, 0, 0, ohne 30, 23, 1, 1, 1 (zusammen mit #1380–#1382); FILE52 Tag 1–8 weiter 0. Der Listenwechsel zählt im Verlauf wie das
Original (`TransferMarket.OriginalListRounds`, im Spiel korrigiert, `docs/transfer.md`); `EM_VERLAUF_LISTENWECHSEL_SPIEL=1` rechnet ihn wie
das Spiel (an diesen Tagen ohne Unterschied).

**Nachrechnung `saison-reste` (Runde 35, Cloud):** Felder Tag 1 mit Schalter 56 → 27 (der Stand nach Runde 34 war durch andere Spuren schon
56 statt 62), Tag 2 weiter 29, Tag 3–6 und FILE52 Tag 1–8 weiter 0, `file80-weltkugel` TAG07 5 → 2, Zugfolgen gleich. Behoben: Teamwerte Deutschlands
ohne Bundestrainer (#1407; Import und Export lasen sie nur im Amt), Saisonverlauf DEB-Pokal und Kennzeichen +0xF3 (#1408, #1429), Energie der
Kaderplätze an Spieltagen ohne eigenes Spiel (#1410), Neuaufstellung von Satz 0 im Modus „nur Weltkugel“ (#1430; der Import schaltete „automatisch
aufstellen“ ab). Übrig an Tag 1: Satznummern und Tabellen (#1409, 17), Nachrichten Satz 2 (#1411, 10). Übrig an TAG07: Konto Satz 5 (Etat je Laden, bewusst
anders) und die Anzeigereihe 0xA88D (0x36 → 0x3E, ohne Issue).

**Nachrechnung `export-reste` (Runde 35, Cloud):** Felder Tag 1 mit Schalter 26 → 6, Tag 2 weiter 29, Tag 3–6 und FILE52 Tag 1–8 weiter 0,
`file80-weltkugel` TAG07 3 → 2, Zugfolgen gleich. Behoben: Satznummern in 0xA88D und Kaderplatz +0x16 (#1428, #1409), Reihe des Rückkehrers vom
Markt (Kaderplatz +0x15), Tabellensicherungen der Absteiger, Zwangsabstieg in 0xCED8, Linienwechsel-Modus ohne Spiel (Z-40), Nachrichten Satz 2 (#1411). Dessen
Meldung trug zudem das falsche Datum: In Schritt (c) der WM-Schleife gilt der Tag der Spiele, nach dem Laden am Markierungstag mit
Zählerversatz. Übrig an Tag 1: Managersatz +0x114 und +0x115 (Rekordgegner; das Original zeigt nach dem Satztausch einen fremden Verein, hier bewusst
der wirkliche Gegner) und vier Zeilen Stapelreste hinter dem Text von Satz 2. Tag 2: nur solche Stapelreste (Sätze 2–5), im Original von Lauf zu
Lauf verschieden (Lauf B). Übrig an TAG07: Konto Satz 5 (Etat je Laden) und Saisonverlauf +0x18 (R35-E3), beide bewusst anders.

**Mitschnitt „nur Weltkugel“ nach dem Laden (für `laden-zuege-2` Teil 2):** FILE80 und FILE81 (Modus 1, ein Manager,
14.04.1994) sowie zwei weitergespielte Stände (28.04.1994 und 14.04.1995) mit `ablauf.ps1 -Mitschnitt -Ablauf laden-zustand`:
in allen vier srand, 625 lrandom und 1 rand der Titelanimation, nach dem Laden 2 Züge an 0x437D5 und der Hauptmenü-Zug
0x44E3F, **keine Würfe an 0x554FD–0x55557**; rand danach `0x1C85A748`, lrandom 3.204.375. Einen Menüstand vom 13. oder 29.04.
gibt es im Modus 1 nicht: jedes „Tag weiter“ geht dort zwei Kalendertage weiter (14., 16., … 28.04.), dann auf den 14.04.1995,
wo das Datum stehen bleibt, solange der WM-Kader leer ist (Abschnitt „Modus 1 ab der zweiten Saison“). Ob ein solcher Stand die Würfe beim Laden zöge, lässt sich mit diesem Weg nicht messen.

**Werkzeug:** `ablauf.ps1` mit Schritt `weiter` (Hot-Seat-Abgabe mit Wiederholung bei verlorenem Klick), Annahme der
Vertragsverhandlung in `seiten` (`Find-EmNegotiation`), Fensterbild, wenn der Debugger-Build kein DOSBox-Foto schreibt;
Abläufe `tag-sichern-2m`, `tag-zustand-2m`, `tag-mitschnitt-2m`, `laden-zustand`. Szenario `verlauf-tag`: bei Hot-Seat
gibt „Tag weiter“ zuerst nur an den nächsten Manager ab; das Szenario klickt weiter, bis sich das Datum ändert, und nimmt
Vertragsverlängerungen wie „Mach ich!“ an. Laufzeit der Mitschnitte: Tag 1 20 min, Tag 2 25 min.

## Ergebnis Teil 3 (Runde 32, Abnahme R32-D4 = A)

**Abnahme D4 erfüllt:** Verlauf FILE52 über 8 Tage, Modus `einzeln`, Remake `main` `ce7beede` (Skripte vom PR-Head): an allen 8 Tagen
rand- und lrandom-Zustand nach dem Laden und nach dem Tag gleich dem Original (`original-zustand/zustand.txt`), **0 abweichende
Felder**, davon 0 neu, **Rundreise 0 Felder** für FILE52 und TAG01–TAG08 (FILE52–TAG07 im Lauf als Ausgangsstand je Tag, TAG08 einzeln mit
Szenario `verlauf-tag` ohne Tag nachgeholt). Erwartet: keine
Diffs – keine gefunden, keine Issues.

| Tag | Datum | rand-Züge (Original = Remake) | lrandom-Züge | rand nach dem Tag | lrandom nach dem Tag | Felder | neu | Rundreise |
|---:|---|---:|---:|---|---:|---:|---:|---:|
| 1 | 13.09. | 1.706 | 25.791 | `0x72D4A30F` | 3.399.447 | 0 | 0 | 0 |
| 2 | 17.09. | 2.571 | 26.137 | `0x145F79BC` | 807.959 | 0 | 0 | 0 |
| 3 | 20.09. | 1.951 | 26.203 | `0x615158A8` | 1.395.991 | 0 | 0 | 0 |
| 4 | 22.09. | 1.588 | 25.301 | `0x6F9FA2E5` | 3.679.767 | 0 | 0 | 0 |
| 5 | 24.09. | 1.303 | 22.603 | `0xB231E870` | 704.791 | 0 | 0 | 0 |
| 6 | 27.09. | 1.922 | 23.639 | `0x12EF1A57` | 3.160.343 | 0 | 0 | 0 |
| 7 | 01.10. | 1.868 | 25.505 | `0x96D203AD` | 3.770.135 | 0 | 0 | 0 |
| 8 | 04.10. | 1.458 | 25.985 | `0xD6E88D67` | 1.539.095 | 0 | 0 | 0 |

Zustand nach dem Laden an allen Tagen beidseitig rand `0xB7F391E9`, lrandom 3.204.375 (#1290 behoben). „Felder“ heißt
`emtool hok diff` ohne Toleranzdatei: alle entschlüsselten Blöcke und der Klartextkopf, ohne die je Sichern gewürfelten Felder
(Spielstand-ID, Füllbyte, Startschlüssel; Prüfsummen geprüft). Die Dateien selbst sind deshalb nicht bytegleich (rund 44.000 Byte
anders, Verschlüsselung mit neuem Schlüssel), inhaltlich gleich.

- **Zugfolge:** `tools/dosbox/zuege-abgleich.py` gegen die Mitschnitte des Originals (`mitschnitt/tagNN/zuege-original.tsv.gz`,
  Spur `dosbox-debug`): je Tag Gesamtfolge rand und lrandom gleich – Zahl, Strom, Grenzen und Ergebnis jedes Zugs („erste Abweichung
  der Folge: keine; Ergebnisse alle gleich“). rand-Zahl zusätzlich aus den Zuständen über den Borland-LCG nachgezählt (gleich).
  Nur die **Bereichszuordnung** des Remake-Protokolls weicht ab: die Züge des Originals „ohne Bereich“ zwischen Jugend bzw.
  Hauptmenü und Spieltag (0x548D3 `rand(0, 4)` je 25 bzw. 49, 0x3F408 je 63) führt das Remake unter „Spieltag“; je Tag ist die
  Summe gleich, die Tabelle je Bereich meldet dort deshalb „ab Zug 1“. Kein Spielbefund (nur Beschriftung im Protokoll).
- **Modus `kette`** (Tag k ab dem eigenen Export des Vortags): ebenfalls an allen 8 Tagen 0 Felder, Rundreise 0, Zustände gleich.
- **„neu“ (#1296 V-01):** `verlauf-remake.ps1` zieht eine Zeile des Tags jetzt nur ab, wenn die Rundreise dieselbe Stelle **mit
  demselben Remake-Wert** zeigt. An der Ablage von Teil 2 nachgerechnet: neu 271, 861, 289, 797, 457, 474, 327, 183 statt der
  Untergrenze 271, 856, 286, 793, 454, 468, 324, 179 (Unterschied 0, 5, 3, 4, 3, 6, 3, 4 wie im Review). Teil 3 hat keine Zeilen.
- **V-02 (Verdacht):** widerlegt. Probe unter Windows PowerShell 5.1.26100 auf JK-NUC6CAY (Kindskript über `powershell -File`):
  `-DosDate '""'` kommt als leere Zeichenkette an (Länge 0, falsch in `if`), `-DosDate ''` fehlt dagegen ganz („Fehlendes
  Argument“) – genau wie der Kommentar in `tage-sichern.ps1` sagt. Keine Änderung.
- **V-03:** Vorgabeuhr des Szenarios `verlauf-tag` jetzt `1993-09-10T08:00:10` wie die Skripte (nur ohne `EM_VERLAUF_UHR`).
- **srand-Probe dieser Sitzung:** nicht möglich – die Sitzung darf kein Fenster in den Vordergrund holen, `Start-EmGame` bricht mit
  „Fokus verloren“ ab (vorn: Windows Terminal). Für die Nachmessung nicht nötig: das Original ist durch die abgelegten Stände und
  Zustände (+2 s, `original-zustand/`) festgelegt, das Remake rechnet ohne DOSBox. Der eine DOSBox-Start lief allein.
- Laufzeit: je Modus rund 3 min (8 Tage samt Rundreise).

Ablage: Referenz-Repo `original/spielstaende/verlauf/file52/remake-ce7beede/einzeln|kette/` (kaaasi/eishockey-manager-referenz#60):
`vergleich.txt`, je Tag (`tagNN/`) Export, `diff.txt`, `neu.txt`, `rundreise.txt`, `zuege.txt.gz`, in `einzeln/tagNN/` dazu `abgleich.md`.

Was ein späterer Harness (R32-D1 Variante A) noch brächte: dieser Vergleich deckt nur FILE52 im September/Oktober 1993 ab;
Saisonwechsel und weitere Stände braucht der nächste Verlauf (R32-D4 Variante D, Runde 33).

## Ergebnis Teil 2

**Bericht mit Diff je Tag** über den Verlauf FILE52 (8 Ereignistage, Startuhr 09/10/1993 08:00:10, srand + 2 s), Remake `f09a6b1b`.
Erste Abweichung: **beim Laden** – im Hauptmenü fehlen dem Remake zwei rand-Züge (#1290). Erste Abweichung im Spielstand: **Tag 1**,
Kursverlauf und Tagesform (Folgen des rand-Stroms, #1291), Spielzähler (#1293); Ligaergebnisse erst an Tag 2 (#1292).

Weg (`tools/dosbox/verlauf-remake.ps1`, Szenario `verlauf-tag`): Je Tag k lädt das Remake wie das Original `TAG(k−1)` (Tag 1:
FILE52) im Laden-Dialog mit `time(0)` = Startuhr + 2 s, klickt einmal „Tag weiter“, sichert, `emtool hok export`, `emtool hok diff`
gegen `TAGk`. Zusätzlich die Rundreise desselben Ausgangsstands ohne Tag: Felder, die schon dort abweichen, zählen nicht als
Abweichung des Tags („neu“). Im Original liest `ablauf.ps1 -Ablauf tag-zustand` den Zustand von rand (DGROUP 0x5984) und lrandom
(0xE017) im Hauptmenü nach dem Laden und nach dem Tag (nur lesen). Vorweg die srand-Probe dieser Sitzung: 2 von 2 Läufen
`0xB7F391E9` (+ 2 s). **Unter Last kippte die Sekunde einmal** (Tag 2 der Zustandsmessung, während parallel gerechnet wurde:
Startwert 0x6C4D = + 3 s); die Messung ist verworfen und wiederholt. Ein Durchlauf des Remakes über 8 Tage dauert rund 2 min.

| Tag | Datum | abweichende Felder | davon neu | Rundreise | lrandom nach dem Tag | rand-Züge Original / Remake | Ligaergebnisse |
|---:|---|---:|---:|---:|---|---:|---|
| 1 | 13.09. | 287 | 271 | 17 | gleich | 1.706 / 3.632 | gleich |
| 2 | 17.09. | 967 | 856 | 129 | Original + 36 | 2.571 / 4.346 | verschieden |
| 3 | 20.09. | 410 | 286 | 137 | gleich | 1.951 / 3.967 | gleich |
| 4 | 22.09. | 915 | 793 | 144 | Original − 119 | 1.588 / 3.659 | verschieden |
| 5 | 24.09. | 567 | 454 | 145 | Original − 181 | 1.303 / 4.080 | – (DEB-Pokal: andere Sieger) |
| 6 | 27.09. | 584 | 468 | 132 | Original + 202 | 1.922 / 3.696 | – |
| 7 | 01.10. | 430 | 324 | 149 | gleich | 1.868 / 3.779 | gleich |
| 8 | 04.10. | 311 | 179 | 152 | gleich | 1.458 / 3.441 | gleich |

rand-Züge: vom Hauptmenü nach dem Laden bis zum Hauptmenü nach dem Tag, aus den Zuständen über den Borland-LCG gezählt (im
Original ab 5, im Remake ab 3 Zügen nach `srand`). lrandom hat die Periode 15.625 (Schritt (16 x + 0xA7) mod 4.000.000 ab
3.204.375); „gleich“ und die Abstände gelten modulo 15.625 – an den vier Tagen mit gleichen Ergebnissen ist ein Vielfaches davon
unplausibel.

Befunde (Issues für Runde 32):

1. **Züge nach dem Laden (#1290, P2):** Remake `0x38787F0B` (3 Züge), Original `0xB7F391E9` (5 Züge); der Import setzt die Ströme
   nach dem Nachspielen zurück und lässt 0x54E71/0x44E3F weg. An Tag 1 gleicht die Jugendschleife (`random(0, 8)` bis Bedingung)
   den Versatz aus: mit `-Nachziehen 2` sind die Stände bytegleich mit dem Lauf ohne – Zufall, keine Regel.
2. **rand-Überschuss (#1291, P1):** Das Remake zieht je Tag 1.775–2.777 rand-Züge mehr (Original 1.303–2.571). lrandom (Spielkern)
   stimmt an den Tagen mit gleichen Ergebnissen genau; der Überschuss liegt in rand (Zugprotokoll: Bereich „Spieltag“ 2.900–3.700).
   Folgen: Tagesform, Teamwerte, Kursverlauf, Werbeangebote, Kaderwerte weichen ab Tag 1 ab.
3. **Spielergebnisse (#1292, P1):** Liga an Tag 2 und 4, DEB-Pokal an Tag 5, Poolstatistik an Tag 6.
4. **Spielzähler (#1293, P2):** Pool `Spiele`/Tore/Vorlagen und Kader `Spiele je Wettbewerb` weichen auch bei gleichen Ergebnissen ab.
5. **Rundreise nach Spieltagen (#1294, P2):** FILE52 (vor dem 1. Spieltag) 17 Felder, TAG01–07 129–152 (Vereinssätze +0x2F–0x33,
   Angriff des letzten Spiels, Kader `Sperre (Markt)`, `+0x1B`).

Modus `kette` (jeder Tag ab dem eigenen Export des Vortags): Rundreise des Remake-Exports 0–1 Felder, Abweichungen wachsen von 287
(Tag 1) auf 2.114 (Tag 8) – erwartbar, solange die Tage einzeln abweichen; aussagekräftig ist der Modus `einzeln`.
Das Konto des Managers (965B, Drittel-DM nach R31-D3 = A) stimmt an allen 8 Tagen; im Managersatz weichen nur Werbebewertung und
Über-/Unterzahl-Zähler ab (Tage 2, 4–7).

Ablage: Referenz-Repo `original/spielstaende/verlauf/file52/` (kaaasi/eishockey-manager-referenz#55): `original-zustand/`
(srand-Probe, Zustände je Tag), `remake-f09a6b1b/einzeln|kette/` (`vergleich.txt`, je Tag Export, Diffs, Zugprotokoll), dazu
`lauf-b/` (Lauf B von Teil 1, bytegleich mit Lauf A – #1260 Befund 4).

## Ergebnis Teil 1

**Abnahme erfüllt:** `FILE52.HOK` über **8 Tage** aus zwei vollständigen Läufen (A, B) mit DOS-Uhr `09/10/1993 08:00:10` – alle
acht Stände bytegleich (`tage-sichern.ps1 … -Vergleich verlauf-a` → „alle 9 Stände bytegleich“, Rückgabe 0; 9 = Ausgangsstand +
8 Tage). Zwei abgebrochene Vorläufe derselben Sitzung (Gründe unten) lieferten für die Tage 1–4 bzw. 1–6 dieselben SHA-256.

Ablage: Referenz-Repo `original/spielstaende/verlauf/file52/` (`TAG01.HOK` … `TAG08.HOK`, `verlauf.txt`), Beschreibung mit
SHA-256 in `original/spielstaende/README.md` (kaaasi/eishockey-manager-referenz#54, gemergt).

„Tag“ heißt hier ein Klick auf „Tag weiter“: Das Original läuft dann bis zum nächsten **Ereignistag** (Spiel, Pokal, Monatsabschluss),
nicht einen Kalendertag weiter – Abstände 3, 4, 3, 2, 2, 3, 4, 3 Tage, „nächster Spieltag“ laut `hok dump` 2, 3, 4, 5, 5, 5, 6, 7.

| Tag | Stand | Datum (`hok dump`) | Konto Manager 0 | Seiten nach dem Tag |
|---:|---|---|---:|---|
| 1 | `TAG01.HOK` | 13.09.1993 | 500.000 DM | Hauptmenü |
| 2 | `TAG02.HOK` | 17.09.1993 | 597.500 DM | Hauptmenü |
| 3 | `TAG03.HOK` | 20.09.1993 | 597.500 DM | Hauptmenü |
| 4 | `TAG04.HOK` | 22.09.1993 | 695.000 DM | Hauptmenü |
| 5 | `TAG05.HOK` | 24.09.1993 | 695.000 DM | DEB-Pokal 1. Runde („60. Minute“, Verlängerung „65. Minute“), dann Hauptmenü |
| 6 | `TAG06.HOK` | 27.09.1993 | 792.500 DM | drei Seiten, Hauptmenü |
| 7 | `TAG07.HOK` | 01.10.1993 | 320.908 DM | Frage „DEB-Pokal-Auslosung live verfolgen?“ → „Kein Gedanke“, Hauptmenü |
| 8 | `TAG08.HOK` | 04.10.1993 | 320.908 DM | Hauptmenü |

Alle Stände 47.949 Byte, beide Prüfsummen gültig, Manager am Zug 0. Ein Tag dauert 88–110 s (Laden ~26 s, Tagesablauf ~20 s,
Sichern ~30 s), 8 Tage 12,6 min.

## Ablauf `tage-sichern`

Das Original lässt nach dem Sichern nicht weiterspielen („Keinen heutigen Spielstand laden !“, `docs/vorlagen/dosbox-aufnahme.md`).
Deshalb ist jeder Tag ein eigener DOSBox-Start: Stand von gestern mit **derselben** DOS-Uhr laden, „Tag weiter“ (Vereinslogo),
Tagesablauf ohne Eingabe, Seiten per Rechtsklick bis zum Hauptmenü, in Platz D sichern (`ablauf.ps1 -Ablauf tag-sichern`). Ein Tag
hängt also nur von (Stand des Vortags, Startuhr) ab: Für Teil 2 heißt das, das Remake startet je Tag den Zufall aus derselben Uhr
(R31-D2 = A) und vergleicht einen Tag, nicht eine fortlaufende Folge – Abweichungen pflanzen sich nicht über den Zufall fort.

Beobachtung: Die Wiederholbarkeit hielt trotz unterschiedlicher Wanduhr-Laufzeiten der Schritte (Tag 2: 89,8 s in Lauf A, 88,6 s
und 91,3 s in den Vorläufen). [APPROX] Schluss aus dem Verhalten: Die gesicherten Werte hängen nicht davon ab, wie viel emulierte Zeit zwischen
den Eingaben vergeht (kein zeitabhängiger Zufallszug zwischen Laden und Sichern, soweit in 8 Tagen berührt); belegen muss das
die Zugkarte (`re-zufall`). Die Spielstand-ID ändert sich bei jedem Sichern (−22259 → −25525 → …), in beiden Läufen gleich.

## Unterwegs gefunden und behoben

- **Pokalseite mit Verlängerung (Tag 5):** Nach dem Rechtsklick auf „DEB-Pokalspiele … 60. Minute“ folgt dieselbe Seite mit
  „65. Minute“; sie unterscheidet sich nur in Minute und Ergebnissen (weniger als 200 Pixel). Die Seitenfolge wartete auf eine
  „deutliche“ Änderung (Schwelle 200 wegen des Zeigers) und brach nach 120 s ab. Jetzt: Zeiger nach dem Klick in die Ecke, Schwelle
  20 Pixel.
- **Frage „DEB-Pokal-Auslosung live verfolgen?“ (Tag 7):** wartet auf einen Knopf. Neuer Bildschirm `Frage` (zwei
  Fragezeichen-Felder, orange Kante); die Seitenfolge klickt den rechten Knopf, die Verneinung. Gegenprobe an 528 Rohbildern des
  Referenz-Repos: die Signatur trifft nur solche Fragen (Pokal-Auslosung zweimal, „und tschüß…“ zweimal – rechts „Kein Gedanke“ –,
  Leihangebot – rechts „Nein!“).

## #1198 (Review dosbox-probe)

- **B1 Fokus:** `Invoke-EmClick` und `Send-EmKey` prüfen vor jeder Eingabe, dass das DOSBox-Fenster des Starts vorn ist
  (`Assert-EmFocus`, Fenster aus `Start-EmGame`); sonst Abbruch „Fokus verloren“. Mausbewegungen ohne Klick bleiben ungeprüft
  (wirken außerhalb von DOSBox nicht).
- **B2 Eingaben:** `Assert-EmStartValues` prüft `-DosDate` (genau `MM/TT/JJJJ`, gültiges Datum), `-DosTime` (genau `hh:mm:ss`,
  gültige Uhrzeit) und die Pfade für die Autoexec (keine Anführungszeichen, keine Zeilenumbrüche) – in `Start-EmGame` und vorab in
  allen drei Skripten. Gegenprobe: `13/10/1993`, `8:00`, `25:00:00`, Datum mit Zeilenumbruch und Pfad mit `"` werden abgelehnt.
- **B4 Datum nach dem Laden:** EXPORT44 (`hok dump` 15.04.1994, Hauptmenü 16.04.) ist ein im Menü des Markierungstags gesicherter
  Stand: Der Lader zählt dort einen Tag weiter (Datei 0x54D41 → Tageswechsel 0x55204, Markierung 0 oder 255 am Tagesindex DGROUP 0xA969, Prüfung 0x54D5F–0x54D65;
  im Remake `Core/Originalstand/GameState.LoadQuirk.cs`). Normale Stände zeigen das Datum des Spielstands – im Verlauf FILE52 zeigt das Hauptmenü
  nach jedem Tag das Datum, das `hok dump` für den danach gesicherten Stand liest (z. B. Tag 1: „Mittwoch, 13. Sept. 1993“ /
  13.09.1993). README: Pflichtproben mit Markierungstag-Ständen erwarten `hok dump` + 1 Tag.

## Handbuchfrage und Startuhr

- Feste Uhr ist jetzt auch in `pflichtprobe.ps1` Standard (`09/10/1993 08:00:10`, wie `ablauf.ps1`); `-DosDate '' -DosTime ''`
  nimmt die Uhr des Rechners.
- Bei einer Handbuchfrage nehmen beide Skripte die DOS-Uhr 10 s später (`Get-EmNextDosTime`; bisher nur `ablauf.ps1`, die
  Pflichtprobe startete mit derselben Uhr neu und bekam dieselbe Frage). Die Uhr des gelungenen Starts steht im Protokoll
  (`Startuhr: …`) und in `startuhr.txt`, im Verlauf je Tag in `verlauf.txt`. Mit 08:00:10 kam in allen 29 DOSBox-Starts dieser
  Sitzung keine Frage.

## Uhrzeit von srand (Zusatzauftrag für `re-zufall`, #1254)

Frage: Welche Sekunde liest `time(0)` bei `srand` Nr. 2 (Datei 0x439F5, nach Titelbild und Vorspann), relativ zur gesetzten
DOS-Startuhr? Weg: indirekt über die Zustände der Generatoren. `tools/dosbox/srand-probe.ps1` lädt FILE52 wie `tage-sichern`
und liest im Hauptmenü DGROUP 0x2C4, 0x5984 (rand) und 0xE017 (lrandom) aus dem Speicher von DOSBox (nur `ReadProcessMemory`;
DGROUP gefunden an der Kennung der Borland-Laufzeit bei DGROUP + 4, genau eine Fundstelle mit Laufzeitwerten). Ausgewertet mit
der Nachbildung `zufall.py` auf `paket/re-zufall` (Head `9c3a672`): rand-Zustand mit dem Borland-LCG rückwärts bis zum ersten
Zustand < 0x10000 (`srand` setzt das obere Wort 0), diesen Startwert gegen `time(0)` der Sekunden ab der Startuhr; Gegenprobe:
der aus demselben Startwert vorhergesagte lrandom-Zustand (Aufwärmen k + 370 Züge der Mischung) muss DGROUP 0xE017 sein.

Startuhr `09/10/1993 08:00:10`, Zeiten in Wanduhr-Sekunden ab dem Start von DOSBox (Titelbild erkannt / Klick):

| Anzahl Läufe | Pause am Titel | Titelbild | Klick | rand 0x5984 | Startwert (5 Züge zurück) | `time(0)` | lrandom 0xE017 = Vorhersage |
|---|---:|---|---|---|---|---|---|
| 5 | 0,5 s | 4,4–6,2 s | 4,9–6,8 s | `0xB7F391E9` | `0x6C4C` (Aufwärmen 255) | Startuhr **+2 s** | 3.204.375 ja |
| 1 | 3,0 s | 4,5 s | 7,6 s | `0x0A7F2E33` | `0x6C4E` (139) | +4 s | 1.576.983 ja |
| 2 | 3,0 s | 4,3–4,4 s | 7,3–7,4 s | `0xB3C4FC58` | `0x6C4F` (284) | +5 s | 326.423 ja |
| 3 | 6,0 s | 4,2–4,3 s | 10,3 s | `0x065098A2` | `0x6C51` (173) | +7 s | 1.493.271 ja |

Ergebnisse:

1. **Abstand Start → `srand` Nr. 2:** mit der Standardfolge (Klick 0,5 s nach dem erkannten Titelbild) in 5 von 5 Läufen
   **Startuhr + 2 s** (gleicher rand- und lrandom-Zustand), obwohl das Titelbild nach 4,4 bis 6,2 s Wanduhr erschien. Die Sekunde
   folgt dem Klick, gerechnet ab dem Titelbild: ≈ 1,5 s + Pause (0,5 → 2, 3,0 → 4 bzw. 5, 6,0 → 7). Die Ladezeit von DOSBox
   selbst geht nicht ein (die DOS-Uhr läuft erst ab der Autoexec). Die Läufe von `tage-sichern` (29 Starts, alle Stände bytegleich)
   passen dazu.
2. **Festnageln:** Der Zeitpunkt hängt an der emulierten Zeit zwischen Titelbild und Klick; die Klickpause legt ihn fest.
   Mit 3,0 s lag der Klick an einer Sekundengrenze (einmal +4, zweimal +5), mit 0,5 s und 6,0 s nicht. „+2 s“ gilt also nur für
   den Vorgabewert 0,5 s (`Start-EmGame -TitleDelayMs`) und ist nachgerechnet, nicht erzwungen: unter Last kann die Sekunde
   kippen (Grenzfall erst bei ≈ 3 s, die Näherung „≈ 1,5 s + Pause“ stimmt für 6,0 s nicht). Deshalb läuft `srand-probe.ps1` in
   jeder Sitzung vor dem Vergleich (Teil 2: 2 von 2 Läufen `0xB7F391E9`, also +2 s). Für FILE52 und Startuhr 08:00:10 gilt
   **Startwert 0x6C4C = `time(0)` von 08:00:12**: Das Remake startet den Zufall nach dem Laden aus `srand(time(08:00:12))`,
   nicht aus der Startuhr selbst. Der eigentliche Beleg der Wiederholbarkeit bleibt die Bytegleichheit der Stände.
3. **Züge nach dem Laden:** Zwischen `srand` Nr. 2 und dem Hauptmenü liegen **5** rand-Züge. Das widerspricht der Zugkarte nicht:
   Sie nennt 3 Züge bis zum Eintritt in die Hauptschleife (Aufwärmzahl, zwei Züge der Sitzungskennung); bis zum Hauptmenü ziehen
   die Tagesfunktion 0x54C9F je Manager `random(0, M + 2)` (Datei 0x54E71) und der Menüaufbau `random(85, 115)` (Datei 0x44E3F) –
   beide nur bei Ereignisbyte ∉ {0, 0xFF} (`analyse/zufall-zugkarte.md`, „Reihenfolge der Züge eines Tages“, Schritte 3 und 4).
   Bei Ständen mit Markierungstag entfallen die zwei Züge: **die Zugzahl nach dem Laden ist nicht konstant** (Hinweis für den
   Import im Remake). Der lrandom-Zustand stimmt mit k + 370 Zügen genau (kein weiterer lrandom-Zug).
4. **Sitzungskennung:** Im Hauptmenü nach dem Laden steht in DGROUP 0x2C4 die Spielstand-ID des geladenen HOK (−22259 = FILE52,
   `hok dump`), nicht die gezogene Kennung (vorhergesagt −14216): Das Laden überschreibt sie. Ein danach gesicherter Stand trägt
   wieder eine andere ID (TAG01: −25525); woher, ist offen.
5. **`srand` Nr. 3 (neues Spiel):** nicht gemessen. Es gibt noch keinen Ablauf durch die Spielvorbereitung bis zum Spielstart;
   nach der Zugkarte liegt Nr. 3 am Ende der Spielvorbereitung, also hinter den Eingaben des Spielers – die Sekunde hängt an deren
   Dauer und lässt sich mit demselben Weg (Speicher im ersten Hauptmenü, rand rückwärts) messen, sobald ein solcher Ablauf da ist.

Rohdaten: Tabelle oben (keine Originalbytes; Zustände sind Laufzeitwerte), Protokolle nur lokal.

## Hinweise für weitere Verläufe

- Hot-Seat-Stände brauchen einen eigenen Tagesablauf (je weiterem Manager `klick 294 53`, `warte Hauptmenue`), `-Ablauf`; das
  Szenario `verlauf-tag` klickt nur einmal „Tag weiter“.
- Vertragsverhandlungen, Saisonwechsel und andere Fenster mit Eingabe bedient `tag-sichern` nicht; der Verlauf FILE52 bleibt im
  September/Oktober 1993. Für längere Verläufe zuerst prüfen, welche Fragen kommen (Seitenfotos je Tag in `tagNN\`).
- Je Sitzung zuerst `srand-probe.ps1`; Zustandsmessungen nicht parallel zu Rechenlast (Sekunde kippt).

## Laufbedingungen

DOSBox Staging 0.83.1, 3000 Zyklen/ms, Fenster 4:3 Standardgröße, Windows PowerShell 5.1; Originaldaten
`eishockey-manager-referenz` `original/gamedata`, `FILE52.HOK` (SHA-256 `899bf758…2aa6`); `emtool` mit .NET SDK 10.0.405.
Bilder und Stände nur lokal bzw. im Referenz-Repo (Regel 2.1).
