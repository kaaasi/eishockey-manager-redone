# Zweite Nachprüfung PR #1609 – Spur `funde-knoepfe`, P2-1 sowie P3-2 und P3-3

Base `fcff10479d4ed17524870df45cb09096229f0592` · Head `f1af1d8317dd968259a19c2c5583004585d9da05` · zuvor geprüft `92a7c3166c28c08a4a186b1beb208cddec512ccd`
([erste Nachprüfung](2027-01-01-funde-knoepfe-nachpruefung.md)) · Checkout nachgewiesen (`git rev-parse HEAD` = Head, Arbeitsbaum leer) · Reviewer: Claude Code (Opus 5.6), „Prüflauf E“, ohne
Mitarbeit am PR. Umfang: der Fix zu P2-1 (`f1af1d83`) und der Fixlauf davor (`0ac3478f`, nach dem Rebase `6f8706df`). `git range-diff 04599200..0ac3478f fcff1047..f1af1d83`:
fünf Commits gleich, neu nur `f1af1d83`.

## 1. Merge-Empfehlung: **ja**

P2-1 ist behoben: Am echten Spielfenster kommen jetzt 100 von 100 Klicks an, wenn die Maus sofort nach dem Loslassen wegspringt. P3-2 und P3-3 sind ebenfalls behoben, neue Befunde gibt es nicht.
Unter Windows ist der neue Stand noch nicht gemessen; die Übergabe verlangt diese Probe auf dem NUC vor dem Merge („Heim“ und „Abbruch“, Soll je 30 von 30), dem schließe ich mich an.
P3-1 (Vertragsfenster) bleibt beim Nutzer.

## 2. Befunde

P0, P1, P2, P3: keine neuen.

| Befund | Ergebnis | Beleg |
|---|---|---|
| P2-1 Klick geht beim Sprung verloren | behoben | Tabelle unten; mein roter Test aus #1612 steht jetzt mit der echten Abfrage im PR |
| P3-2 Drücken vor dem ersten Bild | behoben | Das Drücken wartet auf das erste Bild, auch für Flächen ohne Knopf. Vier Rückmutationen in `ButtonField`: 5, 2, 1 und 1 rot |
| P3-3 Verdecken und Fehlerbericht ohne Test | behoben | alle sieben Mutationen des Erstreviews einzeln wiederholt: jede rot |
| P3-1 Ziehen auf ein Feld | wie angewiesen offen | nur ein `[APPROX]` in `ContractDialog`, Verhalten unverändert |

**Zur Frist von 30 Bildern:** Sie weicht von meiner Gegenprobe (ein Bild) ab, und das zu Recht. Mit einem Bild ist das neue Zeitmodell rot: Nach einer Stockung rechnet MonoGame mehrere Bilder ohne neue
Ereignisse nach. 30 Bilder decken die 0,5 s ab, die es höchstens nachholt.
**Restrisiko (kein Befund, in der Übergabe genannt):** Geht ein Loslassen ganz verloren, gilt die Taste bis zu 31 Bilder länger als gehalten. Die Frist läuft auch ohne Fokus weiter; wer später zurückkommt,
merkt davon nichts. Ein neuer Klick innerhalb der Frist wirkt genau einmal.

## 3. Ausgeführte Prüfungen

### Spielfenster unter Xvfb (`DesktopGame` mit Probebildschirm, XTest, frische Abfrage wie unter Windows; Aufbau wie in der ersten Nachprüfung)

| Bewegung nach dem Loslassen | `92a7c316` | `f1af1d83` |
|---|---:|---:|
| Sprung sofort | 53 von 100 | 100 von 100 |
| Sprung nach 1 ms | 54 | 100 |
| Sprung nach 20 ms | 63 | 100 |
| kein Sprung | 100 | 100 |
| Sprung sofort, dazu zufällige Stockungen bis 90 ms | – | 100 |

Mit Stockungen bis 300 ms kommen 85 bis 89 von 100 an, ohne jeden Sprung 79. Das ist die gewollte Regel aus #1572: Nach mehr als 250 ms verfallen beendete Klicks (`InputExpiry`). Kein Knopf wurde dabei abgebrochen.

| Probe am Spielfenster | Ergebnis |
|---|---|
| 10 Doppelklicks ohne Pause | 20 von 20 |
| Rechte Taste, Mausrad | 10 von 10; je 5 von 5 |
| Knopf drücken, außerhalb des Fensters loslassen; hinaus, zurück, loslassen | beide ohne Wirkung |
| Fokusverlust mit gehaltener Taste | ohne Wirkung, nichts bleibt gedrückt, nächste Klicks 10 von 10 |
| Ziehen neben dem Knopf, auch aus dem Fenster hinaus | jede Stelle kommt an, endet mit dem Loslassen |
| Fenster 1284 × 861 mit Rand | 10 von 10 |

### Echte Bildschirme im Zeitmodell (eigene Tests, Maus springt sofort nach dem Loslassen weg, mit und ohne Nachholbilder)

- **Training:** 300-mal vier Einheiten überstrichen, dann Sprung auf eine fünfte: immer alle vier gesetzt, die fünfte nie.
- **Regler in den Finanzen:** 600-mal beide Regler gezogen: Die Marke steht immer an der Stelle des Loslassens, kein Regler bleibt hängen.
- **Verlorenes Loslassen mit Fokuswechsel:** nach 5, 29, 31 und 100 Bildern ohne Fokus gilt die Taste noch 26, 2, 0 und 0 Bilder als gehalten.

### Rückmutationen (`KnoepfeLoslassenTests`, `FensterBedienungTests`, beim Fixlauf auch `FehlerberichtTests`)

| Mutation | rot |
|---|---:|
| Frist 0 / 1 / unbegrenzt | 5 / 3 / 2 |
| `Cover()` entfernt in `OriginalDialog` / `TeamInfoWindow` / `TransferDialog` / `PlayerInfoPopup` / Firmen-Info | 2 / 1 / 1 / 1 / 1 |
| `CancelButton()` im Fehlerbericht / `LeftDown` nach dem Hinausziehen | 1 / 1 |
| Vor dem ersten Bild: nicht warten / Abbruch vergisst das Drücken nicht / Stelle des Drückens ignoriert / Knopf wirkt beim ersten Bild sofort | 5 / 2 / 1 / 1 |

### `tools/pruefen.sh --schnell` auf genau diesem Head (die Tabelle der Übergabe stammt von vor dem Rebase)

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 6732 | 0 | 0 |

Ergebnis: bestanden (SDK 10.0.402). CI auf dem Head grün. Kein Pixelvergleich: Es ändert sich keine Darstellung.
**`[APPROX]`:** eine neue in `ContractDialog.Update` (P3-1, begründet, wartet auf den Nutzer); akzeptiert.
