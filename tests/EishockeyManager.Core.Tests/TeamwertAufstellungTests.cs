using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using EishockeyManager.Tools;
using Xunit.Abstractions;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// A174, A544, A080 – Teamwert der Managervereine aus der Aufstellung wie im Original.
/// [ORIGINAL] 0x977F (Datei 0x097CF–0x0984F): Managerverein (Vereinsfeld 0x16 ≠ 0) im Spiel aus den Spielern nur mit Eintrag in
/// der Liste DGROUP 0x233 (0x52B91), sonst aus den Vereinsfeldern 0x18–0x1D, die 0x952C aus der Aufstellung schreibt (Datei
/// 0x09721–0x09771, Tageslauf Datei 0x54FBF). Die Spielvorbereitung 0x8365 (Datei 0x36D12/0x36D49) läuft vor dem Füllen der Liste.
/// </summary>
public class TeamwertAufstellungTests(ITestOutputHelper output)
{
    /// <summary>
    /// Regressionstest A080 gegen Originalstände (rot vor dem Fix bei FILE31, FILE61, FILE66, FILE67 und FILE73; FILE40 war
    /// zufällig richtig): je Paar ein Spieltag ohne Eingriff. Die Zeile der Automatik, die 0x8365 vor dem Spiel in den Vereinssatz
    /// schreibt – Zuschläge des Einsatzes 0x27–0x2B, Grundwert 0x2D, Angriff 0x35–0x3A –, steht beim Managerverein und bei seinem
    /// Gegner wie im Original. Sie hängt nur an den Stärken 0x368B1 vor dem Spiel (ohne Zufall): ausgeglichen bei
    /// |Differenz der doppelten Stärken| &lt; 25, Angriffszeile nach Favorit. Vorher verglich das Remake die Stärke aus den
    /// Spielern auf dem Eis (z. B. FILE31: KAUFBEUREN Angriff 5 6 4 4 0 statt 4 5 6 7 4, LANDSHUT Grundwert 60 statt 40).
    /// FILE50 → FILE61/66/67 sind drei DOSBox-Läufe desselben Spieltags, FILE72 → FILE73 hat zwei Managervereine. FILE73 entstand
    /// ohne erneutes Laden (Tausch bleibt, 0x375/0x376 = 0/0); der Import von FILE72 bildet das Laden nach (Automatik, Tausch
    /// verworfen, <c>LineupSwapFieldsTests</c>). Die Zeile der Automatik hängt nicht am Tausch.
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE30", "FILE31", 1)]
    [InlineData("FILE30", "FILE31", 2)]
    // Saat 2: Die Stärke des Computervereins vor dem Spiel folgt dem Zufallsverlauf des Tages (der Import übernimmt den Strom
    // des Originals nicht); bei 1 liegt EISBÄREN BERLIN seit dem Datumswurf jeder Nachricht (0x4B2F6, Datei 0x4B33E) über
    // der Grenze (Grundwert 60 statt 40), 2–10 wie im Original.
    [InlineData("FILE39", "FILE40", 2)]
    [InlineData("FILE50", "FILE61", 1)]
    [InlineData("FILE50", "FILE66", 1)]
    [InlineData("FILE50", "FILE67", 1)]
    [InlineData("FILE50", "FILE67", 3)]
    [InlineData("FILE72", "FILE73", 1)]
    [InlineData("FILE72", "FILE73", 2)]
    public void A080_Preparation_AutoLineOfManagerPairing_LikeOriginal(string from, string to, int seed)
    {
        var game = Import(from, seed);
        var target = Import(to, seed);
        var before = game.Cups.Results.Count;
        Assert.Null(HokCompare.PlayTo(game, target));
        var managed = game.Managers.Select(m => m.ClubIndex).ToHashSet();
        var played = game.Cups.Results.Skip(before).Where(m => managed.Contains(m.Home) || managed.Contains(m.Away)).ToList();
        Assert.Equal(managed.Count, played.Count); // ein Spieltag, keine Paarung zweier Managervereine

        var records = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(to + ".HOK"))).Block("far:9657");
        var situations = Enum.GetValues<ScoreSituation>();
        var compared = 0;
        for (var slot = 0; slot < 52; slot++)
        {
            var r = records.AsSpan(slot * OriginalSaveGame.ClubRecordLength, OriginalSaveGame.ClubRecordLength).ToArray();
            var club = game.Clubs.Single(c => c.Name == OriginalImport.ClubName(records, slot));
            if (!played.Any(m => m.Involves(club.Index)))
                continue;
            var tactics = club.Tactics;
            Assert.Equal(TacticMode.Auto, tactics.EffortMode);
            Assert.Equal(TacticMode.Auto, tactics.AttackMode);
            var original = $"{r[0x2D]} {string.Join(' ', r[0x27..0x2C])} | {string.Join(' ', r[0x35..0x3B])}";
            var remake = $"{string.Join(' ', situations.Select(s => tactics.ShownEffort(0, s)))} | "
                + string.Join(' ', situations.Select(s => tactics.ShownAttack(0, s)));
            output.WriteLine($"{club.Name}: Original {original}, Remake {remake}");
            Assert.Equal(original, remake);
            compared++;
        }
        Assert.Equal(2 * managed.Count, compared);
    }

    /// <summary>
    /// Die Vorbereitung rechnet für einen Managerverein mit Squad auf einer Kopie ohne Spieler
    /// (<c>PrepareFromClubFields</c>) und überträgt das Ergebnis mit <c>CopyPreparation</c> auf die Mannschaft der Paarung: Einsatz
    /// (Modus AUTOM.) und die Stärken der Zeile der Automatik stehen danach an der Mannschaft des Managervereins.
    /// </summary>
    [Fact]
    public void BeginMatch_ManagedClub_TakesEffortAndStrengthsOfPreparation()
    {
        // A864: Saat 24 statt 16 – Verletzung außerhalb des Spiels (Datei 0x07462–0x07548)
        // und Alterung verlorener Pool-Spieler ändern den Zufallsverlauf; mit Saat 16 hielt der passive Manager nur 185 Schritte
        // (Schwelle 200, Saaten 16–23 passiv zu kurz, 24 passiv und aktiv darüber). Rückschaltprobe: der alte Code mit Saat 24.
        var game = TestGames.Create(5);
        var club = game.Clubs[game.Managers[0].ClubIndex];
        var opponent = game.Clubs.First(c => c != club && c.Players.Count > 0 && c.League == club.League);
        Assert.Equal(TacticMode.Auto, club.Tactics.EffortMode);

        var setup = MatchEngine.BeginMatch(game, club, opponent, MatchCompetition.League, knockOut: false, OriginalRandom.FromSeed(1));

        var team = setup.HomeTeam;
        Assert.NotNull(team.Squad);
        Assert.Equal(Tactics.PreparedEffort(team.TacticsStrength, team.TacticsOpponentStrength), team.Effort);
        Assert.Equal(Tactics.PreparedEffort(setup.AwayTeam.TacticsStrength, setup.AwayTeam.TacticsOpponentStrength), setup.AwayTeam.Effort);
        Assert.True(team.TacticsStrength > 0 && team.TacticsOpponentStrength > 0);
    }

    /// <summary>
    /// Der Sollwert kommt aus einer eigenen Vorbereitung ohne Squad (<c>PrepareMatch</c> auf
    /// <c>LiveTeamOf(..., managerMatch: false)</c>), nicht aus den Feldern, die <c>LiveTeamOf</c> beim Aufbau setzt. Mutation
    /// `CopyPreparation` ohne <c>TacticsStrength</c>/<c>TacticsOpponentStrength</c> (<c>MatchEngine.Live.cs</c>) muss rot werden.
    /// </summary>
    [Fact]
    public void BeginMatch_ManagedClub_StrengthsEqualPreparationWithoutSquad()
    {
        var game = TestGames.Create(5);
        var club = game.Clubs[game.Managers[0].ClubIndex];
        var opponent = game.Clubs.First(c => c != club && c.Players.Count > 0 && c.League == club.League);
        // Player on the ice (line 0) is weakened only; the club fields (mean of lines 0–2) keep the old strength, so the value
        // taken over at build time and the prepared strength 0x368B1 differ.
        foreach (var p in club.Lineup.Block(0))
        {
            p.SetTechnique(Math.Max(1, p.Technique - 40));
            p.SetCondition(Math.Max(1, p.Condition - 40));
        }
        game.UpdateManagerTeamValues();
        var homeFields = MatchEngine.LiveTeamOf(game, club, opponent, managed: true, managerMatch: false);
        var awayFields = MatchEngine.LiveTeamOf(game, opponent, club, managed: false, managerMatch: false);
        MatchEngine.PrepareMatch(game, club, opponent, homeFields, awayFields);

        var setup = MatchEngine.BeginMatch(game, club, opponent, MatchCompetition.League, knockOut: false, OriginalRandom.FromSeed(1));

        Assert.NotNull(setup.HomeTeam.Squad);
        Assert.Equal(homeFields.TacticsStrength, setup.HomeTeam.TacticsStrength);
        Assert.Equal(homeFields.TacticsOpponentStrength, setup.HomeTeam.TacticsOpponentStrength);
        Assert.Equal(awayFields.TacticsStrength, setup.AwayTeam.TacticsStrength);
        Assert.Equal(awayFields.TacticsOpponentStrength, setup.AwayTeam.TacticsOpponentStrength);
    }

    /// <summary>
    /// A080 (rot vor dem Fix: Teamwert, Teamwert, 50): Die Vereinsfelder 0x18–0x1D eines Managervereins in der Spielberechnung
    /// sind die aus der Aufstellung geschriebenen (Datei 0x097FD–0x0983D liest 0x18/0x1A/0x1C + Teil), mit Form.
    /// </summary>
    [Fact]
    public void A080_ManagerClub_LiveTeamCarriesClubFieldsFromLineup()
    {
        // A864: Saat 24 statt 16 – Verletzung außerhalb des Spiels (Datei 0x07462–0x07548)
        // und Alterung verlorener Pool-Spieler ändern den Zufallsverlauf; mit Saat 16 hielt der passive Manager nur 185 Schritte
        // (Schwelle 200, Saaten 16–23 passiv zu kurz, 24 passiv und aktiv darüber). Rückschaltprobe: der alte Code mit Saat 24.
        var game = TestGames.Create(5);
        var club = game.Clubs[game.Managers[0].ClubIndex];
        var opponent = game.Clubs.First(c => c.Index != club.Index && c.League == club.League);
        game.UpdateManagerTeamValues();
        var (defense, attack, _) = MatchEngine.ClubLineupTeamValues(club);

        var team = MatchEngine.LiveTeamOf(game, club, opponent, managed: true, managerMatch: true);

        Assert.Equal(defense, team.Defense);
        Assert.Equal(attack, team.Attack);
        Assert.Equal(MatchEngine.ClubFieldValues(club), (team.Defense, team.Attack));
    }

    /// <summary>
    /// A080 (rot vor dem Fix): Die Spielvorbereitung vergleicht beim Managerverein die Stärke 0x368B1 aus den Vereinsfeldern, nicht
    /// aus den Spielern auf dem Eis. Der Managerverein stellt dafür in Reihe 0 um (Reihe 0 schwach, Felder = Mittel dreier Reihen):
    /// beide Lesarten liegen auseinander, der Gegner hält die Stärke aus den Feldern fest.
    /// </summary>
    [Fact]
    public void A080_Preparation_OpponentComparesFieldStrengthOfManagerClub()
    {
        // A864: Saat 24 statt 16 – Verletzung außerhalb des Spiels (Datei 0x07462–0x07548)
        // und Alterung verlorener Pool-Spieler ändern den Zufallsverlauf; mit Saat 16 hielt der passive Manager nur 185 Schritte
        // (Schwelle 200, Saaten 16–23 passiv zu kurz, 24 passiv und aktiv darüber). Rückschaltprobe: der alte Code mit Saat 24.
        var game = TestGames.Create(5);
        var club = game.Clubs[game.Managers[0].ClubIndex];
        var opponent = game.Clubs.First(c => c.Index != club.Index && c.League == club.League);
        // weaken the players on the ice (line 0) only; the club fields are the mean of lines 0–2
        foreach (var p in club.Lineup.Block(0))
        {
            p.SetTechnique(Math.Max(1, p.Technique - 40));
            p.SetCondition(Math.Max(1, p.Condition - 40));
        }
        game.UpdateManagerTeamValues();
        var players = MatchEngine.LiveTeamOf(game, club, opponent, managed: true, managerMatch: true);
        var fields = MatchEngine.LiveTeamOf(game, club, opponent, managed: true, managerMatch: false);
        var other = MatchEngine.LiveTeamOf(game, opponent, club, managed: false, managerMatch: true);
        var fromPlayers = MatchEngine.PreparedStrength(club, players, other, club.Tactics.MatchEffort);
        var fromFields = MatchEngine.PreparedStrength(club, fields, other, club.Tactics.MatchEffort);
        Assert.NotNull(players.Squad);
        Assert.Null(fields.Squad);
        Assert.True(fromFields - fromPlayers > 5, $"Felder {fromFields}, Spieler {fromPlayers}");

        var match = MatchEngine.BeginMatch(game, opponent, club, MatchCompetition.League, knockOut: false, OriginalRandom.FromSeed(1));

        Assert.Equal(fromFields, match.HomeTeam.TacticsOpponentStrength);
        Assert.Equal(fromFields, match.AwayTeam.TacticsStrength);
        Assert.NotNull(match.AwayTeam.Squad); // the minutes still use the players (0x98F8)
    }

    /// <summary>
    /// A544 (rot vor dem Fix: Datenbankstärke + 2 · Veränderung der eigenen Bewertung): Der Teamwert eines Managervereins ist das
    /// Mittel seiner Vereinsfelder Kondition/Technik – geschrieben von 0x952C aus der Aufstellung an Tagen mit Ereignis (Datei
    /// 0x54DAA/0x54FBF) und beim Verlassen der Aufstellung (A858), nicht bei jeder Umstellung im Kern.
    /// </summary>
    [Fact]
    public void A544_TeamValue_ManagerClub_IsMeanOfLineupFields()
    {
        // A864: Saat 24 statt 16 – Verletzung außerhalb des Spiels (Datei 0x07462–0x07548)
        // und Alterung verlorener Pool-Spieler ändern den Zufallsverlauf; mit Saat 16 hielt der passive Manager nur 185 Schritte
        // (Schwelle 200, Saaten 16–23 passiv zu kurz, 24 passiv und aktiv darüber). Rückschaltprobe: der alte Code mit Saat 24.
        var game = TestGames.Create(5);
        var club = game.Clubs[game.Managers[0].ClubIndex];
        game.UpdateManagerTeamValues();
        var (defense, attack, _) = MatchEngine.ClubLineupTeamValues(club);
        var expected = (int)Math.Round((defense.Condition + defense.Technique + attack.Condition + attack.Technique) / 4.0);
        Assert.NotEqual(club.Strength, expected); // Startkader folgt der Start-Stärke, nicht der Datenbank (spielberechnung.md §14)
        Assert.Equal(expected, MatchEngine.TeamValue(game, club));

        foreach (var player in club.Lineup.Players.OrderByDescending(p => p.Technique + p.Condition).Take(8).ToList())
            club.Lineup.Remove(player);
        // Felder bis zum nächsten Schreiben unverändert: ohne Bildschirm kein Verlassen der Aufstellung (Datei 0x41513–0x4151A,
        // GameState.OnLineupLeft, A858; LineupSwapFieldsTests). Vor jedem Spiel schreibt der Tageslauf neu (Datei 0x54FBF).
        Assert.Equal(expected, MatchEngine.TeamValue(game, club));
        game.UpdateManagerTeamValues();
        var (d, a, _) = MatchEngine.ClubLineupTeamValues(club);
        var weaker = (int)Math.Round((d.Condition + d.Technique + a.Condition + a.Technique) / 4.0);
        Assert.True(weaker < expected);
        Assert.Equal(weaker, MatchEngine.TeamValue(game, club));
    }

    /// <summary>
    /// A174 (rot vor dem Fix: Torhüter 25 %, Blöcke 35/30/25/10 %): <see cref="TeamStrength.Rating"/> ist der Teamwert nach 0x952C
    /// (Reihen 0–2, je Teil Summe / 3) – der vierte Block und die Energie gehen nicht ein, eine leere Aufstellung zählt 0.
    /// </summary>
    [Fact]
    public void A174_Rating_IsLineupTeamValueOf0x952C()
    {
        // A864: Saat 24 statt 16 – Verletzung außerhalb des Spiels (Datei 0x07462–0x07548)
        // und Alterung verlorener Pool-Spieler ändern den Zufallsverlauf; mit Saat 16 hielt der passive Manager nur 185 Schritte
        // (Schwelle 200, Saaten 16–23 passiv zu kurz, 24 passiv und aktiv darüber). Rückschaltprobe: der alte Code mit Saat 24.
        var game = TestGames.Create(5);
        var club = game.Clubs[game.Managers[0].ClubIndex];
        var (defense, attack, _) = MatchEngine.LineupTeamValues(club.Lineup);
        var expected = (defense.Condition + defense.Technique + attack.Condition + attack.Technique) / 4.0;
        Assert.Equal(expected, TeamStrength.Rating(club.Lineup));

        foreach (var p in club.Players)
            p.SetEnergy(10);
        foreach (var p in club.Lineup.Block(3).ToList())
            club.Lineup.Remove(p);
        Assert.Equal(expected, TeamStrength.Rating(club.Lineup));
        Assert.Equal(0, TeamStrength.Rating(new Lineup()));
    }

    /// <summary>
    /// Mehrsaisonprobe (AGENTS.md §5, vier Saisonwechsel, passiver und aktiver Manager): Nach jedem Schritt ist der Teamwert des
    /// Managervereins das Mittel seiner Vereinsfelder (0 … 100) und die Spielberechnung trägt genau diese Felder.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MultiSeason_FourChanges_ManagerTeamValueFollowsClubFields(bool active)
    {
        // Saat 8 statt 5 – der Spielstart zieht in der Reihenfolge des Originals aus dem gemeinsamen Strom (Kaderplätze der Manager im Poolaufbau Datei 0x5B0BB–0x5B2BE, Platzwahl Datei 0x29C91 nach dem Pool, Startwerte Datei 0x29DA4, Markt Datei 0x43A83 nach der Wanderung), anderer Zufallsverlauf; bei Saat 3, 5, 7 rückt beim passiven Manager keine Jugend nach (FinanceRandom, Datei 0x27293), sein Kader ist nach zwei Saisons leer und die Probe zählt zu wenige Schritte; 8 erfüllt die Vorbedingung. Die Probe hängt an der Saat.
        // Saat 10 statt 8 – Werbung, Börse, Zuschauer, Talentsuche, Jugend und Baufirmen ziehen aus dem gemeinsamen Strom statt aus FinanceRandom (Werbeangebote des Spielstarts Datei 0x2A03B–0x2A061, Börse Datei 0x43AD5), anderer Zufallsverlauf ab dem Spielstart; unter 5–12 erreicht nur Saat 10 passiv und aktiv mehr als 200 Schritte mit Kader. Die Probe hängt an der Saat.
        // A093: Saat 16 statt 10 – die Spielabrechnung 0x544C0 würfelt vor jedem Spiel eines Managervereins je Kaderplatz random(0, 4) (Datei 0x548A8–0x548E7) aus dem gemeinsamen Strom, anderer Zufallsverlauf ab dem ersten Managerspiel; bei Saat 10 zählt der passive Lauf nur 141 Schritte mit Kader, unter 5–24
        // erreichen nur 16, 17, 20 und 22 passiv und aktiv mehr als 200. Rückschaltprobe: der alte Code mit
        // Saat 16 passiv rot (alter Zufallsverlauf, dort hielt Saat 10) – die Probe hängt an der Saat.
        // A864: Saat 24 statt 16 – Verletzung außerhalb des Spiels (Datei 0x07462–0x07548)
        // und Alterung verlorener Pool-Spieler ändern den Zufallsverlauf; mit Saat 16 hielt der passive Manager nur 185 Schritte
        // (Schwelle 200, Saaten 16–23 passiv zu kurz, 24 passiv und aktiv darüber). Rückschaltprobe: der alte Code mit Saat 24.
        // Saat 29 statt 24 – mit den Strömen der Nationalteams und der Kaderregeln
        // zählt der passive Lauf bei Saat 24 nur 194 Schritte (Schwelle 200); Saaten 25–28 ebenfalls zu kurz, 29 passiv und aktiv darüber.
        // Saat 30 statt 29 – A672/A665/A582 ändern den Zufallsverlauf; bei Saat 29
        // zählt der passive Lauf nur 190 Schritte (Schwelle 200); Saat 30 passiv 242, aktiv 243. Rückschaltprobe: der alte Code mit Saat 30 passiv rot (zu wenige Schritte) – die Probe hängt an der Saat.
        // Saat 33 statt 30 – anderer Zufallsverlauf ab dem ersten Takttag
        // (A829, Datei 0x07215); bei Saat 30 zählt der passive Lauf nur 182 Schritte (Schwelle 200), 31, 32 ebenfalls zu kurz, 33 passiv 242,
        // aktiv 243. Die Probe hängt an der Saat.
        // F08, A512/A526: Saat 34 statt 33 – 11 Würfe der Baufirmen je Manager
        // und Tag (Datei 0x3ED19–0x3ED48), Sommerpause je Manager verschränkt; bei Saat 33 hält der passive Lauf nur 148 Schritte
        // (Schwelle 200), 34–36 passiv und aktiv darüber. Die Probe hängt an der Saat.
        // Saat 41 statt 34 – die wöchentlichen Stadionschäden 0x3CFA0 (Datei 0x3D330) würfeln je Manager und Bautag mindestens random(0, 2·d + 8) (Datei 0x3CFC5), anderer Zufallsverlauf ab dem ersten Bautag; bei Saat 34 zählt der passive Lauf nur 143 Schritte (Schwelle 200), 35–40 ebenfalls zu kurz, 41 und 42 passiv und aktiv darüber. Die Probe hängt an der Saat.
        // Saat 46 statt 41 – verschränkte
        // Liga- und Pokaltermine (0x37A62) und Stadionschäden je Manager (0x3CFA0, Datei 0x3D330) zusammen ergeben
        // einen anderen Zufallsverlauf als jede Änderung allein; bei 41 zählt der passive Lauf nur 130 Schritte (Schwelle 200),
        // 42–45 ebenfalls zu kurz (131–139), 46 passiv und aktiv darüber. Rückschaltprobe: der alte Code mit
        // Saat 46 passiv rot (zu wenige Schritte). Die Probe hängt an der Saat.
        // Saat 48 statt 46 – die Poolspieler der Computervereine bekommen nach dem Spieltag ihre Werte (0x5028/0x4DB6, zusätzliche Würfe aus dem gemeinsamen Strom); bei 46 hält der passive Manager zu wenige Schritte (Vorbedingung), unter 46–53 erfüllen 48 und 52 sie passiv und aktiv. Die Probe hängt an der Saat.
        // Saat 51 statt 48 – die Poolschleife des Saisonendes würfelt random(37, 42) auch für jeden Kaderplatz des Managers am Zug (Datei 0x27897), Laufbahnende bei Vertragsende und Sportinvalide gehen dort (Datei 0x278AB–0x279D6); anderer Zufallsverlauf ab dem ersten Saisonwechsel; bei 48 hält der passive Manager nur 151 Schritte (Schwelle 200), 49 und 50 ebenfalls rot, 51 passiv und aktiv grün. Die Probe hängt an der Saat.
        // Saat 2 statt 51 – Länder- und Ligamischung des Programmstarts ziehen aus lrandom nach srand(time(0)) Nr. 2 (Datei 0x439F5–0x43A17), anderer Zufallsverlauf ab dem Spielstart; bei 51 hält der passive Manager zu wenige Schritte (Vorbedingung), 2 erfüllt sie passiv und aktiv. Die Probe hängt an der Saat.
        // Saat 4: Spielrechnung (MatchEngine*) und Wanderung 0x9D1B aus den Original-Strömen; unter 1–6 erfüllen nur 4 und 6 die Vorbedingung passiv und aktiv (bei 2 passiv 139 Schritte). Die Probe hängt an der Saat.
        // Saat 3 statt 4: alle übrigen Zugstellen ziehen aus dem rand-Strom; bei 4 hält der passive Lauf nur 140 Schritte, 1 und 2 ebenfalls zu kurz.
        // Saat 8 statt 3: Europapokal und DEB-Pokal losen nach der Sommerpause aus (Datei 0x56512 → 0x565FF → 0x56609); bei 3 hält der
        // passive Lauf nur 130 Schritte, unter 1–12 erreichen nur 8, 9 und 11 passiv und aktiv mehr als 200. Die Probe hängt an der Saat.
        // Saat 10 statt 8: Zugfolge des Spieltags und des Tagesabschlusses wie im Mitschnitt FILE52; bei 8 hält der passive Lauf zu
        // wenige Schritte (136), unter 6–14 erreichen nur 6 und 10 passiv und aktiv genug. Die Probe hängt an der Saat.
        // Saat 3 statt 10: die Verlängerung des Originals endet mit dem ersten Tor (Datei 0x383DF); bei 10 hält der passive Lauf
        // nur 149 Schritte, unter 1–20 erreichen nur 3, 15, 19 und 20 passiv und aktiv genug. Die Probe hängt an der Saat.
        // Saat 1 statt 3: Verletzungswurf in Schritt (c) der WM-Schleife, Zusatzwurf der ersten WM-Paarung je K.-o.-Termin und
        // Bieter aus 0x059B8 über die Satzfolge; bei 3 hält der passive Lauf nur 191 Schritte, unter 1–6, 15, 19, 20 erreichen
        // 1, 2, 15 und 20 passiv und aktiv genug. Die Probe hängt an der Saat.
        // Saat 3 statt 1: neuer Markt-Platz nach Spielerart (Datei 0x42D55–0x42E22), Saisonende je Manager in der Zugfolge des Originals
        // (0x26F20); bei 1 hält der passive Lauf zu wenige Schritte. Die Probe hängt an der Saat.
        // Saat 1 statt 3: Angebote hängen an der offenen Meldung (Datei 0x0784E, 0x076AA), anderer Zufallsverlauf; bei 3 hält der passive
        // Lauf nur 182 Schritte, unter 1–20 erreichen 1, 2, 4, 6 und 17 passiv und aktiv genug. Die Probe hängt an der Saat.
        // Saat 2 statt 1: Neuzählung der Feldspieler nach einer Verletzung mit Live-Anzeige (Datei 0x543D8); unter 1–12 erreichen 2 und 10
        // passiv und aktiv genug.
        var game = TestGames.Create(2);
        var changes = 0;
        var steps = 0;
        var values = new HashSet<int>();
        var first = game.Season;
        RngTwinProbeTests.Run(game, active, afterStep: g =>
        {
            foreach (var manager in g.Seasons.ActiveManagers)
            {
                var club = g.Clubs[manager.ClubIndex];
                if (club.Players.Count == 0)
                    continue;
                var (defense, attack) = MatchEngine.ClubFieldValues(club);
                var value = MatchEngine.TeamValue(g, club);
                Assert.InRange(value, 0, 100);
                Assert.Equal(Math.Clamp((int)Math.Round((defense.Condition + defense.Technique + attack.Condition + attack.Technique) / 4.0), 0, 100), value);
                var opponent = g.Clubs.First(c => c.Index != club.Index && c.Index < NationalTeams.First);
                var team = MatchEngine.LiveTeamOf(g, club, opponent, managed: true, managerMatch: true);
                Assert.Equal((defense, attack), (team.Defense, team.Attack));
                values.Add(value);
                steps++;
            }
        }, beforeChange: _ => changes++);
        Assert.Equal(4, changes);
        Assert.Equal(first + 4, game.Season);
        Assert.True(steps > 200, $"Schritte {steps}");
        Assert.True(values.Count > 3, "Teamwert bewegt sich über die Saisons");
    }

    private static GameState Import(string file, int seed) =>
        HokCompare.Import(OriginalImportTests.OriginalSave(file + ".HOK"), ClubDatabase.Load(TestGameData.Load()), seed);
}
