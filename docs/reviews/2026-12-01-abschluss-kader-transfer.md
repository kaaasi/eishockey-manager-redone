# Abschlussprüfung vor v1.0 · Teil 5 von 7 · Kader und Transfer

## 1. Merge-Empfehlung

**Nein für `7677ccf`** (Base `b2705c5`, Stand von `main`). Der automatische Saisonwechsel verjüngt den Poolplatz eines gerade ausgeschiedenen Spielers eine Saison zu früh. Das verfälscht auch den automatischen Vergleich von HOK-Ständen über die Saisonpause. Der Saisonwechsel über das Verhandlungsfenster liefert im selben Fall den erwarteten Zustand.

## 2. Befunde

**P2-1 · Vertragsabbruch ohne Oberfläche zieht die Neuanlage vor.** Bei zwei Managern und Saat 1 läuft der Vertrag eines 42-Jährigen ohne Ruhestandsankündigung aus. In beiden Abläufen geht er gegen Ablöse. Ohne Fenster ersetzt ihn das Remake sofort auf Platz 23 (Alter 24) und trägt ihn in den Ruhestand ein. Nach Abbruch im Fenster steht derselbe Spieler mit Alter 43 auf dem verlorenen Platz. Besitzer bleibt jeweils Manager 0. Der Unterschied entsteht beim sofortigen `CancelRenewal` vor der Prüfung auf verlorene Plätze. Der HOK-Vergleich benutzt genau diesen Weg. [Vertragsablauf](https://github.com/kaaasi/eishockey-manager-redone/blob/7677ccf6d38efc1a2ecbeca942c7f356db0ec592/src/EishockeyManager.Core/Player.Contract.cs#L194) · [Pooldurchlauf](https://github.com/kaaasi/eishockey-manager-redone/blob/7677ccf6d38efc1a2ecbeca942c7f356db0ec592/src/EishockeyManager.Core/Transfer.Pool.cs#L854) · [HOK-Vergleich](https://github.com/kaaasi/eishockey-manager-redone/blob/7677ccf6d38efc1a2ecbeca942c7f356db0ec592/src/EishockeyManager.Tools/HokCompare.cs#L130)

Die em.exe-Gegenprobe unten ergibt für beide Managerzüge Alter 43, Besitzer 0, solange der Spieler auf einem Kaderplatz ohne Ruhestandsbit steht. Die Vertragsverhandlung folgt erst nach diesen Durchläufen. Der Regressionstest zu #1102 deckt einen **schon in der Vorsaison verlorenen** Spieler ab. Ein Test für den Übergang in derselben Saison fehlt in dieser Testklasse. [A945-Test](https://github.com/kaaasi/eishockey-manager-redone/blob/7677ccf6d38efc1a2ecbeca942c7f356db0ec592/tests/EishockeyManager.Core.Tests/Transfer/ReDRestePoolTests.cs#L113)

**Reproduktion ab Repository-Wurzel** mit .NET 10. Das Konsolenprojekt liegt außerhalb des Checkouts.

```bash
probe=$(mktemp -d)
proj="$probe/Probe.csproj"
cat > "$proj" <<XML
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings></PropertyGroup>
  <ItemGroup><ProjectReference Include="$PWD/tests/EishockeyManager.Core.Tests/EishockeyManager.Core.Tests.csproj"/></ItemGroup>
</Project>
XML
cat > "$probe/Program.cs" <<'CS'
using EishockeyManager.Core;
using EishockeyManager.Core.Tests;
foreach (bool fenster in new[]{false,true}) {
    var setup = new GameSetup();
    foreach (var i in new[]{5,6}) setup.Managers.Add(new ManagerSetup{Name=$"M{i}",ClubIndex=i});
    var game=NewGame.Create(TestGames.CreateDatabase(),setup,1);
    foreach(var m in game.Managers) m.Money=10_000_000;
    for(int i=0; game.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver;i++){
        if(i>20000) throw new Exception("Saisonende fehlt");
        if(game.NationalTurn && game.NationalCoach!.Squad.Count==0) game.AutoNominate();
        game.Continue();
    }
    var manager=game.Managers[0];
    var p=game.Clubs[manager.ClubIndex].Players[3];
    var slot=game.TransferMarket.Pool.Single(s=>s.Player==p);
    p.Age=42; p.ContractYears=1; p.Notice=ContractNotice.None;
    if(fenster){
        game.StartNextSeasonWithRenewals();
        foreach(var m in game.Managers) foreach(var q in game.PendingRenewals(m).ToArray()) game.CancelRenewal(m,q);
    }else game.StartNextSeason();
    Console.WriteLine($"Fenster={fenster} Platz={slot.Index} identisch={slot.Player==p} Alter={slot.Player.Age} Ruhestand={game.RetiredPlayers.Contains(p)} Besitzer={slot.Owner}/{slot.Manager}");
}
CS
dotnet run --project "$proj" -c Release
```

Ausgabe: `False / Platz 23 / identisch False / Alter 24 / Ruhestand True` und `True / Platz 23 / identisch True / Alter 43 / Ruhestand False`.

Für die Original-Gegenprobe dieselbe Poolschleife wie A945 mit einem belegten Platz aus Satz 0 ausführen. Die übrigen Bytes des simulierten Kaderplatzes einschließlich Laufzeit und Ruhestandsbit sind 0. Die Variante verändert nur die Eingaben und den Kaderplatz-Hook der Probe.

```bash
d=tools/reverse-engineering/abweichungen
sed -e 's/9: 4/9: 0/' -e 's/45 if i in TEST/43 if i in TEST/' \
    -e 's/cc.arg(1), 4)/cc.arg(1), 0)/' "$d/a945_verlorener_platz.py" > "$probe/orig.py"
PYTHONPATH="$probe:$d" python3 -c 'import orig; print([orig.run_loop(m, True)[1][-1] for m in (0,1)])' gamedata/em.exe
```

Ergebnis je Managerzug `(9, 43, 0)` für Platz, Alter, Besitzer.

## 3. Ausgeführte Prüfungen und akzeptierte Abweichungen

`git rev-parse HEAD` ergab `7677ccf6d38efc1a2ecbeca942c7f356db0ec592`, `git status --porcelain` war vor dem Review leer. SDK 10.0.402. Originaldaten aus dem Referenzrepo, HOK-Dateien für den vollständigen Lauf gegen die Git-Blobs von `7a9dfd37` geprüft. `NuGetAudit=false` galt lokal für den Build mit Paketcache.

| Prüfung | Beobachtung |
|---|---|
| `python3 tools/reverse-engineering/abweichungen/a713_poolgruppen.py gamedata/em.exe` | Grenzen 0–11, 12–23, 24–35, 36–42. Bei Startverein 43–47 enthält die Originalgruppe nach zwei Tauschen Verein 42 anstelle von 30. „VERSCHIEDEN“ im Skript vergleicht das frühere Modell. Am Head folgt Gruppe 3 den Außenplätzen, auch über vier Wechsel mit Vereinen 5 und 45 und Saaten 1, 2, 4. |
| `python3 tools/reverse-engineering/abweichungen/a945_verlorener_platz.py gamedata/em.exe` | Ohne Kaderplatz je 199 Alterswürfe für Manager 0 und 1. Platz 7 und 8 werden mit Alter 18 neu angelegt, Besitzer 0 bzw. 6 bleibt. Mit Platz 9 im Marktsatz nur 198 Würfe, Alter 45 und Besitzer 4 bleiben. Die Gegenproben am Head bestätigen freie, bereits verlorene und auf dem Markt belegte Plätze (#1101 und #1102 geschlossen). |
| `python3 tools/reverse-engineering/abgleich/a411_pool_satz0.py "$EM_SAVEGAMES"/FILE{18,19,54,80}` | In allen vier HOK-Ständen Modus 1, genau 25 Spieler auf 2–3, 22–31, 98–110, Besitzerbyte stets 0. Derselbe Bytevergleich am HOK-Export eines neuen Remake-Spiels mit Originaldatenbank, Verein 2, Saat 1 und ausschließlich Weltkugel ergab dieselben 25 Plätze und Besitzer. |
| Leihe, Markt und Verträge | FILE76 belegt LOTH beim Entleiher mit einem Jahr und 7.622 DM, Pool 100 gehört auch nach HOK-Export Manager 0. Die Rückkehr selbst wurde im Remake bei Ablauf und Restlaufzeit geprüft, dazu vier Wechsel aktiv/passiv. Veraltete, zurückgezogene und wiederholte Marktgebote führen im Transaktionstest zu keiner zweiten Buchung oder Bewegung. FILE44 → FILE46 bestätigt den Verlust KJELLBERGs mit erhaltenem Managerbesitz (R15-E3 = C). |

`EM_SAVEGAMES=<Verzeichnis der Originalstände> tools/pruefen.sh --schnell` am geprüften Head, Release-Build mit Warnungen als Fehler.

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4212 | 0 | 0 |

**Erwartet offen.** #1100, #1120 und #1121 auf GitHub als offen bestätigt. R28-D3 = B gilt für A095, A128, A131, A132, A625, A629, A630 und A706 („offen nach v1.0“).

**Akzeptierte `[APPROX]`.** Für diesen Ausschnitt gelten insbesondere A1041 (Poolgruppen 0–2), A415 (Startkaderwerte), A414/A948 (Freigabe nach Verkauf an Computer), A116 (voller Kader bei Leihrückkehr), A227 (Gehaltsrundung) und A629 (Originalstand nach Leihende fehlt). [Stand Runde 28](../analyse/abweichungen-v1-stand-r28.md)

**Prüfgrenze.** FILE76 belegt die laufende Leihe. Der spätere Rückkehrzustand wurde gegen die Remake-Regeln geprüft. Ein durchgehender DOSBox-Vorher/Nachher-Vergleich dieser Managerleihe liegt weiterhin offen.
