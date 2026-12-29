# Erstreview: Spur `export-reste` (PR #1526)

Reviewer: Claude Code (Opus 5.6), eigene Sitzung ohne Implementierungskontext, unbeaufsichtigter Lauf, 29.12.2026.
Base `e8291c088a0b6976d46240de18a75bb17d9c55e3`, Head `c54117ce7731eb1332f3b97c0156b3cdc41427f1` (= Head des PR vor und nach der Prüfung; `git status --porcelain` leer).

## 1. Merge-Empfehlung: **Ja** für genau diesen Head

Kein P0, P1 oder P2, drei P3. Die sechs Teile tun, was der Plan verlangt. Export und Verläufe sind an keinem Tag schlechter als auf der Base, die
Zugfolgen gleich. Die Schreibstellen in 0x84D7, 0x377F7, 0x3E657, 0x4B101, 0x4B127, 0x4B270 und 0x5602D rechnen aus den Bytes von em.exe dasselbe
wie das Remake.

## 2. Befunde

**P3-1 – Rückkehrer vom Markt: `ForgetDressed` beim Import wirkt nicht, die Angabe zu +0x0A stimmt nicht.**
[OriginalImport.Squads.cs Zeile 109–111](https://github.com/kaaasi/eishockey-manager-redone/blob/c54117ce7731eb1332f3b97c0156b3cdc41427f1/src/EishockeyManager.Core/Originalstand/OriginalImport.Squads.cs#L109-L111),
[VerlaufFile84FelderTests.cs Zeile 19](https://github.com/kaaasi/eishockey-manager-redone/blob/c54117ce7731eb1332f3b97c0156b3cdc41427f1/tests/EishockeyManager.Core.Tests/Random/VerlaufFile84FelderTests.cs#L19).
Der PR nennt „5DC3 Platz 10 +0x0A … der Import ließ das Kennzeichen stehen, behoben, wirkt nach der Rückkehr auch im Spiel“. Belege:
- `Tag1_AlleFelderBisAufDieAusnahmen` auf der Base zeigt für 5DC3 nur `+0x15 Reihe: 00 → 02` und `+0x16: 12 → 11`, nicht +0x0A.
- Am Head ohne `ForgetDressed(player)`: Test weiter grün (0 Felder übrig), ebenso die übrigen 37 Tests der Auswahl.
- Am Head zusätzlich ohne `lastLines[player] = slot[0x15]` (Zeile 66): `+0x15 Reihe: 00 → 02` ist wieder da. Diese Zeile ist die Behebung.
- Probe über alle 199 HOK des Referenz-Repos: 13 angebotene Spieler; bei 11 wurde `Withdraw` angenommen, keiner war danach eingesetzt,
  mit und ohne `ForgetDressed`. A706 und A706B lehnen die Rückkehr ab.

*Vorschlag:* die Schleife samt `onMarket` streichen oder mit einem roten Test belegen; Testkommentar und PR-Tabelle auf +0x15 berichtigen.

**P3-2 – Kommentar „zusammen höchstens 2.000 Aufrufe“ ist falsch.**
[MatchEngine.PenaltyBox.cs Zeile 59–60](https://github.com/kaaasi/eishockey-manager-redone/blob/c54117ce7731eb1332f3b97c0156b3cdc41427f1/src/EishockeyManager.Core/Spiel/MatchEngine.PenaltyBox.cs#L59-L60).
Der Zähler `[bp-0xa]` steigt nur beim Wechsel des Satzes (Datei 0x3782A), der Rücksprung 0x37825 → 0x37802 lässt ihn stehen. Nachbildung ab 0x377F7
mit den Sätzen `[7,0,0,0,FD,54]`: 16 Aufrufe von 0x35540, Zähler am Ende 6. Die Grenze 0x7D0 greift nie. Ohne Folge im Spiel, weil jede Strafe abläuft.
*Vorschlag:* „ohne wirksame Grenze; der Zähler zählt Sätze“.

**P3-3 – Zwei neue Zweige des Nachrichtenspeichers sind ungetestet.**
[FinanceInbox.cs Zeile 187 und 192](https://github.com/kaaasi/eishockey-manager-redone/blob/c54117ce7731eb1332f3b97c0156b3cdc41427f1/src/EishockeyManager.Core/Finanzen/FinanceInbox.cs#L187-L192).
Ohne `StoreChanged(shown: message)` und ebenso ohne `StoreChanged()` nach dem Anlegen bleiben alle 847 Tests zu `Hok|Message|Nachricht|Verlauf|OriginalExport`
grün. Betroffen wären nur Textreste: eine sofort gezeigte Meldung des Saisonendes (0x2790B → 0x2791B) und eine Meldung, die vor der nächsten Änderung
des Speichers wieder gelöscht wird. *Vorschlag:* je ein kleiner Test mit importiertem Stand, der den Text im freien Satz prüft.

**Offen beim Nutzer (kein Befund):** 965B +0x114/+0x115, Rekordgegner nach dem Saisonwechsel. Das Verhalten ist gegenüber der Base unverändert und die
Frage steht in der Übergabe. Die Marke `[ABWEICHUNG]` nimmt die Antwort vorweg; entscheidet der Nutzer „wie im Original“, muss sie weg.

**Erwartet offen:** Für Z-25 / #1412 Punkt 1 liegt inzwischen ein Mitschnitt vor (`verlauf/file84/strafbank`, drei Fälle mit Folge, `docs/analyse/dosbox-verlauf.md`).
Das unveränderte Verhalten ist damit nach `AGENTS.md` 2.9 belegt und markiert. #1412 Punkt 2 bleibt laut Plan aus.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` (alle drei Läufe, SDK 10.0.402, Commit `c54117ce`): **bestanden**. CI-Build auf dem Head: grün.

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 5980 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3660 | 0 | 1101 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3661 | 2319 | 0 |

**Rundreise** (`emtool hok import` → `hok export`, alle 199 HOK des Referenz-Repos, Base und Head; `KAPUTT.HOK` lehnen beide wegen der Prüfsumme ab): Ergebnisliste gleich, jede exportierte Datei zwischen
Base und Head bytegleich. 16 Stände kommen bytegleich zum Original zurück, 88 weitere ohne abweichendes Feld; der Rest weicht genau wie auf der Base ab.

**Verläufe** (Bash-Nachbau von `verlauf-remake.ps1 -Modus einzeln`; Zugprotokolle an allen Tagen gleich der Base):

| Verlauf | Base | Head |
|---|---:|---:|
| FILE52 Tag 1–8 | 0 | 0 |
| FILE84 Tag 1 / Tag 2 / Tag 3–6, mit `EM_VERLAUF_MEISTERREST=1` | 26 / 29 / 0 | 6 / 29 / 0 |
| FILE84 Tag 1, ohne Schalter | 176 | 156 |
| `file80-weltkugel` TAG07 (übrige Tage gleich) | 3 | 2 |
| FILE73 Tag 3, 6, 13, 14, 15 (übrige Tage gleich) | 732, 905, 752, 316, 300 | 731, 904, 751, 310, 299 |

An Vereinssätzen in FILE73 fallen nur Abweichungen weg oder werden kleiner. Die sechs Reste an FILE84 Tag 1 sind die im PR genannten.

**Nachbildung am em.exe** (`emu16.py`, eigene Skripte):

| Stelle | Ergebnis |
|---|---|
| 0x84D7(0) | 8 Läufe auf Vereinsblöcken echter Stände, zur Hälfte mit Zufallswerten: +0x2C, +0x2E, +0x2F, +0x31 wie `BeginMatchDay` |
| 0x377F7–0x37833 | leert Managerverein, Vereinssatz 0 (nur mit freiem Managersatz) und Land in Satz 5; andere Vereine und Länder bleiben |
| 0x4B127, 0x4B101, 0x4B270 | 25 Zufallsspeicher: Ordnung, erster freier Satz und Löschen gleich |
| 0x367B1 | Zähler 231 → 28. April; mit Datumswurf 2 „26. April“ wie im Original |
| 0x55F00–0x563AD (0xCED8) | 40 Zufallsfälle, 77 Einschübe, davon 26 zweite und 18 mit Verschiebung: Paarungszeile gleich |
| 0x3E657 | Argument 0 ohne, Argument 1 mit Zinsertrag; Aufruf 0x3F09A übergibt 0 |
| 0x36169 (gelesen) | tauscht +0x14 nur für Sätze < `[0x386]`; 0xA88D, 5DC3 +0x16 und 965B +0x114/+0x115 fasst es nicht an |

**Regressionstests:** Die zehn als rot genannten Fälle sind auf dem Code der Base rot (nachgestellt), am Head grün.

**Rückmutationen am Head** (19, Auswahl von 38 Tests): 16 rot. Grün blieben `ForgetDressed` (P3-1) und die beiden aus P3-3.

**Nachrichtenspeicher (R35-E8):** eigene Probe mit FILE52, FILE84, A706, FILE65 und FILE44 über mehrere Saisons mit zufälligen Meldungen: rund 1.470 Exporte, davon
339 mit mehr als 24 offenen Nachrichten (höchstens 40). Belegte Sätze = min(24, offen), jede Marke Pool +0x1E passt zu ihrem Satz, keine ohne Satz,
Wiederimport gleich viele. Bildprobe `posteingang-voll`: Leiste bei 1 und 40, Posteingang Seite 1 und 7 in Ordnung.

**Abdrücke und Nummernliste:** Der PR ändert keinen Abdruck. Die geänderten fremden Tests (Satzzahl 24 aus `MessageSlots`, 40 Plätze, Obergrenzen der
Modulzugriffe) sind begründet. Die Nummernliste nennt alle sechs Teile und die vier Punkte aus Z-40.

**Akzeptierte `[APPROX]`:** Stapelreste hinter dem Text (`MessageResidue.cs`; 0x4B5A5 kopiert 0x6E Byte aus dem Stapel), Zeitpunkt des Leerens der
Strafbank (bestand schon).

**Annahmen und Grenzen:** 0x4F325 und das Leeren der Tabellenfelder am Saisonwechsel sind nicht nachgebildet, nur über FILE84 Tag 1 (Sätze 39 und 41)
belegt. Die Reihenfolge in Schritt (c) der WM-Schleife (0x5565C vor 0x55670) ist gelesen und über dieselbe Meldung belegt.
