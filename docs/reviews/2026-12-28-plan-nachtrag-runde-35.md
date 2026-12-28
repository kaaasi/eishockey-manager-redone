# Review PR #1503 – Plan-Nachtrag Runde 35 (Funde der Zweigabdeckung, R35-E1 bis E4)

Reviewer: Claude Sonnet 5.6 (frische Sitzung, geplanter Lauf) · Base `e9f00f57f3d1972dcb0aa69b940d60b465cbe014` · Head
`5f5033587d08a43d06f74715aa7d7a037f3cdd79` · Checkout geprüft (`git rev-parse HEAD` gleich, `git status --porcelain` leer).
Reine Doku-Prüfung: kein Build, keine Testläufe.

## 1. Merge-Empfehlung: **nein**

Die Zuordnung ist bis auf zwei unerwähnte Nummern vollständig. In allen drei betroffenen Spurbeschreibungen (`funde-spiel`, `funde-anzeige`,
`export-reste`) reichen die Dateigrenzen aber nicht für einzelne zugeteilte Funde (P2-1 bis P2-3). Unbeaufsichtigte Läufe müssten dann die Grenze
überschreiten oder den Fund liegen lassen, obwohl R35-E2 „alle vor 0.91“ verlangt. Behebbar mit wenigen Zeilen im Plan.

## 2. Befunde

P0, P1: keine.

**P2-1 – `funde-anzeige`: Z-28 (Symbol 11) braucht Daten aus dem Kern, die Grenze lässt das nicht zu.**
[Zeile 236–237](https://github.com/kaaasi/eishockey-manager-redone/blob/5f5033587d08a43d06f74715aa7d7a037f3cdd79/docs/arbeitspakete.md#L236-L237): Kern nur für Z-29 und Z-32. Das Fenster „Saisonende“ bezieht seine Symbole aus `ManagerSeasonResult.Events`
(`SeasonEndSummaryScreen.Icons`), und `SeasonEvent` kennt weder Laufbahnende noch Invalidität:
`grep -niE 'retire|invalid|Laufbahn' src/EishockeyManager.Core/Saison/SeasonRecord.cs` → kein Treffer. Die Ereignisse entstehen in `Core/Saison` und
`Core/Transfer` (Gebiet von `funde-ablauf`); der Weg wäre wie beim Jugendsymbol ein neuer `SeasonEvent`-Wert im gespeicherten Verlauf.
*Vorschlag:* Kernanteil von Z-28 ausdrücklich `funde-ablauf` geben oder `funde-anzeige` die Ausnahme samt Schemaregel nennen.

**P2-2 – `funde-spiel`: Grenzen passen nicht zu den Teilen 5 und 6 und nicht zur Schemaregel.**
[Zeile 210–211](https://github.com/kaaasi/eishockey-manager-redone/blob/5f5033587d08a43d06f74715aa7d7a037f3cdd79/docs/arbeitspakete.md#L210-L211).
- Z-37 liegt laut `zweigabdeckung.csv` in `MatchDayScreen.cs:Enqueue` (`grep fehlt docs/analyse/zweigabdeckung.csv | grep 'MatchDayScreen.cs:Enqueue'`:
  4 Zeilen, 2 davon Z-37). Die Datei ist kein Live-Bildschirm, gehört also `funde-anzeige`, die dort parallel Z-36 ändert (die anderen 2 Zeilen).
- „Feld der Freundschaftsspiele“ steht samt `[APPROX]` in `CompetitionSlots.Of`, `Kader/Player.Competitions.cs`
  (`grep -rn 'class CompetitionSlots' src`). `Kader/**` gehört `funde-ablauf`.
- [Zeile 37](https://github.com/kaaasi/eishockey-manager-redone/blob/5f5033587d08a43d06f74715aa7d7a037f3cdd79/docs/arbeitspakete.md#L37) erlaubt `funde-spiel` einen Schemawechsel, die Dateiliste enthält `Spielstand/SaveGame*.cs` nicht.

*Vorschlag:* `MatchDayScreen.cs` (nur Seiten nach dem Drittel) und `Kader/Player.Competitions.cs` (nur Zuordnung) aufnehmen, Überschneidung nennen;
`SaveGame*.cs` ergänzen oder `funde-spiel` aus der Schemaregel streichen.

**P2-3 – `export-reste`: Z-40 liegt zum Teil außerhalb der Dateigrenzen.**
[Zeile 245](https://github.com/kaaasi/eishockey-manager-redone/blob/5f5033587d08a43d06f74715aa7d7a037f3cdd79/docs/arbeitspakete.md#L245) und [248](https://github.com/kaaasi/eishockey-manager-redone/blob/5f5033587d08a43d06f74715aa7d7a037f3cdd79/docs/arbeitspakete.md#L248): `Finanzen/FinanceInbox.cs` und `Spiel/**` „nur für die Strafbank“. Von den vier Punkten in Z-40:
- Einnahmen mit Zinsertrag: `FinanceModule.KeepLastIncome` in `Finanzen/FinanceMonthly.cs`, Aufruf in `Ablauf/GameState.Manager.cs:290` – beides nicht erlaubt.
- Linienwechsel-Modus: `Spiel/MatchEngine.LiveTeam.cs` (`LineMode`) bzw. `Preparation` – nicht Strafbank.
- Energie an Tagen ohne eigenes Spiel: `Spiel/MatchEngine.Preparation.cs`, `Kader/Player.Slot.cs` laut CSV (Zeile 0x084D7) – nicht erlaubt.
  Verdacht: teils schon durch #1493 erledigt (nicht geprüft).

*Vorschlag:* Grenzen für Z-40 erweitern (`FinanceMonthly.cs`, `Ablauf` minimal, `Spiel/**` und `Kader/**` für diese Felder).

**P3-1 – Z-27 und Z-34 werden nirgends genannt.** `grep -nE 'Z-27\b|Z-34\b' docs/arbeitspakete.md` → kein Treffer. Inhaltlich sind es #1196
(`zusagen-35`) und #1414 (`p3-reste-35`). *Vorschlag:* ein Satz „Z-27, Z-34: in Welle 1 erledigt“. Alle anderen Nummern von Z-01 bis Z-42 sind
genau einer Spur zugeordnet; Z-30 und Z-42 sind ausdrücklich geteilt. Die neun Punkte „Beifang“ und P3-1 bis P3-3 aus dem Review zu #1496 sind
zugeordnet bzw. im Text aufgenommen.

**P3-2 – Z-25 widerspricht R35-E2 „alle vor 0.91“.** [Zeile 108](https://github.com/kaaasi/eishockey-manager-redone/blob/5f5033587d08a43d06f74715aa7d7a037f3cdd79/docs/arbeitspakete.md#L108) und [245–246](https://github.com/kaaasi/eishockey-manager-redone/blob/5f5033587d08a43d06f74715aa7d7a037f3cdd79/docs/arbeitspakete.md#L245-L246): Ohne Mitschnitt bleibt #1412 außen vor,
`dosbox-strafbank` ist „Start durch den Nutzer“. *Vorschlag:* Folge nennen (nach 0.91 oder Start des Mitschnitts als Voraussetzung) und dem Nutzer vorlegen.

**P3-3 – Abnahmen nicht durchgehend messbar.**
- `funde-spiel` und `funde-anzeige` haben keine Soll/Ist-Liste der Nummern wie `funde-ablauf`. „Je Fund rot → grün“ geht bei Z-12 und Z-38 nicht
  (nur Marke).
- `export-reste` hat keine Abnahme für Z-40 und Z-25; „FILE84 Tag 1“ deckt sie nicht erkennbar.
- `p5-schnitt-2` lässt „jeder Zustandstyp im Schema“ aus der Vorlage (`p5-schnitt-2.md` §4, P-C, in #1497) weg, obwohl Teil 4 genau das Risiko trägt.
- Die Probe der Laufwerksknöpfe durch den Nutzer fehlt in der Liste unter „Release 0.91“ ([Zeile 313](https://github.com/kaaasi/eishockey-manager-redone/blob/5f5033587d08a43d06f74715aa7d7a037f3cdd79/docs/arbeitspakete.md#L313); dort nur „Sichern/Laden“).

**P3-4 – Überschneidungen der `funde`-Spuren sind nur teilweise genannt.** Genannt: Z-39, Abdrücke. Nicht genannt: `LiveClock.cs` (`funde-spiel` über
`Spiel/**` für Z-09, `funde-anzeige` Kommentar), `MatchDayScreen.cs` (P2-2), `Finanzen/FinanceInbox.cs` (Z-29 gegen Z-33/PR35-02),
`Ablauf` (Z-32 `GameState.MainMenu.cs`). Z-26 nennt die CSV unter `Saison/SeasonFlow.UpcomingMatch`; in der Oberfläche allein (über `MatchOn`)
scheint es lösbar, sonst fällt auch das in `funde-ablauf`. Die Merge-Folge (`funde-ablauf` zuletzt, Rebase) fängt Konflikte ab.

**P3-5 – Offene Funde ohne Platz im Plan.**
- Die drei P3 aus dem Review zu `saison-reste` (#1501: Weltkugel +0xF3/0x40, Schema-76-Doku, veralteter Kommentar) stehen in keiner Spur.
- #1502 (Entwurf) meldet Z-43 bis Z-56. Z-43 ist als „Ausschluss des Meisterplatzes“ abgedeckt; für Z-44 bis Z-56 (darunter P2) sagt der Plan nicht,
  ob sie unter R35-E2 fallen. *Vorschlag:* „am Rundenende dem Nutzer vorlegen“ oder neue Entscheidung.

**P3-6 – `funde-ablauf`: Schemawechsel ohne Vorgänger-Sonderfall.** [Zeile 225](https://github.com/kaaasi/eishockey-manager-redone/blob/5f5033587d08a43d06f74715aa7d7a037f3cdd79/docs/arbeitspakete.md#L224-L225) erlaubt „nur Schemanummer“, `export-reste` auch den
Sonderfall. Braucht ein neues Feld, dass der Vorgängerstand „falsche Version“ statt „beschädigt“ meldet (Abnahme `saison-reste`), fehlt die Erlaubnis.

**Zu (3) ohne Befund:** Tabelle, „Folge“, Status der Spuren und Wellenfolge 1 → 1b → 2 → 3 → 4 → 5 stimmen überein; R35-E3 passt zu `funde-spiel` Teil 7
und `funde-ablauf` Teile 3 und 7; die Ausnahme in der Verlaufsregel passt zu E3.

## 3. Ausgeführte Prüfungen

- `git diff --stat e9f00f5..5f50335`: nur `docs/arbeitspakete.md` (+81 / −21). CI entfällt, nur Doku.
- Nummernabgleich per Skript (alle `Z-nn` je Spurabschnitt), Beifang und Review-P3 von Hand.
- Fundstellen der CSV-Zeilen „fehlt“ gegen die Dateilisten, Stichproben am Code der Base (Befehle oben). Keine Nachbildung an em.exe.
- Gelesen zum Abgleich: Reviews zu #1493, #1494, #1495 (Review-Branches), `p5-schnitt-2.md` (#1497), PR-Text #1502.

**Erwartet offen, bestätigt:** Dateiliste von `p5-schnitt-2` folgt nach dem Erstreview von #1497. **Nicht bewertet:** R35-E1 bis R35-E4.
**Hinweis, kein Befund:** Die im Plan verlinkten Reviews `…-p3-reste-35.md`, `…-zusagen-35.md` und `analyse/p5-schnitt-2.md` liegen am Head noch
in offenen PRs (#1499, #1500, #1497); sie müssen vor dem Start von Welle 1b gemergt sein.
