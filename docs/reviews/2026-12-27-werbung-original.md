# Erstreview PR #1475 – Spur `werbung-original`: Reihenfolge der Banden, Eistafeln, Anzeige

Claude Code (Opus 5.6), frische Sitzung ohne Implementierungskontext, geplanter Lauf 27.12.2026.

- Base `2d7a32834113129c2436c136f3e48695f2426241`, Head `52aa6e39e9595ef07156a13ba0d8eb1472392fed` (= Head des PR und der Übergabe; Checkout:
  `git rev-parse HEAD` = Head, `git status --porcelain` leer).
- Referenz-Repo erreichbar (`git ls-remote … HEAD` = `4ffe890`). Mutationen und Proben nur in getrennten Arbeitskopien.
- `main` ist seit dem Lauf weiter (`f2a3c8c`, #1476 und #1478). `git merge-tree` meldet keinen Konflikt; der zusammengeführte Stand ist hier nicht getestet.

## 1. Merge-Empfehlung

**Ja** für Head `52aa6e3`. Alle drei Funde treffen am em.exe zu, unabhängig nachgerechnet. Das Remake stimmt in allen geprüften Folgen mit dem Original
überein, auch bei gleichem Betrag, geteilten Verträgen und mehreren Managern. Geld, Werbebewertung und Zufallszüge bleiben bei gleichen Verträgen
unverändert. Drei P3; zwei davon stehen schon auf der Base.

## 2. Befunde

### WO-01 (P3, schon auf der Base) – Lampe 4 leuchtet bei kündbaren Banden rot

Das Original prüft für die Lampe nur den Betrag (0x42BFF–0x42C07), ein kündbarer Vertrag gilt dort als belegt.
[`FreeAdSpace`](https://github.com/kaaasi/eishockey-manager-redone/blob/52aa6e39e9595ef07156a13ba0d8eb1472392fed/src/EishockeyManager.UI/Screens/MenuLamps.cs#L100)
fragt für die Banden `FreeBoards()`, das kündbare mitzählt; bei Trikot, Fernsehen und Eis stimmt es.

- **Beleg Original:** 0x42BE9–0x42C41 im Emulator, elf Verträge mit Bit 0x80: grün. Gegenproben: Bande frei → rot, Tafel 2 frei mit MEGAFROST → rot.
- **Beleg Remake:** alle Flächen belegt, `MenuLamps.Red(game)[4]` = `False`; nach `MarkContractsCancellable` = `True`.

### WO-02 (P3, schon auf der Base) – Verlängerter Vertrag bleibt „Kündbar.“

„Ja“ in der Verhandlung setzt im Original das ganze Byte +6 auf 0 (0x2B88C), also auch Bit 0x80.
[`AnswerRenewal`](https://github.com/kaaasi/eishockey-manager-redone/blob/52aa6e39e9595ef07156a13ba0d8eb1472392fed/src/EishockeyManager.Core/Finanzen/FinanceSponsors.cs#L568)
löscht nur die Option; der frisch verlängerte Vertrag zählt weiter als freie Fläche und wird beim nächsten „Annehmen“ überschrieben.

- **Beleg Original:** 0x2B75C–0x2B8FE im Emulator, Option 12 mit Bit 0x80, Antwort Ja: Byte +6 = 0.
- **Beleg Remake:** Test mit `MonthsLeft` 0, `OptionMonths` 12, `Cancellable` true, dann `OpenRenewal`, `AnswerRenewal(yes)`: erwartet `(12, False)`, ist `(12, True)`.
- **Beim Beheben beachten:** Das Original übernimmt Bit 0x80 dabei in die Restlaufzeit (0x2B825–0x2B829: 140 statt 12 Monate). Das ist ein Überlauf;
  die 12 Monate des Remakes sollten bleiben und als `[ABWEICHUNG]` markiert werden (`AGENTS.md` §2 Nr. 9).

### WO-03 (P3) – Kein Test hält den Vergleich in Drittel-DM fest

Vergleicht
[`SortBoards`](https://github.com/kaaasi/eishockey-manager-redone/blob/52aa6e39e9595ef07156a13ba0d8eb1472392fed/src/EishockeyManager.Core/Finanzen/FinanceSponsors.cs#L197)
ganze DM (`MonthlyAmount`) statt Drittel, bleiben alle 126 Tests der Auswahl grün. Der Code selbst ist richtig. Vorschlag: ein Testvektor mit
901 vor 900 in `Annehmen_SortiertWieDasOriginal`.

### Erwartet offen – bestätigt

1. **Ungelesene Reihe 4 (#1473), Entscheidung Nutzer:** Der Wurf füllt sie mit eigenen Zügen, kein Bildschirm liest sie. Geld aus dem Nichts, Datenverlust oder
   Absturz folgen nicht daraus; bis zur Entscheidung zu Recht wie im Original.
2. **Trefferflächen Trikot und Fernseher:** Original x 4–79, y 86–161 und 162–239; das Remake weicht an 979 Bildpunkten am Rand ab. Dokumentiert, nicht im Auftrag.
3. **Löschen abgelaufener Optionsverträge am Zugende** (0x459AE–0x45A4F): fehlt weiter, dokumentiert.

## 3. Ausgeführte Prüfungen

**`tools/pruefen.sh`, alle drei Läufe** (SDK 10.0.402, „bestanden“); CI `build` auf dem Head grün:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 5589 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3427 | 0 | 1007 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3428 | 2161 | 0 |

**(1) em.exe nachgerechnet.** Eigenes Skript führt die Bytes von em.exe im 16-Bit-Emulator (`unicorn`) aus; Fernaufrufe sind ersetzt und protokolliert.

- *Sortierung und Lebenslauf der Verträge* (Annahme 0x2BACB–0x2BCCF, Monatserster 0x3EF52, Verhandlung 0x2B75C, „Kündbar“ 0x2713F): 900 Zufallsfolgen mit 21.600 Schritten auf
  allen elf Flächen, vier Managerplätze, oft gleiche Beträge. Nach jedem Schritt verglichen: Betrag, Partner, Restlaufzeit, Option, „Kündbar“, Zusammengehörigkeit der Felder, Summe,
  geleertes Angebot. **0 Abweichungen**, ohne „Ja“ bei kündbaren Verträgen (WO-02).
- *Angebotswurf* 0x3FB47: 60 Würfe mit 11.166 Zügen des Remakes eingespielt. Grenzen, Zahl und Reihenfolge der Züge gleich. Die Tabelle ist gleich bis auf die Fernsehplätze 5–9
  ohne Würfel (vorhandenes `[APPROX]`).
- *Zugriffe auf DGROUP 0xC313:* Suche über alle Adressangaben im Code: 0x2B96A, 0x2BE6F, 0x3FB8C, Sichern und Laden 0x5C2B0 und 0x5CCA1. Reihe 3 für beide Tafeln bestätigt.
- *Trefferfläche* (0x2B367–0x2B40A), alle 320 × 240 Punkte gegen `SlotAt`: Banden und beide Eistafeln ohne Abweichung.
- *Beide Schleifen* (0x2B336–0x2C028) mit Mausfolgen, je dieselbe Folge im Remake:

  | Folge | Original | Remake |
  |---|---|---|
  | Absage beim Zeigen | Feld bleibt bis zum Wechsel, dann Betrag 0; Summen und Flächen nach der Meldung | gleich |
  | Verhandlung aus den Angeboten, Ja | alter Vertrag im Feld, danach letztes Angebot | gleich |
  | „Annehmen“ rückt abgelaufenen Vertrag aufs Feld | Frage sofort, angenommenes Angebot bleibt stehen, dann nächstes Angebot | gleich |
  | Tafel 1 annehmen, dann Tafel 2, dann Tafel 1 | 5.000, dann 2.000, dann kein Angebot; Reihe 4 unberührt | gleich |

- *Video* 6:40–6:44: CCH 3.454 DM, JWE 22.064 − 15.798 − 3.454 = 2.812 DM. JWE steht auf Feld 6, CCH auf Feld 7, die freien Felder links.

**(2) Leser der Feldnummer:** Zeichnen 0x2A6F4, Bandenzahl 0x2AD35, Verhandlung 0x2B8BA, Einnahmen 0x3E722, Monatserster 0x3EF88, Lampe 0x42BFF, Zugende 0x459C8, „Kündbar“ 0x2713F:
alle über alle Felder, keiner hängt an der Reihenfolge. Werbebewertung und Halle lesen die Verträge nicht.

**(3) Geld:** Base und Head mit denselben Annahmen (Banden, Trikot, Fernsehen), 1 bis 4 Manager, 400 Tage mit Saisonwechsel: Kontostand, Einnahme und Bewertung je Tag gleich.

**(4) Eistafeln:** Annahme auf beiden Tafeln zieht 0 Zufallszahlen. Lampe 4: beide belegt grün, Tafel 2 frei rot.

**(5) Spielstände:** Je drei Stände von der Base (Schema 77) und von `3d8c70a` (Schema 76), 2 bis 4 Manager, 6 bis 11 laufende Verträge je Manager: Verträge, Einnahmen und Angebote nach dem Laden
gleich; nach 70 weiteren Tagen ist der gesicherte Stand bytegleich mit dem der Base. *Originalstände:* 102 HOK importiert und exportiert, Verträge gleich. Danach 828 Annahmen im Remake und
im Emulator: Verträge und Angebotstabelle im Export in 102 von 102 gleich.

**(6) Umbau-Nachweis** `nachweis.py origin/main HEAD` (`origin/main` = Base): Schema 77 gleich, Verlauf FILE52 und FILE84 28 von 28 gleich, Bilder 459 von 469 gleich. Die 10 Unterschiede liegen im Ablauf
`werbung` im Bandenstreifen (40|35)–(282|57), eines gesichtet: Logo auf Feld 7 statt Feld 1. Mehrsaisonproben (vier Saisonwechsel, passiv und aktiv) laufen im ersten Lauf mit, grün.

**(7) Dateigrenzen** eingehalten, keine gemeinsame Datei, nichts aus `taktik-live`. Sperre aus #1451: `MoveTo`, `SortBoards` und `OfferRow` sind `internal`, `SperreTests` unverändert und grün.

**Mutationen** (209 Tests, ab der fünften 126 ohne Mehrsaisonproben):

| Mutation | rot |
|---|---:|
| keine Sortierung / absteigend / letztes Feld ausgelassen | 22 / 23 / 16 |
| stabile Sortierung | 2 |
| Sortierung auch nach Trikot, Fernsehen, Eis / auch beim Ablauf | 2 / 1 |
| Vergleich in ganzen DM | **0** (WO-03) |
| Tafel 2 liest eigene Reihe / leert Reihe 4 / Reihe 4 nicht gewürfelt | 3 / 2 / 3 |
| Trefferfläche = gezeichnetes Feld | 4 |
| alter Vertrag nicht gemerkt / bleibt auch beim Wechsel | 4 / 3 |
| nach „Annehmen“ ohne das Angebot im Feld / Logo und Summen sofort nach der Absage | 1 / 1 |

**Angepasste fremde Tests:** gelesen. Neue Feldnummern folgen aus der Sortierung (0x2BB84), sonst liest nur der Aufbau die gemeinsame Reihe.

**`[APPROX]`:** keine neuen. **Annahme, nicht nachgestellt:** Vertragsnummer DGROUP 0x17C (ein Byte) nach mehr als 255 Abschlüssen.
