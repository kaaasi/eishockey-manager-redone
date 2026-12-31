# Review PR #1571 – Spur `zweige-liste`

Base `c7fe2fb0ed17dace91f981fa6a03161dd3ff79e1` · Head `d6b57337bd732d1a5c61b104279c74d94bffde55` · Erstreview, Checkout nachgewiesen (`git rev-parse HEAD` = Head,
Arbeitsbaum leer) · Reviewer: Claude Code (Opus 5.6), frische Sitzung ohne Mitarbeit am PR.

## 1. Merge-Empfehlung: **ja**

Das Werkzeug tut, was der Plan verlangt, die Zahlen stimmen, alle 26 „bewusst anders“ tragen ihre Marke am Code, und die Stichprobe von 20 „umgesetzt“
ergab keine falsche Zuordnung. Z-57 ist am Original nachgebildet und am Remake mit roten Tests belegt. Offen sind nur zwei P3 in Liste und Bericht;
sie halten den Merge nicht auf.

## 2. Befunde

P0, P1, P2: keine.

### P3-1 – Z-57 umfasst fünf Zweige, nicht drei

[`zweigabdeckung.csv`](https://github.com/kaaasi/eishockey-manager-redone/blob/d6b57337bd732d1a5c61b104279c74d94bffde55/docs/analyse/zweigabdeckung.csv):
0x28B9E und 0x28BA7 stehen auf `umgesetzt` („Auswahlfenster öffnen“). Beide unterscheiden Fälle, die es nur bei **schon offenem** Fenster gibt, also genau
den direkten Wechsel aus Z-57:
- 0x28BA7 fragt „Fenster offen?“ (`[bp-2e]`) und lässt dann die Blende vor dem Öffnen weg.
- 0x28B9E fragt „dasselbe Feld wie zuvor?“ und wechselt dann nur die Zeile, ohne das Fenster neu zu zeichnen.

*Beleg Original* (Nachbildung N, Teil 3): Kopfwahl Zeile 1 offen, Klick auf Kopf Zeile 2 → Fenster bleibt offen, gewählt ist Zeile 2, 0x28BC8 (Neuzeichnen)
nicht erreicht. Kopfwahl offen, Klick aufs Wappen → Vereinswahl offen, 0x28BC8 erreicht, Blende 0x28BA9 nicht.
*Beleg Remake* (Probe R): beide Fälle rot; der Klick bleibt ohne Wirkung. Codesuche: `UpdateHeadPicker` und `UpdateClubPicker` rufen weder `HeadArea` noch
`LogoArea` auf (nur `UpdateNormal`).
*Folge:* Der Bericht beschreibt den Wechsel in Worten richtig, die Zweige dazu gelten aber als erledigt.
*Vorschlag:* beide auf `fehlt` (Z-57), Zahlen im Bericht nachziehen (`fehlt` 5, `umgesetzt` 2.992) oder bei der Umsetzung in Welle 2 miterledigen.

### P3-2 – Z-57: Die Fläche zum Schließen ist größer als das Namensfeld

[`zweigabdeckung.md`](https://github.com/kaaasi/eishockey-manager-redone/blob/d6b57337bd732d1a5c61b104279c74d94bffde55/docs/analyse/zweigabdeckung.md) nennt nur
x 46 bis 135. Das Original prüft dazu nur y > 44 (0x28F6E) und keine Zeile: Auch ein Klick zwischen oder unter den Zeilen schließt das Fenster.
*Beleg* (Nachbildung N): x 45 offen, x 46 zu, x 135 zu, x 136 offen; y 44 offen, y 45 zu; (90 | 235) unter den Zeilen zu.
*Vorschlag:* im Bericht „x 46 bis 135, y ab 45, unabhängig von der Zeile“, sonst setzt Welle 2 nur `NameArea` um.

### Hinweis (kein Befund, schon vor dem PR so)

`pruefen` sucht nur die Adresse irgendwo im Berichtstext. Setzt man 0x28B19 (Z-56, dort als umgesetzt geführt) auf `fehlt`, bleibt die Rückgabe 0. Wer in
`zweige-1` bis `zweige-3` einen Zweig `fehlt` einträgt, dessen Adresse schon in einem Bericht steht, bekommt also keine Meldung.

### Erwartet offen – bestätigt

- 2.557 Zweige ohne Zuordnung (Thema „übrige“); keine ihrer Handspalten geändert.
- Z-57, Umsetzung in Welle 2 (mit P3-1 und P3-2).

## 3. Ausgeführte Prüfungen

### Gegenbeispiele (`Z` = `python3 tools/reverse-engineering/zweige/zweige.py <em.exe>`)

| Probe | Ergebnis am Head | Base |
|---|---|---|
| `Z pruefen` | Rückgabe 0; 5.935 / 3.378 / 2.557, `fehlt` 3 | 103 Fehler, Rückgabe 1 |
| `Z liste` gegen die CSV | bytegleich | – |
| `Z zuordnen` mit 0x041A4, `git diff --numstat` | 1 Zeile, Rückgabe 0 | 192 Zeilen, Rückgabe 1 |
| 0x2A21B `fehlt`, in keinem Bericht | gemeldet, Rückgabe 1 | – |
| dasselbe, Adresse nur in `zweigabdeckung-36-2.md` | Rückgabe 0 | – |
| dasselbe, Datei heißt `zweigabdeckung-35-2.md` | gemeldet, Rückgabe 1 | – |
| zwei Zuordnungen auf zwei Branches, `git merge` | ohne Konflikt, 2 Zeilen | – |
| Stelle mit unbekannter Datei; keine Adresse; kein Zweig; unbekannte Klasse; Zeile fehlt in der CSV | je Meldung, Rückgabe 1 | – |
| 60 Zweige ohne Bericht auf `fehlt` gesetzt | 60 Meldungen (keine Grenze bei 50) | – |

### Liste (Vergleich beider CSV-Stände per Skript)

- 121 Zweige `fehlt` der Base = **94 umgesetzt + 1 ohne Wirkung + 26 bewusst anders**. Alle 121 stehen in der Fundliste, ihre Klasse passt zur Übersicht „Übrige Funde“.
- Tabellen je Thema und je Bildschirm im Bericht = CSV.
- 123 weitere Zeilen mit geänderten Handspalten: 98 nur mit neuer Stelle, 0x54964 und 0x5497B mit neuer Klasse, 23 „zusätzlich berichtigt“. Die geänderten
  Stellen sind im genannten Quelltext vereinbart, nicht nur erwähnt.
- Die 23 Berichtigungen und 0x54964/0x5497B am Listing und am Code gelesen: richtig (außer der Vollständigkeit von Z-57, P3-1). Auch 0x5914B–0x5915A:
  Ohne Auswahl springt 0x58F5E vorbei, eine neue Auswahl setzt den Betrag auf −1 (0x5969B ff.).

### Die 26 „bewusst anders“ und 0x47A98

Jeder Zweig am Listing gelesen, Marke `[ABWEICHUNG]` am Code vorhanden und inhaltlich passend:

| Zweige | Marke |
|---|---|
| 0x07654 | `Transfer.Unsolicited.cs`, `ExpireUnsolicitedOffer` |
| 0x091B6 / 0x0920C | `MatchEngine.LineChanges.cs`, `ChangeLines` / `LinesByEnergy` |
| 0x274F7 0x27B5F 0x33D65 0x44F24 0x44F2B 0x45400 0x4540C 0x45412 0x45419 0x45428 0x4543F 0x54D23 | `MainMenuScreen.cs`, `Update` (DGROUP 0x1DB) |
| 0x285F2 0x285FB 0x28605 0x28672 0x2869D | `SetupScreen.cs`, `UpdateNormal` |
| 0x36251 | `CupsEurope.cs`, `InitialChampion`; `OriginalExport.Cups.cs`, `InitialDebCupWinnerName` |
| 0x40E75 / 0x42D1C | `Squad.Lineup.Club.cs`, `ClickPlayer` / `Transfer.cs`, `IsSquadFull` |
| 0x4A765 0x4A76E / 0x4CB3D | `ContractDialog.cs`, `Update` / `SeasonEndScreen.cs`, `ManagersAt` |

0x47A98 „ohne Wirkung“: bestätigt. `[bp-14]` = 1 setzt nur „unfair“; dort ist `[bp-e]` = 0 (0x47542), der Weg geht über 0x477AD nach 0x47A9E.

### Stichprobe „umgesetzt“ (20 von 94)

Zufällig gezogen (Startwert 1571, je Gruppe gleicher Stelle höchstens einer), am Listing und am Code gelesen, alle richtig: 0x087B3 0x26F3A 0x27275 0x28B19 0x2926A
0x30E90 0x35908 0x37B39 0x37D20 0x38BEE 0x3F093 0x40955 0x44E15 0x47A8F 0x4AD81 0x4B5CB 0x4CAB3 0x54217 0x549B9 0x54EA7.

### Z-57

- **N, Nachbildung am Original:** Datei 0x28A6D–0x28FD2 auf den Bytes von `em.exe` im Emulator (Unicorn, 16 Bit), Aufrufe übersprungen, Eingaben x `[bp-48]`, y `si`,
  Ereignis DGROUP 0x5A16, Fenster `[bp-2e]`, Feld `[bp-52]`. Neben den Fällen aus P3-1 und P3-2: Rechtsklick auf Kopf Zeile 2 bei offenem Fenster → Kopf und
  Verein dieser Zeile 0xFF, Fenster zu; Rechtsklick (250 | 100) → nur Fenster zu.
- **R, Probe am Remake** (Wegwerftest in `EishockeyManager.UI.Tests`, zwei Manager angelegt): fünf Fälle, alle rot – Namensfeld schließt Kopfwahl, Namensfeld schließt
  Vereinswahl, Kopf → Wappen, Kopf Zeile 1 → Kopf Zeile 2, Rechtsklick leert die Zeile. `SetupZeilenTests` im selben Lauf grün.

### `tools/pruefen.sh` (alle drei Läufe, SDK 10.0.402, Commit = Head, Ergebnis: bestanden)

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 6232 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3771 | 0 | 1156 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3772 | 2460 | 0 |

CI-Build auf dem Head: grün. Pixelvergleich und Mutationen am Spielcode entfallen (kein `src/**`, keine neuen Tests); Rückprobe des Werkzeugs an der Base siehe Tabelle.

### Akzeptierte `[APPROX]` und Annahmen

- Keine neuen `[APPROX]`; die in der Liste genannten (0x4B191 Posteingang, 0x2962E ff. Name ohne Kopf und Verein) stehen am Code.
- Annahme: Die 74 nicht gezogenen „umgesetzt“ sind nur über Skript (Stelle vorhanden) geprüft, nicht einzeln gelesen.
