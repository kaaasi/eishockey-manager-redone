# Erstreview PR #1460 – Spur `anzeige-animation`

Claude Code (Opus 5.6), frische Sitzung ohne Implementierungskontext, geplanter Lauf 25.12.2026.

- Base `bed6d4fe2ba682c6938e0d33e694cdbfdd73c75b` (= `main`), Head `503661eb46bd07b16d05c3d892b94aa6c4cdcaac` (= Head des PR und der Übergabe;
  Checkout: `git rev-parse HEAD` = Head, `git status --porcelain` leer).
- Referenz-Repo erreichbar (`git ls-remote … HEAD` = `4ffe890`). Mutationen und Proben nur in getrennten Arbeitskopien.

## 1. Merge-Empfehlung

**Ja** für Head `503661e`. Beide Bewegungen stimmen Bild für Bild mit dem überein, was die Originalbytes tun. Spielstand, Zufall und Endbilder sind
gegenüber der Base unverändert, F12 und ESC wirken in jeder geprüften Phase genau einmal. Kein P0, P1 oder P2; drei P3.

## 2. Befunde

### AA-01 (P3) – Getippter Text während der Regler-Bewegung geht verloren

[`SetupRoll.Release`](https://github.com/kaaasi/eishockey-manager-redone/blob/503661eb46bd07b16d05c3d892b94aa6c4cdcaac/src/EishockeyManager.UI/Screens/SetupRoll.cs#L52-L62)
gibt nur den Text des letzten Bilds weiter. Klicks und Tasten werden gemerkt, `InputState.Text` nicht.

- **Beleg** (Probe mit `ScreenDriver`): Manager „A“ angelegt, Klick auf den Pfeil Level, ein Bild, Klick auf das Namensfeld (100 | 50), Text „B“, zwölf
  Bilder, Text „C“. Base: Name `ABC`. Head: Name `AC`.
- **Einordnung:** Das Fenster ist höchstens zehn Bilder (rund 0,17 s) lang, und der Klick ins Namensfeld muss ebenfalls hineinfallen. Von Hand kaum
  zu treffen.
- **Vorschlag:** Text wie die Klicks sammeln und erst im Bild nach dem gemerkten Klick weitergeben. Im selben Bild reicht nicht: `UpdateNormal`
  wertet keinen Text aus.

### AA-02 (P3) – `docs/wettbewerbe.md` widerspricht dem neuen Befund

[Zeile 64](https://github.com/kaaasi/eishockey-manager-redone/blob/503661eb46bd07b16d05c3d892b94aa6c4cdcaac/docs/wettbewerbe.md?plain=1#L64) sagt weiter, das
Original decke im Endspiel zwei Plätze ohne Fenster auf. Der PR belegt das Gegenteil (0x33E86).

- **Beleg:** Nachbildung von 0x33E5E mit Wettbewerb 0 und Runde 4 (DGROUP 0x3B1 + 4 = 2 Plätze): kein einziger Aufruf, die Funktion kehrt sofort zurück.
- Zeile 62 („Aufdeckreihenfolge aus eigener Quelle“) ist schon länger überholt: `CompetitionModule.OnDebCupDrawLive` zieht aus dem gemeinsamen Strom.

### AA-03 (P3) – Drei neue Verhalten ohne Test

Diese Mutationen bleiben in den zugehörigen Testklassen grün:

| Mutation | Tests |
|---|---|
| `SetupRoll.Advance`: gemerkter Rechtsklick entfernt | `SetupReglerWalzeTests` 13 von 13 grün |
| `DebCupDrawLiveScreen`: Rechtsklick beschleunigt nicht mehr | `DebCupAufdeckBewegungTests`, `DebCupDrawFlowTests` 11 von 11 grün |
| `BugReportScreens.NameOf`: Eingriff im Live-Spiel nennt seinen Bildschirm nicht | drei Berichtsklassen 113 von 113 grün |

Das Verhalten selbst stimmt: Rechtsklick in der Auslosung und Eingriffsname (`Live-Spiel-Aufstellung`, `Live-Spiel-Taktik`) sind mit eigenen Proben
geprüft, der Rechtsklick während der Regler-Bewegung nur am Code.

### Erwartet offen, bestätigt

- **26 Bildunterschiede** wie im PR: 14 neue Abläufe und Bilder, 9 nur in Spalte 307, 3 mit Porträt-Rand.
- **Fund 1** (Vereinsauswahl markiert im Original das Wappenfeld): 0x28AFD–0x28B0B rechnet x = 7 + 132 · (Modus − 1), also 139 bei Modus 2.
- **Fund 2** (Taktik, Bandenwerbung): 0x2AA0F und 0x48C30 prüfen DGROUP 0x120 + Manager und setzen sonst die Richtung 0. Der Aufbau 0x482E9 ruft
  immer mit Richtung 0 auf, rollt also nie.
- **Fund 3** (Pfeile): 0x287EA verlangt x > 308; 0x28892–0x288A6 wartet auf das Loslassen, erst 0x2890A verstellt. Bestand schon auf der Base.
- **Fund 4** (`FehlerberichtTests.Bericht_InhaltUndSpielstandBytegleich`): in meinen Läufen nicht aufgetreten, Ursache nicht geprüft.
- **Pausen der Auslosung** `[APPROX]`: siehe unten.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` (alle drei Läufe) auf `503661e`, SDK 10.0.402, Ergebnis: bestanden. CI `build` auf dem Head: success.

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 5470 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3395 | 0 | 969 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3396 | 2074 | 0 |

**em.exe nachgerechnet** (Originalbytes in Unicorn, Fernaufrufe gestubbt und protokolliert; Übriges in der Disassembly gelesen)

| Stelle | Ergebnis |
|---|---|
| 0x0AF8D, Streifen 3 → 4 und 3 → 2 | elfmal „Rücklauf, Kopie 113 × 10“, Quellzeile 30 … 40 bzw. 30 … 20; Richtung 0: eine Kopie ohne Rücklauf |
| 0x33E5E | Streifen setzen, Pause 40, zehnmal (Name 120 × (n + 1) ab Zeile 0, Streifen 120 × (9 − n) ab Zeile n + 1, zwei Rückläufe, Kopie), Pause 40 |
| 0x33E5E nach einem Klick | nur Schritt 9, ein Rücklauf, keine Pause |
| 0x10AA5 | prüft nur den Pegel von Bit 3 an 0x3DA: Der zweite Aufruf direkt danach kehrt im selben Rücklauf zurück, also ein Bild je Schritt |
| 0x1027C, CRTC-Tabelle | 0xE3 an Port 0x3C2, 525 Zeilen: 60 Hz |
| 0x130EE mit 40 | 40 / 3 = 13 BIOS-Takte |
| 0x0FECF | ein Merker je Ereignis; mehrere Klicks fallen zusammen, Tasten setzen ihn nicht |
| 0x28111 | zwei Linien x 7–42, y 40 und 79; links und rechts nichts, `[ABWEICHUNG]` ist richtig |

**Eigene Proben**

| Prüfung | Ergebnis |
|---|---|
| Base gegen Head: drei Startwerte „live“, zwei ohne, je zwölf Tage | `SaveGame.Save`, Zufallsstand, Aufdeckfolge und Endbilder der Auslosungen (32 und 16 Plätze) gleich |
| Base gegen Head: 44 Reglerschritte, Bild nach der Bewegung | gleich bis auf die Spalten 305–307 (dort ausgeblendet) |
| Regler, F12 und ESC in jedem Bild 0–11 | F12 friert ein und setzt fort; ESC wirkt einmal, nach der Bewegung |
| Auslosung, 14 Zeitpunkte mit F12, ESC, Rechtsklick und dauernd Enter | jedes Mal 32 Plätze, dann Halt bis zum Klick; kein Hänger |
| Je 32 Plätze bei drei Startwerten | kein Punkt springt nach der Bewegung; Hintergrund des Felds Farbe 4 wie im Original |
| Berichte `_120120`, `_120314`, `_120419` Bild für Bild nachgespielt | Rand geschlossen, Level-Regler zwischen zwei Werten, Streifen halb weggeglitten |
| Absturz auf fremdem Thread, während die Bildschleife läuft | `…_Absturz_DEB-Pokal-Auslosung` vollständig nach 0,4 s |
| `nachweis.py bed6d4f 503661eb4` | Schema 76 gleich, Verlauf 28 von 28, Bilder 440 von 452 gleich; Rückgabe 1 wegen der 26 Unterschiede oben |
| `git diff bed6d4f 503661eb4 -- src/EishockeyManager.Core` | leer |

**#1458:** Ordnernamen enthalten nur Buchstaben, Ziffern und Bindestriche und enden nie auf Punkt oder Leerzeichen, sind also auch unter Windows zulässig
(nicht unter Windows ausgeführt). Der längste mögliche Eingriffsname hat 35 von 40 Zeichen. Gleiche Sekunde ergibt `_2`. Namen ohne Ergebnis, mit
Ausnahme oder Hänger ergeben `…_Absturz` innerhalb der Zeitgrenze (`BerichtBildschirmnameTests`). Ein Hänger verbraucht bis zu 10 der 30 s aller Teile;
der Standardweg liest nur Felder.

**Videos:** Spalte 307 weicht von `eisbaeren_f01_00204` mit Breite 110 um 14,7 ab, mit Breite 113 um 7,8 (Nachbarspalten 5 bis 10). `speedrun_t1_00057`
zeigt nur waagerechte gelbe Linien. `folge01_00217` und `eisbaeren_f28_00706` zeigen die Frage, keine Bewegung. **Kein** geprüftes Videobild zeigt eine der
Bewegungen; sie sind allein aus em.exe belegt.

**Mutationen:** 19 ausgeführt, 14 rot: Richtung, Breite 110, Klick und Tasten während der Bewegung, Ecke des Rands, Klick deckt sofort alle auf, Klick
bricht den Platz ab, Pause 42, Streifen steht still, F12 und Absturz ohne Namen, Namensfindung ohne Absicherung, Länge 41, fehlender Eintrag. Grün
blieben die drei aus AA-03, „letzten Text nicht weitergeben“ (zu AA-01) und `SetupRoll.Frames` = 9 (gleiche Bilder, Eingabe ein Bild früher; gleichwertig).

**Angepasste fremde Tests:** warten nur die Bewegung ab oder heben Schrittgrenzen an; keine Prüfung entfernt.

**Akzeptierte `[APPROX]`:** Pausen der Auslosung mit 43 Bildern (13 Takte zu 18,2 Hz = 42,8 Bilder, im Original bis zu einen Takt kürzer); rechte Maustaste
und Tasten beschleunigen die Auslosung (im Original ohne Wirkung, wie bisher).

**Annahme:** Eine Kopie dauert im Original länger als der Rücklauf (rund 64 µs). Auf sehr schnellen Rechnern liefen sonst mehrere Schritte je Bild.
