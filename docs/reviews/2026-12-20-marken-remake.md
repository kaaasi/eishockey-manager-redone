# Review PR #1338 – `marken-remake` (Marken `[REMAKE]` und `[ABWEICHUNG]`)

Erstreview, Claude Code (Opus 5.5), frische Sitzung ohne Implementierungskontext, geplanter Lauf 20.12.2026.
Base `eabdc63d7b696e5f7fe9967b85890087021058e7`, Head `4a6447158754d74455ad6a77995c0286fbdd7e4d`
(Checkout: `git rev-parse HEAD` = Head, `git status --porcelain` leer). Zusätzlich lokaler Merge `main` `50b8b55` + Head
= `50c3932` (nicht gepusht, ohne Konflikt).

## 1. Merge-Empfehlung

**Nein** für Head `4a64471` – Nachbesserung klein (drei Kommentarzeilen, eine CSV-Zeile, Rebase). Regel 2.7, Prüfskript,
Werkzeuge und die mechanische Umstellung sind sauber (152 Zeilen, nur Marke getauscht, 0 Verstöße, auch am Merge; kein
Verhalten geändert; alle drei Läufe grün). Aber an drei Stellen steht unter der neuen Marke genau das, was die Spur vermeiden
sollte: offene Originaltreue unter `[REMAKE]` bzw. ein falscher Verweis (P2-1 bis P2-3). Dazu ist die Inventur-Abnahme am
Stand `main` + Head rot (P2-4). Nach Behebung genügt eine Nachprüfung (`--schnell`, Zahlenprobe, Diff-Skript, Abnahme).

## 2. Befunde

**P2-1 – Offene Frage unter `[REMAKE]`.** [Squad.Tactics.cs:87](../../blob/4a6447158754d74455ad6a77995c0286fbdd7e4d/src/EishockeyManager.Core/Squad.Tactics.cs#L87):
„[REMAKE] ältere Spielstände behalten Startwert … **Ob das Umschalten eines Modus die Vereinsfelder löscht (FILE33 Köln), ist
nicht gelesen.**“ Der zweite Satz ist offene Originaltreue. Fix: Satz abtrennen und mit `[APPROX]` versehen (CSV-Zeile 251:
neue Zeile bzw. Marke anpassen). Beleg: Probe P-W (unten) meldet die Stelle.

**P2-2 – Sichtbare Abweichung und Ungeprüftes unter `[REMAKE]`.** [SeasonEndGameOverScreen.cs:18](../../blob/4a6447158754d74455ad6a77995c0286fbdd7e4d/src/EishockeyManager.UI/Screens/SeasonEndGameOverScreen.cs#L18):
neben dem Remake-eigenen Teil („kehrt zum Titel zurück“) stehen „das Original zeichnet mit der zuletzt gesetzten Palette; das
Remake nimmt die Standardpalette kb\21“ (andere Farben auf einem Originalbildschirm) und „Tastatur **nicht geprüft**“. Fix:
Palette `[APPROX]` (oder `[ABWEICHUNG]` mit Grund, falls gewollt), Tastatur `[APPROX]`. Beleg: Probe P-W.

**P2-3 – Querverweis verfälscht.** [Highscore.cs:232](../../blob/4a6447158754d74455ad6a77995c0286fbdd7e4d/src/EishockeyManager.Core/Highscore.cs#L232):
„Spielerwerte nach 0x49D36 (`PlayerValue`) mit den Eingängen des Remakes (**dort [ABWEICHUNG]**)“. Die Marke ist ein Verweis
auf die Eingänge der Spielerwerte; dort steht `[APPROX]`
([Player.Value.cs:178](../../blob/4a6447158754d74455ad6a77995c0286fbdd7e4d/src/EishockeyManager.Core/Player.Value.cs#L178));
Base hatte „(dort [APPROX])“. Der bewusste Teil (A061, Öffnen ohne Zustand) ist schon an Zeile 388 `[ABWEICHUNG]`. Fix: Zeile 232
zurück auf `[APPROX]` (CSV Nr. 68 → `[APPROX]`, Art nach dem Verweis). Beleg: `grep -n 'APPROX\|ABWEICH' src/EishockeyManager.Core/Player.Value.cs`
→ nur `178: … [APPROX] Mitte der Spannen`.

**P2-4 – Inventur-Abnahme am Merge rot.** #1336 hat die Marke in `MatchEngine.National.cs` umformuliert und um eine Zeile
verschoben (216 → 217); CSV-Zeile Nr. 97 zeigt noch auf 216 mit altem `grund`. Abnahmeskript aus `approx-inventur.md` am
Merge `50c3932`: `515 515 ABWEICHUNG`, nur src `(MatchEngine.National.cs, 217, [APPROX])`, nur CSV `(…, 216, [APPROX])`; am
Head `515 515 gleich`. Fix: Rebase auf `main`, Nr. 97 auf 217 und neuen Wortlaut. **Neue `[APPROX]` aus #1336:** keine; die
Stelle ist dieselbe Marke mit neuem Text („Das Spielerfeld Tore +0x1B führt das Remake nicht getrennt (siehe `CreditLineup`)“).

**P3-1 – Endlosschutz uneinheitlich.** [Transfer.PoolDistribution.cs:173](../../blob/4a6447158754d74455ad6a77995c0286fbdd7e4d/src/EishockeyManager.Core/Transfer.PoolDistribution.cs#L173)
„nach 100.000 verworfenen Zügen endet die Schleife (im Original ohne Grenze)“ ist `[REMAKE]`; gleichartige Grenzen
(`MatchEngine.Injuries.cs`, `FinanceTalent.cs`, `GameState.AddManager.Swap.cs`) sind `[ABWEICHUNG]`. Empfehlung: `[ABWEICHUNG]`.

**P3-2 – OPL2 „nicht bitgenau“ (Verdacht).** [Opl2.cs:9](../../blob/4a6447158754d74455ad6a77995c0286fbdd7e4d/src/EishockeyManager.Formats/Opl2.cs#L9), :475:
genäherte Attack-Kurve betrifft den hörbaren Klang des Originals; vertretbar als Plattform (`[REMAKE]`), ehrlicher wäre
`[APPROX]`. Entscheidung der Leitstelle, kein Merge-Hindernis.

**P3-3 – Prüflücken der Kommentarprüfung.** Probe (temporäre Kopie, Zeile 70 von `MatchEngine.National.cs`): `[REMAKE2]`,
`[Remake]`, `[remake]`, `[ABWEICHUNGEN]`, `[APPROX2]`, `[APPROXIMATE]`, `[ORIG]`, `[ABW]`, `[Original]`, `[TODO]` → Treffer
(Rückgabe 1); **nicht erkannt** (Rückgabe 0): `[REMAKE ]`, `[ Remake ]`, `[XX]`. Ebenso nicht erkannt: Entscheidungs-IDs ohne
`= X`, die schon in Base standen und jetzt unter den neuen Marken liegen: „Erweiterung Netzwerkmodus (E2)“
([FinanceInbox.cs:143](../../blob/4a6447158754d74455ad6a77995c0286fbdd7e4d/src/EishockeyManager.Core/FinanceInbox.cs#L143), `[REMAKE]`;
E2 = Entscheidung aus `re-geld.md`) und „N6-Quellen“ ([Highscore.cs:390](../../blob/4a6447158754d74455ad6a77995c0286fbdd7e4d/src/EishockeyManager.Core/Highscore.cs#L390),
`[ABWEICHUNG]`). Empfehlung: Leerzeichen in der Klammer mit erfassen; die zwei IDs bei Gelegenheit entfernen (2.7 verlangt
„ohne Entscheidungs-ID“).

**P3-4 – Markerliste.** [markerliste.py:398](../../blob/4a6447158754d74455ad6a77995c0286fbdd7e4d/tools/reverse-engineering/markerliste.py#L398)
schreibt weiter „(= `grep -rc '\[APPROX\]' src/` …)“, zählt aber alle drei Marken (Head: 514 Markerzeilen, `[APPROX]` in src
allein 360). Klassifizierte IDs bleiben stabil (Base 1163 IDs ⊂ Head 1166; neu A1164–A1166); die drei Abspann-`[REMAKE]` kommen
als neue Einträge hinzu, dadurch rücken die IDs unklassifizierter Einträge um 3 (z. B. EmergencyFont A1144 → A1147). Text anpassen.

**Erwartet offen – Bewertung und Empfehlung:**
- Nr. 346 (`MusicPolicy.cs:19`): **bleibt `[APPROX]`** – „ob das Original die Musik an weiteren Stellen spielt, ist nicht
  geprüft“ ist offene Originaltreue; der Einstufung „Remake-eigen“ der Inventur-Review nicht folgen.
- Nr. 484 (`SmallButton.cs:5`): **`[REMAKE]`** – Baustein nur für Erweiterungen ohne Vorbild; die Herleitung aus kb\2 ist Stil.
- Nr. 214 (`Season.cs:112`): **bleibt `[APPROX]`** – bekannte, im Spiel nicht erreichbare Abweichung ohne Entscheidung.
- Nr. 333 (`OriginalSaveWriter.cs:74`): **`[ABWEICHUNG]`** – Original-Inhalt undefiniert (Stapelreste), Nullbytes bewusst,
  Laden liest die Einträge nicht. 484/333 im Fixlauf mit umstellen oder als Folgepunkt; kein Merge-Hindernis.

## 3. Ausgeführte Prüfungen

| Prüfung | Befehl / Ablauf | Ergebnis |
|---|---|---|
| Zahlenprobe Base/Head/main/Merge | `git grep -h -o "\[M\]" <rev> -- src tests \| wc -l` | APPROX 569/417/569/417, REMAKE 3/136/3/136, ABWEICHUNG 0/19/0/19; 569 − 417 = 152 = 133 + 19 ✓ |
| Diff-Skript (PR-Kommentar, mit Head-Parameter) | `python3 -I check.py eabdc63d 4a644715`; `… 50b8b55 50c3932` | je `152 Zeilen, 0 Verstöße`; `tests/**` unverändert |
| Probe unbekannte Marke | `[REMAKE2]` in Kopie → `kommentarpruefung.py` | Rückgabe 1 ✓ (weitere Varianten P3-3) |
| `tools/pruefen-selbsttest.sh` | Head | 39 ok, 0 Fehler |
| Inventur-Abnahme | Skript aus `approx-inventur.md` | Head `515 515 gleich`; Merge rot (P2-4) |
| Markerliste | `markerliste.py --repo .` Base/Head/Merge | klassifizierte IDs stabil; Rückgabe 1 wie Base (unklassifiziert 110 → 113) |
| Funktionskarte | `funktionskarte.py gamedata/em.exe --csv` Base/Head | Status je Funktion gleich (umgesetzt 354, genähert 4, dokumentiert 103, unbekannt 218) |
| P-W: Unsicherheitswörter hinter neuen Marken | Python: Text ab `[REMAKE]`/`[ABWEICHUNG]` bis zur nächsten Marke auf „nicht gelesen/geprüft“, „genähert“ u. a. | 6 Treffer: P2-1, P2-2, P3-2 (2×); Transfer.cs:404, Transfer.Squads.cs:142 Wortfehltreffer |
| Stichprobe | alle 136 `[REMAKE]` (`grund` der CSV, 19 im Volltext) und alle 19 `[ABWEICHUNG]` im Volltext | Befunde P2-1–P2-3, P3-1, P3-2 |

`tools/pruefen.sh` (alle drei Läufe, Head, SDK 10.0.402, Ergebnis: bestanden):

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4911 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3061 | 0 | 858 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3062 | 1849 | 0 |

**Regeltext 2.7/2.8:** klar; vier Marken, Abgrenzung offen (`[APPROX]`) / ohne Gegenstück (`[REMAKE]`) / bewusst
(`[ABWEICHUNG]`, Begründung, keine Entscheidungs-ID) verträgt sich mit 2.8 („Bleiben dürfen die Marken aus Nr. 7“).

**`[ABWEICHUNG]` gegen dokumentierte Entscheidungen** (19): Finanzbuch/`Book` (AGENTS §4) – FinanceTalent, Transfer.ComputerClub,
Transfer.Insurance, Transfer.SeasonEnd, StadiumStatistics; Öffnen ohne Zustand (§4, E4 = B) – Highscore:388 (A061),
ManagerFinance.LastIncome, Squad.Tactics.QuotaSaved; Endlosschleifen (§5 Abbruchzähler, A599/N2 = B) – Mogelguru, Injuries,
FinanceTalent (2×), AddManager.Swap; Überlauf/Division (16 Bit, Kurs 0) – FinanceStadiumDamage, Highscore:298, FinanceStocks,
FinanceScreen; OriginalSaveWriter:54 (Export-ID aus Inhalt) bewusst begründet. Fehlzuordnung nur Highscore:232 (P2-3).

**Akzeptierte `[APPROX]`:** keine neuen in diesem PR; aus #1336 keine neuen (P2-4). **Annahmen:** Die 117 `[REMAKE]` ohne
Volltextlesung sind nach CSV-`grund` und der Wortprobe P-W eingestuft; eine offene Frage ohne Signalwort wäre dort nicht erkannt.
