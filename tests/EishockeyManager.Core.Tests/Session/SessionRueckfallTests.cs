using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests.Session;

/// <summary>
/// Session mit Rückfallpunkt (<see cref="GameSession"/>, <c>docs/analyse/p8-session.md</c> F1 B, F5 A): Tageswechsel und Aktionen
/// werden nur bei Erfolg übernommen; ohne Fehler verhalten sie sich wie der direkte Aufruf (gleicher Spielstand, gleiche Züge).
/// </summary>
public sealed class SessionRueckfallTests
{
    private const int ManagedClub = 2;

    private static GameState NewGame(int seed)
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "M", Head = 0, ClubIndex = ManagedClub });
        return Core.NewGame.Create(TestGames.CreateDatabase(), setup, seed);
    }

    /// <summary>Live-Treiber, der nach <paramref name="minutes"/> gerechneten Minuten abbricht (Programm beendet, Fehler im Bildschirm).</summary>
    private sealed class AbortingDriver(int minutes) : ILiveMatchDriver
    {
        public int Runs { get; private set; }

        public void Run(LiveMatchDay day)
        {
            Runs++;
            for (var i = 0; i < minutes; i++)
                Assert.True(day.Step());
            throw new OperationCanceledException("Abbruch mitten im Tageswechsel");
        }
    }

    /// <summary>Live-Treiber, der jede Minute rechnet (Live-Bildschirm ohne Eingriff).</summary>
    private sealed class StepDriver : ILiveMatchDriver
    {
        public void Run(LiveMatchDay day)
        {
            while (day.Step())
            {
            }
        }
    }

    /// <summary>
    /// Abbruch mitten im Tageswechsel lässt den Spielstand unverändert: Der Live-Treiber bricht in der 20. Minute der Managerpaarung
    /// ab, nachdem der Tag schon Abrechnung, Züge und Minuten gerechnet hat. Danach ist der Spielstand bytegleich mit dem vor dem
    /// Tageswechsel (Save vorher = Save nach Rücksprung), und ein erneutes „Tag weiter“ ergibt denselben Stand wie ein Zwilling,
    /// der nie abgebrochen hat. Ohne Rücksprung (direkter Aufruf) bleibt ein halber Spieltag zurück – das prüft der erste Teil.
    /// </summary>
    [Fact]
    public void AbbruchMittenImTageswechsel_LaesstSpielstandUnveraendert()
    {
        // Ohne Session: der Abbruch hinterlässt einen halben Tag (Grundlage des Tests).
        var direct = NewGame(4);
        var directDriver = new AbortingDriver(20);
        var directBefore = SaveGame.Save(direct);
        for (var day = 0; day < 40 && directDriver.Runs == 0; day++)
        {
            directBefore = SaveGame.Save(direct);
            try
            {
                using (MatchEngine.UseLiveDriver(directDriver))
                    direct.Seasons.Continue();
            }
            catch (OperationCanceledException)
            {
            }
        }
        Assert.Equal(1, directDriver.Runs);
        Assert.NotEqual(directBefore, SaveGame.Save(direct));

        // Mit Session: Rücksprung auf den Stand vor dem Tageswechsel.
        var session = new GameSession(NewGame(4));
        var twin = NewGame(4);
        var driver = new AbortingDriver(20);
        for (var day = 0; day < 40 && driver.Runs == 0; day++)
        {
            var before = SaveGame.Save(session.Game);
            var original = session.Game;
            try
            {
                session.ContinueLive(driver);
            }
            catch (OperationCanceledException)
            {
                Assert.Equal(1, session.Rollbacks);
                Assert.IsType<OperationCanceledException>(session.LastRollbackCause);
                Assert.NotSame(original, session.Game);
                Assert.Equal(before, SaveGame.Save(session.Game));
                break;
            }
            Assert.Same(original, session.Game);
            twin.Seasons.Continue();
        }
        Assert.Equal(1, driver.Runs);
        Assert.False(session.InTransaction);

        // Weiter nach dem Rücksprung wie ein Zwilling ohne Abbruch.
        for (var i = 0; i < 3; i++)
        {
            session.ContinueLive(new StepDriver());
            twin.Seasons.Continue();
            Assert.Equal(SaveGame.Save(twin), SaveGame.Save(session.Game));
        }
    }

    /// <summary>
    /// Wie <see cref="AbbruchMittenImTageswechsel_LaesstSpielstandUnveraendert"/> mit Originaldaten und zwei Managern (Verein 2 und
    /// Verein 17, Startwert 11 wie die Messung im Konzept): Abbruch in der 30. Minute, Rücksprung bytegleich, danach gleich wie der Zwilling.
    /// </summary>
    [GameDataFact]
    public void AbbruchMittenImTageswechsel_Originaldaten()
    {
        var database = ClubDatabase.Load(TestGameData.Load());
        GameState Create()
        {
            var setup = new GameSetup();
            setup.Managers.Add(new ManagerSetup { Name = "A", Head = 0, ClubIndex = 2 });
            setup.Managers.Add(new ManagerSetup { Name = "B", Head = 1, ClubIndex = 17 });
            return Core.NewGame.Create(database, setup, 11);
        }

        var session = new GameSession(Create());
        var twin = Create();
        var driver = new AbortingDriver(30);
        for (var day = 0; day < 60 && driver.Runs == 0; day++)
        {
            var before = SaveGame.Save(session.Game);
            try
            {
                session.ContinueLive(driver);
            }
            catch (OperationCanceledException)
            {
                Assert.Equal(before, SaveGame.Save(session.Game));
                break;
            }
            twin.Seasons.Continue();
            Assert.Equal(SaveGame.Save(twin), SaveGame.Save(session.Game));
        }
        Assert.Equal(1, driver.Runs);
        Assert.Equal(1, session.Rollbacks);
        for (var i = 0; i < 3; i++)
        {
            session.Continue();
            twin.Seasons.Continue();
        }
        Assert.Equal(SaveGame.Save(twin), SaveGame.Save(session.Game));
    }

    /// <summary>
    /// Fehler in einer Aktion → Rücksprung: Eine Aktion aus mehreren Schritten (Tageswechsel, dann Feldänderung) wirft am Ende; der
    /// Spielstand ist danach bytegleich mit dem vor der Aktion, die Ausnahme kommt beim Aufrufer an.
    /// </summary>
    [Fact]
    public void FehlerInEinerAktion_SpringtZurueck()
    {
        var session = new GameSession(NewGame(6));
        session.Continue();
        var before = SaveGame.Save(session.Game);
        var version = session.Version;

        var error = Assert.Throws<InvalidOperationException>(() => session.Do(game =>
        {
            game.Seasons.Continue();
            game.Clubs[ManagedClub].AutoLineupEnabled = !game.Clubs[ManagedClub].AutoLineupEnabled;
            throw new InvalidOperationException("Fehler in der Aktion");
        }));

        Assert.Equal("Fehler in der Aktion", error.Message);
        Assert.Same(error, session.LastRollbackCause);
        Assert.Equal(before, SaveGame.Save(session.Game));
        Assert.Equal(version + 1, session.Version);
        Assert.False(session.InTransaction);
    }

    /// <summary>
    /// Ohne Fehler verhält sich die Session wie der direkte Aufruf: gleicher Spielstand nach jedem Tag, dasselbe Objekt (keine toten
    /// Verweise), kein Rücksprung. Der Rückfallpunkt liest nur.
    /// </summary>
    [Fact]
    public void OhneFehler_GleichWieDirekterAufruf()
    {
        var session = new GameSession(NewGame(7));
        var game = session.Game;
        var twin = NewGame(7);
        for (var i = 0; i < 8; i++)
        {
            var steps = session.Continue();
            var twinSteps = twin.Seasons.Continue();
            Assert.Equal(twinSteps.Count, steps.Count);
            Assert.Equal(SaveGame.Save(twin), SaveGame.Save(session.Game));
        }
        Assert.Same(game, session.Game);
        Assert.Equal(0, session.Version);
        Assert.Equal(0, session.Rollbacks);
        Assert.Equal(42, session.Do(_ => 42));
    }

    /// <summary>
    /// Aktionen innerhalb einer laufenden Aktion gehören zu deren Transaktion: kein eigener Rückfallpunkt, ein dort abgefangener
    /// Fehler springt nicht zurück; ein Fehler der äußeren Aktion nimmt auch die innere zurück.
    /// </summary>
    [Fact]
    public void InnereAktion_GehoertZurAeusserenTransaktion()
    {
        var session = new GameSession(NewGame(8));
        var before = SaveGame.Save(session.Game);
        var club = session.Game.Clubs[ManagedClub];
        var flag = club.AutoLineupEnabled;

        session.Do(_ =>
        {
            Assert.True(session.InTransaction);
            try
            {
                session.Do(g =>
                {
                    g.Clubs[ManagedClub].AutoLineupEnabled = !flag;
                    throw new InvalidOperationException("innen");
                });
            }
            catch (InvalidOperationException)
            {
            }
        });
        Assert.Same(club, session.Game.Clubs[ManagedClub]);
        Assert.Equal(!flag, club.AutoLineupEnabled);
        Assert.Equal(0, session.Rollbacks);

        club.AutoLineupEnabled = flag;
        Assert.Equal(before, SaveGame.Save(session.Game));
        Assert.Throws<InvalidOperationException>(() => session.Do(_ =>
        {
            session.Do(g => g.Clubs[ManagedClub].AutoLineupEnabled = !flag);
            throw new InvalidOperationException("außen");
        }));
        Assert.Equal(before, SaveGame.Save(session.Game));
        Assert.Equal(1, session.Rollbacks);
    }

    /// <summary>Ersetzen (neu, laden, importieren) und Spielende: nicht während einer Aktion; nach dem Ende wirft <see cref="GameSession.Game"/>.</summary>
    [Fact]
    public void ErsetzenUndSpielende()
    {
        var first = NewGame(9);
        var session = new GameSession(first);
        var before = SaveGame.Save(first);
        // Der Fehler springt zurück (neues Objekt mit dem Stand von vorher).
        Assert.Throws<InvalidOperationException>(() => session.Do(_ => session.Replace(NewGame(10))));
        Assert.Throws<InvalidOperationException>(() => session.Do(_ => session.End()));
        Assert.False(session.Ended);
        Assert.Equal(2, session.Rollbacks);
        Assert.Equal(2, session.Version);
        Assert.Equal(before, SaveGame.Save(session.Game));

        var loaded = SaveGame.Load(before).Game!;
        session.Replace(loaded);
        Assert.Same(loaded, session.Game);
        Assert.Equal(3, session.Version);

        session.End();
        Assert.True(session.Ended);
        Assert.Throws<InvalidOperationException>(() => session.Game);
        Assert.Throws<InvalidOperationException>(() => session.Continue());

        session.Replace(first);
        Assert.False(session.Ended);
        Assert.Same(first, session.Game);
        Assert.Equal(5, session.Version);
    }
}
