# Review PR #1095 – Spur weltkugel-satz0 (A411, A408, A671)

Erstreview, Claude Code (Opus 5.5), geplanter Lauf ohne Implementierungskontext. Geprüfter Stand: Base `df0a38f`, Head
`3d2b42c926c04c076314d718d891b0baea44fb16` (`git rev-parse HEAD` = Head, `git status --porcelain` leer).

## 1. Merge-Empfehlung

**Ja, für genau Head `3d2b42c`.** Alle drei Gegenbeispiele lassen sich aus den Bytes nachstellen und decken sich mit den Tests.
Jede Kernänderung macht ihre neuen Tests bei Rückmutation rot. Trainingskosten und Vertragsverlauf von Satz 0 im Modus 1
stimmen mit allen Modus-1-Ständen überein. Die Änderungen an Import und Startordnung wirken nur im Modus 1. Einziger Fehlschlag
am Head ist #1105, nicht von dieser Spur. Auf `main` `c4b1a70` + PR ist `--schnell` mit Originaldaten grün (4136/0/0). Es gibt nur
P3-Befunde.

## 2. Befunde

**R1095-01 (P3): Ein alter Spielstand im Modus 1 (Schema 65, vor dem Merge gespeichert) verliert beim Export alle 25
Kaderplätze von Satz 0.**
[`OriginalExport.Squads.cs` Z. 94–117](https://github.com/kaaasi/eishockey-manager-redone/blob/3d2b42c926c04c076314d718d891b0baea44fb16/src/EishockeyManager.Core/OriginalExport.Squads.cs#L94-L117)
- Ursache: Der Ersatzweg `AddUnseatedSquadPlayers` ist entfernt. Das Schema bleibt aber 65
  ([`SaveGame.cs` Z. 51](https://github.com/kaaasi/eishockey-manager-redone/blob/3d2b42c926c04c076314d718d891b0baea44fb16/src/EishockeyManager.Core/SaveGame.cs#L51)).
  Deshalb lädt ein Modus-1-Stand von `main` ohne Meldung, und sein Kader von Satz 0 steht nicht im Pool.
- Beleg (Probe, nicht eingecheckt): Im Worktree `df0a38f` ein neues Spiel anlegen (Modus 1, Verein 2, Saat 3, Originaldatenbank)
  und mit `SaveGame.Save` sichern. Im Worktree `3d2b42c` den Stand mit `SaveGame.Load` laden und mit `OriginalExport.Export`
  exportieren.
  - Ergebnis: `load ok True`, `squad 25 seated 0`, Poolindex +0x0F aller 25 Kaderplätze = `0`.
  - Vorher vergab der Export die Plätze wie FILE01 (#780). Das ist eine Regression für diese Stände.
- Wirkung gering: Der Export hängt nur am Werkzeug (`EishockeyManager.Tools/HokExport.cs`), nicht an der Spieloberfläche.
  Betroffen sind nur Modus-1-Stände aus der Zeit vor dem Merge.
- Vorschlag: Beim Laden eines Modus-1-Stands den Kader in den Pool setzen, oder die Grenze im `[APPROX]` von Z. 94 nennen
  („Altstände im Modus 1 vor Runde 28“). Alternativ zurückstellen.

**R1095-02 (P3): Kommentar in fremder Datei überholt (von der Spur schon gemeldet, hier nur bestätigt).**
[`MatchEngine.TeamValues.cs` Z. 219](https://github.com/kaaasi/eishockey-manager-redone/blob/3d2b42c926c04c076314d718d891b0baea44fb16/src/EishockeyManager.Core/MatchEngine.TeamValues.cs#L219)
- Der Kommentar sagt: „Import lässt seine Teamwerte leer“. Seit `OriginalImport.cs` Z. 380–381 setzt der Import sie aber auch im
  Modus 1. `PoolSlotImportTests.ImportWorldOnly_FirstMatch_KeepsImportedTeamValues` prüft jetzt `NotNull`.
- Das Verhalten bleibt richtig: Die Bedingung in `EnsureTeamValues` greift weiter nur bei `null`. Beim nächsten Lauf mitnehmen,
  der die Datei berührt.

**Ohne Befund geprüft (Schwerpunkte der Anfrage):**
- **Trainingskosten Modus 1:** Feld 0x97EE (`965B+0x193`) ist in FILE18, 19, 20, 48, 54, 80, 92 und 93 überall 0. Das ist die
  Probe `hokraw`, Managerblock Datei 0xE87 + 0x193. Im Remake bucht ein neues Spiel (Modus 1, Saaten 3, 5, 11, je 4 Saisons)
  `Training` = 0.
- **Vertragsmeldungen Modus 1:**
  - Original: Satz 0 hat in allen Modus-1-Ständen +0x0B = 2. Das gilt auch für FILE92 → FILE93 über einen Saisonwechsel; die
    Saisonschleife zählt den Managerkader dort nicht herunter. +0x18 ist überall 0. FILE54 hat +0x09 = 0x40 (unaufgefordertes
    Angebot), wie es (c) jetzt im Modus 1 erzeugen kann.
  - Remake (Probe wie oben): `ContractYears` = 2 für 25 von 25 über 4 Saisons. `Offered`, `Retiring` und Spielermeldungen sind
    jeweils 0, denn `Player.Contract.cs` Z. 131 nimmt den Managerverein im Modus 1 vom Herunterzählen aus.
  - Die Übergabe vom 30.11. 10:39 erwartete Meldungen „Saison 2, Verträge 1 Jahr“. Sie treten nicht auf, das deckt sich mit dem
    Original. Im Code steht diese Erwartung nicht.
- **Import Modus 1 ohne Wirkung auf Modus 0:**
  - `OriginalImport.cs` berechnet `TeamValues` für alle Vereine wie vorher, nur vor der Modusabfrage.
  - `WorldOnlyStartTable` liefert außerhalb des Modus 1 `null`, also gilt wie bisher `LeagueTable.Compute`.
  - Der einzige weitere Aufrufer von `FinalTables`, `TopFiveManager`, läuft nur im Modus Full.
  - Die Mehrsaisonproben beider Modi im Vollauf sind grün: Modus 1 neu (`WeltkugelSatz0*`, passiv/aktiv), Modus 0 die
    bestehenden.
- **Fremde Tests (R15-E2 = C):** Begründung und Rückschaltprobe stehen im PR. Die Rückmutation des Imports (siehe Teil 3) macht
  `OriginalExportRoundTripTests` rot (FILE11/19/20/21/47/48/49/49A). Ohne die Lockerung bliebe der Test also rot.
  `WorldCupLoopAllModesTests` prüft nur `booked % cost == 0`. Das ist schwach, aber M1 macht ihn rot.
- **Export ohne `AddUnseatedSquadPlayers`:** Test #780 `SquadLossLoanReturnTests.WorldOnly_NewGame_Export_SquadOfRecord0OnFile01Slots`
  ist im Vollauf grün. Die Codesuche nach `AddUnseatedSquadPlayers` in `src/` findet nichts mehr.
- **Erwartet offen, bestätigt:**
  - #1106 (Startwerte Modus 1, `[APPROX]` in `Squad.Setup.cs`) ist offen.
  - #1108 (Startordnung `Season.cs`) ist offen.
  - Die Pfeile (Statusbits) im Modus 1 sind ungeprüft; die Spur sagt das auch.
  - #1105 ist auf `main` behoben (#1107): `LoadQuirkTests` ist im Mergelauf grün.

## 3. Ausgeführte Prüfungen

**Gegenbeispiele (Referenz-Repo erreichbar, `git ls-remote` HEAD `7a9dfd3`):**

| Probe | Ergebnis |
|---|---|
| `a411_pool_satz0.py` | FILE18/19/54/80: Modus 1, Satz 0 auf Pool 2–3, 22–31, 98–110, Besitzer {0: 25} |
| `a408_tageslauf_modus1.py` | „Aufruffolge gleich: True“ (Training 0x0659C 25×, Heilung 0x07C12 25×) |
| `kaderdiff.py FILE18 FILE48 0` | +0x13 bei 13 Plätzen −1, +0x14 bei 25, Verletzung Platz 17 (+0x09/+0x0D/+0x17) |
| `kaderdiff.py FILE19 FILE20 0` | Felder +0x13 13, +0x14 25, +0x19 12 geändert (Training/Belastung wie beschrieben) |
| `a671_konto.py` | Managersatz Oberliga-Platz 12 → 1.200.000 Drittel gesetzt, 4 · 210.600 → 357.600 = **119.200 DM** „gleich“; ohne Setzen 219.200 |

**Mutationen (temporärer Worktree, `dotnet test` gefiltert):**

| Mutation | Ergebnis |
|---|---|
| M1 `if (WorldOnly) return;` vor `AnnounceContractEnds` (`CupsNational.WorldCupLoop.cs`) | `WeltkugelSatz0TageslaufTests` + `WorldCupLoopAllModesTests`: 4 rot / 20 |
| M2 `managerSlots && !game.WorldOnly` (`Transfer.Pool.cs`) | `WeltkugelSatz0PoolTests`: 11 rot / 11 |
| M3 `WorldOnlyStartTable` immer `null` | `WeltkugelSatz0KontoTests`: 8 rot / 8 |
| M4 Import setzt `TeamValues = null` für Managerverein Modus 1 | Konto-, PoolSlotImport- und RoundTrip-Tests: 14 rot / 72 (u. a. Konto Saat 77, RoundTrip FILE11/19/20/21/47/48/49/49A) |

**`tools/pruefen.sh` (alle drei Läufe, Head `3d2b42c`, SDK 10.0.402):**

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4131 | 1 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 2841 | 0 | 684 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2842 | 1290 | 0 |

Der einzige Fehlschlag mit Daten ist `LoadQuirkTests.OnlyMarkerDaySaves_GetTheOffset` = #1105, fremd und auf `main` behoben.

**`tools/pruefen.sh --schnell` auf `main` `c4b1a70` + PR** (Merge ohne Konflikt, `49f25d9`, nur lokal):

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4136 | 0 | 0 |

- CI auf dem Head: `build` success.
- Weitere Proben: Modus 1, neues Spiel, 4 Saisons (Verträge, Training, Meldungen; Head und Base gleich bis auf den Zufallsverlauf);
  Altstand-Export (R1095-01).

**Akzeptierte `[APPROX]`:**
- `WorldOnlyStartTable`: Paare aus der Ligazugehörigkeit abgeleitet. Gegen FILE92A sind alle drei Ligen gleich. Ein Tausch
  innerhalb einer Liga und die gepatchte Platzliste eines Imports bleiben unsichtbar. Für FILE92 löst Platz 11 statt 12 dasselbe
  Setzen aus, belegt durch `a671_konto.py`.
- `FinishStartSquads`: Die Startwerte von Satz 0 im Modus 1 kommen aus der eigenen Quelle (#1106).
- Grundeinnahmen nach der eigenen Wanderung: Der Test erlaubt ±2 % der Änderung.

**Annahmen (nicht geprüft):**
- Ob das Original im Modus 1 überhaupt einen kostenpflichtigen Trainingsplan zulässt. 0x97EE ist in allen Ständen 0.
  `WorldCupLoopAllModesTests` setzt den Plan künstlich.
- Lesarten von em.exe über die genannten Skripte hinaus. Die Fundstellen in den Kommentaren habe ich nicht einzeln
  disassembliert.
