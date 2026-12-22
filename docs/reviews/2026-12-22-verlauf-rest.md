# Erstreview PR #1403 – Spur `verlauf-rest` (#1380, #1381, #1382)

Reviewer: Claude Code, frische Sitzung · Base `f1ab25a` · Head `1b0f9582a7668d79e236397a27d6bbb5f4fc76e5` (Checkout nachgewiesen, sauber).

## 1. Merge-Empfehlung

**Nein** für Head `1b0f958`, allein wegen P2-1: Die neue Regel „Listenwechsel setzt den Schleifenzähler zurück“ gibt es im Original
(aus den Bytes belegt), das Remake nimmt aber die falsche Liga und lässt den Verein des Bundestrainers aus. In FILE84, dem
Belegstand der Spur, weicht jeder Listenwechsel ab, in dem die Regel greift. Der Fix ist klein, liegt in `Transfer.Pool.cs`
(Dateigrenze der Spur) und ist unten erprobt. Alles andere ist in Ordnung: #1380, #1381 und #1382 stimmen mit dem Original
überein, die Zahlen der PR-Beschreibung sind bestätigt, die Rückschaltproben sind nachgeholt und unauffällig.

## 2. Befunde

**P2-1 – Rücksetzung und Ersatzverein rechnen mit dem Vereinsindex statt mit dem Vereinssatz und ohne das Team des Bundestrainers.**
[`Transfer.Pool.cs:276–292`](https://github.com/kaaasi/eishockey-manager-redone/blob/1b0f9582a7668d79e236397a27d6bbb5f4fc76e5/src/EishockeyManager.Core/Transfer.Pool.cs#L276-L292)
und [`:984–991`](https://github.com/kaaasi/eishockey-manager-redone/blob/1b0f9582a7668d79e236397a27d6bbb5f4fc76e5/src/EishockeyManager.Core/Transfer.Pool.cs#L984-L991).
Das Original sucht die Liga über die Satznummer (Pool +0x1D gegen DGROUP 0x7C0/0x7B1), also die **heutige** Liga des Vereins, und zieht
auch den Ersatzverein als Satz. Das Remake rechnet `Vereinsindex / 12`, also die Liga der Datenbank. Beispiel FILE84: Weißwasser ist
Satz 8 (Liga 0, weiter mit Durchgang 1); das Remake nimmt Liga 1 und zieht aus 12 … 23. Außerdem prüft das Original nur Vereinsfeld
+0x16 ≠ 0; das trifft auch das Land des Bundestrainers (+0x16 = 6). `TransferMarket.IsManaged` kennt es nicht, Rücksetzung und
Ersatzverein entfallen dann. Der falsche Ersatzverein besteht schon auf der Base (Grundstärken aus der falschen Liga); die
Rücksetzung mit dieser Liga ist neu in diesem PR und als `[ORIGINAL]` markiert.

Beleg 1, Nachbildung über die Bytes: 0x494EF samt 0x425B6, 0x42CB1, 0x4981E, 0x49D36 und `random` 0xC037 unverändert aus em.exe
ausgeführt (Unicorn, Overlays mit ihren eigenen Relokationen), Blöcke des HOK geladen, rand = 7919 · k. Gegen `ChangeList` am
selben Stand, 100 Stände (FILE*, FILE52/FILE84 TAG*) × 12 Startwerte, verglichen alle Züge mit Grenzen, Marktliste und rand danach:

| Fassung | Fälle | mit Rücksetzung im Original | abweichend |
|---|---:|---:|---:|
| Head | 1200 | 123 | **113** (43 falscher Satz: FILE84 TAG01–06 36 von 36, FILE85 4, FILE21 2, FILE78 1; 70 Bundestrainer: FILE18–20, 47–49A, 54, 80, 81) |
| Probe: Liga und Ersatzverein über `Club.League`/`LeagueSlots`, dazu `NationalCoach?.Nation` | 1200 | 123 | **0** |

Beleg 2, roter Test auf dem Head (Sollwerte aus Beleg 1; mit der Probe grün, `MarketPoolTests` und `VerlaufFile84*` ebenso):

```csharp
[GameDataTheory]
[InlineData("verlauf/file84/TAG04.HOK", new[] { 20, 78, 61, 36, 83, 62, 186, 193, 160 }, 18)] // Head: …, 62, 193, 158, 160; 17
[InlineData("FILE18.HOK", new[] { 11, 80, 189, 58, 67, 137, 125, 141 }, 14)]                  // Head: 180, 64, 34, 153, 131, 144; 10
public void ChangeList_WieEmExe(string file, int[] list, int rounds)
{
    var game = GameState.ImportOriginal(OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file))),
        ClubDatabase.Parse(OriginalExportTests.RawDatabase()), 5);
    game.OriginalRandom.Restore(new OriginalRandomState(7919, 1));
    using var log = Draws.Record();
    var market = game.TransferMarket;
    market.ChangeList(game, game.OriginalRandom);
    Assert.Equal(list, market.Listings.Select(l => market.Pool.ToList().FindIndex(s => s.Player == l.Player) + 1));
    Assert.Equal(rounds, log.Entries.Count(e => (e.Low, e.High) == (0, 9)));
}
```

`ChangeList_ManagedPoolClub_RestartsRoundCounterAtLeague` bemerkt das nicht, weil der Test selbst `managed / 12` rechnet. Beim Fix
können sich Abdrücke erneut ändern (Regel Z in Abschnitt 3).

**P3-1 – Ursachen in den Kommentaren angepasster Tests unvollständig.** Genannt ist nur „Markt-Platz nach Spielerart“. Laut
Rückschaltprobe ändern auch andere Regeln den alten Abdruck: `GameModeTests.Mode4` (Z), `RngTwinProbeTests` Saat 3 und
Originaldatenbank aktiv (Z), Saat 11 aktiv und `DebCupDrawFlowTests` (U), `LiveSessionUmbauTests` (E; dort steht gar keine Ursache).
Nur Kommentar; beim Fixlauf mitnehmen.

**Punkt 1 der Übergabe (Eigenheit oder Fehler?) – Entscheidung des Nutzers.** Der überschriebene Zähler ist **belegt**: Haltepunkte in der
Nachbildung zeigen `[bp-2]` vor 0x49683 und an 0x496ED, z. B. TAG04: 2 → 0 und 6 → 0, 18 statt 10 Durchgänge. Wirkung im Original je
Listenwechsel, je Stand 100 Startwerte, Gegenlauf mit erhaltenem Zähler:

| Stand (freie Poolspieler eines Managervereins) | Wechsel mit Rücksetzung | Durchgänge | Marktgröße danach | ersetzte alte Plätze |
|---|---:|---:|---:|---:|
| 76 von 100 Ständen (0) | 0 % | 10 (9) | – | gleich |
| FILE44A, 44B, 46, 78, 84, 84B (1–2) | 6–13 % | +0,2 … +0,8 | +0,05 … +0,2 | höchstens +0,1 |
| FILE84 TAG01–06, FILE85 (8–9) | 39–44 % | 10 → 12,2–12,6 (höchstens 33) | 7,5–7,6 → 7,8–8,0 | 5,6–5,7 → 5,7–5,9 |
| Modus „nur Weltkugel“, 11 Stände (12–21) | 51–71 % | 10 → 13,4–14,9 (höchstens 44) | 7,7–7,8 → 8,2–8,3 | +0,2 … +0,4 |

„Stärker umgewälzt“ trifft also nur schwach zu: Meist ersetzen die zusätzlichen Durchgänge eben gezogene Spieler. In neuen Spielen des
Remakes (Verein 2; 2 und 15; vier Vereine; passiv/aktiv, je 3 Saaten, 4 Saisonwechsel) greift die Regel in 13 von 2.562 Wechseln, bei
6 von 14 Ziehungen mit falscher Liga. Kein Geld aus dem Nichts, kein Datenverlust, kein Hänger; ein eindeutiger Fehler nach
`AGENTS.md` 2.9 ist es nicht.

**Erwartet offen, bestätigt:** Werbebewertung Satz 1 ist an FILE84 Tag 4–6 das einzige Feld (R33-E4 = B); #1412 (0x35691 ausgeführt: bei
Manager 0 trifft die Freigabe ohne Eintrag 0x5D98/0x5D99/0x5D9C, der Satz von Platz 1 bleibt stehen); „Ganzer Tag“ bleibt in der
Vorgabe aus (`GameOptions.ManagerDayMinuteLoop`, nur `verlauf-tag` schaltet sie ein und stellt sie vor dem Sichern zurück).

## 3. Ausgeführte Prüfungen

| Lauf (`tools/pruefen.sh`, SDK 10.0.402, Head `1b0f958`) | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 5098 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3167 | 0 | 897 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3168 | 1930 | 0 |

- **Verlauf** (`verlauf-tag` → `hok export` → `hok diff`, Base → Head): FILE84 Tag 1–6 1015/30/23/2/60/318 → 1015/30/23/1/1/1 Felder; FILE52
  Tag 1–8 je 0 → 0. #1380 und #1381 damit erledigt (Platz 29 +0x0A, Marktplätze und Poolbesitzer gleich).
- **#1382:** `zuege.txt` gegen `mitschnitt/tag06/zuege-original.tsv.gz`: 1.775 rand- und 25.781 lrandom-Züge mit Grenzen und Ergebnis gleich,
  auch in der verschränkten Reihenfolge; danach rand `0x614EBFD8`, lrandom 2.191.127.
- **Überzahl ab vier Feldspielern:** 0x977F bis 0x98B0 aus den Bytes ausgeführt, Differenz −5 … 5, beide Teile, drei Reihen, 34 Technikwerte, mit
  und ohne Untergrenze: 4.488 Fälle, 0 Abweichungen zu `LineValues` (Technik 40: 50/60/80/40/40 bei +1 … +5). Der Weg der
  Managervereine (0x98F8 ff.) schiebt nicht nach der Überzahl und ist nicht betroffen.
- **#1380:** 0x35691 ausgeführt: Manager 1 bzw. 3 ohne Eintrag schreibt Satz 0 bzw. 2, Platz 29 (+0x0A = 0xD096, +0x0D = 0).
- **Gegenproben neuer Tests** (je Regel abgeschaltet): Einsortieren → 5 rot, Zähler → 2, Energie +0x1B → 1, Überzahl → 3, Strafbanksatz → 2.
- **Rückschaltprobe fremder Tests (R15-E2 = C):** alte Tests auf neuem Code mit allen Regeln aus: 153 von 153 grün; alle an: 24 rot, genau
  die im PR genannten Tests. Welche Regel den alten Wert allein bricht: S Einsortieren, Z Zähler, U Überzahl, E Energie +0x1B.

| Test | Regel | prüft seine Regel noch? (Mutation der geprüften Regel, neue Saat) |
|---|---|---|
| `RngTwinProbeTests` (6), `JugendTeamsTests` (2) | S; RngTwin teils auch Z, U | ja, interner Abdruck; neuer Wert ohne S rot |
| `GameModeTests.Mode4`, `DebCupDrawFlowTests`, `LiveSessionUmbauTests` | S, dazu Z bzw. U bzw. E | ja, wie oben |
| `LifecycleScreenRegressionTests.R204` | S | ja; nur der Herkunftsverein 24 ist neu, übrige Zusicherungen unverändert |
| `SpielberechnungAnschlussTests` (2) | S | ja: Vorlagen dreifach gezählt → rot |
| `TeamwertAufstellungTests` | S | ja: Teamwert + 1 → rot |
| `WorldCupTests.Continue_…` | S | ja: Halt an jedem WM-Tag → rot |
| `SeasonEndEventsAccountTests` | S | ja: Abzug nur beim ersten Manager → rot |
| `ListedReturnFullSquadTests` | S | ja: Rückkehrer hinten angehängt → rot |
| `A1050KaderlaufTests` (Saat 6) | nur zusammen | ja: ohne Laufbahnende in der Poolschleife → beide Saaten rot |
| `SlotPoolValuesMultiSeasonTests` | S | ja: Import ohne abweichende Poolkondition → rot |
| `TagesabschlussStadionTests` | S | ja: ohne Stadionschäden → rot |

- **Dateigrenzen:** eingehalten bzw. im PR begründet. Außerhalb: `Transfer.cs` (eine Zeile), Aufrufe in `MatchEngine.Live/Minutes/PenaltyBoxDayEnd`,
  Ursachen von #1382 in `MatchEngine.Original.cs` und `Verlauf.cs`. `StartPoolSeason`/`AgeLostPlayers` unberührt, kein Schemawechsel,
  Merge mit `main` konfliktfrei. Dieselben Dateien ändern #1406 (u. a. `Transfer.Pool.cs`, `Transfer.cs`, `Verlauf.cs`) und #1404
  (`MatchEngine.Live.cs`): nacheinander mergen und Abdrücke neu setzen.
- **CI** auf dem Head grün. **Nicht ausgeführt:** Pixelvergleich (kein Bildschirmcode geändert), eigenes Fuzzing von Laden/Speichern.
- **Akzeptierte `[APPROX]`:** 30. Kaderplatz mit Spieler (`GameState.PenaltyBoxResidue.cs`). Annahme: Die Nachbildung setzt `[0xA70E]` auf Manager 0.
