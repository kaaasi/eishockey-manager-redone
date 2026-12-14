# Review PR #1303 – `laden-zuege` (Erstreview)

Geprüft: Head `b5db9f3da375b97bd6bc47bee52485d597990090` auf Base `228ffb510cc87f5baa48af2a6aab9762dab7d33a` (Checkout verifiziert:
`git rev-parse HEAD` = Head, `git status --porcelain` leer). Reviewer: Claude Opus 5.5, geplanter Lauf, Sitzung ohne
Implementierungskontext.

## 1. Merge-Empfehlung

**Nein** für diesen Head. Gegenbeispiele, Mutationen und alle drei Läufe sind grün; die Kernstellen (Wurf ab dem Manager am Zug,
Faktor, Markierungstag) stimmen. Offen bleibt **R1 (P2)**: An reinen Europapokaltagen (Ereignis 0x20), an denen ein Managerverein
spielt, baut das Original nach dem Laden das Menü 0x44E22 und zieht den Faktor 0x44E3F; der Import zieht ihn nicht. Das
`[APPROX]` „an reinen Europapokaltagen fragt das Original nicht“ ist durch die Bytes widerlegt. Kleiner Fix in
`ResumeTurnAfterLoad`, danach genügt eine Nachprüfung nur von R1.

## 2. Befunde

### R1 (P2): Kein Faktor 0x44E3F nach dem Laden an Europapokaltagen mit Spiel eines Managervereins

Stelle: [`OriginalImport.cs` Z. 209–212](https://github.com/kaaasi/eishockey-manager-redone/blob/b5db9f3da375b97bd6bc47bee52485d597990090/src/EishockeyManager.Core/OriginalImport.cs#L209-L212)
(und Kommentar Z. 195–198).

Lesart des PR: Halt (`[bp−0x1A]`) gebe es nur über eine „Frage“ an Tagen 0x08/0x40. Tatsächlich ruft die Schleife Datei
0x54DBC–0x54E37 für **jedes** e ∉ {0, 0xFF} und jeden Manager die Gegnersuche 0x44A48 (0x110:0x61) auf (Ausnahmen nur
e = 0x40 bzw. 0x08 mit DGROUP 0xD0E5/0xD0E4 = 0 und 0xCCA3 ≠ 0). 0x44A48 hat einen eigenen Zweig für e = 0x20
(Datei 0x44CE2–0x44D6A) und liefert 1, wenn der Managerverein in den Europapokal-Paarungen steht. Der Lauf nach dem Laden geht
durch dieselbe Schleife (erst Datei 0x54E3F prüft `bp+6`). Danach baut Datei 0x54E96 das Menü bei Halt auch für e & 7 = 0.

Beleg 1 – Nachbildung über die Bytes von em.exe (`tools/reverse-engineering/zufall/cpu.py`, Stand-ins nur für die
Paarungssuche 0xe8:0x6b, 0x110:0x61, 0x110:0x66, 0x120:0x2A; Skript `halt_probe.py` im Review-Lauf, Aufruf
`python3 -I halt_probe.py <repo> gamedata/em.exe`):

```
Teil A: 0x44A48(e) -> Rueckgabe al
  e=0x20 Verein in Paarung=True : al=1 (1 Suchen)
  e=0x20 Verein in Paarung=False: al=0 (3 Suchen)
Teil B: Schleife 0x54DBC-0x54E37 -> [bp-0x1A]
  e=0x20 0x110:0x61 liefert 1: Halt=1      (0: Halt=0; ebenso 0x08, 0x40)
Teil C: 0x54E81-0x54EB8 -> Aufrufe Hauptmenue 0x44E22
  e=0x20 Halt=1: Menue 1x    e=0x20 Halt=0: Menue 0x    e=0x07: Menue 1x
```

Beleg 2 – Remake-Probe (temporärer Test in `tests/EishockeyManager.Core.Tests/Import/`, nicht committet): neues Spiel, ein
Manager mit Verein 2 (Deutscher Meister, Europapokal), Bundesliga, Saat 7; `Continue()` bis zum ersten Halt an einem Tag 0x20
mit `ManagerPlaysOn`; `OriginalExport.Export` → `GameState.ImportOriginal(save, database, 0x6C4C)`; rand-Züge seit Startwert:

```
Neues Spiel: Tag 55 Ereignis 0x20 ManagerPlaysOn=True
  HOK A70E=0 M=1
  nach dem Laden: Züge seit Startwert = 4 (resumeTurn: false: 3)   → erwartet 5 (3 + Wurf 0x54E71 + Faktor 0x44E3F)
```

Das Remake hält an diesem Tag selbst im Managermenü (`ManagerPlaysOn` → `StartTurns` → Faktor in `BeginManagerTurn`); der Stand
ist also gewöhnlich erreichbar, nicht „nur über den Bundestrainer“. Unter den vorhandenen HOK liegt keiner auf einem Tag 0x20
(Suche über alle `spielstaende/**/*.HOK`, Tagesindex `A969` − 1), daher kein Fall in den bestehenden Tests.

Vorschlag: Faktor ziehen, wenn e & 7 ≠ 0 oder Halt; Halt an Tagen 0x20 wie 0x44A48 (ein Managerverein in den Paarungen, im
Remake `ManagerPlaysOn(day)` bzw. `MatchOn`), an 0x08/0x40 weiter das bestehende `[APPROX]`. Regressionstest wie Beleg 2
(rot 4 → grün 5), Kommentar Z. 195–198 berichtigen (0x44A48 ist die Gegnersuche, keine Frage; sie läuft für jedes e).

### Erwartet offen (bestätigt)

- **P3 #1305** (Faktor im Menü 0x55350 des Markierungstags, „nur Weltkugel“, WM-Schleife, Neuaufstellung 0x54D68–0x54DBA nach dem
  Laden): offen, unverändert.
- **`[APPROX]` Halt 0x44A48 an Tagen 0x08/0x40 gilt als bestätigt:** akzeptiert – im Original hängt der Halt dort an der Gegnersuche
  und den Schaltern 0xD0E4/0xD0E5; ein im Menü gesicherter Stand hatte Halt. Der Teil „0x20 ohne Faktor“ ist R1.

### Besonders geprüft

1. **`ResumeTurnAfterLoad`:** Wurf `random(0, M + 2)` über `TransferMarket.ListChangeTurn` (Datei 0x54E65–0x54E7C, M =
   `Managers.Count`, Listenwechsel 0x494EF bei 0), dann `DrawContractTurnFactor` (0x44E3F → `_contractTurnFactor`), nur für
   den Manager am Zug (Datei 0x54E45: `[bp−0x19]`); weitere Manager über `PassTurn`/`RollListChangesThrough`, Hot-Seat-Zustand
   aus `A70E` (bereit vor dem Manager am Zug) – stimmt. Markierungstag: `else if` hinter `ReopenMarkerDayAfterLoad`, Datei
   0x54D5F–0x54D65 – stimmt. Reine Europapokaltage: R1.
2. **Fremde Tests:** Rückschaltprobe (alle `resumeTurn: false` entfernt, NÜRNBERG-Eintrag entfernt) → 10 rot: HokImportWerte
   FILE09/75/76, LiveTagesmerker ×2, RoundTrip FILE09/75/76 und `RemakeStand_SecondRoundTrip_IsIdentical`, Pairs FILE02→FILE03
   nur Saat 2 – genau wie im PR. Je Test begründet: Rundreisen und Feldvergleiche prüfen den gesicherten Stand; LiveTagesmerker
   prüft den Tageswert der Paarung, nicht den Strom (5:3 bleibt am festgehaltenen Verlauf); der optionale Eintrag folgt dem
   LEER4-Muster der Wanderung. Kein verdeckter Fehler gefunden.
3. **Dateigrenzen:** nur `OriginalImport.cs`, Tests und der eigene Statusabschnitt in `docs/arbeitspakete.md`; keine gemeinsame
   Datei berührt.

## 3. Ausgeführte Prüfungen

Gegenbeispiele:

- FILE52 + TAG01–TAG07, Uhr 08:00:12 (Startwert 0x6C4C): rand `0xB7F391E9`, lrandom 3.204.375 – grün
  (`LadenZuegeTests`, 10/10).
- Rückschaltprobe (Aufruf `ResumeTurnAfterLoad` entfernt): **9 von 10 rot** (Markierungstag bleibt grün) – wie im PR.

Mutationen (`OriginalImport.cs`, temporäre Kopie, `dotnet test … --filter LadenZuegeTests`):

| Mutation | Ergebnis |
|---|---|
| Faktor 0x44E3F weggelassen | 9 rot |
| Würfe für Manager 0 … am Zug statt nur am Zug | 1 rot (FILE85) |
| Wiedereintritt auch am Markierungstag (ohne `IsListChangeDay`) | 1 rot (A706) |
| Faktorbedingung entfernt (Faktor an jedem Tag mit Wurf) | 0 rot (`LadenZuegeTests`, `OriginalImportTests`, `HokImport*`: 221 grün) – Lücke von R1 |

`tools/pruefen.sh` (alle drei Läufe, Head `b5db9f3`, SDK 10.0.402, Ergebnis: bestanden):

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4547 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3028 | 0 | 785 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3029 | 1518 | 0 |

CI auf dem Head: `build` success. Kommentarprüfung grün. Machbarkeitsprüfung „Original zieht endlos“: nicht betroffen.

**Akzeptierte `[APPROX]`:** Halt an Tagen 0x08/0x40 nach dem Laden als bestätigt (siehe oben). **Annahmen:** Die Stand-ins der
Interpreterprobe ersetzen nur Paarungssuche, Menü und Bildschirmaufrufe; dass 0xe8:0x6b für einen Europapokal-Teilnehmer am
Spieltag ≠ 0xFF liefert, folgt der dokumentierten Lesart der Gegnersuche (`FinanceSponsorRating.cs`, A037).
