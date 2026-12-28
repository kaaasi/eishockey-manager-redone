# Review PR #1493 – Spur `saison-reste` (Runde 35)

Reviewer: Claude Opus 5.6 (frische Sitzung, Erstreview) · Base `baf2dc4055206ba5a542ae54fc6bbbb14240157c` · Head `77fbf9c15540541f0d2eeb9df7d5321734f8e8cf` (Checkout geprüft, Arbeitsbaum sauber)

## 1. Merge-Empfehlung: **ja**

Alle fünf Teile sind am Original belegt und durch rot → grün gedeckt. Die neuen Zustandsfelder überstehen Sichern, Laden, Rücksprung, Saisonwechsel und Hinzufügen. Keine P0–P2; drei P3, einer davon nur im Export, zwei nur Doku und Kommentar.

## 2. Befunde

**P3-1 – „Nur Weltkugel“: Der 13. April löscht +0xF3 und setzt Bit 0x40, das Original nicht.** [GameState.SeasonEnd.cs:47-53](https://github.com/kaaasi/eishockey-manager-redone/blob/77fbf9c15540541f0d2eeb9df7d5321734f8e8cf/src/EishockeyManager.Core/Saison/GameState.SeasonEnd.cs#L47-L53): `ResetSeasonEndFlags` nimmt nur `ClubOnly` aus. Der Klassenkommentar darunter (Zeile 65) sagt selbst, dass dieser Modus am Löschen und am Bit 0x40 vorbeispringt. Wirkung nur im Export, der Modus zeigt kein Fenster „Saisonende“.
- *Original:* Nachbildung mit `unicorn` über die Bytes von em.exe ab 0x54CEE, +0xF3 vorher 03, Fernaufrufe übersprungen (0xE8:0x93 liefert 1):
  `Modus 1: Halt 0x553FF, F3=03` · `Modus 0: 0x54D3B, dann 0x553AF → 0x553FF, F3=40` · `Modus 2: ebenso, F3=00`.
- *Remake:* Probe `Import(FILE54.HOK)` (Modus „nur Weltkugel“, Verein auf Platzindex 4 der 1. Liga, +0xF3 = 00), `Continue()` bis Saisonende → `SeasonEndFlags = 0x40`. Neues Spiel in diesem Modus mit Verein 0 bis 4: drei Saisons lang 0x40, mit Verein 5: 00.
- *Testlücke daneben:* Ohne `first.AddSeasonEndFlags(…)` ([SeasonFlow.SeasonFinish.cs:106](https://github.com/kaaasi/eishockey-manager-redone/blob/77fbf9c15540541f0d2eeb9df7d5321734f8e8cf/src/EishockeyManager.Core/Saison/SeasonFlow.SeasonFinish.cs#L106)) bleiben 1.881 Tests grün (Filter Hok, Original, Weltkugel, Kaderplatz, GameMode, Slot, Saisonwechsel, Verlauf). Der Code stimmt: FILE92 über den Saisonwechsel ergibt Verlauf `19 02 01 00` und +0xF3 = 03 wie FILE93.
- *Vorschlag:* In `WorldOnly` nicht zurücksetzen; Test FILE92 → FILE93 (Verlauf und 03) und FILE54 (kein 0x40).

**P3-2 – Doku nennt Schema 76 weiter als ladbar.** [spielstand-original.md:499](https://github.com/kaaasi/eishockey-manager-redone/blob/77fbf9c15540541f0d2eeb9df7d5321734f8e8cf/docs/formate/spielstand-original.md#L499) („ladbar sind nur das aktuelle Schema und Schema 76“) und [Zeile 687](https://github.com/kaaasi/eishockey-manager-redone/blob/77fbf9c15540541f0d2eeb9df7d5321734f8e8cf/docs/formate/spielstand-original.md#L687) („Stände mit Schema 76 laden mit „an““). Beleg: `grep -n "Schema 76" docs/formate/spielstand-original.md`; `OlderSchema_CanNoLongerBeLoaded(76)` belegt das Gegenteil.

**P3-3 – Kommentar überholt.** [SeasonFlow.SeasonFinish.cs:195](https://github.com/kaaasi/eishockey-manager-redone/blob/77fbf9c15540541f0d2eeb9df7d5321734f8e8cf/src/EishockeyManager.Core/Saison/SeasonFlow.SeasonFinish.cs#L195): „Das Remake hält kein Statusbyte … braucht keine Schemaänderung“. Seit diesem PR gibt es `Manager.SeasonEndFlags` mit Bit 0x40. Beleg: Codelesen.

### Erwartet offen – bestätigt
- FILE84 Tag 1: 27 Felder, davon 17 zu #1409 und 10 (`D294` Satz 2) zu #1411.
- `file80-weltkugel` TAG07: 2 Felder, `A88D` +0 (36 → 3E) und Konto Satz 5 (Etat je Laden, bewusst anders).
- Frage an den Nutzer zum Verlauf im Modus „nur Weltkugel“: Die Umsetzung entspricht dem Original (TAG07 `33 00 01 00`, FILE93 `19 02 01 00`).

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh`, alle drei Läufe auf dem Head:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 5655 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3452 | 0 | 1026 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3453 | 2202 | 0 |

Build ohne Warnungen, Kommentarprüfung grün, `Ergebnis: bestanden`; kein Test wiederholt.

**Gegenbeispiele.** Testdateien des Heads in einen Arbeitsbaum der Base kopiert: 8 rot, 27 grün. Rot sind beide genannten Strafbanktests, alle drei `VerlaufFile84SaisonresteTests`, `Tag06BisTag07_VerlaufUndAufstellungWieOriginal` und beide Fälle von `NurWeltkugel_KeinePunkteUndTitel` (im PR nur geschlossen, hier gelaufen).

**Einzelne Rückmutationen am Head** (ohne Mutation 31 von 31 grün):

| Zurückgenommen | rot |
|---|---|
| Teil 1: Strafbanksätze nach dem Laden 0 | `Freigabe_…_NachDemLadenWieNahtlos`, `Freigabe_…_SchreibtLetztesEingesetzt` |
| Teil 2: +0xE6 nicht importiert | `Bestenliste_NimmtPokalstandDesImports`, `Tag1_…` |
| Teil 2: Ereignisbits · Zurücksetzen von +0xF3 | `Tag1_…`, `VierSaisonwechsel_…` (2) · `VierSaisonwechsel_…` (2) |
| Teil 2: Verlauf „nur Weltkugel“ | `Tag06BisTag07_VerlaufUndAufstellung…` |
| Teil 2: Stufe je Sieg · 1 nach Auslosung · 30 für Neue | `DebPokalstandTests` 4 · 4 (dazu `Tag1_…`) · 1 |
| Teil 3: Import · Export ohne Bundestrainer | `Folgesaison_LadenBehaelt…` · `Tag1_…` |
| Teil 4: Spieltagsbeginn · Drittelpause | `Tag1_…`, `Energie_…` · `Energie_…` |
| Teil 5: „automatisch aufstellen“ | `Tag06BisTag07_VerlaufUndAufstellung…` |

**Zustandsfelder (eigene Proben):**
- 181 HOK-Stände importiert und exportiert: +0xE6, +0xF3, 0x376 und Teamwerte Deutschlands überall gleich, ebenso +0xE6 und +0xF3 nach Sichern und Laden.
- 22 Stände nahtlos gegen Sichern und Laden vor jedem Schritt: jeder Schritt bytegleich, 21 mit 12 Schritten, FILE54 mit einem (Spielende). Das ist eine eigene Auswahl; die 28 Stände des Umbau-Nachweises habe ich nicht wiederholt.
- Rücksprung der `GameSession` nach einer Ausnahme: Stand bytegleich, alle vier Felder wieder da.
- Hinzugekommener Manager: FILE65 und FILE84 tragen 1/30 bzw. 3/30; der Neue bleibt bis Saisonende 30 (Verlauf „nicht im Wettbewerb“, 0 Punkte).
- Entlassung: Kein Weg des Spiels setzt `Manager.Dismissed` (Kommentar an `SetDismissed`, Codesuche); nichts zu prüfen.

**Pokalsieger-Stufe (Z-18):** Mit diesem Stand 6 statt 5. Drei Spiele mit Pokalsieg (Startwerte 1–3, Kader auf 99) und EXPORT02 bis Saisonende: Stufe 6, Bestenliste 6; in den drei Spielen Verlauf 0x86, Bit 0x10 gesetzt. Original: 0x34D8D schreibt [0x5CF3] + 1, im Endspiel 5 + 1. Z-18 ist damit erledigt.

**Fundstellen em.exe (Disassembly):**
- 0x34333 setzt 1 je Manager; 0x34D8D nur nach dem dritten Termin ([0xD074] = 2, 0x34D06), wie im Remake; 0x29905 setzt 30.
- 0x55C87 liest +0xE6 und addiert Bit 7 für 0x387. 0x55B91–0x55BD2: Suche 13 … 8, Satz 0 trifft sofort (0x35), sonst 0x33.
- 0x5D351 zählt Werte 1 bis 6 mit 150; 30 zählt nicht.
- 0x84D7 (0x865D–0x8744) läuft ohne Prüfung auf ein eigenes Spiel über alle Kaderplätze. 0x07169 ruft am Ende 0x426BC (0x07C07).
- 0xD095 ff. liegt hinter dem letzten Byte des Blocks `D075` (0x20 Byte), steht also nicht im HOK. Das Tagesende löscht 0xD097 (0x55186), nicht 0xD096.

**Verlauf (`verlauf-tag`, `EM_VERLAUF_MEISTERREST=1`):** FILE84 Tag 1/2/3: 27/29/0 Felder, `file80-weltkugel` TAG07: 2. Wie im PR. Die Zugprotokolle habe ich nicht eigens verglichen.

**Angepasste fremde Tests:**
- `Freigabe_OhneEintrag_SchreibtLetztesEingesetzt` verlangte den Fehler aus #1437 (Verlust beim Laden). Die neue Fassung prüft das Gegenteil und ist unter der Mutation rot; keine Abschwächung.
- `ModulzugriffeTests`: 14 Obergrenzen gesenkt, keine erhöht. Die Umbauten dafür (lokale Variablen, zusammengefasste Aufrufe) ändern kein Verhalten.
- `RngTwinProbeTests`: nur die zwei neuen Felder ausgenommen, Abdrücke unverändert. `GameModuleTests` verlangt zusätzlich, dass die fünf ersetzten Felder weg sind.
- Stände 76 und 77 melden „falsche Version“ (`WrongVersion`).

**Akzeptierte `[APPROX]`** (nur Export): Freundschaftsspiele des Bundestrainers setzen die Energie der Vereinskader nicht; „nur Weltkugel“ ohne Bits 0x08/0x10 stehender Titelträger. `[ABWEICHUNG]` kein Titel im Verlauf für stehende Titelträger: passt zur Ewigen Tabelle.

**Annahme:** [0xDD39] sperrt in 0x34D73 die Pokalstufe. Die Querverweise zeigen nur Leser, ich nehme 0 an.
