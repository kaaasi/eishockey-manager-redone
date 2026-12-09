# Review PR #1213 – Spur `dosbox-d-reste`

Head `545fddabffcfc462c01d8336702327109f523ccf`, Base `519133f`. Checkout des Heads (`git status --porcelain` leer), SDK 10.0.402,
Linux. Reviewer: Claude (Sonnet 5.5), geplanter Lauf, nicht an #1213 beteiligt.

## 1. Merge-Empfehlung

**Nein – für genau diesen Head.** `tools/dosbox/ablauf.ps1` ist im Head kaputt: Der Parameter `-SaveGame` ist aus dem
`param`-Block verschwunden (P1). Alle bestehenden Abläufe, die README und die Abnahme „Laufbelege = Abnahme“ beziehen sich auf
ein Skript, das so nicht läuft. Nach der Korrektur (eine Zeile) und erneutem Lauf wäre der PR ein Ja: Bericht, Belege und Issues
stimmen.

## 2. Befunde

**P1 – `$SaveGame` fehlt im `param`-Block** ([ablauf.ps1:16-18](../../blob/545fddabffcfc462c01d8336702327109f523ccf/tools/dosbox/ablauf.ps1#L16)).
Die Zeile `[Parameter(Mandatory)] [string]$SaveGame,` wurde durch den Kommentar „Spielstand *.HOK …; entfällt mit -OhneLaden“
ersetzt, ohne neue Deklaration.
- Beleg: `git show 519133f:tools/dosbox/ablauf.ps1 | grep -n 'SaveGame'` → Zeile 17 deklariert ihn; `grep -n 'SaveGame'
  tools/dosbox/ablauf.ps1` im Head → nur Verwendungen (Z. 35, 36, 150, 155) und das README-Beispiel (Z. 13), keine Deklaration.
- Folge: `ablauf.ps1 -Ablauf … -SaveGame X.HOK` (Aufruf aller Abläufe und jedes Beispiels) scheitert mit „A parameter cannot be found
  that matches parameter name 'SaveGame'“ (`[CmdletBinding()]` lehnt unbekannte Namen ab). Mit `-OhneLaden` ist `$SaveGame` leer,
  dort geht es. Abgeleitet aus dem Quelltext, nicht ausgeführt (kein PowerShell hier). Die Laufbelege im Bericht stammen
  vermutlich von einem Stand davor.
- Korrektur: `[string]$SaveGame = '',` wieder einfügen (Kommentar darüber lassen), dann einen Lauf mit `-SaveGame` und einen mit
  `-OhneLaden` auf dem Windows-Rechner wiederholen.

**P3 – BOM von `ablauf.ps1` entfernt.** Erste Bytes `3c 23 0a` im Head, `pflichtprobe.ps1` und `EmDosBox.psm1` haben `ef bb bf`; der
Base-Stand hatte die BOM (Diff-Zeile 1 `-﻿<#` → `<#`). Windows PowerShell 5.1 liest eine .ps1 ohne BOM als ANSI: Umlaute in
Strings (`'Nicht gefunden'`, „Dialog „Speichern“ öffnet sich nicht“) werden zu Zeichensalat; Funktion bleibt. BOM wieder setzen.

**P3 – Sicherheit/Prozesse (Prüfpunkt 3): kein Befund.** `sichern` führt keine Eingabe aus: `$Name` geht nur in `Join-Path $OutDir
"$Name.HOK"` (kein Namensfilter: `..\`-Anteile im Ablauf schreiben außerhalb von `OutDir`; Ablaufdateien sind aber vom Nutzer
gewählt, daher nur Hinweis). Schrittnamen werden vorab gegen `$known` geprüft, `-SaveGame` weiter gegen `^[A-Za-z0-9_~-]{1,8}\.HOK$`
(entfällt mit `-NoLoad`, dann kein Pfad). Die DOSBox-Prozesse werden wie bisher im `finally` des Laufs beendet (Code unverändert).
Endlosschleifen sind begrenzt (5 Versuche, 20 s Schreibwarten).

**Bestätigt (Prüfpunkt 2, Regel 2.1):** Diff enthält nur 7 Dateien (Bericht, `arbeitspakete.md`, README, 2 Abläufe, `ablauf.ps1`,
`EmDosBox.psm1`); keine `.hok`/Bild-/Videodateien, keine Spielstandinhalte (Namen wie LOTH/SOLBACH sind Spielernamen im
Berichtstext, keine Dateiauszüge).

## 3. Abnahme der Spur (Prüfpunkt 1)

- **Bericht:** Alle 14 Einträge haben Ausgangsstand/Ergebnis/Klasse. Lücke (P3): bei A128/A131/A132/A630, A629, A095 und H-A15 fehlt
  der Ausgangsstand bzw. er steht nur als „wie A706“ (A1050, A629); bei A128 ff. gar nicht. Klasse E für „Ergebnis gleich, Weg
  nicht belegt“ stützt sich auf „im Rahmen der Zufallsprüfung“, ohne Zahl.
- **Stichprobe Referenz-Repo** (kaaasi/eishockey-manager-referenz#52, gemergt): Dateien laut README vorhanden (5 `.HOK`, 29 Bilder).
  - H-A9: `ha9_rechts_name` bytegleich `ha9_angelegt` (MD5 a69b…), `ha9_rechts_wappen` bytegleich `ha9_rechts_kopf` (MD5 ef87…) –
    **bestätigt**.
  - H-C1: `f08_finanzen.png` zeigt „-701.000 DM“ und „-28.040 DM/M.“ in der Bankkachel; Zeile im Bild lesbar, Rot nicht pixelweise
    nachgemessen (Sichtprüfung, Farbe erscheint rot) – bestätigt.
  - H-D17: `f80_staerken_wm.png`, „7. DEUTSCHLAND“ gelb, Rest weiß – **bestätigt**.
  - A706/A625 (Bildinhalt, HOK-Vergleich, `emtool abgleich`) nicht nachgerechnet: **nicht geprüft** (keine Originaldaten hier).
- **Issues #1215–#1219:** alle offen, Titel passen zu Bericht (A706, H-A9, H-C1, H-D17, Pool-Kondition P3).
- **Status in `arbeitspakete.md`:** passt zum Bericht. „H-A4/H-A13/H-A18 nicht bearbeitet“ steht im Bericht, nicht im Status (nur Hinweis).

## 4. Ausgeführte Prüfungen

- `tools/claude/setup-workspace.sh`, `source ~/claude-tools/env.sh`, `dotnet --version` → 10.0.402.
- `tools/pruefen.sh --schnell` (Head, ohne Originaldaten, enthält `kommentarpruefung.py`): Build ok, Kommentarprüfung ok.

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten | – | – | – (nicht vorhanden) |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 2956 | 0 | 720 |

- Kein C#-Code im Diff; die Tabelle belegt nur, dass nichts gebrochen wurde. Skripte nicht ausgeführt (kein Windows/PowerShell).
- **Erwartet offen, bestätigt:** Skript nur auf dem Windows-Rechner gelaufen; A095 nicht herstellbar; H-A4/H-A13/H-A18 nicht bearbeitet;
  12 Windows-Testfehler (#1191); Kommentarprüfung lokal nicht gelaufen (hier gelaufen, grün).
- **`[APPROX]`:** keine neuen im Diff. Der Vorschlag, A625 auf `[ORIGINAL]` zu heben, ist Folgearbeit in `Core/OriginalImport.cs`.
