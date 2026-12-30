using EishockeyManager.Core;
using EishockeyManager.Formats;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Sechster Feldspielerplatz (A875, Rest A490): sechster Feldspielerplatz in der Nationalaufstellung
/// (Satz 5, gleicher Bildschirm 0x40364 wie beim Verein: Datei 0x40EC4–0x40EFF, 0x413C9–0x414B4) und Mehrsaisonprobe des Vereins.
/// Synthetisch, ohne Originaldaten.
/// </summary>
public class SixthSkaterNationalTests
{
    /// <summary>Bundestrainer ernannt, Kader nominiert, „A“ aufgestellt, dann den Torhüter heraus.</summary>
    private static (GameState Game, NationalCoach Coach) CoachWithoutGoalie(int seed = 5)
    {
        var game = GameModeTests.Create(seed, flag: false, globe: true, 5);
        game.Continue();
        game.National.AutoNominate();
        var coach = Assert.IsType<NationalCoach>(game.National.NationalCoach);
        coach.AutoFormation();
        coach.ClearSlot(LineupSlot.Goalkeeper);
        return (game, coach);
    }

    private static Player Free(NationalCoach coach, PlayerRole role) =>
        coach.Squad.Select(m => m.Player).First(p => p.Role == role && p.Available && !coach.Formation.Contains(p));

    /// <summary>
    /// A875: Reihe 1 voll (3 + 2), kein Torhüter: ein weiterer Verteidiger kommt auf den sechsten Feldspielerplatz, eingesetzt; er zählt
    /// in der Aufstellung des Spiels (Länderspiele), nicht in den Reihenwerten der Anzeige. Vorher: „Kein / Platz mehr !“.
    /// </summary>
    [Fact]
    public void NationalClick_Line1FullWithoutGoalie_OpensSixthSkaterSlot()
    {
        // Saat 2 statt 5 – Verletzungswurf in Schritt (c) der WM-Schleife (Ereignisbyte des WM-Tags), anderer Verlauf; bei 5 ist
        // der Kader danach voll („Kader voll“ statt „Kein Platz mehr“). Die Probe hängt an der Saat.
        // Saat 1: „auto“ wählt den WM-Kader nach den Poolwerten (Datei 0x3CC01); unter 1–7 (ohne 5) erfüllen 1, 3, 6 und 7 die
        // Vorbedingung.
        var (_, coach) = CoachWithoutGoalie(1);
        var values = Enumerable.Range(0, NationalCoach.Lines).Select(l => coach.Lineup().LineValue(l, attack: false)).ToList();
        int? line = 0;
        var sixth = Free(coach, PlayerRole.Defender);

        Assert.Equal(LineupResult.Assigned, coach.ClickPlayer(sixth, ref line, right: false));

        Assert.Same(sixth, coach.Formation.SixthSkater);
        Assert.True(coach.IsDressed(sixth));
        Assert.Contains(sixth, coach.Lineup().Players);
        Assert.Equal(values, Enumerable.Range(0, NationalCoach.Lines).Select(l => coach.Lineup().LineValue(l, attack: false)));
        Assert.Equal(LineupResult.NoRoom, coach.ClickPlayer(Free(coach, PlayerRole.Forward), ref line, right: false));
    }

    /// <summary>A875: „Schon 6 Feldspieler / auf dem Eis !“ für einen Torhüter in der Torhüterreihe, außerhalb und im Spiel.</summary>
    [Fact]
    public void NationalClick_GoalieWhileSixthOpen_SixSkatersMessage()
    {
        var (_, coach) = CoachWithoutGoalie(1); // Saat 1: Kader ohne volle Reihen (bei 5 „Kader voll“); die Probe hängt an der Saat
        int? line = 0;
        Assert.Equal(LineupResult.Assigned, coach.ClickPlayer(Free(coach, PlayerRole.Defender), ref line, right: false));
        var goalie = Free(coach, PlayerRole.Goalkeeper);

        line = NationalCoach.GoalkeeperLine;
        Assert.Equal(LineupResult.SixSkaters, coach.ClickPlayer(goalie, ref line, right: false));
        Assert.Equal(LineupResult.SixSkaters, coach.ClickPlayerInMatch(goalie, ref line, right: false));
        Assert.Null(coach.Formation[LineupSlot.Goalkeeper]);
    }

    /// <summary>
    /// A875: Im Länderspiel öffnet der Eingriff den Platz ebenso (Kennwert nur an 0x41533, Datei 0x413E8); nach der Übernahme zählt 0x38A36
    /// sechs Feldspieler ohne Torhüter (0xCC37 = 3/3, Vereinsfeld 0x32 = 6, 0x2C Bit 3), der Spieler steht auf +0x15 = 1.
    /// </summary>
    [Fact]
    public void NationalInMatch_OpensSixthSkater_RecountsSix()
    {
        var (game, coach) = CoachWithoutGoalie();
        var forward = Free(coach, PlayerRole.Forward);
        if (!coach.IsDressed(forward))
            Assert.Equal(LineupResult.Dressed, coach.Dress(forward)); // [ORIGINAL] Datei 0x41287: im Spiel nur Eingesetzte
        var squad = MatchEngine.NationalSquad(game, coach);
        var team = new LiveTeam { Managed = true, Squad = squad, InjuryManager = NationalCoach.ManagerRecord };
        int? line = 0;

        Assert.Equal(LineupResult.Assigned, coach.ClickPlayerInMatch(forward, ref line, right: false));
        MatchEngine.ApplyNationalLineup(team, coach);

        Assert.Same(forward, coach.Formation.SixthSkater);
        Assert.Equal(1, squad.Players.Single(p => ReferenceEquals(p.Player, forward)).Position);
        Assert.Equal([3, 3], squad.SkatersPerPart);
        Assert.Equal(6, team.Box.Skaters);
        Assert.True(team.GoaliePulled);
        Assert.Equal(1, MatchEngine.NationalSquad(game, coach).Players.Single(p => ReferenceEquals(p.Player, forward)).Position);
    }

    /// <summary>
    /// Mehrsaisonprobe (AGENTS.md §5): vier Saisonwechsel mit einem Managerverein ohne Torhüter und sechstem Feldspieler, passiv (einmal
    /// vor Saison 1 aufgestellt) und aktiv (vor jedem Schritt wieder geöffnet, soweit möglich); Kader voll gehalten (<c>KeepSquad</c> mit
    /// Verlängerung). Nach jedem Schritt: Der sechste Platz ist nur ohne Torhüter belegt, steht auf +0x15 = 1, sein Spieler auf keinem zweiten Platz; Sichern und Laden halten ihn. Aktiv spielt der
    /// Verein in jeder Saison mit herausgenommenem Torhüter (Vereinsfeld 0x2C Bit 3 am Spielende, A838).
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MultiSeason_SixthSkaterLineupStaysConsistent(bool active)
    {
        // Die Probe hängt an der Saat (Saat 10): Pokal-, Play-off- und WM-Termine rechnen je Minute alle Paarungen
        // (0x37A62 Datei 0x380D0–0x3853E, MatchEngine.PlayDate), Liga- und Pokaltermine laufen verschränkt (0x37A62) mit
        // Stadionschäden je Manager (0x3CFA0, Datei 0x3D330), die Poolspieler der Computervereine bekommen nach dem Spieltag
        // ihre Werte (0x5028/0x4DB6), und die Poolschleife des Saisonendes würfelt random(37, 42) auch für jeden Kaderplatz des
        // Managers am Zug (Datei 0x27897; Laufbahnende bei Vertragsende und Sportinvalide Datei 0x278AB–0x279D6). Die Vorbedingung
        // verlangt, dass der aktive Verein in Saison 4 nie ohne Torhüter spielt; Saat 9 erfüllt sie nicht, Saat 10 erfüllt sie
        // passiv und aktiv.
        // Saat 3 statt 10 – Länder- und Ligamischung des Programmstarts ziehen aus lrandom nach srand(time(0)) Nr. 2 (Datei 0x439F5–0x43A17), anderer Zufallsverlauf ab dem Spielstart; bei 10 spielt der aktive Verein in Saison 4 nie ohne Torhüter; 3 erfüllt die Vorbedingung passiv und aktiv. Die Probe hängt an der Saat.
        // Saat 2 statt 3 – jede Nachricht zieht beim Anlegen random(0, 3) für ihr Datum (0x4B2F6, Datei 0x4B33E), anderer
        // Zufallsverlauf ab der ersten Nachricht; bei 3 spielt der aktive Verein in Saison 4 nie ohne Torhüter. Unter 1–16 erfüllen
        // 2, 4, 6, 7, 10–12 und 16 die Vorbedingung passiv und aktiv. Die Probe hängt an der Saat.
        // Saat 6 statt 2 – Länder- und Ligamischung am Saisonwechsel ziehen aus lrandom (Datei 0x35EDD), anderer rand-Verlauf ab dem ersten Saisonwechsel; bei 2 spielt der aktive Verein in Saison 3 nie ohne Torhüter. Unter 1–16 erfüllen 6, 11, 15
        // und 16 die Vorbedingung passiv und aktiv. Die Probe hängt an der Saat.
        // Saat 2 statt 6 – Bestenliste beim Saisonwechsel: je Manager am Zug Werbebewertung und Spielerwerte aller Manager aus dem rand-Strom (Datei 0x56647 → 0x5D90D → 0x5D04F), anderer Zufallsverlauf ab dem ersten
        // Saisonwechsel; bei 6 spielt der aktive Verein in Saison 4 nie ohne Torhüter. Unter 1–16 erfüllen 2, 7 und 12 die
        // Vorbedingung passiv und aktiv. Die Probe hängt an der Saat.
        // Saat 6 statt 2 – Zugfolge des Spieltags und des Tagesabschlusses wie im Mitschnitt FILE52 (Tagesform je Liga vor der
        // Statistik, Zuschauer- und Werbewürfe); bei 2 spielt der aktive Verein in Saison 4 nie ohne Torhüter. Unter 1–12 erfüllen
        // 6, 7, 9 und 12 die Vorbedingung passiv und aktiv. Die Probe hängt an der Saat.
        // Saat 2 statt 6 – die Verlängerung des Originals endet mit dem ersten Tor (Datei 0x383DF), Strafbank nach Gegentor (0x35691);
        // bei 6 spielt der aktive Verein in Saison 4 nie ohne Torhüter. Unter 2–4, 6, 7, 9 und 12 erfüllen 2 und 12 die Vorbedingung
        // passiv und aktiv. Die Probe hängt an der Saat.
        // Saat 1 statt 2 – Training mit dem Tendenzwert (Datei 0x065BD), anderer Verlauf; bei 2 spielt der aktive Verein in Saison 4
        // nie ohne Torhüter. Unter 1–7 erfüllen 1, 6 und 7 die Vorbedingung passiv und aktiv. Die Probe hängt an der Saat.
        // Saat 3 statt 1 – Würfe Deutschlands nur am 13. April, nicht mehr am 29. April (Datei 0x553BB → 0x554CF), anderer Verlauf
        // ab dem ersten 29. April; bei 1 spielt der aktive Verein in Saison 4 nie ohne Torhüter. Unter 1–16 erfüllen 3, 4, 6–9 und
        // 14–16 die Vorbedingung passiv und aktiv. Die Probe hängt an der Saat.
        // Saat 1 statt 3 – die Werbebewertung am Anfang des ersten Tageslaufs und die Platzwahl ohne Meisterplatz ziehen beim Spielstart (Datei 0x54CC2, 0x29CCC),
        // anderer Verlauf; unter 1–12 erfüllen 1, 2, 5, 9 und 11 die Vorbedingung passiv und aktiv. Die Probe hängt an der Saat.
        // Saat 3 statt 1 – Bieter beim unaufgeforderten Angebot nach der Platznummer (Datei 0x07A81), anderer Zufallsverlauf;
        // unter 1–10 erfüllen 3, 4, 5, 8, 9 und 10 die Vorbedingung passiv und aktiv. Die Probe hängt an der Saat.
        var game = TestGames.Create(3);
        var manager = game.ActiveManager;
        var club = game.Clubs[manager.ClubIndex];
        Assert.True(Open(club), "sechster Platz vor Saison 1 nicht zu öffnen");
        var keptSteps = 0;
        for (var change = 0; change < 4; change++)
        {
            var pulled = false;
            for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
            {
                Assert.True(guard < 1000, "Saisonende nicht erreicht");
                TestSeason.KeepSquad(game, manager, extendExpired: true);
                if (manager.Money < 2_000_000)
                    manager.SetMoney(2_000_000); // keine Entlassung im Testlauf
                if (active)
                    Open(club);
                var before = club.Lineup.SixthSkater;
                game.Continue();
                pulled |= club.Tactics.GoaliePulledAtEnd;
                AssertConsistent(club);
                if (!active)
                    keptSteps += AssertKeptOrClosedForReason(club, before, $"Saison {change + 1}, Schritt {guard}");
            }
            if (active)
                Assert.True(pulled, $"Saison {change + 1}: nie ohne Torhüter gespielt");
            else if (change == 0)
                Assert.True(keptSteps > 0, "passiv: sechster Platz schon nach dem ersten Schritt geschlossen");
            var loaded = SaveGame.Load(SaveGame.Save(game)).Game!.Clubs[club.Index];
            Assert.Equal(club.Lineup.SixthSkater?.Id, loaded.Lineup.SixthSkater?.Id);
            game.Seasons.StartNextSeason();
        }
    }

    /// <summary>Torhüter heraus, Automatik aus, Reihe 1 auffüllen und den sechsten Platz öffnen (Club.ClickPlayer).</summary>
    private static bool Open(Club club)
    {
        club.SetAutoLineupEnabled(false);
        if (club.Lineup[LineupSlot.Goalkeeper] is not null)
            club.ClearLineupSlot(LineupSlot.Goalkeeper);
        if (club.Lineup.SixthSkaterOpen)
            return true;
        foreach (var p in club.Players.Where(p => p.Role != PlayerRole.Goalkeeper && p.Available && !club.Lineup.Contains(p)).ToList())
        {
            int? line = 0;
            club.ClickPlayer(p, ref line, right: false);
            if (club.Lineup.SixthSkaterOpen)
                return true;
        }
        return false;
    }

    /// <summary>
    /// Passiv darf der sechste Platz nur aus einem Grund schließen – der Spieler ist nicht mehr einsatzfähig oder nicht mehr
    /// im Kader (Lineup.RemoveUnavailable), oder er ist in eine frei gewordene Abwehrzelle der Reihe 1 nachgerückt (Datei
    /// 0x40B95/0x41043, Lineup.MoveSixthSkaterInto). Liefert 1, wenn derselbe Spieler den Platz behalten hat.
    /// </summary>
    private static int AssertKeptOrClosedForReason(Club club, Player? before, string step)
    {
        if (before is null)
            return 0;
        if (ReferenceEquals(club.Lineup.SixthSkater, before))
            return 1;
        var movedUp = club.Lineup.FindSlot(before) is { Role: PlayerRole.Defender, Block: 0 } slot && !slot.IsSixthSkater;
        Assert.True(!before.Available || !club.Players.Contains(before) || movedUp,
            $"{step}: sechster Feldspieler {before.Name} ohne Grund vom Platz genommen");
        return 0;
    }

    private static void AssertConsistent(Club club)
    {
        if (club.Lineup.SixthSkater is not { } sixth)
            return;
        Assert.Null(club.Lineup[LineupSlot.Goalkeeper]);
        Assert.Equal(LineupSlot.SixthSkater, club.Lineup.FindSlot(sixth));
        Assert.Equal(1, club.Lineup.PositionOf(sixth));
        Assert.Single(LineupSlot.All, s => ReferenceEquals(club.Lineup[s], sixth));
        Assert.Contains(sixth, club.Players);
    }
}
