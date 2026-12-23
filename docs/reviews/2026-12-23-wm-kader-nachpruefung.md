# Nachprüfung PR #1404 – `wm-kader` (Runde 34, Fixlauf zu P2-1, P2-2, P3-1 und #1415)

Claude Code (Opus 5.6), frische Sitzung ohne Implementierungskontext, geplanter Lauf 23.12.2026. Nachprüfung von
[`2026-12-22-wm-kader.md`](2026-12-22-wm-kader.md), nur das Delta.

- Base `2d0183a31c78a9ba600869d3752823e0418b009a`, Head `3e88975ca72bd7a943985b9d03a9dc04fb87e848` (= Head des PR und des letzten
  Übergabekommentars; Checkout: `git rev-parse HEAD` = Head, `git status --porcelain` leer).
- Vorheriger geprüfter Head `906769af76aa75b669fb9cc2fb10c137ad825917`, dessen Base `4076ceaea178d1f37390466873a4fd3f96a1e5de`.
- Referenz-Repo erreichbar (`git ls-remote … HEAD` = `9e2df6d`). Mutationen und Proben nur in getrennten Arbeitskopien.

## 1. Merge-Empfehlung

**Ja** für Head `3e88975`. P2-1, P2-2 und P3-1 sind behoben und durch rote Rückmutationen gesichert. #1415 ist gelöst: TAG05 und TAG06 stimmen
Zug für Zug und bis auf das Konto von Satz 5 feldgleich mit dem Original überein. Die neue Verlängerungsregel ist an em.exe belegt, und
sie ist neben der Ausländerkennung die einzige Änderung an Spielen mit Verein. Offen sind zwei P3 ohne Einfluss auf das Verhalten.

## 2. Befunde

**P3-1 – Die Marke `[ABWEICHUNG]` zur leeren letzten Zeile der WM-Liste fehlt noch.**
[`NationalSquadScreen.cs:49`](https://github.com/kaaasi/eishockey-manager-redone/blob/3e88975ca72bd7a943985b9d03a9dc04fb87e848/src/EishockeyManager.UI/Screens/Competitions/NationalSquadScreen.cs#L49).
Der Nutzer hat am 22.12.2026 entschieden (O3 = A), dass der Klick nichts bewirkt; der Kommentar im PR von 21:30 Uhr UTC verlangt dafür die Marke
mit Fundstelle 0x3C93C. Das Verhalten stimmt (`At` liefert hinter dem Listenende `null`).
- **Beleg:** `git grep -n "0x3C93C" 3e88975 -- src docs` findet nur das Erstreview, `git grep "\[ABWEICHUNG\]"` in dieser Datei nichts.

**P3-2 – Zwei Zeilen des Fixlaufs sind richtig, aber von keinem Test im Core-Projekt abgesichert.** Je Mutation der ganze Lauf von
`EishockeyManager.Core.Tests` mit Originaldaten: 3736 bestanden, 0 fehlgeschlagen (samt 9 eigenen Probefällen).
- *`Caps = old.Caps` in `Rename`*
  ([`Transfer.Pool.cs:816`](https://github.com/kaaasi/eishockey-manager-redone/blob/3e88975ca72bd7a943985b9d03a9dc04fb87e848/src/EishockeyManager.Core/Transfer.Pool.cs#L816)),
  Mutation: 0 statt des alten Werts. Am Wechsel TAG06 → TAG07 laufen die umbenannten Plätze mit Länderspielen über `Exchange`; nur dessen Zeile prüft der
  Test. `Rename` trifft solche Plätze erst später: in einer Probe über je drei Wechsel ab sieben Ständen viermal (z. B. Saison 1995,
  Platz 46 TRUNZER → STANKOVIC, 8 Länderspiele).
- *`RecountSkaters` in der Verlängerung*
  ([`MatchEngine.Minutes.cs:542`](https://github.com/kaaasi/eishockey-manager-redone/blob/3e88975ca72bd7a943985b9d03a9dc04fb87e848/src/EishockeyManager.Core/MatchEngine.Minutes.cs#L542)),
  Mutation: Aufruf entfällt. Das Original zählt vor der Prüfung der Merker (Datei 0x38BA9–0x38BBA vor 0x38BC3), die Zeile ist also richtig. Sie
  wirkt: Verein 2, Saat 3, vier Wechsel ergeben ohne sie einen anderen Abdruck (aktiv und passiv), mit der Saat 2 des Tests nicht.
- **Vorschlag:** `WmPoolfelderTests` um einen zweiten Wechsel ab TAG07 ergänzen (Zähler je Platz bleiben) und eine Verlängerung im Play-off mit
  Strafe prüfen.

**Gegenbeispiele des Erstreviews, erneut ausgeführt:**

| Befund | Ergebnis am Head | Rückmutation |
|---|---|---|
| P2-1 | Export → Import: 0 falsche Plätze (Kennung und Länderspiele) bei FILE14, 49, 77, 78, 84, TAG06, TAG07, je vor und nach 1, 2 und 3 Wechseln; `.ems`-Rundreise gleich. Neues Spiel in beiden Modi grün | +0x13 aus dem Importrest: 4 Tests rot; +0x19: 8 rot |
| P2-2 | TAG06 → Saisonwechsel: Länderspiele an allen Plätzen gleich TAG07 (29 Plätze) | ohne Tausch in `Exchange` 1 rot; `Rename` siehe P3-2 |
| P3-1 | FILE77 Platz 48 mit Managerverein: PODLAHA, Kennung bleibt 0; ohne Managerverein umbenannt | ohne Prüfung des Managervereins 1 rot |

Ohne die Kennung am Saisonwechsel werden 5 Tests rot.

**#1415, geprüft:**
- *Felder und Züge:* TAG04 → TAG05 und TAG05 → TAG06 je 1 Feld (Konto von Satz 5, 1.500.000 Drittel-DM). Die Zugfolge ist gleich (1.154 rand und
  8.675 lrandom, 742 und 8.841), ebenso der Endzustand (`0xA5C5E6BE`/477975, `0xF9AD84BA`/2817047) laut `zustand.txt`.
- *Ursache 1, „Ganzer Tag“:* 0x36FEA–0x3700B sammelt die sechs Merker 0xA729 + m, 0x37028 springt damit vor allen Wettbewerbsprüfungen zur
  Minutenschleife 0x37088. Ohne die Einstellung sind beide K.-o.-Fälle rot. Mit der Vorgabe (aus, Nutzer 01.11.2026) bleiben 74 und 89 Felder.
- *Ursache 2, Verlängerung:* Alle Schreiber der Merker gesucht (`disasm.py --xref 0xA728 0xA72F`): gesetzt nur in 0x544C0 (einziger Aufrufer
  0x36B5D, vor den Minuten) und in 0x32AA3, dort nur im Zweig des DEB-Pokals. 0x32AA3 läuft nach Minute 60 (Datei 0x37211) und löscht alle
  sechs. `verletzung_verlaengerung.py` liefert das Ergebnis des PR: Würfe je Verlängerungsminute DEB-Pokal markiert 1, unmarkiert 0,
  Play-off 0, WM 0. Der Mitschnitt TAG06 zählt 60 Würfe in 0x38B8F bei 61 in 0x37A62 (TAG05: 60 und 60). Regel aus: TAG06 und 3 Fälle von
  `MatchInjuryTests` rot; DEB-Pokal mit gesperrt: 1 rot.
- *Wirkung auf Spiele mit Verein* (je 1.500 K.-o.-Spiele, Verletzungen bis Minute 60 / danach): Play-off 63 / 0 bei 226 Verlängerungen,
  Aufstiegsrunde 70 / 0 bei 213, DEB-Pokal 77 / 1 bei 197.

**Besonders geprüft, ohne Befund:**
1. *Abdrücke nach dem Rebase:* `range-diff` zeigt in den alten Commits nur Konflikte in Testkommentaren und Sollwerten, keine in `src/`.
   Rückschaltprobe über vier Saisonwechsel, `IsForeigner` aus dem Abdruck genommen:

   | Verein / Saat, passiv und aktiv | Base | Head | Head ohne Verlängerungsregel |
   |---|---|---|---|
   | 42 / 3 (`RngTwinProbeTests`) | `052EC463…`, `92984931…` | gleich Base | gleich Base |
   | 2 / 3 (bisher in `SpielberechnungAnschlussTests`) | `F9B8173A…`, `871CBA4C…` | anders | gleich Base |
   | 2 / 2 (neu dort) | `EC7C1E09…`, `A1F1A20E…` | anders | gleich Base |

   `LiveSessionUmbauTests`: Zufallszustand, Konto und alle Ergebnisse gleich Base; nur der gesicherte Stand (Schema, Ausländerfelder) ist anders.
   `JugendTeamsTests` (passiv): vor dem Commit zu #1392 grün mit dem alten Wert, mit ihm der neue Wert; die Verlängerungsregel ändert ihn nicht.
2. *Neue Saaten* (`DebCupTests`, `SeasonPaymentTests`, `SlotPoolValuesMultiSeasonTests`): mit der alten Saat und ohne die Regel grün, mit der Regel
   je ein Test rot. Der Wechsel folgt also nur aus der Regel.
3. *Regeln aus #1403* erhalten: Mit beiden Regeln zurückgeschaltet gleicht der Head der Base (Tabelle oben), FILE84 Tag 4–6 bleibt bei je 1 Feld.

**Erwartet offen (bestätigt):** Konto von Satz 5 (kein Etat beim Laden) als einziges Feld in TAG00 → TAG06 und AUTO08 · #1407 Rest: FILE84 → TAG01, unter den Ländersätzen
52–63 nur Satz 58, Teamwerte `5C 5A 58 56` → `54 5D 5B 5B` · Klick in die leere letzte Zeile bewirkt nichts (Marke: P3-1).

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh --schnell` (Head `3e88975`, SDK 10.0.402, Ergebnis: bestanden); CI `build` auf dem Head grün:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 5161 | 0 | 0 |

Verlauf (`verlauf-tag`, `hok export`, `hok diff`; Uhr 08:00:10, srand + 2 s, jeder Tag einzeln), abweichende Felder:

| Schritte | Base `2d0183a` | alter Head `906769a` | Head `3e88975` |
|---|---|---|---|
| FILE52 Tag 1–8 | je 0 | je 0 | je 0 |
| FILE84 Tag 1–6 | 1015, 30, 23, 1, 1, 1 | 954, 30, 23, 2, 60, 318 | 961, 30, 23, 1, 1, 1 |
| TAG00 → 01 → 02 → 03 → 04 | 278, 274, 264, 274 | je 1 | je 1 |
| TAG04 → 05 → 06 | 127, 120 | 74, 89 (Ablauf dort ohne „Ganzer Tag“) | je 1 |
| TAG07 → „auto“ → AUTO08 | 450 | 1 | 1 |

FILE84 Tag 1 hat 7 Felder mehr als der alte Head: Neun Plätze unterscheiden sich in +0x13 (acht neu, einer entfällt), weil der Export die Kennung jetzt
zum neuen Namen schreibt. An allen neun Plätzen zieht das Remake schon einen anderen Namen als das Original.

`main` steht inzwischen auf `4564fcb` (nur Doku und `tools/dosbox` neu); Zusammenführung ohne Konflikt.

Akzeptierte `[APPROX]`: im Delta keine neuen. Annahme: Für Play-offs ist die Verlängerungsregel nur durch Emulation und die Schreiber der Merker
belegt, nicht durch einen Mitschnitt. Nicht geprüft (außerhalb des Deltas): Bilder, Vollprüfung mit allen drei Läufen.
