# Review PR #1400 – `dosbox-mitschnitt` (Runde 34, Mitschnitte FILE84 und Modus 1)

Erstreview, Claude Code (Sonnet 5.6 konfiguriert), frische Sitzung ohne Implementierungskontext, geplanter Lauf 22.12.2026.
Base `63a3f4db5695f2dc2e7afd2b33643da0120a5f35`, Head `34206e55d78bd7a0467d9dd6248b98e65f4044b9` (Checkout: `git rev-parse HEAD` =
Head, `git status --porcelain` leer). Referenz-Repo erreichbar (`git ls-remote … HEAD` = `9e2df6d7`).

## 1. Merge-Empfehlung

**Ja** für Head `34206e55`. Kein P0–P2. Vollständigkeit, Hashes und Zahlen des Berichts stimmen mit den abgelegten Daten überein. Ein
P3-Verdacht zum Nachklicken in `seiten` betrifft keine der abgelegten Daten.

## 2. Befunde

**P3-1 (Verdacht, nur Codelesen) – Doppelklick in `seiten` ist nicht vollständig ausgeschlossen.**
[`ablauf.ps1` Zeile 140–153](https://github.com/kaaasi/eishockey-manager-redone/blob/34206e55d78bd7a0467d9dd6248b98e65f4044b9/tools/dosbox/ablauf.ps1#L140-L153)
Nachgeklickt wird, wenn sich das Bild 30 s lang um höchstens 20 Pixel von `$shown` unterscheidet und `Test-EmBusy` falsch ist. Zwei Fälle
erfüllen das trotz angekommenem Klick: (a) das Spiel rechnet länger als 30 s bei stehendem Bild (ohne `-Mitschnitt` ist `Test-EmBusy` immer
falsch, mit Mitschnitt nur während Halte fallen); (b) die Folgeseite weicht in höchstens 20 Pixeln ab. Dann kann der zweite Klick eine Seite
überspringen. In Fall (b) brach der Lauf vorher ab (Zeitüberschreitung), jetzt liefe er weiter. Ob ein Fall vorkommt, ist nicht belegt
(kein Windows/DOSBox).

- **Kein falscher Erfolg nach Fehlversuchen:** Nach dem dritten Versuch wird die Ausnahme weitergeworfen (`if ($a -eq $holds.Count - 1) { throw }`);
  Fehler des zweiten Wartens (120 s) und von `Invoke-EmClick` laufen ebenfalls nach außen. Die Schleife kann nicht ohne `break` oder `throw` enden.
- **Daten unberührt:** Das Nachklicken griff laut Protokollen in TAG00, TAG01, TAG04 und TAG07. Deren Stände sind bytegleich, die
  Zustandsketten lückenlos.

## 3. Ausgeführte Prüfungen

**Vollständigkeit (14 von 14):** FILE84 `mitschnitt/tag03–06`, Modus 1 `mitschnitt/tag00–07`, `zweite-saison/mitschnitt-auto08` und
`-tag10`. 13 Ordner mit `mitschnitt.tsv.gz`, `zuege-original.tsv.gz`, `auswertung.txt`, `protokoll.txt`, `zustand.txt`, `tag.HOK.sha256`
(AUTO08 dazu `felder.txt`); TAG10 ohne `zuege-original` und `auswertung`. FILE84 `tag01`, `tag02` sowie `mitschnitt-tag08`, `-tag09` liegen vor.

**SHA-256:** In allen 14 Ordnern gleich dem abgelegten Stand (`TAG03–06.HOK`, `TAG00–07.HOK`, `auto/AUTO08.HOK`, `TAG10.HOK`).
Ausgangsstand und Ablauf laut `protokoll.txt` passen zur Tabelle.

**Zahlen nachgerechnet:** `mitschnitt-auswerten.py` (Head) je Tag auf der entpackten Rohdatei mit den Zuständen aus `zustand.txt`:

- 13 Tage: erzeugte Zugliste zeilengleich mit `zuege-original.tsv.gz`; rand- und lrandom-Anzahl gleich der Berichtstabelle.
- Eigene Kettenprüfung (jeder Zustand = ein Generatorschritt nach dem vorigen, vom Zustand `geladen` bis `tag`): 0 Brüche, Endzustände gleich.
- TAG10: `geladen` = `tag` (rand `0x1C85A748`, lrandom 3.204.375), also 0/0 Züge im Abschnitt. Die Rohdatei hat danach 4 rand-Züge
  (Funktion 0x5B9DD, beim Sichern laut Zeitstempel); das Auswerteskript meldet bei gleichem Von/Bis deshalb Rückgabe 1.
- AUTO08: 174 rand-Züge vor 0x3F408, je 29 an 0x49085, 0x4909B, 0x490B1, 0x490CA (0x4907A), 0x42E54, 0x42F34 (0x42CB1). rand danach
  `0x0F524B72` = `zustand auto`, lrandom unverändert 3.204.375.

**Erwartet offen (bestätigt):** FILE84 Tag 4, Zug 8807 (lrandom): Stelle `?`, Grenzen 23012/4588805 ungültig, Kette ohne Bruch. Die
Aufrufe 0x09FB9 an diesem Tag haben alle die Obergrenze 7. TAG10 ohne Züge (siehe oben).

**Übriger Bericht:** Laufzeiten aus den Protokollen (FILE84 22,1–25,5 min, Modus 1 9,1–15,7 min, TAG10 104 s) passen. Die abgebrochenen
Erstläufe sind nicht abgelegt und damit nicht geprüft.

**`felder`-Vorabprüfung (Codelesen):** Regex, Grenze `0xFFFC` und Dublettenprüfung nach Zahlwert decken die fünf Beispiele der
PR-Beschreibung ab; nicht ausgeführt (kein `pwsh`).

**Repo-Regeln:** Diff nur `docs/analyse/dosbox-verlauf.md`, `docs/arbeitspakete.md` (eigener Status), `tools/dosbox/**`; 5 Textdateien,
keine Originaldaten oder Bilder; Dateigrenzen eingehalten. Kommentare mit Pfaden in #1382 und #1392 vorhanden. CI am Head: `build` grün.

**`tools/pruefen.sh`:** nicht ausgeführt, nicht nötig (kein `src/**`, keine Tests geändert). Das SDK wurde nicht eingerichtet.

**Akzeptierte `[APPROX]`:** keine neuen.
