# Abschlussprüfung vor v1.0 · Teil 4/7 · Wettbewerbe

## 1. Merge-Empfehlung

**Nein für `7677ccf6d38efc1a2ecbeca942c7f356db0ec592`** (Stand `main`, Base `b2705c5`). Der WM-Spielplan ermittelt den richtigen Sieger. Die Endrundenübersicht schreibt ihm nach einem Auswärtssieg die Tore seines Gegners zu. Vor der Freigabe sollte die Anzeige auch für abgeschlossene Spiele die Tore der jeweils angezeigten Mannschaft zuordnen.

## 2. Befunde

**P2 · AW-01 · WM-Endrundenspiele zeigen Auswärtssieger als Verlierer.** Nach jedem K.-o.-Termin setzt der Kern den Sieger auf den linken, den Verlierer auf den rechten Platz. Die Übersicht liest die Länder aus diesen umsortierten Plätzen und die Tore aus dem Spiel in ursprünglicher Heim-Gast-Reihenfolge. Die nächste Runde erhält den richtigen Teilnehmer, während die vorherige Zeile das Gegenteil anzeigt. Dieselben abgeschlossenen Zeilen erscheinen auf den Live-Seiten späterer Runden. [Umsortierung](https://github.com/kaaasi/eishockey-manager-redone/blob/7677ccf6d38efc1a2ecbeca942c7f356db0ec592/src/EishockeyManager.Core/CupsWorld.cs#L293) · [Zuordnung der Tore](https://github.com/kaaasi/eishockey-manager-redone/blob/7677ccf6d38efc1a2ecbeca942c7f356db0ec592/src/EishockeyManager.UI/Screens/Competitions/WorldCupKnockoutScreen.cs#L108)

Reproduktion ab Repo-Wurzel mit Originaldaten und .NET 10. Das Konsolenprojekt liegt außerhalb des Checkouts.

```bash
p=$(mktemp -d)
cat > "$p/Probe.csproj" <<XML
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><TargetFramework>net10.0</TargetFramework><OutputType>Exe</OutputType><ImplicitUsings>enable</ImplicitUsings></PropertyGroup>
  <ItemGroup><ProjectReference Include="$PWD/src/EishockeyManager.UI/EishockeyManager.UI.csproj" /></ItemGroup>
</Project>
XML
cat > "$p/Program.cs" <<'CS'
using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.UI.Screens.Competitions;
var setup = new GameSetup { EuropeAndWorldCup = true };
setup.Managers.Add(new ManagerSetup { Name = "Trainer", ClubIndex = 5 });
setup.ToggleClubCompetitions();
var game = NewGame.Create(ClubDatabase.Load(GameData.Locate()), setup, 5);
game.Continue();
game.AutoNominate();
var wm = game.WorldCup!;
for (int i = 0; i < 500 && wm.Winner == null; i++) game.Continue();
if (wm.Winner == null) throw new Exception("WM unvollständig");
var rows = WorldCupKnockoutScreen.Of(wm).SelectMany(s => s.Rows);
int wrong = 0;
foreach (var (row, match) in rows.Zip(wm.Knockout.SelectMany(r => r))) {
    int left = row.Left == match.Home ? match.HomeGoals : match.AwayGoals;
    if (row.LeftGoals == left) continue;
    Console.WriteLine($"Land {row.Left}: Anzeige {row.LeftGoals}, erzielt {left}");
    wrong++;
}
Console.WriteLine($"{wrong}/12 Ergebniszeilen falsch");
return wrong == 0 ? 0 : 1;
CS
dotnet run --project "$p/Probe.csproj" -c Release
```

Ergebnis mit Saat 5: **6/12 Ergebniszeilen falsch**, Exit 1. Beispiel Viertelfinale: Land 54 gewinnt auswärts bei Land 56 mit 6:2. In der Zeile „54 – 56“ steht 2:6. Auf dem Originalbild `eisbaeren_f44_01330` lassen sich die Viertelfinalsieger anhand ihrer Tore bis ins Halbfinale verfolgen. [Referenzbild](https://github.com/kaaasi/eishockey-manager-referenz/blob/7a9dfd37eed1770ff75b4ddaa635395187a81828/eisbaeren_f44/eisbaeren_f44_01330.png)

## 3. Ausgeführte Prüfungen und akzeptierte Abweichungen

`git rev-parse HEAD` ergab den oben genannten Head, `git status --porcelain` war leer. SDK `10.0.402`. `tools/pruefen.sh --schnell` mit Originaldaten und HOK-Ständen aus dem Referenzrepo. Release-Build mit Warnungen als Fehler.

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4212 | 0 | 0 |

**Saisonläufe über `GameState.Continue()`.** Die folgenden Fälle liefen in der Prüfung auf dem Head. Einzeln wiederholbar mit `dotnet test tests/EishockeyManager.Core.Tests -c Release --no-build --filter 'FullyQualifiedName~TESTNAME'`. Regelgrundlage: [Wettbewerbe](https://github.com/kaaasi/eishockey-manager-redone/blob/7677ccf6d38efc1a2ecbeca942c7f356db0ec592/docs/wettbewerbe.md).

| Wettbewerb | Ausgeführte Gegenprobe und Ergebnis |
|---|---|
| DEB-Pokal | `DebCupTests`: 32 verschiedene Teilnehmer, fünf Runden, zwei Siege je Serie. Heimrecht des unterklassigen Vereins, Heimwechsel, drittes Spiel bei 1:1 und Titel im Saisonrückblick geprüft. |
| Europapokal | `EuropeanCupTests.FullCompetition_GroupsThenFinalRound_WinnerIsFinalLeader`: je zwei Vierergruppen, sechs Termine je Phase. Die ersten beiden beider Gruppen erreichen die Endrunde, deren Tabellenerster gewinnt. |
| Aufstiegsrunde | `SeasonFlowTests.RelegationGroups_TopTwoPlayInUpperLeague` und `TabellenGruppenTests.MultiSeason_FourChanges_GroupTablesLikeOriginal`: sechs Spiele je Verein, Ordnung nach Punkten, Tordifferenz und erzielten Toren, die ersten beiden qualifiziert. |
| Play-offs | `SeasonFlowTests.Playoffs_ProduceChampionFromTopEight` und `PlayoffSemifinalTests.MultiSeason_FourChanges_PlayoffsPairByTable0x144`: drei bis fünf Spiele je Serie, Halbfinal- und Finalpaarungen samt erstem Heimrecht, Meister im Rückblick. |
| WM | `WorldCupTests.FullTournament_GroupsQuarterFinalsPlacements_AsInOriginal` (Saaten 1–4): je 15 unterschiedliche Gruppenspiele, Viertelfinale A1–B4 bis A4–B1, Sieger- und Verliererzweige, Plätze 1–8 und Titel. Anzeigefehler separat in AW-01. |

**S01 und Schnellrechnung.** `LiveVerschraenktTests`, `LiveVerschraenktPokalTests` und `LiveVerschraenktUiTests`: beide Managerpaarungen im selben Minutenschritt, Verlängerung nur für Gleichstände, Abgleich der gespeicherten Zustände mit/ohne Treiber. Originalprobe `python3 tools/reverse-engineering/live/minutenschleife.py gamedata/em.exe`: alle 18 Ligapaarungen in jeder der Minuten 1–20 in derselben Reihenfolge. `WithoutManagerFastPathTests` und `DebCupFastPathTests`: Anzeigeschalter für Pokale, WM-K.-o. ohne Manager und Play-offs/Aufstieg mit aus- und eingeschalteter Ergebnismeldung. Bei den beiden letzteren mit ausgeschalteter Meldung ein Schnellaufruf und null Minutenschleifen.

**A961.** `SpielwertungVorbereitungTests`: Bei Wertung zählt der zuvor vorbereitete Manager die aufgestellten Spieler im Wettbewerbsfeld. Die Belastung seines Kaders wird auf 50–150 begrenzt. Steht der ausfallende Manager zuerst, bleiben Spiele und Belastung beider Vereine gleich. Der bedingte Originalabzug des Strafenzählers bei Statusbit 0 betrifft in der Liga Kader- und Marktplätze. Das Remake führt die Strafbank nur im laufenden Spiel. Für einen Restzähler nach Spielende gilt die akzeptierte Grenze A964/A980. [Wertung](https://github.com/kaaasi/eishockey-manager-redone/blob/7677ccf6d38efc1a2ecbeca942c7f356db0ec592/src/EishockeyManager.Core/MatchGate.cs#L164)

**F068.** `LiveSeitenUiTests` prüft die aktuelle DEB-Spalte einschließlich Heim-/Gast-Sicht. In der WM-Probe (Aufbau wie AW-01, `ShowWorldCup=true`, `LiveMode=0`) lieferte ein `ILiveMatchDriver` nach `day.Step()` in Minute 60 die Seiten über `LivePageScreens.For/Create`. Alle 30 laufenden Gruppenzeilen und die drei laufenden K.-o.-Zeilen mit übereinstimmender Heim-/Gastpaarung entsprachen dem jeweiligen `LiveMatch.Report`. Originalabgleich: `python3 tools/reverse-engineering/live/drittelseiten.py gamedata/em.exe` ruft für die WM-Gruppe zuerst die Live-Tore und dann beide Gruppenseiten auf. `python3 tools/reverse-engineering/live/pokalseiten.py gamedata/em.exe` zeigt die vorbereiteten WM-K.-o.-Stände 3:1 und 4:1 bei Minute 20 und 60. Der offene Doku-Punkt F068 bleibt bei #1121.

**Erwartet offen.** #1100 (Torhüterprämie FILE84→FILE85), #1120 (vier X-Marker) und #1121 (Funktionskarte/Klassenliste) auf GitHub weiterhin offen. Klasse D mit acht IDs gemäß R28-D3 = B „offen nach v1.0“.

**Akzeptierte [APPROX].** Für diese Läufe gelten die Grenzen des R28-Stands, insbesondere getrennte Schleifen für Europapokalgruppen und Play-offs/Aufstieg (A1010/A1019), Tormeldungen im schnellen Pokalweg (A1023), WM-Mischung beim Start (A822) und ältere importierte WM-Ergebnisse (A603). AW-01 tritt in einer neu gespielten WM auf. [Abweichungsliste R28](https://github.com/kaaasi/eishockey-manager-redone/blob/7677ccf6d38efc1a2ecbeca942c7f356db0ec592/docs/analyse/abweichungen-v1-stand-r28.md)

**Prüfgrenze.** Der Bildvergleich betrifft die Zuordnung von Ländern und Ergebnissen. Eine pixelweise Vermessung sämtlicher Paarungsseiten war nicht Teil dieser Gegenprobe.
