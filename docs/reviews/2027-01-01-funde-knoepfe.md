# Review PR #1609 – Spur `funde-knoepfe`

Base `2941caf0a31cc4e226dbe1f4ff0bcc56fa159a02` · Head `56a185df4661583063dba5f751a67a93b8e04540` · Erstreview, Checkout nachgewiesen (`git rev-parse HEAD` = Head,
Arbeitsbaum leer) · Reviewer: Claude Code (Opus 5.6), frische Sitzung ohne Mitarbeit am PR.

## 1. Merge-Empfehlung: **ja**

Z3-13 ist umgesetzt: Ein grauer Knopf wirkt beim Loslassen auf ihm, Herausziehen bricht ab. In 1.500 zufälligen Mausfolgen wirken dieselben Knöpfe in
derselben Reihenfolge wie im Code von em.exe. Sehr kurze Klicks wirken genau einmal, ein Bildschirmwechsel beim Halten löst nichts aus. Offen sind drei P3, die
den Merge nicht aufhalten; zu P3-1 gehört eine Entscheidung des Nutzers.

## 2. Befunde

P0, P1, P2: keine.

### P3-1 – Vertragsfenster: Wer vom Knopf auf ein Feld zieht, klickt im Original das Feld an

[`ButtonField.cs:74`](https://github.com/kaaasi/eishockey-manager-redone/blob/56a185df4661583063dba5f751a67a93b8e04540/src/EishockeyManager.UI/ButtonField.cs#L74)
meldet nur den Abbruch, `ContractDialog` wertet ihn nicht aus. Die Übergabe nennt die Stelle als „gelesen, nicht nachgebildet“; hier ist die Nachbildung.

*Beleg Original* (`emu16.py`, ab 0x4A5F1 mit dem echten 0x4BEBD; Mausabfrage 0x0C068 durch eine Ereignisliste ersetzt, Lage in beiden Mauszeigern 0xC147 und
0xC157 gleich gesetzt, Fenster y = 24, Knopf ab y + 0x4F): Drücken auf dem Knopf, dann mit gehaltener Taste nach

| Ziel (x 50) | Ergebnis |
|---|---|
| auf dem Knopf losgelassen | 0x4AB66, Knopf 1 |
| y + 0x35, + 0x40, + 0x48, + 0x4D | 0x4A660, der Klick gilt dem Feld |
| y + 0x34, y + 0x4E, seitlich hinaus (x 200) | keine Wirkung, wartet weiter |

*Beleg Remake* (Wegwerftest, `ContractDialog`, Angebot 500 DM): Direkt auf „Versicherung“ gedrückt wechselt `Insured` von false auf true; auf „Mach' ich!“ gedrückt und
auf „Versicherung“ gezogen bleibt es false.
*Folge:* nur diese eine Bewegung. Die übrigen Aufrufer sind gelesen: Sie prüfen die Lage von vor dem Drücken oder fragen neu ab; die Meldung ohne Frage ist umgesetzt.
*Vorschlag:* Eigenheit oder Fehler entscheidet der Nutzer (`AGENTS.md` §2 Nr. 9). Bis dahin wie im Original, oder nach seiner Entscheidung `[ABWEICHUNG]` am Code.

### P3-2 – Vor dem ersten gezeichneten Bild wirkt ein Knopf beim Drücken

[`ButtonField.cs:51`](https://github.com/kaaasi/eishockey-manager-redone/blob/56a185df4661583063dba5f751a67a93b8e04540/src/EishockeyManager.UI/ButtonField.cs#L51)
leert die Liste beim Wechsel; erst `ScreenHost.Draw` füllt sie. Im Zwischenbild (150 ms, `DesktopGame.cs:246`) wird der Bildschirm nicht gezeichnet, bekommt aber Eingaben.
Im PR als Restlücke genannt, im Code ohne Marke.

*Beleg:* `Host.Show(new SettingsScreen(…))`, dann ohne Bild `Host.Update` mit `LeftClick = LeftDown = true` auf `BackButton`: Der Bildschirm ist sofort verlassen,
erwartet war Warten auf das Loslassen.
*Folge:* In dieser Zeit lässt sich ein Druck nicht durch Herausziehen zurücknehmen. Er wirkt weiterhin nur einmal, wie vor dem PR.
*Vorschlag:* Das Drücken bis zum ersten gezeichneten Bild zurückhalten (wie beim Rollen in der Werbung) oder die Stelle mit `[REMAKE]` begründen.

### P3-3 – Verdecken durch Fenster und Loslassen beim Fehlerbericht sind kaum durch Tests geschützt

*Beleg:* Diese Mutationen lassen alle 96 Fälle von `KnoepfeLoslassenTests`, `FehlerberichtTests` und den Tests der Eingabeschlange grün:
`s.Buttons.Cover()` entfernt in `OriginalDialog.DrawWindow`, `TeamInfoWindow`, `TransferDialog`, `PlayerInfoPopup` und in der Firmen-Info der Werbung;
`host?.CancelButton()` entfernt in `BugReportControl`; `input.LeftDown = false` nach dem Hinausziehen entfernt in `ButtonField.Filter`.
Der Code selbst ist an allen Stellen richtig. `VerdeckteKnoepfe_WirkenNicht` und `AbgebrochenerKnopf_WirktNicht` prüfen nur den Baustein, nicht die Aufrufer.
*Vorschlag:* `FensterUeberDerTabelle_NurSeineKnoepfe` auf die genannten Fenster über ihrem Bildschirm ausweiten; je ein Fall für Bericht und Hinausziehen.

### Besonders geprüft

- **Sehr kurze Klicks:** 3.000 zufällige Läufe durch `InputQueue` und `ScreenHost` mit Maus an anderer Stelle beim nächsten Bild: 2.714 Klicks, jeder genau einmal.
- **Wechsel beim Halten:** `BildschirmwechselBeimHalten_WirktNicht`; ohne `Buttons.Reset()` rot.
- **Klickflächen ohne Knopf:** In der Zufallsprobe und in `NebenDemKnopf_WirktDasDruecken` unverändert beim Drücken. Der WM-Knopf „Gruppe 1/2“ wirkt auch im Original beim
  Drücken (0x2F6AC, 0x2FA2D selbst gelesen).
- **Fenster über Bildschirmen:** keine Doppelauslösung gefunden; alle Fenster mit Knöpfen und Fenster über Knöpfen rufen `Cover` auf.
- **Soll = Ist:** Die 13 Aufrufer von 0x4BEBD sind selbst gesucht (10 über 0x120:0x6B, 2 über 0x14CF:0x6B, 1 nah) und decken sich mit der Liste im Test; 19 von 19 Dateien.

### Erwartet offen (bestätigt)

- Keine Nummern vorgegeben. Die Trefferfläche ohne linke Spalte und oberste Zeile (Übergabe) ist nachgebildet: im Original x + 1 bis x + 56, y + 1 bis y + 11.
  Sie bestand schon vorher; die Leitstelle entscheidet, ob daraus ein Issue wird.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` (alle drei Läufe), SDK 10.0.402, Ergebnis „bestanden“:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 6685 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3993 | 0 | 1239 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3994 | 2691 | 0 |

- **Nachbildung 0x4BEBD** (eigenes Skript mit `emu16.py`): Klick und Halten wirken; Herausziehen, Loslassen daneben und Zurückziehen liefern 0; der Rechtsklick beim Halten ändert
  nichts. 1.500 Zufallsfolgen mit zwei Knöpfen, 1.516 Knopfwirkungen, gegen `ScreenHost`: 0 Abweichungen.
- **Mutationen:** 21, davon 14 rot (Filter aus, Herausziehen, Zurückziehen, Wechsel, Meldung und Frage, Stelle des Loslassens, WM-Knopf, Rollen, Finanzbuch, Rechtsklick,
  Vereinsfenster, Protokoll, gedrücktes Bild), 7 grün (P3-3).
- **Bildvergleich Base gegen Head:** 25 Abläufe von `emtool screens`, 152 Bilder. Neun unterscheiden sich in Laden/Sichern nur im zufälligen Ordnernamen,
  eines in der Firmen-Info: Der Knopf darunter steht nach dem Klick nicht mehr gedrückt da, wie im Original (0x4BF97).
- **`zweige.py pruefen`:** ohne Meldung, 5.935 von 5.935 Zweigen zugeordnet, 0 auf `fehlt`. CI auf dem Head grün.
- **Nicht geprüft:** Bedienung unter Windows mit echter Maus.

**Akzeptierte `[APPROX]`:** keine neue. Unverändert bleibt: Die Pfeile der WM-Paarungen wirken beim Drücken, im Original beim Loslassen (0x2FB31, nachgebildet; in der Zweigliste
als „bewusst anders“ geführt).
**Annahme:** Der Mauszeiger 0xC157 (+4, +6) zeigt dieselbe Lage wie 0xC147; 0x4A62E prüft damit auch jeden gewöhnlichen Klick auf ein Feld.
