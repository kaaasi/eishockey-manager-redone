# Review PR #1192 – Spur `dosbox-probe` (Sonnet 5.5, unabhängig)

Base `cec4805`, Head `636436652d753df56433ffe724dbf7fa142d116e` (Checkout geprüft, `git status --porcelain` leer; Diff
`cec4805...HEAD`: 5 Dateien, nur Skripte und Doku, kein C#). Geplanter Lauf, unbeaufsichtigt.

## 1. Merge-Empfehlung

**Ja** für diesen Head (`review-ja`). Kein P0/P1/P2. Die drei P3 unten sind Nachbesserungen für den Ausbau (Runde 31), keine
Merge-Sperre. Einschränkung: Der Laufbeleg (Windows, DOSBox) ist von hier **nicht nachprüfbar** – Abnahme nach R30-D7 = D durch
den Beleg im PR, hier nur bestätigt, nicht reproduziert. Kein `pwsh` in der Sitzung: Skripte nur gelesen, nicht geparst.

## 2. Befunde

| ID | Prio | Befund | Beleg |
|---|---|---|---|
| B1 | P3 | **Fokusprüfung nur einmal.** README Z. 16 verspricht „verliert es den Fokus, bricht der Lauf ab“; geprüft wird nur vor dem Titelklick ([pflichtprobe.ps1:79](https://github.com/kaaasi/eishockey-manager-redone/blob/636436652d753df56433ffe724dbf7fa142d116e/tools/dosbox/pflichtprobe.ps1#L79)). Die späteren Klicks (Laden, Spielstand) und `Strg+F5` gehen ohne Prüfung per `SendInput` an das Vordergrundfenster – bei Fokuswechsel landen Klicks/Tasten in einer fremden Anwendung. | `grep -n GetForegroundWindow tools/dosbox/*` → nur Z. 79 (plus `DllImport` in der .psm1). Fix: Prüfung in `Invoke-EmClick`/`Send-EmKey` oder README-Satz einschränken. |
| B2 | P3 | **`-DosDate`, `-DosTime`, `-GameData` ungeprüft in die Autoexec** ([pflichtprobe.ps1:51](https://github.com/kaaasi/eishockey-manager-redone/blob/636436652d753df56433ffe724dbf7fa142d116e/tools/dosbox/pflichtprobe.ps1#L51), :58). Ein Wert mit Zeilenumbruch fügte beliebige DOSBox-Befehle (z. B. `mount`) ein. Nur Eigeneingabe des Aufrufers, kein Fremdpfad; trotzdem billig zu schließen: `-DosDate '^\d\d/\d\d/\d{4}$'`, `-DosTime '^\d\d:\d\d:\d\d$'`, Pfade ohne `"`/Zeilenumbruch. `-SaveGame` ist dagegen geprüft (Z. 31, Namensmuster 8.3). | Codelesen (Verdacht, kein Lauf). |
| B3 | P3 | **Bericht nennt Spielstandwerte** (`Joerg`, `KÖLNER EC`, Konto 18.027.183 DM, [dosbox-probe.md:19](https://github.com/kaaasi/eishockey-manager-redone/blob/636436652d753df56433ffe724dbf7fa142d116e/docs/analyse/dosbox-probe.md#L19)) und zwei Handbuchwörter (Z. 72). Das sind Einzelwerte, keine Bilder/Dateiausschnitte; im Repo üblich (`OriginalSaveHeader.cs:18`, `LoadQuirkTests.cs`; „Regel“/„Bereiche“ stehen schon in `docs/reverse-engineering.md:206,220`). Regel 2.1 nach meiner Lesart nicht verletzt – Leitstelle bitte bestätigen. | `grep -rn "18\.027\.183" tests docs` → Treffer in Tests und älteren Reviews. |
| B4 | P3 | **Datum nicht erklärt:** `hok dump` meldet 15.04.1994, das Hauptmenü zeigt „Montag, 16. April 1994“ (Bericht Z. 19 vs. Z. 55). Vermutlich Tagesschritt beim Laden/Aufbau (`OnMainMenu`), im Bericht aber nicht gesagt; für die Pflichtprobe (Datum vergleichen) relevant. | Verdacht, ohne Originaldaten nicht prüfbar. |

## 3. Prüfungen

**(1) Abnahme `dosbox-probe`:** Vollständig laut `docs/arbeitspakete.md`. Skript `tools/dosbox/` (Autoexec mit `mount`, je Lauf neuer
Start, Laden, Bildschirmfoto, Ende) ✓; README mit Voraussetzungen, Aufruf, Ablageort ✓; Bericht: Laufbeleg mit Protokoll ✓,
Laufzeit (31 s, Tabelle Läufe 1–10) ✓, DOS-Uhrzeit festlegbar mit Folge für P1 ✓ (`[APPROX]` gekennzeichnet), Vorschlag Ausbau ✓,
`emtool hok dump` unter Windows ✓. Laufbeleg-Zahlen intern stimmig (Protokollzeiten 31,2 s, Wanduhr 33,9 s). Status der Spur im
eigenen Abschnitt, sonst keine fremde Spur berührt (`arbeitspakete.md`: 1 Zeile).
**(2) Regel 2.1:** Diff enthält keine Bilder, Binärdateien oder Datenbankinhalte (`git diff --stat`: nur .md/.ps1/.psm1).
Erkennungspunkte in `EmDosBox.psm1` sind einzelne Farbwerte (3–4 je Bildschirm), keine Ausschnitte. `gamedata` nur als Parameter
(`-GameData`, Standard ein Pfad im Referenz-Klon) – nichts eingecheckt.
**(3) PowerShell:** Eingaben: Spielstandname per Muster geprüft, kein `Invoke-Expression`, kein `Add-Type` mit Fremdtext (fester
C#-Block). Prozess: `finally` beendet DOSBox bei Erfolg, Fehler und `continue` (Z. 126f.). Schreiben: nur in `$OutDir\lauf<n>`
(Kopie des Spielordners, Kopie des Spielstands, Konfig, Bilder; Original unverändert, `-SaveGame` nur gelesen). Nicht belegbar
ohne Windows: dass DOSBox selbst nichts außerhalb schreibt (`--noprimaryconf --nolocalconf` vermeidet fremde Konfig).

**Ausgeführt:** `source ~/claude-tools/env.sh; tools/pruefen.sh --schnell` (Linux, SDK 10.0.402, Commit 6364366):

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten | – | – | – (nicht geprüft: Referenz-Klon nicht eingebunden; Diff ohne Codewirkung) |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 2956 | 0 | 720 |

**Erwartet offen, bestätigt (nicht neu geprüft):** Skript nur auf Windows-Rechner gelaufen (R30-D7 = D); Bilder lokal, Ablage im
Referenz-Repo durch Nutzer/Leitstelle; #1191 (Windows de-DE, 9 Tests rot, unabhängig vom Diff); #1187. Originaldaten nicht geprüft.
**Akzeptierte `[APPROX]`:** DOS-Uhrzeit als Zufallsquelle (Schluss aus dem Verhalten, Fundstelle klärt P1).
