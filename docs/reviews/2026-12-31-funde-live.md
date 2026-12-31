# Review PR #1590 – Spur `funde-live`

Base `556c670bb2a2eed17eba311153c50b407f0c6245` · Head `ecd06db458455de2e93efcfa26e8d6e924b8db8b` · Erstreview, Checkout nachgewiesen (`git rev-parse HEAD` = Head,
Arbeitsbaum leer) · Reviewer: Claude Code (Opus 5.6), frische Sitzung ohne Mitarbeit am PR.

## 1. Merge-Empfehlung: **ja**

Alle sieben Funde sind umgesetzt bzw. (Z3-17) wie entschieden markiert. Die Nachbildungen am em.exe laufen und stimmen mit dem Remake überein, auch mit vielen
zusätzlichen Zufallsfällen außerhalb der Tests des PR. Ohne eingeschaltete Drittelseiten bleibt das Spiel bitgleich zur Base, die Originalverläufe ändern sich nicht. Zwei P3
(ein ungetesteter Schutz, veraltete Sätze) halten den Merge nicht auf.

## 2. Befunde

P0, P1, P2: keine.

### P3-1 – Kein Test bemerkt, wenn der Reporter eine stumme Chance doch meldet (Z3-18, Oberfläche)

[`LiveMatchScreen.cs:731`](https://github.com/kaaasi/eishockey-manager-redone/blob/ecd06db458455de2e93efcfa26e8d6e924b8db8b/src/EishockeyManager.UI/Screens/Live/LiveMatchScreen.cs#L731)
überspringt die Meldung bei `ScoreboardChance.Silent`. Der Code ist richtig (Nachbildung Abschnitt 4: ohne Eingesetzten kein Reporter), aber nicht abgesichert.
- *Beleg:* `if (c.Silent) continue;` gelöscht, dann `EM_REQUIRE_GAMEDATA=1 dotnet test tests/EishockeyManager.UI.Tests -c Release`: 1768 bestanden, 0 fehlgeschlagen.
  `Silent` kommt in den Tests nur in `EmptyLineupGoalSceneTests` (Kern) vor.
- *Wirkung bei einem Rückfall:* eine Meldung ohne Schützen und zusätzliche Züge aus lrandom. Der Fall tritt praktisch nie ein.
- *Vorschlag:* Test am Live-Bildschirm mit einem Managerverein ohne Eingesetzte: `MessagesShown` enthält keine Chance dieses Vereins.

### P3-2 – Drei Stellen sagen weiter, der Managerwert entstehe nur im Tageslauf

Der PR widerlegt den Satz mit Z3-24, lässt ihn aber stehen:
- [`docs/spielberechnung.md:587`](https://github.com/kaaasi/eishockey-manager-redone/blob/ecd06db458455de2e93efcfa26e8d6e924b8db8b/docs/spielberechnung.md?plain=1#L587) („Schalter 1 nur im Tageslauf
  0x54C9F“); Zeile 630 derselben Datei sagt jetzt das Gegenteil.
- [`docs/reverse-engineering.md:996`](https://github.com/kaaasi/eishockey-manager-redone/blob/ecd06db458455de2e93efcfa26e8d6e924b8db8b/docs/reverse-engineering.md?plain=1#L996).
- [`MatchEngine.Live.cs:405`](https://github.com/kaaasi/eishockey-manager-redone/blob/ecd06db458455de2e93efcfa26e8d6e924b8db8b/src/EishockeyManager.Core/Spiel/MatchEngine.Live.cs#L405) und 411–412, dort unter `[ORIGINAL]`.
- *Beleg:* `r36_funde_live.py`, Abschnitt 1: Datei 0x4F1C1–0x4F1E9 schreibt 0x974B in Modus 2 (40, 40, 30, 100), in Modus 0 nicht.
- *Vorschlag:* „nur“ streichen und die Ligapaarungen (0x4F1D5) ergänzen.

### Hinweise ohne Befund

- **Verläufe belegen Z3-24 nicht:** In FILE52, FILE73, FILE84, `file94-saison` und `file10-fahne` wird `OnLeaguePairingsShown` kein einziges Mal gerufen (Zählprobe im Code). Der
  Nachweis beruht auf der Nachbildung, nicht auf einem Spielstand des Originals.
- **Ergebnisse ohne Live-Anzeige:** Mit eingeschalteten Drittelseiten ändern sie sich auch dann, wenn keinem Verein zugesehen wird. Das ist richtig: 0x37A62 ruft den Seitenwähler
  0x3A88A am Drittelende nur abhängig von DGROUP 0x5A55, nicht von 0x5A56 (Datei 0x385E7–0x385FC).
- **Für die Leitstelle:** Die zwei nur gemeldeten Unterschiede aus „Restlücken“ (Pfeilflächen der WM-Gruppenseite; Schützenname bei ein bis drei Eingesetzten) stehen nur im PR und
  gehören nach `docs/arbeitspakete.md` (Merge-Prüfung Nr. 6). Ich habe sie nicht nachgestellt.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` (alle drei Läufe, SDK 10.0.402), Ergebnis „bestanden“; CI-Build auf dem Head grün:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 6347 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3866 | 0 | 1168 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3867 | 2480 | 0 |

**Gegenbeispiele** (`python3 r36_funde_live.py gamedata/em.exe`, Ausgabe gleich den Zahlen im PR; jede Mutation einzeln in einer Kopie):

| Fund | Nachbildung | Mutation → rote Tests |
|---|---|---|
| Z3-24 | Abschnitt 1 | Aufruf in `Step` 1, in `Skip` 1, Spielstandwert 6, Strafenwert des Vorgängers 6, „unter neun“ 3, Dauer-Eisfeld 1 |
| Z3-06 | Abschnitt 2 | keine Meldung 6 + 1 (UI), ohne Tempogrenze 2, leere Aufstellung 1, Anzeige 1, vorgegebene Züge 2 |
| Z3-11 | Abschnitt 3 | 1 |
| Z3-16 | Abschnitt 5 | 2 |
| Z3-17 | R36-E3 | nur Marke und Kommentar geändert, Verhalten unverändert: bestätigt |
| Z3-18 | Abschnitt 4 | Szene 1, Dauer-Eisfeld 1, Meldung **0** (P3-1) |
| Z2-08 | Abschnitt 6 | Gruppe 1, Endrunde 1 |

**Zweigliste:** Soll 11 = Ist 11 (9 `umgesetzt`, 2 `bewusst anders`); `zweige.py gamedata/em.exe pruefen` Rückgabe 0, ohne Meldung.

**Besonders geprüft:**

- **Z3-24, Rechnung:** 400 zufällige Kader (Reihen, Eingesetzte, Werte, Reihe auf dem Eis) durch 0x4F1C1–0x4F1E9 und durch `OnLeaguePairingsShown`: Managerwert, Felder 0x18–0x1D, Zahl der
  Verteidiger und Abwehrreihe in 400 von 400 Fällen gleich (207-mal 100 wegen weniger als neun Spielern).
- **Z3-24, Zufallsfolge und Spielstand:** Base gegen Head, 4 Startwerte, je 150-mal `Continue` über den Saisonwechsel, zwei Manager, mit und ohne Zusehen; verglichen sind nach jedem Schritt beide
  Ströme, Managerwert und Prüfsumme des Spielstands. Seiten aus: alle 40 Messpunkte gleich. Seiten an: Folge anders, wie verlangt. Kein neues Zustandsfeld, keine Stufe nötig.
- **Penaltyschießen:** 150 zufällige Fälle (Tempo 0 bis 80, 0 bis 22 Eingesetzte, mit und ohne Manager, zufällige Startwerte) mit 1.656 Schüssen gegen die Nachbildung: Schussfolge, Züge je Schuss
  und Endstand beider Ströme in allen Fällen gleich, unter und ab Tempo 70.
- **Verläufe** (Szenario `verlauf-tag`, je Tag aus dem Stand des Originals vom Vortag, Bash-Nachbau von `verlauf-remake.ps1 -Modus einzeln`, ohne `EM_VERLAUF_MEISTERREST`): Summe der abweichenden
  Felder Base = Head, Felder und Ströme auch je Tag gleich.

| Verlauf | Tage | Base | Head |
|---|---:|---:|---:|
| `file52` / `lauf-b` | 8 / 8 | 0 / 0 | 0 / 0 |
| `file73` | 15 | 45 | 45 |
| `file84` / `lauf-b` | 6 / 6 | 212 / 212 | 212 / 212 |
| `file80-weltkugel` | 10 | 2738 | 2738 |
| `file94-saison` | 61 | 1771 | 1771 |
| `file10-fahne` | 10 | 12 | 12 |

- **Abdrücke:** keiner geändert. Geänderte Erwartungen in vorhandenen Tests: `ModulzugriffeTests` (Spiel → Originalstand 14, Spiel → Ablauf 228) und `PenaltyDarstellung0UiTests` (Meldung je Schuss), beide im PR
  begründet und nachvollzogen.
- **Bildvergleich Z3-16:** kb\143 gegen `eisbaeren_f20`: 02826 Gast 0,99, 02930 Heim 0,98, jeweils ohne Versatz; Gegenprobe Ligaspiel 04418 höchstens 0,17.

**Akzeptierte `[APPROX]`:** `LiveMatchDay.ShowLeaguePairings` – ein Eingriff während der Meldungen der Minute 20, 40 oder 60 zählt erst nach der Neurechnung.

**Annahmen, nicht selbst geprüft:** Übrige Funde der anderen `funde`-Spuren sind erwartet offen. Die Verläufe `mitschnitt` und `strafbank` liefen nur über die vorhandenen Tests.
