namespace EishockeyManager.Core;

public sealed partial class MatchModule
{
    /// <summary>
    /// Führt <paramref name="write"/> mit vollständigen Teamwerten aus. Neue Spiele ziehen sie beim Spielstart (NewGame.Create, Datei
    /// 0x439BB). Fehlen sie noch (Spielstände älterer Schemata, synthetische Aufbauten), zieht der Export sie wie das erste Spiel und
    /// stellt danach Teamwerte und Zufallszustand wieder her, damit der Spielstand unverändert bleibt (Export_IsPure).
    /// </summary>
    internal void WithTeamValues(Action write)
    {
        if (_game.Clubs.All(c => c.TeamValues is not null))
        {
            write();
            return;
        }
        var random = _game.OriginalRandom.Capture();
        var before = _game.Clubs.Select(c => c.TeamValues).ToArray();
        try
        {
            MatchEngine.EnsureTeamValues(_game);
            write();
        }
        finally
        {
            _game.OriginalRandom.Restore(random);
            for (var i = 0; i < _game.Clubs.Count; i++)
                _game.Clubs[i].SetTeamValues(before[i]);
        }
    }
}
