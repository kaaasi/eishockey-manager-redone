# Review PR #1586 – Nachtrag Runde 36, Welle 2

Base `c56a7d1bdcdd10f4d7e1c3d9f5b039d055dc3f22` · Head `570f9be087a162d8f8f1f45214c1093f319e055b` · Erstreview, unbeaufsichtigt · Reviewer: Claude Code
(konfiguriert: Sonnet 5.6), frische Sitzung ohne Mitarbeit am PR. Checkout nachgewiesen (`git rev-parse HEAD` = Head, `git status` leer). Reiner Doku-PR: Build und Tests entfallen.

## 1. Merge-Empfehlung: **nein**

Zahlen, Vollständigkeit, umgestellte Zweige und Entscheidungen stimmen. Aber zwei Funde sind in den Dateien ihrer Spur nicht vollständig lösbar; beide
führen in Dateien der gleichzeitig laufenden Nachbarspur (P2-1, P2-2; gleiche Einstufung wie P2-2/P2-3 im Plan-Review #1568). Beides sind kleine Textänderungen
in der Spurtabelle. Die Klausel „Berührungen“ deckt Ausnahmen, ersetzt aber nicht die richtige Zuteilung bekannter Stellen.

## 2. Befunde

### P2-1 – Z3-23 steht in `funde-mannschaft`, gezeichnet wird in Dateien von `funde-vertrag-markt`

[`docs/arbeitspakete.md`, Spurtabelle](https://github.com/kaaasi/eishockey-manager-redone/blob/570f9be087a162d8f8f1f45214c1093f319e055b/docs/arbeitspakete.md). Z3-23 (Markierungslinien: Farbe 0x10, x 7 bis 236 / 258 / 158) betrifft Aufstellung, Verträge
und Transferliste. `funde-mannschaft` nennt dafür `PlayerHintLine.cs`; diese Datei zeichnet nichts.

- *Probe:* `grep -rnE "HoverRow|HoverColor" src/EishockeyManager.UI` → Zeichnen und Farbe in `TeamUi.cs` Z. 24 und 56–59; Aufrufe in `ContractsScreen.cs` Z. 326,
  `TransferScreen.cs` Z. 458, `LineupScreen.cs` Z. 359, `NationalLineupScreen.cs` Z. 279. `grep -n HLine src/EishockeyManager.UI/Screens/Team/PlayerHintLine.cs` → kein Treffer.
- `TeamUi.cs`, `ContractsScreen.cs` und `TransferScreen.cs` gehören `funde-vertrag-markt`.
- *Vorschlag:* Z3-23 nach `funde-vertrag-markt` (dort dann auch die Aufrufe in den beiden Aufstellungen, siehe P2-2).

### P2-2 – Z3-09 „alle Listen“ reicht in die Aufstellungen von `funde-mannschaft`

Z3-09 verlangt laut [Bericht 36-3](https://github.com/kaaasi/eishockey-manager-redone/blob/570f9be087a162d8f8f1f45214c1093f319e055b/docs/analyse/zweigabdeckung-36-3.md) „ART bei Ausgeliehenen in 0x13 (alle Listen)“ und steht ganz in `funde-vertrag-markt`.

- *Probe:* `grep -n RoleShort` → die Spalte ART zeichnen `LineupScreen.cs` Z. 363, `NationalLineupScreen.cs` Z. 283 und `ContractsScreen.cs` Z. 327, jeweils selbst in der
  Rollenfarbe (`TeamUi.RoleColor(p.Role)`). Die ersten beiden Dateien gehören `funde-mannschaft`.
- *Vorschlag:* Z3-09 teilen (ART in den Aufstellungen an `funde-mannschaft`) oder die vier Zeichenstellen ausdrücklich einer Spur geben, z. B. über einen
  gemeinsamen Baustein in `TeamUi.cs` mit genannter Ausnahme.

### P3-1 – Beifang `RowAt`: nur „Verträge“ zugeteilt

Bericht 36-3, „Beifang“: Zeilenklick in Verträgen **und Aufstellung** um ein Pixel falsch. `funde-vertrag-markt` nimmt nur „Verträge“. Dieselbe Formel steht in
`LineupScreen.cs` Z. 125 (auch von `NationalLineupScreen.cs` Z. 122 und 272 benutzt); keine Spur nennt sie. *Vorschlag:* in `funde-mannschaft` ergänzen.

### P3-2 – Berichte: zwei Angaben ungenau

- Der neue Satz „die Tabellen dieses Berichts zeigen den Stand davor“ passt in 36-3 nicht ganz: Die Fundtabellen enthalten Z3-24 und 0x484D4 schon. Der Text darüber
  nennt weiter „23 Funde: einen P1, acht P2“; es sind 24 und neun P2. Gemeint sind nur die Zähltabellen.
- Aus Review `zweige-3` P3-3 fehlt im Bericht die dritte Präzisierung: Die Kürzung Z3-20 ändert im Spiel nichts (`grep -n "Z3-20" docs/analyse/zweigabdeckung-36-3.md`).

### Besonders geprüft

- **Vollständigkeit:** Skript über die Spurtabelle: 55 Nummern (Z1-01–13, Z2-01–17, Z3-01–24, Z-57), jede in genau einer Spur; geteilt nur Z1-06 (Gehalt, Name),
  Z2-04 (ohne Jugend, Jugend) und Z3-14 (Taktik, Verträge, Tabelle/Stärken), die Teile sind zusammen vollständig. Aus `aufstellung-reste`: P3-1, P3-2, P3-4,
  lückenloses Ordnen und Verteidiger im Halt in `funde-mannschaft`; „VERL.“ = Z3-21, Blockreiter = Z3-02; P3-3 ist im Merge-Kommentar zu #1573 erledigt.
- **Dateigrenzen:** übrige Funde an den Codestellen nachgesehen; Ausnahmen P2-1, P2-2. Die Dateilisten der parallelen Spuren überschneiden sich selbst nicht.
- **Elf Zweige:** CSV-Diff: genau 11 Zeilen „umgesetzt“ → „fehlt“ (Z1-13 3×, Z2-16 2×, Z2-17 3×, Z3-24 2×, Z3-14 1×), dazu nur die Stelle von 0x38C2C
  (`TurnManagerRegister.cs:ManagerValue`). Funde und Werte entsprechen den drei Reviews (Ausnahme P3-2). Summen 4.935 / 648 / 147 / 205 stimmen mit der CSV.
- **R36-E1 bis E4:** kein Widerspruch zu einer Spurbeschreibung. E1: Z2-07, Z2-10, Z3-15 „nur Marke“; Z3-02 und Z3-01b bleiben echte Umsetzung. E2: Z1-07 nur Marke.
  E3: Z3-17 nur Marke. E4: in `funde-bedienung`, Start nach `regel-reste`.

### Erwartet offen – bestätigt

Die Spurbeschreibung verlangt den Start nach dem Merge von `regel-reste` und `fenster-bedienung` und `funde-knoepfe` zuletzt. #1574 und #1572 sind zum Prüfzeitpunkt offen.

## 3. Ausgeführte Prüfungen

| Prüfung | Ergebnis |
|---|---|
| `git diff --stat c56a7d1b 570f9be0` | 6 Dateien, nur `docs/**` (+73 −27) |
| `zweige.py <em.exe> pruefen` | Rückgabe 0; 5.935 von 5.935 zugeordnet, `fehlt` 205 |
| CSV gezählt (Python) | 4.935 umgesetzt, 648 ohne Wirkung, 147 bewusst anders, 205 fehlt |
| Nummern je Spur (Python) | 55 von 55, Mehrfachnennung nur die drei Teilungen |

Keine neuen `[APPROX]`. **Grenzen:** Dateigrenzen per Lesen und Codesuche; die Funde selbst nicht erneut am em.exe nachgebildet (Sache der Erstreviews). Beifang außer
`RowAt` nicht als Fund gewertet.
