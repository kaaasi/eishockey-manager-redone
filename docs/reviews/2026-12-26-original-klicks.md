# Erstreview PR #1470 – Spur `original-klicks`: Bandenwerbung und Taktik im Spiel

Claude Code (Opus 5.6), frische Sitzung ohne Implementierungskontext, geplanter Lauf 26.12.2026.

- Base `059281cd64605e040699a3ca465d12333828f54a` (= `main`), Head `77e76e06a5630e4d93aa8d8fd29230ba10cf640d` (= Head des PR und der Übergabe;
  Checkout: `git rev-parse HEAD` = Head, `git status --porcelain` leer).
- Referenz-Repo erreichbar (`git ls-remote … HEAD` = `4ffe890`). Mutationen und Proben nur in getrennten Arbeitskopien.

## 1. Merge-Empfehlung

**Ja** für Head `77e76e0`. Beide Funde treffen am em.exe zu, unabhängig nachgerechnet, und das Remake folgt dem Original in allen geprüften Fällen. Dass der PR über
den Wortlaut von #1467 hinausgeht (Vertrag beim Zeigen, rechte Taste, Fortsetzung nach „Annehmen“), ist nötig und belegt: Nur mit dem neuen Klick wäre der
Vertrag einer Fläche nirgends mehr zu sehen. Ein P3, schon auf der Base vorhanden.

## 2. Befunde

### OK-01 (P3) – Umrandung des Logokastens bleibt während der Verhandlung gelb

Klick auf einen abgelaufenen Vertrag mit Option: Das Original färbt den Kasten weiß (Farbe 7, 0x2B719–0x2B734), bevor es die Option prüft (0x2B75F). Das Remake zeichnet
ihn gelb (24), weil [`DrawOfferPanel`](https://github.com/kaaasi/eishockey-manager-redone/blob/77e76e06a5630e4d93aa8d8fd29230ba10cf640d/src/EishockeyManager.UI/Screens/Manager/AdvertisingScreen.cs#L557)
Weiß an `Cursor >= 0` knüpft und [`Enter`](https://github.com/kaaasi/eishockey-manager-redone/blob/77e76e06a5630e4d93aa8d8fd29230ba10cf640d/src/EishockeyManager.UI/Screens/Manager/AdvertisingScreen.cs#L285)
den Cursor auf −1 setzt. Nur Optik, auf der Base genauso.

- **Beleg Original:** Nachbildung (unten), Klick auf Fläche 8 mit Restlaufzeit 0 und Option: „VERTRAG Fläche 8, Umrandung Farbe 24, Umrandung Farbe 7, VERHANDLUNG“.
- **Beleg Remake:** Probe (Sendervertrag mit `MonthsLeft` 0, `OptionMonths` 12, Klick auf `TvPanel`, Frage offen), `Pixels[190 * 320 + 99]`: erwartet 7, ist 24,
  aus dem Zeigen wie aus den Angeboten.
- **Vorschlag:** Weiß auch bei offener Verhandlung zeichnen, bei Gelegenheit.

### Erwartet offen – bestätigt

1. **Reihenfolge der Banden:** Das Original sortiert nach „Annehmen“ aufsteigend nach Betrag, freie Felder links (0x2BB80–0x2BC91). Nachbildung: Feld 0 mit 5000, Feld 2 mit 300,
   Angebot 1008 für zwei Banden → 0, 0, 0, 300, 1008, 1008, 5000. Betrifft den Kern, hier zu Recht nicht geändert.
2. **Eistafeln:** Beide Tafeln lesen im Bildschirm dieselbe Angebotsreihe (Art 3: 0x2B3FD und 0x2BA49 setzen für beide `[bp−0x2F]` = 2, 0x2B711 addiert 1). Der Angebotswurf ist
   auch hier nicht geprüft.
3. **Trefferfläche der Banden:** Original Zeilen 29–53 (0x2B378–0x2B387, 0x2B9CC–0x2B9DB), Remake 34–58 (Probe). Sie wirkt jetzt auch beim Zeigen. Im PR benannt.

## 3. Ausgeführte Prüfungen

**`tools/pruefen.sh`, alle drei Läufe** (SDK 10.0.402, „bestanden“); CI `build` auf dem Head grün:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 5547 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3401 | 0 | 1003 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3402 | 2145 | 0 |

**(1) em.exe nachgerechnet.** Eigenes Skript führt die Bytes von em.exe im 16-Bit-Emulator (`unicorn`) aus. Fern- und Zeichenaufrufe sind ersetzt und
protokolliert, Mausereignisse vorgegeben.

- *#1467, Startangebot* (0x2B92E–0x2B99C): Banden, Trikot, Sender, Eisfläche; Manager 0, 1, 3; Angebote {}, {0}, {4}, {1,3}, {1,6,3}, {2,9}, dazu Störsätze eines anderen
  Managers. 72 von 72: höchster Partner mit Betrag (Sender höchstens 4), ohne Angebot 0.
- *#1467, beide Schleifen* (0x2B336–0x2C028) mit Ereignisfolgen:

  | Folge | Original | Remake |
  |---|---|---|
  | Zeigen auf belegte Fläche, dann Klick | Vertrag schon ohne Taste, dann „Angebot Partner 6“ | gleich |
  | Pfeil hoch, dann Klick auf dieselbe Fläche | Partner 5 bleibt | gleich |
  | aus den Angeboten auf andere Fläche | neue Fläche, deren letztes Angebot | gleich |
  | rechte Taste, Maus weg, rechte Taste | Feld bleibt bis zur nächsten Fläche, dann Ende | gleich |
  | „Annehmen“, Banden bleiben frei / keine frei | nächstes letztes Angebot / Feld leer, Zeigen | gleich |
  | Option abgelaufen, aus dem Zeigen / aus den Angeboten | danach Zeigen / danach Angebote | gleich |
  | gesperrte Eistafel aus den Angeboten | hält fest, zweimal rechte Taste wirkungslos | `[ABWEICHUNG]` |

- *#1468* (0x486F1–0x48DDC), Klick auf die Pfeile von Feld 0, 1, 2, je oben und unten: Kennwert 0 trifft alle, Kennwert 1 trifft Feld 0 nie, Feld 1 und 2 immer. Den Kennwert
  setzt der Aufruf im Spiel auf 1 (0x54368–0x54385, unabhängig vom Team), der vom Hauptmenü auf 0 (0x4578D–0x4579C). Feld 0 ist DGROUP 0x375 (0x47CB2).
- *Auswahlrahmen:* DGROUP 0x4B82 = 3, 78, 3, 78, 87, 315; 0x4B8E = 86, 157, 164, 235, 86, 158 – passt zu den drei neuen Rechtecken.
- *Video* 6:19–6:48 gegen die neuen Bilder gesichtet: Rahmen und „unbefleckt“ folgen der Maus, nach dem Klick weiße Umrandung mit CCH, JWE ohne Angebot, 4 SAT.

**(2) Bandenwerbung, eigene Proben.** Drei Manager mit je anderen Angeboten, je einer am Zug: alle Flächen zeigen, anklicken, bis an beide Enden blättern, „Annehmen“ ohne
Angebot, zweimal rechts. `StateFingerprint` (mit Zufallszustand) und `SaveGame.Save` sind danach gleich, das Startangebot gehört zum Manager am Zug. Kündbarer
Vertrag über sieben Banden: erst 3, dann 4 Banden angenommen, dazwischen gleich das nächste Angebot.

**(3) Taktik, eigene Proben.** Nationalteam im Spiel: Pfeile und Tasten (A, C, Leertaste, Enter) ohne Wirkung, `StateFingerprint` gleich, auch nach Wechsel zur
Aufstellung und zurück. Außerhalb schaltet der Knopf bei Verein und Nationalteam. Beim Verein folgt die Neuaufstellung beim Verlassen, aus dem Hauptmenü wie
aus der Aufstellung.

**(4) Umbau-Nachweis** `nachweis.py origin/main HEAD`: Schema 77 gleich, Verlauf 28 von 28, Bilder 457 von 469 gleich (13 davon bis auf den Temp-Namen). Alle 14 gemeldeten Unterschiede liegen im
Ablauf `werbung` und decken sich mit der Tabelle im PR; gesichtet, je Bild erklärt (umbenannt, anderes Startangebot, neuer Rahmen, Folgewerte).

**(5) Dateigrenzen:** `git diff --stat origin/main...HEAD -- src/EishockeyManager.Core` leer. Keine gemeinsame Datei geändert.

**Rot→grün:** `BandenwerbungKlickTests` und `TaktikImSpielSperreTests` mit den beiden Bildschirmen der Base: 21 von 21 rot.

**Mutationen** (92 Tests zu Werbung, Taktik, Rollen), alle rot:

| Mutation | rot |
|---|---:|
| erstes statt letztes Angebot | 17 |
| Zeigen ohne Vertrag | 11 |
| Klick auf die gewählte Fläche beginnt neu | 1 |
| nach „Annehmen“ auch ohne freie Bande weiter | 1 |
| nach der Verhandlung immer Angebote | 1 |
| rechte Taste verlässt sofort | 2 |
| Zuschauerrahmen nur bei freier Tafel | 1 |
| gesperrte Tafel bleibt in der Angebotsschleife | 1 |
| Sperre in der Taktik entfernt | 3 |
| Sperre in der Taktik auch außerhalb des Spiels | 7 |

**Angepasste fremde Tests:** gelesen. Sie legten nur das alte Klickverhalten fest und prüfen weiter dasselbe. Der entfallene Test galt einem Schritt, den es nicht mehr gibt.

**`[APPROX]`:** keine neuen, zwei entfallen. **`[ABWEICHUNG]` gesperrte Eistafel:** akzeptiert. Die Schleife ohne Ausweg über die rechte Taste ist oben nachgebildet und als Fehler
des Originals einzuordnen (`AGENTS.md` §2 Nr. 9).

**Annahme, nicht nachgestellt:** Ohne „Scrolling“ wartet das Original auch beim Zeigen und beim ersten Angebot 3 Takte (0x2AE69–0x2AE7F). Das Remake wartet nur beim Blättern.
