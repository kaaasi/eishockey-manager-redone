using System.Reflection;
using System.Security.Cryptography;
using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Live;
using EishockeyManager.UI.Screens.Team;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Live-Spiel über die Session (<c>docs/analyse/p8-muster.md</c>): Eingriffe am Live-Halt laufen als Aktionen in der Transaktion des
/// Tags, die Probe über einen Live-Spieltag mit Eingriff bleibt bei denselben Zügen und demselben Spielstand.
/// </summary>
public sealed class LiveSessionUmbauTests
{
    /// <summary>Abdruck: Spielstandformat (enthält die Zufallsquellen, sonst wäre der Rücksprung der Session nicht bytegleich).</summary>
    private static string Fingerprint(GameState game) =>
        Convert.ToHexString(SHA256.HashData(SaveGame.Save(game)))[..16];

    /// <summary>Spielstart mit Originaldaten, Geschwindigkeit 0, „Tag weiter“ bis zum Live-Bildschirm.</summary>
    private static (ScreenDriver Driver, LiveMatchScreen Live) StartLive()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        d.Host.View.Game.Options.MatchSpeed = 0;
        d.NextDay();
        while (d.Host.Current is MatchDayScreen)
            d.Frame();
        return (d, Assert.IsType<LiveMatchScreen>(d.Host.Current));
    }

    /// <summary>
    /// Probe über einen Live-Spieltag mit Eingriff (Einsatz, Angriff, Reihe, Aufstellung über Kopf/Logo mit geleertem Platz, Taktik)
    /// und zwei weiteren Tagen: derselbe Abdruck wie ohne Session (<see cref="Sollabdruck"/>). Ein Umbau ohne Verhaltensänderung lässt
    /// ihn stehen.
    /// </summary>
    [GameDataFact]
    public void LiveSpieltagMitEingriff_AbdruckUnveraendert()
    {
        var (d, live) = StartLive();
        var game = d.Host.View.Game;
        var day = game.Day;
        var shown = Assert.Single(live.Session.Shown);
        var side = shown.HomeTeam!.Managed ? 0 : 1;
        var team = side == 0 ? shown.HomeTeam! : shown.AwayTeam!;
        var club = side == 0 ? shown.Home : shown.Away;
        var x0 = LiveMatchScreen.BoardX(side);
        for (var i = 0; i < 300; i++)
            d.Frame();
        d.Click(x0 + 39 + 5, 22);
        Assert.Equal(20, team.Effort);
        d.Click(x0 + 39 + 25, 30);
        d.Click(x0 + 8 + 8 + 2, 14 + 7 * 2 + 2);
        Assert.Equal(2, team.AttackLine);

        d.Click(LiveMatchScreen.CrestX(side) + 10, 20);
        var lineup = Assert.IsType<LineupScreen>(LiveIntervention.Current(d.Host));
        var slot = LineupSlot.Forward(team.AttackLine, 0);
        var r = LineupScreen.SlotButton(slot);
        d.Click(r.X + 2, r.Y + 2);
        for (var i = 0; lineup.MessageLines.Count > 0; i++)
        {
            Assert.True(i < 2000);
            d.Frame();
        }
        d.Click(TeamUi.SwitchButton.X + 2, TeamUi.SwitchButton.Y + 2);
        Assert.IsType<TacticsScreen>(LiveIntervention.Current(d.Host));
        d.Press(Key.Escape);
        Assert.Same(live, d.Host.Current);
        d.Frame();
        Assert.Equal(1, live.Interventions);
        Assert.Null(club.Lineup[LineupSlot.Forward(slot.Block, 2)]); // nach dem Verlassen lückenlos (Datei 0x40478–0x404D7)

        for (var days = 0; days < 3;)
        {
            if (d.Host.Current is MainMenuScreen)
            {
                if (++days == 3)
                    break;
                d.NextDay();
                continue;
            }
            if (d.Host.Current is LiveMatchScreen { WaitingForClick: true })
                d.Click(160, 120);
            else
                d.Press(Key.Enter);
        }
        Assert.True(game.Day > day);
        Assert.Equal(Sollabdruck, Fingerprint(game));
    }

    /// <summary>
    /// Rückkehr aus Aufstellung und Taktik über Kopf/Logo: Schon das erste Bild nach der Rückkehr zeigt den Stand nach dem Ende des
    /// Eingriffs. [ORIGINAL] Datei 0x5438D–0x54419: erst Feldspieler neu zählen (0x38A36) und die Aufstellung übernehmen, dann den
    /// Live-Bildschirm neu aufbauen (0x5353C). Die Aufstellung leert einen Platz der Angriffsreihe auf dem Eis, sodass sich die
    /// Feldspielerzahl im Bild ändert; das Bild des Rückkehr-Frames muss dem nächsten Bild gleichen.
    /// </summary>
    [GameDataFact]
    public void RueckkehrAusDemEingriff_ErstesBildZeigtDieUebernahme()
    {
        var (d, live) = StartLive();
        var shown = Assert.Single(live.Session.Shown);
        var side = shown.HomeTeam!.Managed ? 0 : 1;
        var team = side == 0 ? shown.HomeTeam! : shown.AwayTeam!;
        while (live.DisplayMinute < 5)
            d.Frame();
        d.Frames(8); // nach dem Zwinkern, mitten in der Pause der Minute: Das Bild ändert sich von selbst nicht
        var skaters = team.Box.Skaters;

        d.Click(LiveMatchScreen.CrestX(side) + 10, 20);
        var lineup = Assert.IsType<LineupScreen>(LiveIntervention.Current(d.Host));
        var r = LineupScreen.SlotButton(LineupSlot.Forward(team.AttackLine, 0));
        d.Click(r.X + 2, r.Y + 2);
        for (var i = 0; lineup.MessageLines.Count > 0; i++)
        {
            Assert.True(i < 2000);
            d.Frame();
        }
        d.Click(TeamUi.SwitchButton.X + 2, TeamUi.SwitchButton.Y + 2);
        Assert.IsType<TacticsScreen>(LiveIntervention.Current(d.Host));
        d.Press(Key.Escape);

        Assert.Same(live, d.Host.Current);
        Assert.False(live.Session.Run.Intervening);
        Assert.Equal(1, live.Interventions);
        Assert.NotEqual(skaters, team.Box.Skaters);
        var first = Convert.ToHexString(SHA256.HashData(d.Surface.Pixels));
        d.Frame();
        Assert.Equal(first, Convert.ToHexString(SHA256.HashData(d.Surface.Pixels)));
    }

    /// <summary>
    /// Eine Ausnahme in einem Eingriff am Live-Halt bricht den Tag über <see cref="LiveRun.Abort"/> ab: Die Ausnahme kommt beim
    /// Aufrufer an, die Session springt auf den Stand vor dem Tag zurück (bytegleich, Teilzustand des Eingriffs verworfen) und ist
    /// danach außerhalb jeder Transaktion. Ohne den Abbruch bliebe der Tag am Halt stehen (<see cref="GameSession.InTransaction"/>),
    /// und jede weitere Aktion liefe ohne Rückfallpunkt in ihm.
    /// </summary>
    [GameDataFact]
    public void FehlerImEingriff_BrichtDenTagAb()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        d.Host.View.Game.Options.MatchSpeed = 0;
        var session = d.Host.Session!;
        var before = SaveGame.Save(session.Game);
        var manager = session.Game.CurrentManager;
        d.NextDay();
        while (d.Host.Current is MatchDayScreen)
            d.Frame();
        var live = Assert.IsType<LiveMatchScreen>(d.Host.Current);
        for (var i = 0; i < 300; i++)
            d.Frame();
        var run = live.Session.Run;
        Assert.NotNull(run.Day);
        Assert.True(session.InTransaction);
        var game = session.Game;

        var error = Assert.Throws<InvalidOperationException>(() => LiveIntervention.Act(run, () => session.Do<bool>(g =>
        {
            g.CurrentManager = manager + 1; // Teilzustand vor dem Fehler
            throw new InvalidOperationException("Fehler im Eingriff");
        })));

        Assert.Equal("Fehler im Eingriff", error.Message);
        Assert.True(run.Aborted);
        Assert.True(run.Completed);
        Assert.False(run.Intervening);
        Assert.False(session.InTransaction);
        Assert.Equal(1, session.Rollbacks);
        Assert.NotSame(game, session.Game);
        Assert.Equal(manager, session.Game.CurrentManager);
        Assert.Equal(before, SaveGame.Save(session.Game));
    }

    /// <summary>
    /// Architektur (F3 B): Die Bildschirme des Live-Spiels (<c>Screens/Live</c>, <see cref="MatchDayScreen"/>) überschreiben nur die
    /// neuen Signaturen <c>Update(InputState, GameActions)</c>/<c>Draw(Surface, GameView)</c>.
    /// </summary>
    [Fact]
    public void LiveBildschirme_NurNeueSignatur()
    {
        const BindingFlags declared = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        bool Overrides(Type type, string name, params Type[] parameters) =>
            type.GetMethod(name, declared, parameters) is { } m && m.GetBaseDefinition().DeclaringType == typeof(Screen);
        var screens = ScreenReflection.AllScreenTypes()
            .Where(t => t.Namespace == typeof(LiveMatchScreen).Namespace || t == typeof(MatchDayScreen))
            .ToList();
        Assert.Contains(typeof(LiveMatchScreen), screens);
        var old = screens
            .Where(t => Overrides(t, nameof(Screen.Update), typeof(InputState)) || Overrides(t, nameof(Screen.Draw), typeof(Surface)))
            .Select(t => t.Name)
            .ToList();
        Assert.True(old.Count == 0, string.Join(", ", old));
    }

    /// <summary>
    /// Sollwert der Probe. Er folgt dem Spielkern: Ändert eine Regel den Zufallsverbrauch oder Stand der ersten Tage, ändert er sich
    /// mit und wird mit Beleg neu gesetzt; ein Umbau ohne Verhaltensänderung lässt ihn
    /// stehen. Ihn bestimmen u. a. der Markt-Platz nach Spielerart (0x42CB1, Datei 0x42D55–0x42E22) und dessen geleerte Felder (Energie
    /// +0x1B = 0, Datei 0x42E2A–0x42E3A) samt den Gegentoren eines gelisteten Torhüters (Datei 0x42E93–0x42E9A), die Poolverteilung des Spielstarts nach
    /// Vereinssatz (0x07EF1); der Abdruck läuft über den gesicherten Spielstand, also auch über Schemanummer, Prüfsumme, Ausländernamen und
    /// -kennung (Pool +0x13), Stand im DEB-Pokal (+0xE6) und Strafbanksätze (0xD095). Der Eingriff lässt „automatisch aufstellen“ an (0x54FCE–0x54FE8): Nach dem Spieltag ist neu aufgestellt.
    /// Dazu im Spielstart die Werbebewertung am Anfang des ersten Tageslaufs (Datei 0x54CC2) und gesperrter Meisterplatz (Datei 0x29CCC),
    /// ebenso die Nationalspieler des Pools (Datei 0x2A0B5: gemischte Länderfolge, Deutschland neu gezogen) und die Namen des
    /// Poolaufbaus (Datei 0x5AB77–0x5ABA9: doppelt ist auch ein Name vom Kaderplatz eines Managers).
    /// Der Eingriff verlässt die Taktik und schreibt damit den Einsatz des laufenden Spiels (0x48E62, Datei 0x4903E).
    /// Der Stand führt auch das Kennzeichen, ob ein Blockreiter der Taktik gewählt ist, und den Platz der letzten Vorlage
    /// (<see cref="ScorerRegister.AssistSlot"/>); ohne diese Felder bleibt der Ablauf derselbe.
    /// Seit Schema 83 fehlt das Feld <c>GameOptions.ManagerDayMinuteLoop</c>; der Ablauf der drei Ligatage ist davon unberührt.
    /// </summary>
    private const string Sollabdruck = "FFE79D9E26D82E01";
}
