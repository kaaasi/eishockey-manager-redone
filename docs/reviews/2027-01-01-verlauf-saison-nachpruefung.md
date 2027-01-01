# Nachprüfung PR #1596 – Spur `verlauf-saison`

Base `29d4693756f2086ed7b7420b7397fe3f654bf4ca` · Head `33aa0136ee4359a5232c40b327cf3037683a6efd` · zuvor geprüft `7c57091932beaf26e736e6183266946c8718ddf3`
([Erstreview](2026-12-31-verlauf-saison.md)) · Checkout nachgewiesen (`git rev-parse HEAD` = Head, Arbeitsbaum leer) · Reviewer: Claude Code (Opus 5.6), „Prüflauf E“, ohne Mitarbeit am PR.
Umfang: Commits 4d8d7bf7, bfb5e3aa, 33aa0136. **Nicht geprüft:** der gleichzeitig rebaste Head `3bc079ce`; den Vergleich macht die Leitstelle (Auftrag in #1588).

## 1. Merge-Empfehlung: **ja**

Für genau `33aa0136`. P3-1 bis P3-4 sind behoben, R36-E5 gilt an jeder Stelle, die einen Wert rechnet. Die Originalformel ist im Spiel nicht erreichbar,
und kein Verlauf ist schlechter als im Erstreview. Neu ist ein P3 zu einer Testlücke; der Code ist an dieser Stelle richtig.

## 2. Befunde

P0, P1, P2: keine.

### P3-1 (neu) – Listenpreis und Computergebot sind für R36-E5 ungetestet

[`Player.Value.cs` Z. 222–226](https://github.com/kaaasi/eishockey-manager-redone/blob/33aa0136ee4359a5232c40b327cf3037683a6efd/src/EishockeyManager.Core/Kader/Player.Value.cs#L222-L226):
`PriceWithOffer` (Gebot eines Computervereins, `RollBid`) und `ListPrice` (Preis beim Anbieten, `Offer`) sind im Fixlauf neu. `TorhueterwertTests` sagt „an jeder Stelle“, prüft sie aber nicht:
[Z. 43](https://github.com/kaaasi/eishockey-manager-redone/blob/33aa0136ee4359a5232c40b327cf3037683a6efd/tests/EishockeyManager.Core.Tests/TorhueterwertTests.cs#L43)
ruft `TransferMarket.Price`, das im Spiel niemand mehr aufruft (nur Tests und das Szenario `TransferVertrag`).
*Beleg:* Beide Methoden in einer Kopie auf „Gegentore zählen“ gestellt: `EishockeyManager.Core.Tests` bleibt grün (4384 von 4384), `EishockeyManager.UI.Tests` ebenso bis
auf die Zugriffszählung `ModulzugriffeTests` (die zählt den Schaltcode meiner Mutation und ist in der Kopie auch mit abgeschalteter Mutation rot). Sonst wird nur meine eigene Probe rot
(Torhüter mit 0 und 70 Gegentoren, `ListPrice` und `PriceWithOffer`). Ohne die Mutation ist sie grün: 453.000 DM und 1.344.000 Drittel-DM in beiden Fällen.
*Vorschlag:* in `Kader_PreisUndGehalt` beide Methoden mit `AssertSame` aufnehmen.

### Befunde des Erstreviews

| Befund | Ergebnis | Beleg |
|---|---|---|
| P3-1 Rest Tag 48 | behoben | Text in `dosbox-verlauf.md` entspricht dem Diff (der Schalter schreibt die Tore gut, nicht das Original) |
| P3-2 Tabellen | behoben | Tag 60, 61 und `file80-weltkugel` Tag 8–10 mit den genannten Schaltern nachgemessen: 4, 0 und 1, 1, 1 |
| P3-3 Leihgehalt | behoben | Markt-Spieler mit 0 Spielen und mit 40 Spielen und Strafen 3/4: beide 7.600 DM; der Wert am Markt-Platz steigt dabei von 7.600 auf 11.500 DM |
| P3-4 fehlende Tests | behoben | `SameRun` an beiden Stellen und `fromManager` im Kauf einzeln zurückgenommen: je genau ein Test rot |

## 3. Ausgeführte Prüfungen

### R36-E5: Gegentore zählen nicht

- **Zwillingslauf (eigene Probe):** zwei gleiche Spiele, in einem stehen die Gegentore aller Torhüter vor jedem Tag auf 0. Verglichen je Tag: Zustand beider Zufallsströme, Kontostände,
  Werbebewertung, Vermögen der Bestenliste, Preis und Gehalt aller Markt-Plätze, Gehälter und Angebote der eigenen Torhüter. Sechs Läufe über je vier Saisonwechsel (neues Spiel Saat 4 passiv und
  aktiv, Saat 9 aktiv; FILE94 passiv und aktiv; FILE84 aktiv; zusammen 2.676 Schritte, aktiv mit 106 Leihen und 104 Käufen von Torhütern): **gleich.** Einziger Unterschied ist die Prämie
  von 100.000 DM für den besten Torhüter. Sie hängt zu Recht an den Gegentoren und wurde in der Probe angeglichen.
  Gegenprobe mit der Originalformel: anders ab dem sechsten Tag.
- **Aufrufer:** Codesuche nach `PlayerValue.`, `PlayerValueOf`, `SalaryValueOf`, `GoalsAgainst` in `src`. Jede Rechnung im Spiel geht über `ValueInputs` oder `NewSlotInputs` und damit über `PlayerValueRule`.
  Pokal- und Europapokaltore sind beim Torhüter immer 0; über sie kommen keine Gegentore herein.
- **Feldspieler:** Der Zweig liest unverändert `SeasonGoals(League)`; auf 0 gestellt wird `Feldspieler_ToreZaehlenWieImOriginal` rot.

### Originalformel im Spiel nicht erreichbar

- `originalValue: true` setzen in `src` nur `HokCompare.Import` und das Szenario `verlauf-tag`, beide in `emtool`. `GameState(bool)`, `ImportOriginal` und die Überladung von `TryImport` sind `internal`;
  UI und Desktop haben keinen Zugang (`InternalsVisibleTo` nur für Session, `emtool` und Tests).
- `SaveContext.Importer` ist öffentlich austauschbar, die UI kann damit aber nur die öffentliche Fassung mit der Spielregel rufen. Die Vorgabe ersetzt nur das Szenario.
- Eigene Probe durch die Oberfläche: neues Spiel, FILE94 im Laden-Dialog, sichern und wieder laden. Überall gilt die Spielregel. `emtool hok import` (`HokImport.cs`) nutzt ebenfalls die öffentliche Fassung.
- **Export:** Das Feld +0x03 bzw. Pool +0x1B behält die Gegentore; der Export rechnet keinen Wert neu außer dem Vermögen der Bestenliste, das der Regel folgt.
- Nicht im Spielstand: Ein Spiel mit Originalformel, gesichert und geladen, hat die Spielregel (`Originalformel_ImSpielNichtErreichbar`).

### Verläufe (Szenario `verlauf-tag`, `emtool hok diff`; `MEISTERREST=1` bei FILE94 und FILE84, `OHNE_AUTO=1` bei `file80-weltkugel` Tag 8–10)

110 Tage auf `7c570919` und `33aa0136` gespielt: Ausgabe von `hok diff` und Zugprotokoll sind an **allen 110 Tagen bytegleich**.

| Verlauf | Felder am Head | Zufallszustand |
|---|---|---|
| FILE94, 61 Tage | 17 Tage mit 1–22 Feldern, 44 Tage 0, wie im Erstreview | 61 von 61 gleich `zustand.txt` |
| FILE10 „nur Fahne“, 10 Tage | Tag 7: 11, sonst 0 | 10 von 10 gleich |
| FILE52 / FILE84 | alle 0 / 6, 29, 0, 0, 0, 0 | wie `7c570919` |
| FILE73 | 5, 24, 0, 0, 0, 2, 0, 0, 0, 0, 0, 7, 0, 7, 0 | wie `7c570919` |
| `file80-weltkugel` | 1, 1, 1, 1, 1, 1, 2, 1, 1, 1 | wie `7c570919` |

Mit `EM_VERLAUF_TORHUETERWERT_SPIEL=1` weichen in FILE94 zusätzlich genau die 13 Tage ab, die die Doku nennt, an 39, 44 und 58 auch der Zustand.

### Abdrücke und Saaten

Die neun geänderten Testdateien in der Fassung vor dem Fixlauf (Commit 34fc846f), gegen den Head:

| Stand | Ergebnis |
|---|---|
| 34fc846f selbst | 85 von 85 grün |
| Head, Originalformel für jedes Spiel | 85 von 85 grün |
| Head unverändert, nur die 79 Core-Tests | 13 rot: nur die Fälle, die der PR als geändert nennt |

Alle geänderten Abdrücke und Saaten kommen also allein vom Torhüterwert; das korrigierte Leihgehalt ändert keinen. Die Dateien: `RngTwinProbeTests`, `GameModeTests`, `JugendTeamsTests`,
`SpielberechnungAnschlussTests`, `FinanceWerbungTests`, `SeasonPaymentTests`, `PlayoffShootoutScoreTests`, `SlotPoolValuesMultiSeasonTests`, `DebCupDrawFlowTests`.

### Rückmutationen (je einzeln, `TorhueterwertTests`, `LoanSalaryTests`, `PlayoffAufstiegGemeinsamerTerminTests`, 19 Tests)

| Mutation | rot |
|---|---:|
| Gegentore zählen: Kaderplatz / neuer Platz / öffentliche `Inputs` | 4 / 2 / 1 |
| Gegentore zählen: `PriceWithOffer` / `ListPrice` | 0 / 0 (P3-1) |
| `SameRun` in `TurnManager.cs` / `Scoreboard.cs`; `fromManager` im Kauf | 1 / 1; 1 |
| Leihgehalt wieder am Markt-Platz | 5 |
| öffentlicher Import bzw. neues Spiel mit Originalformel | 1 / 7 |
| Originalformel wirkungslos (`VerlaufFile94Tests` und drei weitere Klassen) | 10 |

`fromManager` bei der Leihe zurückgenommen bleibt grün; das wirkt nur mit der Originalformel, im Spiel nie.

### `tools/pruefen.sh --schnell`

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 6620 | 0 | 0 |

Ergebnis: bestanden (SDK 10.0.402). CI auf dem Head grün. Mehrsaisonprobe: `VierSaisonwechsel_WertOhneGegentore` passiv und aktiv grün, dazu der Zwillingslauf oben.
**`[APPROX]`:** keine neuen. **Annahme:** In HOK-Ständen und alten Spielständen gespeicherte Preise und Gehälter bleiben stehen; die Regel gilt ab der nächsten Berechnung.
