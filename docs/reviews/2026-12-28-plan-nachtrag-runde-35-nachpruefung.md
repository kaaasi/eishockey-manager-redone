# Nachprüfung PR #1503 – Plan-Nachtrag Runde 35

Reviewer: Claude Sonnet 5.6 (frische Sitzung, geplanter Lauf) · Base `7b3ee0fd5d16dee298178cef86d436f2d0359fde` · Head
`4dd00d764a419b903c6b57947e90a7332c39963f` (Checkout geprüft, Arbeitsbaum sauber) · Erstreview #1504. Reine Doku: kein Build, keine Tests.

## 1. Merge-Empfehlung: **ja**

P2-1 bis P2-3 sind behoben, jede Nummer Z-01 bis Z-56 hat einen Platz. Offen sind nur P3.

**Erstreview:** P2-1 behoben (Kernanteil Z-28 bei `funde-ablauf`). P2-2 behoben (`MatchDayScreen.cs`, `Player.Competitions.cs`; Schema über die
Rundenregel). P2-3 behoben. P3-1, P3-2, P3-3, P3-6 behoben. P3-4 weitgehend (Rest: P3-b). P3-5 zum Teil: Z-43 bis Z-56 zugeordnet, #1501 nicht (P3-c).

**Zuordnung:** Z-27, Z-34, Z-18 erledigt laut R35-E2; Z-30 und Z-42 ausdrücklich geteilt; alle übrigen in genau einer Spur. Die Dateigrenzen von
`funde-vertrag` reichen nach Stichproben am Code (`Kader/Contracts.cs`, `Transfer/**`, Vertragsdialoge).

## 2. Befunde

P0 bis P2: keine.

**P3-a – Reihenfolge `funde-vertrag` vor `funde-anzeige` steht nur im Spurabschnitt.** [Zeile 253](https://github.com/kaaasi/eishockey-manager-redone/blob/4dd00d764a419b903c6b57947e90a7332c39963f/docs/arbeitspakete.md#L253) verlangt für Teil 5 den Merge von
`funde-vertrag`; „Folge“ ([Zeile 102–103](https://github.com/kaaasi/eishockey-manager-redone/blob/4dd00d764a419b903c6b57947e90a7332c39963f/docs/arbeitspakete.md#L102-L103)) sagt „parallel“ und ordnet nur `funde-ablauf` zuletzt, der Status nennt nur Welle 1.
Ein unbeaufsichtigter Lauf kann Teil 5 dann nicht abschließen. „Dieselben Fenster“ gilt zudem nicht für Z-55, Z-56 (Spielvorbereitung).
*Vorschlag:* in „Folge“ „`funde-vertrag` vor `funde-anzeige`“ ergänzen.

**P3-b – Berührungsliste unvollständig.** [Zeile 103–104](https://github.com/kaaasi/eishockey-manager-redone/blob/4dd00d764a419b903c6b57947e90a7332c39963f/docs/arbeitspakete.md#L103-L104) nennt `SeasonEndSummaryScreen.cs` nicht (`funde-ablauf` Symbol 11,
[Zeile 231](https://github.com/kaaasi/eishockey-manager-redone/blob/4dd00d764a419b903c6b57947e90a7332c39963f/docs/arbeitspakete.md#L231); `funde-anzeige` Teil 2 ändert dasselbe Fenster) und nicht `ContractDialog.cs`/`ContractsScreen.cs`/`TransferScreen.cs`
(`funde-vertrag`, `funde-anzeige`).

**P3-c – Ohne Spur** (`grep -nE '1501|5914B|fünfte Aktie|Lineup\.Club' docs/arbeitspakete.md` → kein Treffer): die zwei Finanzen-Punkte aus dem
„Beifang“ von #1502 (0x5914B, fünfte Aktie), das dort widerlegte `[APPROX]` in `Squad.Lineup.Club.cs` und die drei P3 aus #1501.
*Vorschlag:* Finanzen an `funde-anzeige`, `[APPROX]` an `funde-spiel`, #1501 an `export-reste` oder in die Nutzervorlage.

**Widersprüche Tabelle/„Folge“/Spuren:** außer P3-a keine gefunden.

## 3. Ausgeführte Prüfungen

- `git diff 5f50335 4dd00d7 -- docs/arbeitspakete.md`; `git diff --stat 7b3ee0f 4dd00d7`: nur diese Datei.
- Nummernabgleich per Skript je Spurabschnitt; Z-43 bis Z-56 gegen Bericht und CSV auf `paket/zweigabdeckung-2` (`360a3f5`).
- Dateigrenzen per `grep` am Head, nur Codelesen.

**Erwartet offen, bestätigt:** Dateiliste `p5-schnitt-2`. **Nicht bewertet:** R35-E1 bis R35-E4.
**Hinweis:** #1502 muss vor Welle 1b gemergt sein, sonst fehlen Z-43 bis Z-56 im Bericht auf `main`.
