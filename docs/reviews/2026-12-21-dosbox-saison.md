# Review PR #1345 – Spur `dosbox-saison` (DOSBox-Start, Verlauf über den Saisonwechsel) – Erstreview

Geprüft: Base `f9ca9d39005e1c7e328acb11109e27833485ec5c`, Head `f9ae6a796c09dd36cfa41cae22891ab28ad3ea86`
(`git rev-parse HEAD` = Head, `git status --porcelain` leer; Checkout vollständig). Reviewer: Claude Opus 5.5, geplanter Lauf in
der Cloud, frische Sitzung, keine Mitarbeit am PR. Daten: Referenz-Repo `main` `84e59252` (#62). Diff: `tools/dosbox/**`,
`docs/analyse/dosbox-verlauf.md`, Status in `docs/arbeitspakete.md`, Szenario `Verlauf.cs` (8 Zeilen).
**PowerShell/DOSBox-Teile (#1335, `EmDosBox.psm1`, `ablauf.ps1`, `mitschnitt.ps1`, Abläufe) nur Codelesen** – in der Cloud nicht
ausführbar; die Läufe des Originals (EXPORT44, FILE84, FILE80) sind nicht nachgefahren, nur ihre abgelegten Ergebnisse geprüft.

## 1. Merge-Empfehlung

**Nein** für genau diesen Head – wegen eines P2 (2.1), der mit einer Berichtszeile und einem Issue erledigt ist (Delta-Prüfung
der Leitstelle genügt, `zusammenarbeit.md` §5 Nr. 4). Sonst schlüssig: realign-Fix mit Probe rot→grün, Mitschnitte Tag 1/2
lückenlos, Tabelle je Tag aus den Ablagen nachgerechnet, Szenario ändert kein Spielverhalten, Head reproduziert die abgelegten
Remake-Zugprotokolle Tag 1 und 2 zeilengleich. Erwartet offen und bestätigt: #1354 (an `laden-zuege-2`), #1355 (Entscheidung
Nutzer), „bytegleich“ nur TAG01, Weltkugel im Modus 1 am 13./29.04. nicht erreichbar.

## 2. Befunde

**P2-1 – Rundreise Tag 6 (1 Feld) weder erklärt noch als Issue.** Abnahme R33-D4 = A verlangt „Rundreise 0“, Teil 4 Abweichungen
als Issues. Die Tabelle ([`dosbox-verlauf.md:33`](../../blob/f9ae6a796c09dd36cfa41cae22891ab28ad3ea86/docs/analyse/dosbox-verlauf.md#L33))
zeigt für Tag 6 Rundreise 1, der Text ([Z. 35](../../blob/f9ae6a796c09dd36cfa41cae22891ab28ad3ea86/docs/analyse/dosbox-verlauf.md#L35))
erklärt nur Tag 1; die Zeile fällt dadurch aus „neu“ (534 → 533) und verschwindet aus der Ursachenliste. Offene Befunde
(`labels=befund`) haben dazu nichts. Beleg mit dem Head (Spielcode wie im Lauf, s. 3):
`EM_VERLAUF_HOK=…/file84/TAG05.HOK EM_VERLAUF_OHNE_TAG=1 EM_VERLAUF_UHR=1993-09-10T08:00:10 EM_VERLAUF_SRAND=2 emtool screens gamedata <ziel> verlauf-tag`,
`emtool hok export <ziel>/verlauf-tag/tag.ems x.HOK --gamedata gamedata --force`, `emtool hok diff TAG05.HOK x.HOK` →
`07A9 0x7A9–0x7AB nächster Spieltag je Liga; 0x7AF Europapokal-Termin, 0x7B0 Runden +0x4 ungedeutet: 00 → 01`, „1 Felder (1 Byte)“.
Gegenprobe TAG04: „Keine Abweichung.“ Der Remake-Import/-Export verändert also ein Byte im Europapokal-Kopf des Stands vom
22.09.1994. Fix: Satz im Bericht und Issue (`befund`, P3 oder nach Bewertung) an `verlauf-saison-fix`.

**P3-1 – Herkunft „Remake 90602ebf“ nicht nachvollziehbar.** Ablage `remake-90602ebf/`, `vergleich.txt` nennt „Remake 90602ebf“,
der Bericht ([Z. 23](../../blob/f9ae6a796c09dd36cfa41cae22891ab28ad3ea86/docs/analyse/dosbox-verlauf.md#L23)) „`main` `9185f5e8`“.
`git cat-file -t 90602ebf` → „Not a valid object name“ (weder in `main` noch im PR-Branch, vermutlich lokaler Vor-Rebase-Stand).
Inhaltlich unkritisch: der Head erzeugt die Zugprotokolle Tag 1 und Tag 2 zeilengleich (s. 3). Vorschlag: im Bericht einen
Satz „Ablageordner nach lokalem Commit benannt, Spielcode = 9185f5e8 + Szenario aus diesem PR“.

**P3-2 – Probe deckt nur einen von drei Verwerf-Zweigen.**
[`mitschnitt-auswerten.py:280/288/294`](../../blob/f9ae6a796c09dd36cfa41cae22891ab28ad3ea86/tools/dosbox/mitschnitt-auswerten.py#L280):
die Probe trifft nur „letzter Halt, kein Nachfolger“. Gegenprobe: Zeile 280 durch `pass` ersetzt → Probe rot
(`FEHLER: Abbildung [(261, …), (517, 'direkt', [517])], verworfen []`); Zeilen 288 und 294 entfernen bliebe unbemerkt (kein Fall
mit Nachfolger). Fix (optional): zweiter Fall mit Nachfolger, dessen Vorgänger zwei Stellen haben.

**P3-3 – Modus 1 am 14.04.1995: Remake rückt das Datum vor, das Original nicht (außerhalb der Spur, für die Leitstelle).**
Original: `file80-weltkugel/TAG07`–`TAG10` alle „Datum 14.04.1995“ (`emtool hok dump`), TAG09→TAG10 ändert nur Konto Satz 5
(`hok diff`: 1 Feld). Remake: `EM_VERLAUF_HOK=…/TAG10.HOK emtool screens … verlauf-tag` → „Samstag, 14. April 1995 → Montag,
16. April 1995 … 1483 rand- und 11368 lrandom-Züge“. Der Bericht ([Z. 61](../../blob/f9ae6a796c09dd36cfa41cae22891ab28ad3ea86/docs/analyse/dosbox-verlauf.md#L61))
beschreibt das Verhalten des Originals, ein Abgleich/Issue fehlt; Codesuche nach Issues zu „14.04.1995“/„Weltkugel Datum“ erfolglos.
Vorschlag: Issue an `laden-zuege-2` oder eine Weltkugel-Spur.

**Hinweis (kein Befund) zum Szenario:** Die neue Schleifenbedingung in
[`Verlauf.cs:88`](../../blob/f9ae6a796c09dd36cfa41cae22891ab28ad3ea86/src/EishockeyManager.Tools/Scenarios/Verlauf.cs#L88)
klickt weiter, bis sich das Datum ändert; bleibt es stehen, endet sie über `StepLimit` (1000) mit `TimeoutException` – Abbruch
vorhanden. Nur `Tools`, kein Core/UI geändert, also kein Spielverhalten.

## 3. Ausgeführte Prüfungen

- `tools/pruefen.sh` (alle drei Läufe, Erstreview), SDK 10.0.402, Head `f9ae6a79`:

  | Lauf | bestanden | fehlgeschlagen | übersprungen |
  |---|---:|---:|---:|
  | Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4911 | 0 | 0 |
  | Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3061 | 0 | 858 |
  | Pflichtlauf ohne Daten (scheitert wie gewollt) | 3062 | 1849 | 0 |

  Ergebnis: bestanden (Build mit Warnungen als Fehler, Kommentarprüfung grün).
- **realign-Probe (#1337 P3-1):** `python3 -I tools/dosbox/mitschnitt-auswerten-probe.py` → „bestanden“, Rückgabe 0. Gegen Base
  (`git show f9ca9d39:tools/dosbox/mitschnitt-auswerten.py`) rot: mit Probe des Heads `TypeError` (Signatur), mit auf vier
  Argumente angepasster Probe inhaltlich rot (`mapped[1]` behält Scheinstelle 0x205). Fix erhält die bisherigen Korrekturen;
  neue Ausgabezeile „ohne Korrektur“ in beiden Auswertungen 0.
- **`zuege-abgleich.py` nachgerechnet:** Tag 1 und Tag 2 aus `mitschnitt/tagNN/zuege-original.tsv.gz` gegen
  `remake-90602ebf/einzeln/tagNN/zuege.txt.gz` → `abgleich.md` identisch mit der Ablage (ohne Kopfzeilen).
- **Mitschnitt vollständig:** Borland-LCG (`s·0x015A4E35+1`) vom Ladezustand genau 15.838 (Tag 1, `0x8B8C5DB3`→`0x0311BF45`) bzw.
  3.377 Schritte (Tag 2, `0xB7F391E9`→`0x976F9D0E`) weiter = Zustand nach dem Tag; ±30 Schritte trifft sonst nichts. `auswertung.txt`:
  0 ohne Abbildung, 0 verworfen. lrandom nur über die Zahl geprüft (Generator nicht nachgerechnet).
- **Tabelle je Tag:** Zugzahlen Remake aus `zuege.txt.gz` (Tag 1–6) = Tabelle; Zustände = `original-zustand/zustand.txt` und
  `vergleich.txt`; Felder/neu/Rundreise = `vergleich.txt`.
- **#1354 schlüssig:** Original Tag 1 Nr 750 `rand(85,115)` an 0x44E3F, Nr 751–756 die Würfe 0x554FD/0x5552A/0x55557, im ganzen Tag
  genau 6; Remake dieselben Grenzen erst als Nr 3662–3667.
- **#1355 schlüssig:** Tag 2 mit nach Grenzen normierter Folge erste Abweichung bei rand-Zug 2.460 (Original `rand(0,400)` an 0x579B2,
  Tagesabschluss); die Meldung „Zug 145“ von `zuege-abgleich.py` ist nur die vertauschte Grenzenreihenfolge `rand(-5,-12)` vs.
  `rand(-12,-5)` mit gleichem Ergebnis. lrandom 27.914/27.914 alle gleich.
- **„bytegleich“ nur TAG01:** `lauf-b` TAG01 gleicher SHA-256; TAG02–06 je 28 Byte, laut `hok diff` nur 4 Felder in „D294
  Nachrichten“; `mitschnitt/tag02/tag.HOK.sha256` ein dritter Wert. Bestätigt.
- **Weltkugel:** `file80-weltkugel/laden/{file80,file81,tag06,tag07}/zuege-original.tsv` je 0 Züge an 0x554FD–0x55557, Zustand
  `0x1C85A748`/3.204.375; TAG07–10 alle 14.04.1995 (s. P3-3). 13./29.04. nicht erreichbar: nur aus dem Bericht übernommen.
- **Szenario reproduziert:** Head, `verlauf-tag` auf FILE84 (SHA `e94d4fbf…` = `verlauf.txt`) und TAG01 → `zuege.txt` zeilengleich mit
  der Ablage Tag 1 und Tag 2 (nach Entfernen von CR); Tag 1: 16.04.→10.09.1994, 14.477/2.192 Züge.
- PowerShell: nur gelesen (Fenstersuche ohne `ConsoleWindowClass`, stabiles Fenster 0,5 s, `--noconsole` ohne Debugger,
  `Find-EmNegotiation` mit drei Versuchen, `weiter` mit vier). Kein Widerspruch zum Bericht gefunden; nicht ausgeführt.

**Akzeptierte `[APPROX]`:** keine neuen. **Annahmen:** Läufe des Originals (Uhr, Klickfolge, Vertragsannahmen) wie im Protokoll.
