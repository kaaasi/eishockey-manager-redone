# Review PR #1492 – Mitschnitte zur Strafbank (Erstreview)

Reviewer: Claude Sonnet 5.6 (frische Sitzung) · Base `f46e2ed3` · Head `c48f8d434062dccaffce6b540fc36929575cceda` (gleich Übergabe und PR-Head;
`git rev-parse HEAD`, `git status --porcelain` leer) · Referenzdaten: Referenz-Repo `main` `95ecd367` (PR #69 gemergt).

## 1. Merge-Empfehlung: **ja**

Die Kernaussage ist gedeckt: Nach zwei gleichzeitigen Strafen bleibt der Eintrag stehen, das Tagesende setzt den Spieler ein, die Verletzung ist danach
gelöscht (3 Fälle). Rohdaten liegen im Referenz-Repo, die Zahlen folgen aus ihnen, die Abnahme der Spur ist erfüllt. Kein `src/**`, keine
Originaldateien oder Bilder im PR (8 Textdateien). Offen sind nur P3 an Bericht und Ablage.

## 2. Befunde (nur P3)

**P3-1 – „18 verschiedene Spieltage“ stimmt nicht: 16 verschiedene, 18 Läufe.**
`docs/analyse/dosbox-verlauf.md`, Abschnitt „Strafbank“, erste Absätze. Die drei Läufe ab FILE84 spielen **denselben** Spieltag (ab `TAG02.HOK`) mit drei
Startuhren. Beleg: Spalte `tag` (DGROUP 0x3B7) in allen drei `file84/strafbank/*/strafbank.tsv.gz` gleich `0,4,7,8`; die 15 Dateien ab FILE73 laufen
fortschreitend von 4 bis 46. „18 gespielte Tage“ und die Grenze von 30 bleiben richtig; 167/23/11 sind Summen über Läufe. Gleiche Lesart in PR-Text,
Kommentar in #1412 und Statuszeile in `docs/arbeitspakete.md`.

**P3-2 – Ein Teil der Belege zur Wiederholbarkeit ist nicht abgelegt.**
Von den „sechs Läufen bytegleich“ zu 16:37:00 sind vier belegt (`163700/tag.HOK` mit Beobachter und drei `tag.HOK.sha256` der Debugger-Läufe, alle
`ef2a7d60…`). Die „zwei ohne alles“ haben weder Datei noch Prüfsumme; ebenso fehlen der siebte Lauf und der Nachweis zu 39 bzw. 958–1.046 Feldern.
Die Abnahme („gleich einem Lauf ohne Debugger“) trägt schon der Beobachter-Lauf, der ohne Debugger lief. Die Aussage „der Beobachter ändert den Stand
nicht“ (`tools/dosbox/README.md`) stützt sich dagegen auf die nicht abgelegten Läufe. Auch die Suche (2.100 Startuhren, 1.323 Einträge) ist mit der
Wegwerfkopie nicht nachrechenbar; die drei daraus vorhergesagten Fälle sind im Original belegt.

**P3-3 – „rund einmal in 700 Spieltagen“ ist keine Häufigkeit je Spieltag.**
Die 2.100 Läufe sind Startuhren über drei Ausgangsstände (TAG02, TAG04, TAG05), alle drei Treffer stammen aus TAG02. Besser: „3 von 2.100 Läufen, alle
ab TAG02“.

**P3-4 – Angaben zum Remake-Vergleich und zur Messgenauigkeit.**
- „sonst nur 35 abweichende Felder“: Es sind 35 **einschließlich** der drei Felder des Falls (`35 Felder (79 Byte) abweichend`).
- Der Bericht nennt den Remake-Stand nicht (der PR-Text: `baf2dc40`).
- Der Auftrag nennt Speicher-Haltepunkte; so liefen nur die Läufe zu 16:37:00. Sonst wurde abgetastet, mit Lücken bis 160,6 ms (`# Ende:`-Zeilen der
  TSV). Kurze Zustände können fehlen; 167 und 23 sind deshalb Untergrenzen. Der Bericht nennt den Leser, nicht diese Folge.

## Hinweis an die Leitstelle (kein Befund gegen diesen PR)

Auf dem Head weicht das Remake (`verlauf-tag`, `srand` +2 s) zu 12:00:00 in 681 und zu 16:37:00 in 617 Feldern vom Original ab, zu 18:26:00 in 35;
`srand` +1, +3, +4 s passt zu 12:00 und 16:37 nicht besser. Zu 16:37:00 liegt ein vollständiger Mitschnitt von rand/lrandom vor. Ursache nicht untersucht.

## 3. Ausgeführte Prüfungen

`tools/claude/setup-workspace.sh <referenz>/original/gamedata`, `tools/pruefen.sh --schnell` (SDK 10.0.402, Head wie oben):

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 5709 | 0 | 0 |

Stichproben an den Rohdaten:

1. `strafbank-auswerten.py` auf die entpackten TSV: FILE73 136 Strafen, 16 gleichzeitig, 7 Leerungen, 0 mit Folge; FILE84 31, 7, 4, 3. Summen wie im Bericht.
2. Eigener Zähler (unabhängig vom Skript: `+0x09` Bit 0 gesetzt mit `+0x0D` 2/5; Spielerbyte von Platz 1 → 0 ohne laufende Strafe): 136 und 31 Strafen,
   7 Leerungen an 7 Tagen und 4 Leerungen.
3. Drei Fälle in den TSV: `0D` 2/14/8 → 0 mit `0A` 0 → 1, rund 1,0–1,2 s später `09` 02 → 00, je am genannten Manager und Kaderplatz.
4. Endstände: `emtool hok diff` Remake gegen `tag.HOK` zeigt in allen drei Fällen Original gesund und eingesetzt, Remake verletzt (Restdauer 1, 13, 7).
5. Schreibende Befehle: Bytes der Halte in `mitschnitt-satz/-dauer` in `em.exe` gesucht: 0x35BB0, 0x55186, 0x35C0C, 0x3579A, 0x5BE5, 0x55168 bestätigt;
   am Strafbanksatz zwischen Eintrag und Tagesende kein weiterer Schreibzugriff.
6. `zuege-original.tsv.gz`: 2.930 rand, 28.231 lrandom.

Keine neuen Tests im PR, daher keine Mutationen; die PowerShell-Werkzeuge sind nur gelesen (kein Windows/DOSBox).
Keine neuen `[APPROX]`. Annahme, nicht belegt: Herausgenommene Spieler verhalten sich wie im Code gelesen (der Bericht sagt das selbst).
