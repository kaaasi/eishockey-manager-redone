# Review: Plan Runde 29, Nachtrag `abgleich-dosbox-22c` (PR #1151)

Prüfer: Claude Code (Sonnet 5.5), geplanter Lauf, frische Sitzung ohne Mitarbeit am PR.
Geprüft: Head `7a3570f1a0ea4a7e0a070fd9813687f259eb8370`, Base `2da837e` (= `main` zum Prüfzeitpunkt). Checkout verifiziert, nur Doku
(`docs/arbeitspakete.md`, +26/−2), kein Build nötig. **Nur Codelesen/Doku-Prüfung.**

## 1. Merge-Empfehlung

**Nein** für diesen Head. Spur `abgleich-dosbox-22c` ist übernahmefähig, aber E1 = C und E2 = A stehen nur im Kopf, nicht in den
Spuren `saisonende` und `hok-rundreise`; ein Lauf dieser Spuren liest die alten Umfänge (P2-1, P2-2). Beide Korrekturen sind
Doku-Einzeiler; danach Nachprüfung des Deltas genügt.

## 2. Befunde

- **P2-1 – E2 = A (#1145) fehlt in Spur `hok-rundreise`.** Kopf nennt „E2 = A (#1145 in `hok-rundreise`)“
  ([arbeitspakete.md Z. 22–24](../arbeitspakete.md)), der Abschnitt `hok-rundreise` (Z. 76–88) nennt als Befund nur #1128, Teile 1–2
  ohne Versatz-2-Import, Dateien nur `OriginalExport.cs`, `OriginalImport.cs` „(nur Prüfung Markierungstag)“; `GameState.LoadQuirk.cs`
  (Ort der Änderung laut #1145, Option A: `OriginalImport.SavedOnMarkerDay`) fehlt, ebenso Abnahme (FILE84 → FILE85 wie `file85_02`).
  Beleg: `git show 7a3570f:docs/arbeitspakete.md | sed -n 76,88p` enthält kein „1145“; `grep -n 1145` trifft nur Z. 23 und 24.
  Bestätigt: #1145 open, Optionen A/B, Entscheidung A im Kommentar von #1141 vorgesehen. Folge: Fortsetzung ohne #1145, `SavedOnMarkerDay`
  außerhalb der Dateigrenze.
- **P2-2 – E1 = C (#1100) in Spur `saisonende` nicht auf Umfang C gebracht.** Teil 3 (Z. 66–69) beschreibt noch „klären … sonst
  Klasse mit Beleg und Issue schließen“. Option C laut Issue #1100: Ranglisten und Einzelprämien über die Poolplätze wie em.exe plus
  Statistikwerte freier Poolplätze (Import, Spielbetrieb), „berührt Ranglisten-Bildschirm“, A198 entfällt. Fehlt: Umfang, „Fortsetzung 2
  nach Fortsetzung 1“ (Kommentar #1100), Dateigrenze für Import/Spielbetrieb/Ranglisten-UI (bisher nur `StatisticsPlayers.cs`,
  `StatisticsClub.cs`, `FinancePremiums.cs`), Abnahme (Mehrsaisonprobe, Bildvergleich Ranglisten). `pruefung-karte` (Z. 107 ff.) führt
  die A198-Korrektur nicht als entfallen.
- **P3-1 – Abhängigkeit Teil 1 ↔ `hok-rundreise`.** Teil 1 importiert FILE77 (14.04.1994) und FILE78; Import und Tageszähler hängen an
  `GameState.LoadQuirk.cs`/`OriginalImport` (#1145, Versatz 0/1 → 2). Gate nur auf `saisonende`; Verdacht (kein Lauf): Vergleich
  Remake gegen Original verschiebt sich um einen Tag, wenn #1145 danach gemergt wird. Vorschlag: Teil 1 prüft zuerst den Zählerstand
  von FILE77 und nennt die Abhängigkeit, oder wartet auf #1141.
- **P3-2 – Folge-Absatz und Erstreview-Zeile.** „Welle 1b“ kommt nur in der Tabelle vor (Folge-Text Z. 40–43 kennt Welle 1/2/3);
  Zeile „Erstreviews: …“ (Z. 53) nennt kein Modell für `abgleich-dosbox-22c`. Kopfzeile „Base: `main` `714caa3`“ (Z. 25) ist veraltet
  (Plan-PR-Base `2da837e`; vorbestehend).
- **P3-3 – Referenz-README widerspricht.** `original/spielstaende/README.md` Abschnitt „Runde 22, Sitzung 2“ (Z. 514): „Auswertung nach
  v1.0 (R28-D3 = B)“; gilt seit R29-E3 = C nicht mehr. Referenz-Repo, nur Hinweis an die Leitstelle (Ablage per PR `daten/…`).

## 3. Ausgeführte Prüfungen

Auftrag (1) Übernahmefähigkeit (`zusammenarbeit.md` §2): **erfüllt** – Ziel, Befunde (A629, A128, A131, A132, A630, A706; S01, S02,
S05, A450, A472), Teile 1–3, Dateien, Abnahme, Abhängigkeit (Teil 2 nach `saisonende`), Status „offen“, Modell. Alle IDs außer
S01/S02/S05 stehen in `docs/analyse/restliste-v1-klassen.csv` (A450, A472 bereits X, „nur Bestätigung“ stimmig; S-Nummern sind
keine CSV-Zeilen, Teil 1 ändert dort nur vorhandene IDs). Branch/Base/Draft-PR legt der Spurstart an (`spur-start.md`).

(2) Dateigrenzen gegen #1142 (`gh api …/pulls/1142/files`): Teil 1 überschneidungsfrei (neue Dateien, Skript `abgleich_dosbox_22c`
neben `a1100_…`, `a1146_…`, `a667_…`; `restliste-v1-klassen.csv` nur Zeilen der IDs, `pruefung-karte` erst danach). Teil 2 berührt
`Transfer.Pool.cs`, `Transfer.SeasonEnd.cs`, `Player.Contract.cs`, die #1142 ändert → Gate „nach Merge `saisonende`“ richtig. Hinweis:
#1142 ändert zusätzlich `FinanceSponsors.cs`, `OriginalImport.Finance.cs`, `SeasonFlow.LeagueSlots.cs` (#1146, nicht im Plan der
Spur); kein Konflikt mit Teil 1, für Teil 2 relevant.

(3) Entscheidungen: R29-E3 = C korrekt (Kopf, Tabelle, Spur, Folge `pruefung-karte` wartet). E1 = C und E2 = A nur im Kopf (P2-1,
P2-2). Material im Referenz-Repo (`fbe6a34`, Merge #47) geprüft: `FILE76A/77/78.HOK`, `bilder/file77_01…22` (22), `file78_01…27`
(27), `r22s2_optionen_*`, `videos/r22s2_live_stufe1.avi`, `…stufe2.avi`; README-Abschnitt „Runde 22, Sitzung 2“ (Z. 512) enthält
„Schon 29 Mann im Team.“ (`file77_04`), Preis vom Programm bestimmt, Hinweis Leitstelle zu A706 (vermutlich nicht eingetreten). Stimmt
mit dem Plan überein.

Erwartet offen (bestätigt, `gh api …/issues/<n>`): #1100, #1120, #1121 open; #1141, #1142 open (PR); zusätzlich #1145, #1128 open.

Befehle: `git ls-remote …/eishockey-manager-referenz HEAD` (ok), `git diff 2da837e 7a3570f -- docs/arbeitspakete.md`, `gh api` für PR/Issues,
Greps im Referenz-Klon. `tools/pruefen.sh` nicht ausgeführt (nur Doku, Auftrag). Keine `[APPROX]` berührt.

---
_Generated by [Claude Code](https://claude.ai/code)_
