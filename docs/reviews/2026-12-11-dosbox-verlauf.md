# Review PR #1256 – Spur `dosbox-verlauf` Teil 1 (PowerShell-Skripte, Bericht)

Reviewer: Claude Code (Sonnet 5.5, geplanter Lauf, frische Sitzung ohne Mitarbeit am PR) · Base `ba90c28988c00d89ddac14bc111794f813ba09ca` ·
Head `f5cf128fdb6940172675fba9753534b280d86bba` (`git rev-parse HEAD` = Head, `git status --porcelain` leer) · 11.12.2026

## 1. Merge-Empfehlung

**Ja** für genau diesen Head – mit dem Vorbehalt **„PowerShell nur Codelesen“**: In der Cloud gibt es kein `pwsh`/`powershell`, die
Skripte (`tools/dosbox/*.ps1|psm1`) wurden nicht ausgeführt; der Lauf unter Windows/DOSBox steht nur im PR-Text. Der Diff enthält kein
C#, keine Originaldaten, keine Bilder; `docs/arbeitspakete.md` ändert nur den eigenen Statusabschnitt. Kein Befund über P3.
Die offenen Punkte (`srand` Nr. 3, Spielstand-ID beim Sichern, Teil 2/Welle 4) sind wie angekündigt offen; der angebliche
Zugwiderspruch ist keiner (Befund 1).

## 2. Befunde

| # | Stufe | Befund | Beleg |
|---|---|---|---|
| 1 | P3 (Bericht ungenau) | **„5 statt 3 rand-Züge“ ist kein Widerspruch zur Zugkarte, die „unbelegten“ zwei Züge sind belegt.** Die Zugkarte (`paket/re-zufall`, `bbf0c5e`) nennt 3 Züge *beim Eintritt in die Hauptschleife*. Die Probe liest *im Hauptmenü*. Davor zieht die Tagesfunktion 0x54C9F je Manager `random(0, M+2)` (Schritt 3, 0x54E71) und der Menüaufbau `random(85, 115)` (Schritt 4, 0x44E3F), beide nur bei Ereignisbyte e ∉ {0, 0xFF}: 3 + 2 = 5. | `zufall-zugkarte.md` Abschnitt „Reihenfolge der Züge eines Tages“, Schritte 3 und 4. Nachrechnung (Python, LCG `s·0x015A4E35+1`): Vorwärts ab Startwert `0x6C4C` sind es genau 5 Züge bis `0xB7F391E9` (gemessen); entsprechend `0x6C4E`→`0x0A7F2E33`, `0x6C4F`→`0xB3C4FC58`, `0x6C51`→`0x065098A2`; Rückwärts bis Zustand < 0x10000 jeweils 5 Schritte. `zufall.py <em.exe> laden --seed 0x6C4C` (Head `bbf0c5e`): 3 Züge → `0x38787F0B`, lrandom `3204375` = gemessen 3.204.375, Kennung `-14216` = „vorhergesagt“ im Bericht. [Bericht Z. 108–110](https://github.com/kaaasi/eishockey-manager-redone/blob/f5cf128fdb6940172675fba9753534b280d86bba/docs/analyse/dosbox-verlauf.md#L108) umformulieren; **Hinweis für `zufall-kern`:** bei Ständen mit e ∈ {0, 0xFF} (Markierungstag) entfallen die zwei Züge, die Anzahl ist nicht konstant 5. |
| 2 | P3 (Hinweis) | **Startuhr + 2 s ist nachgerechnet, „festgenagelt“ nur per Vorgabewert.** Aus 0x6C4C folgt `time(0)` = Unix-Sekunde von 10.09.1993 08:00:12 mit lokal + 4 h (`0x6C4C` ≡ 747662412 mod 65536 bei UTC = lokal + 4 h, die einzige Zeitzone ±12 h, die passt; passt zu Borland-Vorgabe EST5EDT mit Sommerzeit – Annahme, nicht geprüft). Der Abstand hängt aber an der Wanduhr-Latenz zwischen Titelbild und Klick (`Wait-EmScreen`-Abtastung + `-TitleDelayMs` 500, [EmDosBox.psm1:394](https://github.com/kaaasi/eishockey-manager-redone/blob/f5cf128fdb6940172675fba9753534b280d86bba/tools/dosbox/EmDosBox.psm1#L394)); `tage-sichern.ps1`/`ablauf.ps1` prüfen den Zustand je Start nicht. Der Bericht belegt 5/5 bei 0,5 s (Marge groß: Grenzfall erst bei ≈ 3 s), die Näherung „≈ 1,5 s + Pause“ stimmt für 6,0 s nicht (7,5 → gemessen +7). Unter Last (Windows) kann der Abstand um eine Sekunde kippen; die Bytegleichheit der Stände (29 Starts) ist der eigentliche Beleg. | Python-Rechnung wie oben; Tabelle Bericht „Uhrzeit von srand“. Teil 2 sollte `srand-probe` einmal je Sitzung vorweg laufen lassen (oder den Startwert nach dem Laden prüfen). Spalte „Läufe“ der Tabelle ist die Anzahl der Läufe, nicht die Nummer – beschriften. |
| 3 | P3 | **„Tag“ ist ein Ereignistag, nicht +1 Kalendertag.** `hok dump`: Ausgang FILE52 10.09.1993, TAG01–08: 13.09., 17.09., 20.09., 22.09., 24.09., 27.09., 01.10., 04.10. (Abstände 3, 4, 3, 2, 2, 3, 4, 3); „nächster Spieltag“ 2, 3, 4, 5, 5, 5, 6, 7. Konten wie im Bericht (500.000 … 320.908 DM, Tag 7 Monatsabschluss). Plausibel (ein Klick auf „Tag weiter“ läuft bis zum nächsten Ereignistag), aber der Bericht sagt das nicht; die Erwartung „Datum + 1“ trifft nicht zu. Für Teil 2 („spielt einen Tag“) festhalten. | `emtool hok dump` je Stand, Referenz-Repo `original/spielstaende/verlauf/file52/`. |
| 4 | P3 | **Zwei Läufe nicht nachprüfbar.** Im Referenz-Repo liegt nur ein Satz (`TAG01–08.HOK`, `verlauf.txt`); `sha256sum` aller acht = `verlauf.txt` (alle 8 und Ausgang `899bf758…` stimmen), Größe je 47.949 Byte. Lauf B fehlt, ein `cmp` zweier Läufe ist von hier aus nicht möglich; die Bytegleichheit der Läufe beruht auf dem PR-Text. | `sha256sum TAG*.HOK` im Klon. |
| 5 | P3 | **B4 im Text ungenau:** README Z. 36 und Bericht Z. 63 nennen „Markierung 255“; [LoadQuirk.cs](https://github.com/kaaasi/eishockey-manager-redone/blob/f5cf128fdb6940172675fba9753534b280d86bba/src/EishockeyManager.Core/GameState.LoadQuirk.cs) beschreibt Markierung **0 oder 255** (0x54D5F–0x54D65). Ansonsten stimmt B4 mit dem Code überein (Datei 0x54D41 → Tageswechsel 0x55204, `inc [0x3B7]`). | Codelesen. |
| 6 | P3 | **README-Tabelle zerrissen:** die Absätze „Die DOS-Uhr …“ und „Datum nach dem Laden“ stehen zwischen der `-MaxAttempts`-Zeile und der Zeile `-GameData, -DosBox`, die damit außerhalb der Tabelle steht ([README.md Z. 30–39](https://github.com/kaaasi/eishockey-manager-redone/blob/f5cf128fdb6940172675fba9753534b280d86bba/tools/dosbox/README.md#L30)). | Codelesen. |
| 7 | P3 (Randfälle B2/B1) | `Assert-EmStartValues` lehnt ab: `13/10/1993`, `8:00`, `25:00:00`, `09/10/1993\n`, Datum mit eingebettetem Befehl. Die Regex `$` lässt ein End-`\n` durch, `TryParseExact` fängt es ab (.NET-Probe, gleiche Muster: `regex=True parse=False`). Durchgelassen: `01/01/0001`; `Get-EmNextDosTime` über Mitternacht (23:59:55 → 00:00:05) ändert das Datum nicht. `Assert-EmFocus` prüft nichts, solange `$script:Window` leer ist (fail-open außerhalb von `Start-EmGame`); `Move-EmPointer` läuft vor der Prüfung (im Bericht genannt). Verdacht, ungeprüft: `& powershell -File … -DosDate $DosDate` verwirft in PS 5.1 ein leeres Argument, `-DosDate ''` über `tage-sichern.ps1` könnte dann scheitern. | .NET-Probe (`TryParseExact`/`Regex`) mit den Mustern aus [EmDosBox.psm1:356](https://github.com/kaaasi/eishockey-manager-redone/blob/f5cf128fdb6940172675fba9753534b280d86bba/tools/dosbox/EmDosBox.psm1#L356). Keine Eingabe schreibt in die Autoexec ohne Prüfung; `-SaveGame` bleibt über das 8.3-Muster geschützt. |

**Gegenbeispiele #1198:** B1 (`Assert-EmFocus` in [Invoke-EmClick](https://github.com/kaaasi/eishockey-manager-redone/blob/f5cf128fdb6940172675fba9753534b280d86bba/tools/dosbox/EmDosBox.psm1#L231) und [Send-EmKey](https://github.com/kaaasi/eishockey-manager-redone/blob/f5cf128fdb6940172675fba9753534b280d86bba/tools/dosbox/EmDosBox.psm1#L305), Titelklick Z. 432;
`grep` findet keinen weiteren `[EmWin]::Button/Key`-Aufruf ohne Prüfung) – **behoben** (Codelesen); B2 – **behoben** (.NET-Probe, Befund 7);
B4 – **erklärt** (Befund 5). Die Frage-Signatur (`Frage`) auf allen 528 Rohbildern 320 × 240 im Referenz-Repo (`original/spielstaende/bilder`, `dosbox/`):
5 Treffer (Pokal-Auslosung ×2, „und tschüß…“ ×2, Leihangebot), Knopf (190 | 171) liegt in beiden gesichteten Bildern (Pokal, Leihangebot) im rechten Knopf.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` (alle drei Läufe, Linux, SDK 10.0.402, Head `f5cf128`):

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4359 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 2974 | 0 | 749 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2975 | 1384 | 0 |

Der übersprungene Test des PR (Windows-Lauf 4358 + 1) ist `SaveLoadScreenTests` mit `Skip` ohne Linux-sysfs ([Z. 16–24](https://github.com/kaaasi/eishockey-manager-redone/blob/f5cf128fdb6940172675fba9753534b280d86bba/tests/EishockeyManager.UI.Tests/SaveLoadScreenTests.cs#L16)); unter Linux 0 übersprungen. Weitere Prüfungen: Diff ohne `*.hok|png|exe|zip|gamedata`; Statusänderung in `docs/arbeitspakete.md` nur im Abschnitt „Spur `dosbox-verlauf`“; Python-Nachrechnung der Zufallszustände; `emtool hok dump` FILE52 und TAG01–08; .NET-Probe zu B2. Gegenprobe/Mutation entfällt (kein neuer Test, PowerShell-Werkzeuge).
**Nicht geprüft:** Ablauf der Skripte (kein PowerShell, kein DOSBox), Fokus-/Klickverhalten, Lauf B.

**Akzeptierte `[APPROX]`:** keine im Code. Der `[APPROX]`-Schluss im Bericht (keine zeitabhängigen Züge zwischen Laden und Sichern) bleibt Annahme; die Zugkarte stützt ihn (Tagesfunktion zieht nach dem Laden nur die genannten Züge), belegt ist er durch die 8 bytegleichen Tage.
