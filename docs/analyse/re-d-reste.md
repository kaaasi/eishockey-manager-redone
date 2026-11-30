# Spur `re-d-reste` – D aus em.exe klären (Runde 28, R28-D3 = D)

Bearbeiter: Claude Code (Opus 5.5), PR #1098, Base `main` `df0a38f`. Kein Produktcode; Belege als Nachbildung über die Bytes von
em.exe (`docs/prozess/zusammenarbeit.md` §5 Punkt 7) mit dem Interpreter `tools/reverse-engineering/abweichungen/emu16.py`.
Aufruf je Skript: `python3 tools/reverse-engineering/abweichungen/<skript> [~/referenz/original/gamedata/em.exe]`.

| ID | Klasse neu | Kurz | Beleg | Issue |
|---|---|---|---|---|
| A713 | V → X (umgesetzt) | Gruppe 3 = Sätze 36–42; Remake wich ab, wenn ein Manager einen Verein auf Satz 43–47 wählt | `a713_poolgruppen.py` | #1101 |
| A949 | X | Gruppen 0–2 = Vereine der Liga, Reihenfolge der Umordnung ohne Belang | `a713_poolgruppen.py` | – |
| A945 | V → X (umgesetzt) | Neuanlage für jeden Platz ohne Kaderplatz (frei, verloren; nicht Liste), je Manager | `a945_verlorener_platz.py` | #1102 |
| A896 | X | Weg hängt am Managerverein (Satz 0x966F, auch Satz 5), nicht an der Reihenliste; Rest je Tag = A1015 (E) | `a896_pokalweg.py` | – |
| A912 | V → X (umgesetzt) | Strafe des Bundestrainer-Landes → [0xA70E] = 5; 0x1DB-Teil gleich (E) | `a912_verletzungsmerker.py` | #1103 |

Die roten Tests stehen in den Issues. Entscheidung Nutzer R28-E2 = A (30.11.2026): Umsetzung in dieser Spur, siehe „Fortsetzung 1“ am Ende.

## A713 / A949 – Poolgruppen am Saisonwechsel (Datei 0x07C7E, 0x35EDD)

Ausgabe `a713_poolgruppen.py`:

```
1. Gruppengrenzen DGROUP 0x7C6/0x7C7 (Satzpositionen): q0 = 0–11, q1 = 12–23, q2 = 24–35, q3 = 36–42
2. 0x07C7E bis Datei 0x07DA9, Listen frei[q] (Vereinssätze der freien Poolplätze):
   q0: 12 Sätze, 0–11 · q1: 12 Sätze, 12–23 · q2: 12 Sätze, 24–35 · q3: 7 Sätze, 36–42   (Stubs 0x05521 0x07f6b)
3. 0x35EDD: 185 Tausche 0x36169 – WM 20 (Sätze 52–63), Liga 0/1/2 je 55 (Sätze 0–11, 12–23, 24–35)
4. Gruppe 3 nach Spielstart-Tausch v ↔ r = 30 und zwei Oberliga-Tauschen (35 ↔ 38, 34 ↔ 36):
   v = –, 36 … 42: gleich · v = 43 … 47: VERSCHIEDEN: nur Original [42], nur Remake [30]
```

- DGROUP 0x7C6–0x7CD hat keinen Schreiber (`disasm.py … 0x7C6 0x7CD --xref`: nur Leser 0x07D1A/0x07D36, 0x2638D, 0x496BF …).
  Die Gruppe hängt also allein an der Satzposition (Pool +0x1D), die Reihenfolge innerhalb eines Bereichs spielt keine Rolle;
  die Listen frei[q] entstehen in Poolplatzfolge 1 … 179.
- 0x35EDD mischt nur innerhalb der Ligen (Schleife `[bp-6]` < 3, Bereich 0x7C0[l] … 0x7C0[l] + 0x7B1[l] − 1) und der WM-Länder.
  Auf- und Abstieg tauschen ganze Sätze (0x36169). Damit sind Gruppe 0–2 genau die Vereine der Liga – **A949: X**, das Remake
  (`Club.League`) ist gleichwertig; der Hinweis „Reihenfolge der Umordnung unbelegt“ ist erledigt.
- Gruppe 3 = Sätze 36–42. Sie wechseln nur über den Oberliga-Tausch (random(36, 41)) und den Platztausch beim Spielstart bzw.
  Hinzufügen 0x29C78 (0x36169(v, r, 0x80)); das Remake führt beides als `GameState.OutsidePlaces()`. Die Regel „sieben Vereine
  ohne Liga mit kleinstem Index“ ist gleich, solange die Sätze 43–47 ihre Datenbankvereine halten: Vereine auf 36–41 stammen
  stets aus 0–41, Satz 42 ist Verein 42. Wählt ein Manager einen Verein auf 43–47, liegt der Verdrängte (Index < 36) dort
  und fällt im Remake in Gruppe 3, Verein 42 heraus – **A713: V (Vorschlag)**, #1101 (roter Test: Remake `[26, 36, …]`,
  Original `[36, …, 42]`).

## A945 – Neuanlage eines Platzes ohne Kaderplatz (Datei 0x2787A, 0x26F20)

Ausgabe `a945_verlorener_platz.py` (Plätze 7/8/9 mit Besitzer 0/6/4 und Alter 45, 0x4C6B6 liefert Null):

```
Schleife Datei 0x27696–0x279EA mit DGROUP 0xA70E = 0 (und ebenso = 1), 0x386 = 2:
   Würfe random(37, 42): 199
   Platz 7 (Besitzer vorher 0): Alter 18, Besitzer 0 – neu angelegt
   Platz 8 (Besitzer vorher 6): Alter 18, Besitzer 6 – neu angelegt
   Platz 9 (Besitzer vorher 4): Alter 18, Besitzer 4 – neu angelegt
Schleifenende Datei 0x279ED: 0xA70E = 0 → 0x26FB0 (nächster Manager), 0xA70E = 1 → 0x279FD
```

Schleifenkopf (Datei 0x2769E–0x27732): Platz i = 1 … 199, Kaderplatz über 0x4C6B6; Kaderplatz eines anderen Managers → nächster
Platz; kein Kaderplatz → 0x2787A; Kaderplatz des Managers am Zug mit +0x0D ≠ 0xFF → 0x2787A. Bei 0x2787A ohne Kaderplatz und
Alter > random(37, 42) → 0x27947 Neuanlage (Alter random(18, 25), s = random(40, 92), +0x15/+0x16, +0x19 = 0); der Besitzer
+0x1A wird auf diesem Weg nicht geschrieben (nur mit Kaderplatz 0x27942: 6). Die Schleife liegt in der Managerschleife von
0x26F20 (0x279ED–0x279FA), das Altern 0x274A7 nur bei Manager 0.

Remake `GameState.RenewAgedPoolPlayer`: nur `PoolOwner.Free`, einmal je Saison. Der verlorene Platz allein wäre K (unsichtbar),
mit den Folgebefunden Markt (Besitzer 4) und Wurf je Manager hat die Regel Spielwirkung – **A945: V (Vorschlag)**, #1102.
Vollständige Fassung der beiden Folgetests (Hilfsmethode `PlayToSeasonOver` wie in `PoolSlotTests`):

```csharp
[Fact]
public void A945_MarketSlot_IsRenewedWhenOld()
{
    var setup = new GameSetup();
    setup.Managers.Add(new ManagerSetup { Name = "M5", ClubIndex = 5, StartLeague = League.Bundesliga });
    var game = NewGame.Create(TestGames.CreateDatabase(), setup, 1);
    PlayToSeasonOver(game);
    var market = game.TransferMarket.Pool.Where(s => s.Owner == PoolOwner.Market).ToList();
    Assert.NotEmpty(market);
    foreach (var s in market)
        s.Player.Age = 45;
    var idx = market.Select(s => s.Index).ToList();
    game.StartNextSeason();
    foreach (var i in idx)
        Assert.InRange(game.TransferMarket.Pool[i - 1].Player.Age, 18, 25); // rot: 46
}

[Fact]
public void A945_FreeSlot_RollsOncePerManager()
{
    int renewed = 0, total = 0;
    foreach (var seed in new[] { 1, 2, 3 })
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "M5", ClubIndex = 5, StartLeague = League.Bundesliga });
        setup.Managers.Add(new ManagerSetup { Name = "M6", ClubIndex = 6, StartLeague = League.Bundesliga });
        var game = NewGame.Create(TestGames.CreateDatabase(), setup, seed);
        PlayToSeasonOver(game);
        var free = game.TransferMarket.Pool.Where(s => s.Owner == PoolOwner.Free).ToList();
        var before = free.ToDictionary(s => s.Index, s => s.Player);
        foreach (var s in free)
            s.Player.Age = 37;
        game.StartNextSeason();
        foreach (var (i, p) in before)
        {
            total++;
            if (!ReferenceEquals(game.TransferMarket.Pool[i - 1].Player, p) || game.TransferMarket.Pool[i - 1].Player.Age < 30)
                renewed++;
        }
    }
    Assert.True(renewed > total * 0.24, $"{renewed} von {total}"); // rot: 84 von 420
}
```

Offen (nicht Teil der Spur): ob im Original am Saisonende Plätze mit Besitzer 4 stehen, hängt am Listenwechsel davor; das
Remake hat dort Marktplätze (Test oben, `Assert.NotEmpty`).

## A896 – Schneller Pokalweg (Datei 0x36FEA–0x37085)

Ausgabe `a896_pokalweg.py`:

```
1. 0x544C0(Heim, Gast, 1, 0, 0, 0), ein Manager mit Verein 7, Bundestrainer (Satz 5) Land 60:
   Verein 7 gegen 9 (Managerverein): 0xA729 + m = [1, 0, 0, 0, 0, 0]
   Verein 3 gegen 9, beide in der Reihenliste 0x233 und Feld 0x16 = 1: 0xA729 + m = [0, 0, 0, 0, 0, 0]
   Land 60 gegen 61 (Bundestrainer): 0xA729 + m = [0, 0, 0, 0, 0, 1]
2. Weg ab Datei 0x36FEA, DEB-Pokal (0xD0C2 = 6), Anzeigeschalter 0x227 = 0:
   kein Merker: schneller Weg 0x3731F · 0xA729 + 0 = 1: Minutenschleife · 0xA729 + 5 = 1: Minutenschleife
```

Der Merker `[bp-5]` entsteht aus DGROUP 0xA729 + m (m = 0 … 5); Schreiber sind nur 0x544C0 (Datei 0x545A6/0x547C7: Managerverein
DGROUP 0x966F + 0x1AF · m ist Heim oder Gast, Managerwert ≠ 100) und die Löscher 0x32AA3/0x54C9F (`disasm.py … 0xA729 0xA72E
--xref`). Weder 0x544C0 noch 0x36FEA–0x3731F lesen die Reihenliste DGROUP 0x233. Das Remake (`MatchEngine.FastCupPath`,
`IsManaged` = aktiver Managerverein oder Land des Bundestrainers) entscheidet damit nach derselben Größe; offen bleibt nur „je Tag
statt je Paarung“, und das ist A1015 (E, Einstellung `GameOptions.ManagerDayMinuteLoop`). **A896: X** – die Markerzeile in
`MatchEngine.Live.cs` („nicht an der Reihe“) kann auf `[ORIGINAL]` mit diesen Fundstellen (Generatorlauf `pruefung-karte`).
Nebenbefund ohne V-Rang: Mit Managerwert 100 (Datei 0x54589) setzt 0x544C0 den Merker nicht (Spielwertung 0x54420) – im Remake
`MatchGate`/A913, nicht weiter geprüft.

## A912 – Merker [0xA70E] in der Verletzungsprüfung

Ausgabe `a912_verletzungsmerker.py`:

```
1. Strafe Datei 0x35AA8–0x35AC6 (Verein 60): Feld 0x16 = 0 → 0x0 (Sprung 0x35C1C), = 1 → 0x0, = 6 → 0x5
2. Tageslauf Datei 0x54D68–0x54DBA, ein Manager: 0x952C(m, 0) für 0x9EDA = 0x3C: [0, 5]; 0x9EDA = 0x40: [0]
3. Verletzungsprüfung Datei 0x38C1C–0x38C2E:
   [0xA70E] = 5, Satz 0 = 100, Satz 5 = 0: weiter · [0xA70E] = 5, Satz 0 = 0, Satz 5 = 100: Abbruch · [0xA70E] = 0, Satz 0 = 100: Abbruch
4. Verletzung Datei 0x5416D–0x5419D, verletzter Manager 2:
   0x5A56 = 0, 0x1DB = 0: [0xA70E] = 2 · 0x5A56 = 1, 0x1DB = 0: unverändert (0x5434C) · 0x5A56 = 1, 0x1DB = 1: [0xA70E] = 2
```

- **Satz 5:** Das Land des Bundestrainers (Feld 0x16 = 6, A084) setzt [0xA70E] = 5; dessen Managerwert rechnet der Tageslauf
  (0x952C(5, 0) bei ernanntem Bundestrainer). Das Remake setzt für das Land Manager 0 (`ManagerSlot` null) und kennt keinen Wert
  für Satz 5 – **V (Vorschlag)**, #1103 (roter Test: 0 statt 5).
- **DGROUP 0x1DB:** Mit 0x1DB ≠ 0 („Durchlauf ohne Halt“) nimmt die Verletzung trotz Live-Anzeige den Weg ohne Anzeige. Das Remake
  hat diesen Durchlauf nicht (0x1DB stets 0, wie `GoalSceneCall`, `DebCupDrawLive`); mit 0x1DB = 0 ist das Verhalten gleich –
  dieser Teil ist E.
- **Merker je Spieltagsablauf:** 0x36B5D setzt [0xA70E] = 0 zu Beginn (Datei 0x36B7A); das Remake je Tag und Wettbewerb. Die
  WM-Aufrufe 0x30F65 (Gruppen) und 0x3102B (Endrunde) liegen auf getrennten Wegen derselben Funktion (Datei 0x3100F springt ans
  Ende); weitere Aufrufer (0x303A2, 0x314B1, 0x31ACC, 0x35E4C/0x35EA4) wurden nicht einzeln auf Mehrfachaufrufe je Tag geprüft.

Klasse der Markerzeile A912 insgesamt: V (Vorschlag) wegen Satz 5.

## Fortsetzung 1 – Umsetzung #1101, #1102, #1103 (R28-E2 = A)

| ID | Umsetzung | Tests (rot vorher) |
|---|---|---|
| A713 | `TransferMarket.PoolGroup`: Gruppe 3 = `OutsidePlaces().Take(7)`, einmal je Verteilung gerechnet | `ReDRestePoolTests.A713_Group3_IsRecords36To42_AfterStartPickOutside` (`[26, 36, …]`), Mehrsaisonprobe `A713_Group3_FollowsOutsidePlaces_OverFourSeasonChanges` |
| A945 | `StartPoolSeason`: erst Altern, dann je Manager ([0x386], auch Entlassene) eine Runde `RenewAgedPoolPlayer` über alle Plätze; `TransferMarket.WithoutSquadPlace` = frei oder vergeben mit verlorenem Spieler (Besitzer und Manager bleiben) | `A945_LostSlot_IsRenewedWhenOld` (46), `A945_FreeSlot_RollsOncePerManager` (84 von 420), `A945_MarketSlot_IsNotRenewed` (grün vorher) |
| A912 | `LiveTeamOf`: Land des Bundestrainers `ManagerSlot = 5`; `StoredManagerValue(5)` = `NationalManagerValue(NationalSquad)`, ohne Bundestrainer 0 | `ReDResteTurnManagerTests.A912_NationalCoachCountry_SetsTurnManagerFive` (null), `A912_ManagerValueOfRecordFive_IsNationalCoachValue` (0) |

**Korrektur zu #1102, Punkt 2 (Plätze der Transferliste):** Die Nachbildung des Vorschlags ließ 0x4C6B6 für alle Plätze Null
liefern. 0x4C6B6 sucht den Kaderplatz aber auch im Markt-Satz 4 (`docs/archiv/analyse/re-rest.md`), und der Schleifenkopf
überspringt jeden Platz, dessen Kaderplatz in einem anderen Satz als DGROUP 0xA70E steht (Datei 0x2770C–0x27714:
`cmp al, [bp-9]; jz …; jmp 0x279E0`). Ein Platz auf der Liste (Besitzer 4, Kaderplatz in Satz 4; die Liste bleibt über den
Saisonwechsel, #688) wird also nie neu angelegt. Dritter Lauf von `a945_verlorener_platz.py` (Platz 9 mit Kaderplatz in Satz 4):

```
Schleife Datei 0x27696–0x279EA mit DGROUP 0xA70E = 0 (Manager am Zug), 0x386 = 2, Platz 9 mit Kaderplatz in Satz 4 (Transferliste):
   Würfe random(37, 42): 198
   Platz 7 (Besitzer vorher 0): Alter 18, Besitzer 0 – neu angelegt
   Platz 8 (Besitzer vorher 6): Alter 18, Besitzer 6 – neu angelegt
   Platz 9 (Besitzer vorher 4): Alter 45, Besitzer 4 – unverändert
```

Das Remake war hier schon gleich (Markt-Plätze haben eine Anzeige in der Liste); `A945_MarketSlot_IsNotRenewed` hält das fest.

Restlücken: Der Weg „Kaderplatz des Managers am Zug“ (Datei 0x2772B–0x27732 → 0x2787A, Laufbahnende im Kader nur bei Vertrag
+0x0B = 0 und +0x18 & 0x80) bleibt beim Kaderlauf des Remakes (nicht Teil von A945). Die Zufallsfolge ändert sich mit mehreren
Managern und mit verlorenen Plätzen (A100); mit einem Manager ohne verlorene Plätze ist sie gleich (Altern ohne Zufall).

