# Review PR #1551 – verlauf-file73 (Erstreview)

Reviewer: Claude Opus 5.6 (frische Sitzung, geplanter Lauf) · Base `38c0501176d0cdcbb652209d4fc6173ea8e72da4` · Head
`97298f5aebf493157587f434aeadffdd9b5651c0` (gleich Übergabe und PR-Head; `git rev-parse HEAD` geprüft, `git status --porcelain` leer) ·
Referenz-Repo `91e9139d`.

## 1. Merge-Empfehlung: **nein**

Wegen P2-1: Der dritte Verteidiger der Reihe 3, die Hauptursache der Abweichungen, spielt jetzt mit, fällt aber beim ersten Eingriff im laufenden Spiel
wieder heraus. Das Original behält ihn. Die Korrektur ist eine Zeile.

Der Rest hält. Die Felderzahlen, die Zugfolge aller 15 Tage und die übrigen Regeländerungen stimmen, FILE52, FILE84, `file80-weltkugel` und die
Strafbank-Vergleiche sind unverändert, und der Vergleichsschalter wirkt nicht im Spiel. Eine Verschlechterung gegenüber `main` habe ich nicht gefunden.

## 2. Befunde

**P2-1 – Nach einem Eingriff im Spiel spielt der dritte Verteidiger nicht mehr mit.**
[`LiveLineup.Apply`](https://github.com/kaaasi/eishockey-manager-redone/blob/97298f5aebf493157587f434aeadffdd9b5651c0/src/EishockeyManager.Core/Spiel/MatchEngine.Intervention.cs#L129)
nimmt den Platz weiter nur aus dem Gitter (`club.Lineup.PositionOf`), nicht wie `LiveSquad.Create` über `IsFielded`/`SlotLine`. Für einen Spieler ohne Zelle
wird er 0. `EndIntervention` ruft das nach jedem Klick auf Kopf oder Logo und nach jeder Verletzung mit Live-Anzeige, auch ohne Änderung.
- *Probe* (Core-Test in temporärer Kopie, je Tag aus dem Stand des Originals vom Vortag, `GameSession.StartLive`, Schalter wie `VerlaufFile73Tests.PlayDay`; am ersten Halt
  `BeginIntervention` und sofort `EndIntervention` für Manager 1, Vergleich mit dem Mitschnitt; Stellen ab 0 je Strom):

  | Tag | ohne Eingriff | Platz von T.STERFLING | Managerwert | erste Abweichung rand / lrandom |
  |---:|---|---|---|---|
  | 1 | alle Züge gleich | 3 → 0 | 22 → 21 | 172 / 350 |
  | 3 | alle Züge gleich | 3 → 0 | 21 → 20 | 289 / 2486 |
  | 7 | alle Züge gleich | 3 → 0 | 21 → 20 | 169 / 303 |
  | 9 | alle Züge gleich | 3 → 0 | 21 → 20 | 155 / 331 |

- *Original* (Nachbildung aus den Bytes mit `emu16.py`, Kader und Pool aus FILE73, Manager 1; Gitteraufbau 0x403A5–0x404E8, dann das gemeinsame Ende 0x41513–0x41521;
  Neuzählung 0x38A36 ersetzt): Die Plätze 4, 9 und 10 behalten +0x15 = 3 und +0x0A, das Gitter führt alle drei. 0x952C schreibt danach die Felder 0x18–0x1D
  = 77 70 75 69 60 48; mit +0x15 = 0 auf Platz 10 wären es 69 70 69 69 55 48. Im Aufstellungscode schreiben nur die Klickwege +0x15 (Bytesuche:
  0x40CF8, 0x41210, 0x4158A, 0x415AB).
- *Folge:* Bei einem importierten Stand wie FILE73 ist der Verein nach dem Eingriff für den Rest des Spiels schwächer; Strafen, Verletzungen und Tore laufen anders.
  Von den 202 Ständen im Referenz-Repo betrifft das 19, alle aus dem Verlauf ab FILE73. Auf `main` spielte er gar nicht mit.
  Die Tests des PR merken es nicht, weil keiner eingreift und sich in den 15 Tagen niemand von Manager 1 mit Live-Anzeige verletzt.
- *Vorschlag:* `club.IsFielded(p.Player) ? club.SlotLine(p.Player) : club.Lineup.PositionOf(p.Player)` wie in `LiveSquad.Create`. Erprobt: alle vier Tage sind mit
  Eingriff wieder ganz gleich dem Mitschnitt, dazu 243 von 243 Tests (Probe, `Live`, `InMatch`, `ImSpiel`, `InjuryLineup`) grün. Die Probe als Regressionstest übernehmen.

**P3-1 – Klick auf den dritten Verteidiger in der Aufstellung (Verdacht, Original nur gelesen).** Probe außerhalb des Spiels, FILE73, `ClickPlayer(T.STERFLING)` ohne gewählte
Reihe: links `NoLineSelected`, rechts `Undressed`. Im Original führt +0x0A ≠ 0 und +0x15 ≠ 0 für beide Tasten in den Weg „aus dem Platz nehmen“ (0x40F1E–0x40F7C): links
danach nicht eingesetzt, rechts eingesetzt ohne Reihe. Das Verhalten ist alt, fällt aber erst jetzt auf, weil er mitspielt, ohne dass die Aufstellung ihn
in einer Reihe zeigt.

**P3-2 – Drei Texte passen nicht mehr.**
- [`RecordRankSlots`](https://github.com/kaaasi/eishockey-manager-redone/blob/97298f5aebf493157587f434aeadffdd9b5651c0/src/EishockeyManager.Core/Finanzen/FinanceSponsorRating.cs#L336-L341):
  „gelesen werden die Felder der laufenden Saison ohnehin aus der Tabelle“ gilt nicht mehr, `RankSlot` liest jetzt die gespeicherten.
- [`TableRank`](https://github.com/kaaasi/eishockey-manager-redone/blob/97298f5aebf493157587f434aeadffdd9b5651c0/src/EishockeyManager.Core/Finanzen/FinanceStadium.cs#L450-L455):
  „das Remake rechnet ihn aus der Tabelle“ ebenso.
- `docs/analyse/dosbox-verlauf.md`, Tabelle „Ursachen“: Bei der Zuschauerformel fehlen Tag 6 und 12, bei den Fernsehangeboten Tag 6. Die PR-Beschreibung stimmt
  (Rückmutationen unten).

Keine P0, P1.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` (alle drei Läufe, SDK 10.0.402, Ergebnis „bestanden“); CI auf dem Head: `build` grün.

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 6142 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3710 | 0 | 1149 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3711 | 2431 | 0 |

**Felder gegen das Original** (Base und Head selbst gebaut; `verlauf-tag`, `hok export`, roher `hok diff`, Uhr wie `verlauf.txt`, `srand` +2 s):

| Verlauf | Base | Head |
|---|---|---|
| FILE73 Tag 1–15 | 1065, 974, 731, 358, 351, 905, 1027, 785, 1031, 820, 1041, 814, 771, 310, 299 | 5, 24, 0, 0, 0, 3, 0, 0, 0, 0, 0, 7, 0, 7, 0 |
| FILE73 ohne Vergleichsschalter | – | Tag 1: 798, Tag 6: 749, Tag 12: 795, sonst wie oben |
| FILE52 Tag 1–8 | je 0 | je 0 |
| FILE84 Tag 1–6 | 156, 30, 23, 1, 1, 1 | gleich |
| `file80-weltkugel` Tag 1–10 (Tag 8–10 mit `EM_VERLAUF_OHNE_AUTO=1`) | je 1, Tag 7: 2 | gleich |
| `file84/strafbank` 12:00, 16:37, 18:26 | 37, 34, 31 | gleich |

Für FILE52, FILE84 und `file80-weltkugel` sind auch die Diff-Texte von Base und Head bytegleich.

**Zugfolge** (eigenes Skript, `zuege.txt` gegen `zuege-original.tsv.gz`): 15 von 15 Tagen gleich in Zahl, Stromfolge, Grenzen und Ergebnis, Endzustand gleich `zustand.txt`.
Nicht verglichen sind nur Tag 15 Nr 7205 und Tag 1 Nr 26180, beide mit unterer über oberer Grenze; der Test überspringt genau solche Züge.

**Reste (46 Felder):**

| Rest | Nachvollzogen |
|---|---|
| Tag 2, 12, 14: 35 Felder in D294 | alle hinter dem Textende (Nullbyte); auch zwei Läufe des Originals (`TAGnn.HOK`, `tag.HOK`) unterscheiden sich nur in diesem Bereich |
| Tag 1, 12: 8 Felder | Tore in Satz 2 und Pool 0; Ursache ist die Gutschrift des Schalters, im Spiel aus |
| Tag 6: 2 Felder in AB7B | Paarung 8–3 trägt in TAG05 am dritten Termin die Marke 0x64 (D014, Zeile 2); 0x34B90 ruft 0x34B3E vor der Prüfung 0x34BE2, also 0:0 über 0x34C5C |
| Tag 6: Verein 3 +0x32 | 0x952C ruft vor der Rechnung die Neuzählung (0x9567) |

**Regeländerungen am em.exe** (`ndisasm`, je mit Rückmutation gegen `VerlaufFile73Tests`; alle rot):

| Regel | em.exe | Rot nach Rückmutation |
|---|---|---|
| Reihe im Spielkader; „gespielt“ | 0x9958–0x99D4 | 17 (alle Tage); 13 |
| Teamwerte der Zuschauerformel | 0x545AB | Tag 4, 5, 6, 8, 11, 12, 15 |
| Platzfelder gelesen; beim Import festgehalten | 0x43BED, 0x51049 | Tag 3, 4, 5 und 1 Einzeltest; 16 |
| Tabellenfeld | 0x54608–0x54629, Schreiber 0x51115 | 1 Einzeltest |
| Bieter nach Platznummer; Platz 0 | 0x07A81 ([bp−2] = Platz), 0x059E2–0x05A35 | Tag 2; 1 Einzeltest |
| Betrag Fernsehen 5–9 | 0x3FBDA → 0x3FDB5 (nur +0 bis +3) | Tag 6, 11 |
| Neun-Spieler-Regel; `IsFielded` ohne „eingesetzt“ | 0x3896F–0x38986 | 1 Einzeltest; 8 |
| Paarungen (Gast 14, Managerregel 15) | 0x35768, 0x35791–0x3579A: 0x5D8F + 9, +0Ah, +0Dh | Tag 1, 6, 12; Tag 1, 12 |

- Platznummer: Über 202 Stände (Import ohne Zugbeginn, Plätze 1–29, 5.858 Werte) gleicht `SlotNumberStrength` immer dem Pooleintrag; Eintrag 0 hat in allen die Grundwerte 0.
- Geänderte Abdrücke: Mit altem Bieter und den Testdateien der Base (12 Klassen) sind 107 von 107 Tests grün. Die neuen Werte kommen also nur von 0x07A81.

**Startwert und Schalter nur im Vergleich:** Der PR setzt keinen Startwert aus dem Mitschnitt; der Zustand folgt aus Uhr und `srand` wie bisher. `OriginalPairOverwrite` wird nur in
`Verlauf.cs` und im Test eingeschaltet (Codesuche), gilt je Ablauf (`AsyncLocal`) und steht nicht im Spielstand. Mutation „immer an“: `Tag1_OhneSchalter_…` rot.

**Akzeptiert:** beide `[ABWEICHUNG]` (Paarungen, 0:0 im Pokal); kein neues `[APPROX]`.

**Annahmen, nicht geprüft:** Punkt (b) der Übergabe (Gegentore des Torhüters auf dem Markt) und die Listen erfüllender Saaten in den Testkommentaren. Kein Pixelvergleich, die
Oberfläche ist unverändert.
