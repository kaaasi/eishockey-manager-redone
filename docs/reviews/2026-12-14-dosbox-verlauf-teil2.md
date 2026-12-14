# Review PR #1289 (Spur `dosbox-verlauf` Teil 2, Erstreview)

Base `ebb8175e1a490294d7ad4e3422ff0c481b1b1298` · Head `a6a58743d94d9fed7137b495170694a57b5c94e3` · Reviewer: Claude Code (Sonnet 5.5), geplanter Lauf in frischer
Sitzung ohne Mitarbeit am PR. Checkout = Head (`git rev-parse HEAD`), `git status --porcelain` leer, SDK 10.0.402, Originaldateien und Verlauf aus dem Referenz-Repo (Stand `e80181d`).

## 1. Merge-Empfehlung: **ja** (für genau diesen Head)

Die Gegenbeispiele sind im Remake und aus den abgelegten Zuständen reproduzierbar, das Szenario verändert nichts außerhalb seines Ablaufs, Originaldaten
oder Bilder liegen nicht im Diff, alle drei Prüfläufe sind wie erwartet. Die offenen Befunde sind P3 (Methode, nicht Ergebnis). Die Issues #1290–#1294 sind als
Grundlage für Runde 32 tragfähig; Einstufung P1 (#1291, #1292) und P2 (#1290, #1293, #1294) ist plausibel. Einschränkung: Die PowerShell-Skripte und die
DOSBox-Messungen des Originals ließen sich in der Cloud nicht ausführen (nur Codelesen, s. 3).

## 2. Befunde

**V-01 (P3) – „neu“ maskiert Tagesänderungen an Stellen, die auch die Rundreise zeigt**
- [`verlauf-remake.ps1` L95/L129](https://github.com/kaaasi/eishockey-manager-redone/blob/a6a58743d94d9fed7137b495170694a57b5c94e3/tools/dosbox/verlauf-remake.ps1#L129):
  `known` führt nur die Stelle (`Get-Place`, ohne Werte). Ändert der Tag den Remake-Wert an einer Stelle, die schon die Rundreise zeigt, zählt das Feld nicht als „neu“.
- Beleg (Referenz-Repo `remake-f09a6b1b/einzeln/tagNN/{diff,rundreise}.txt`, Remake-Wert rechts des Pfeils am Tag ≠ in der Rundreise, Stelle in beiden):
  Tage 1–8 → 0, 5, 3, 4, 3, 6, 3, 4 Felder. Beispiele: `5DC3 Kaderplätze, Satz 4 Platz 1 +0x6 Spiele je Wettbewerb` Tag 2 `00 → 02`, Rundreise `00 → 01`;
  `far:9657 Vereinssätze, Verein 4 +0x2C Angriff des letzten Spiels` Tag 2 `C2 → 40`, Rundreise `80 → 00`.
- Folge: „neu“ ist eine Untergrenze (Tag 2: 856 statt 861). Schlüsse der Issues ändern sich nicht (betroffen sind #1293/#1294, ohnehin offen). Für Runde 32 beim
  Nachmessen den Remake-Wert in den Schlüssel von `known` aufnehmen. Tag 1 (Gegenbeispiel) ist unberührt: 16 gemeinsame Stellen, alle mit gleichem Remake-Wert.

**V-02 (P3, Verdacht, nur Codelesen) – leeres `-DosDate`/`-DosTime` als `'""'` in `tage-sichern.ps1`**
- [`tage-sichern.ps1` L72–75](https://github.com/kaaasi/eishockey-manager-redone/blob/a6a58743d94d9fed7137b495170694a57b5c94e3/tools/dosbox/tage-sichern.ps1#L72):
  Ob Windows PowerShell 5.1 an `-File` den Wert leer oder als zwei Anführungszeichen übergibt, hängt von der Argumentaufbereitung ab. Kommt `""` wörtlich an,
  ist es in `ablauf.ps1` wahr und `Assert-EmStartValues` lehnt es ab. Ohne PowerShell nicht prüfbar; der Standardweg (feste Uhr) ist nicht betroffen, die
  Begründung im Kommentar stammt aus einem Lauf auf dem Rechner des Autors.

**V-03 (P3) – Vorgabeuhr des Szenarios passt nicht zur Standarduhr** – [`Verlauf.cs` L43](https://github.com/kaaasi/eishockey-manager-redone/blob/a6a58743d94d9fed7137b495170694a57b5c94e3/src/EishockeyManager.Tools/Scenarios/Verlauf.cs#L43):
Ohne `EM_VERLAUF_UHR` gilt `1993-10-13T08:00:10`, die Standarduhr der Skripte ist 10.09.1993 (`09/10/1993`, MM/TT). Nur der Rauchtest nutzt die Vorgabe, Ergebnis ohne
Wirkung; zur Vermeidung von Verwechslungen auf `1993-09-10T08:00:10` setzen.

Kein Befund: Rundreise-Abzug als Methode (Ausgangsstand = `TAG(k−1)` des Originals mit gleicher Startuhr; je Tag gleiche Ströme: Original nach dem Laden in allen 8 Tagen
`0xB7F391E9`, Remake `0x38787F0B`) ist belastbar; Szenario ändert keinen Zustand außerhalb des Ablaufs (s. u.).

## 3. Ausgeführte Prüfungen

**Gegenbeispiele erneut ausgeführt**
- Szenario `verlauf-tag`, Tag 1 (`EM_VERLAUF_HOK=…/FILE52.HOK`, `EM_VERLAUF_UHR=1993-09-10T08:00:10`, `EM_VERLAUF_SRAND=2`), `emtool hok export`, `emtool hok diff … TAG01.HOK`:
  **287 Felder** (Rückgabe 1), Rundreise (`EM_VERLAUF_OHNE_TAG=1`, Diff gegen FILE52) **17**, davon neu **271** (Stellenabzug wie im Skript) – wie im Bericht.
  Ausgabe des Szenarios: `rand 0x38787F0B, lrandom 3204375`, Tag: **3632 rand**- und 25791 lrandom-Züge; Hauptmenü 10.09. → 13.09.1993.
- rand-Zählung mit eigenem Zähler (Borland-LCG `x·0x015A4E35+1`, Schritte von „geladen“ bis „tag“ aus `original-zustand/zustand.txt` bzw. `vergleich.txt`, ohne `zufall.py`):
  Original 1706 / 2571 / 1951 / 1588 / 1303 / 1922 / 1868 / 1458, Remake 3632 / 4346 / 3967 / 3659 / 4080 / 3696 / 3779 / 3441 – alle 16 Werte wie im Bericht.
  lrandom-Periode 15625 (Schritt 16x+0xA7 mod 4 000 000); Abstände Original − Remake modulo Periode: 0, +36, 0, −119, −181, +202, 0, 0 – wie im Bericht.
  Das Zugprotokoll des Remakes (`zuege.txt.gz`, Tag 1) bestätigt den Überschuss im Bereich „Spieltag“: 2495 rand-Züge plus 642 in der Minutenschleife (Original gesamt 1706).
  Das Fenster des Originals endet nach dem Menüaufbau (Zug 0x44E3F), das des Remakes enthält ihn nicht (#1290): Verzerrung ≤ 2 Züge gegen 1775–2777 Überschuss.
- Befunde #1260 1–7 im Bericht/Code nachvollzogen: (1) „5 statt 3 Züge“ mit Hinweis „Zugzahl nach dem Laden nicht konstant“ im Bericht; (2) Startuhr +2 s nur als Vorgabewert,
  `srand-probe` je Sitzung vorweg (Bericht, README); (3) „Tag“ = Ereignistag; (4) `lauf-b/` im Referenz-Repo; (5) B4 „Markierung 0 oder 255“ (Bericht, README);
  (6) README-Tabelle (`-GameData`/`-DosBox` an richtiger Stelle); (7) `Assert-EmStartValues` (`\z`, Jahr 1980–2099), `Get-EmNextDosTime` (Mitternacht), `Assert-EmFocus` (ohne Fenster Abbruch; `Invoke-EmClick`
  prüft vor der Bewegung) – nur Codelesen. `$script:Window` wird in `Start-EmGame` vor allen Eingaben gesetzt, die zusätzliche Prüfung bricht keinen bisherigen Ablauf.
- #1290–#1294: offen, Labels `befund` + P2/P1/P1/P2/P2 + `dosbox`, Titel passend zu den Belegen. **Erwartet offen, nur bestätigt.** srand-Versatz unter Last: offen, im Bericht als Grenzfall
  dokumentiert (`original-zustand/srand.txt` 2/2 Läufe `0xB7F391E9`; verworfener Lauf `02x` mit Startwert +3 s in `zustand.txt`); nicht neu gemessen (kein DOSBox in der Cloud).

**Szenario und Rauchtest.** `Verlauf.cs` setzt nur `Host.Seed`, den Speicherordner des Ladedialogs (`SaveContext.Directory`, `AutoSaveOverride=false`) auf ein temporäres Verzeichnis,
führt Laden und Tag aus und löscht den Ordner im `finally`; Ströme werden nur mit `EM_VERLAUF_NACHZIEHEN>0` umgestellt; die Aufzeichnung (`Draws`) ist `AsyncLocal`. Der Rauchtest
`Scenario_RunsAndWritesImages(verlauf-tag)` läuft grün mit dem Eintrag `["verlauf-tag"] = 1`; `HokImportAblauf.SaveGamesFolder` wurde nur `internal` gemacht. Abbruchzähler (`StepLimit` 1000) vorhanden.
Eine Mutation des Rauchtests habe ich nicht gefahren (Eintrag ist eine reine Bildzahl).

**Regel 2.1.** `git diff --name-only ebb8175e..HEAD` enthält keine Bild-, HOK-, VGA- oder Videodateien; Referenzdaten werden nur gelesen.

**`tools/pruefen.sh` (alle drei Läufe, Commit a6a58743, SDK 10.0.402, Ergebnis: bestanden)**

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4535 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3027 | 0 | 781 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3028 | 1507 | 0 |

Der im PR genannte eine übersprungene Test mit Originaldaten ließ sich nicht nachstellen: im Lauf mit Daten **0 übersprungen**; im Testcode gibt es kein festes Überspringen
(`Skip`-Suche nur LINQ). Wahrscheinliche Ursache ist eine auf dem Rechner des Autors fehlende Zusatzdatei (nicht belegt); die Leitstelle kann im PR nachfragen. Kein Hindernis für den Merge.

**Nicht geprüft / Annahmen.** PowerShell (`verlauf-remake.ps1`, `ablauf.ps1`, `EmDosBox.psm1`) und die DOSBox-Messungen des Originals (Zustände, TAGk) nur gelesen bzw. aus den abgelegten Dateien
nachgerechnet; kein Pixelvergleich (keine Oberflächenänderung). Keine neuen `[APPROX]`; die Schlussfolgerung „kein zeitabhängiger Zufallszug“ im Bericht ist als `[APPROX]` gekennzeichnet und wird
akzeptiert, solange `re-zufall` sie nicht widerlegt. Ablage: Reviewdatei nur auf `review/dosbox-verlauf-teil2`; nichts am Code oder im Referenz-Repo geändert.
