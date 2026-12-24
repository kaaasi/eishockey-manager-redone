namespace EishockeyManager.Core;

public sealed partial class GameState
{
    /// <summary>
    /// Führt <paramref name="write"/> mit vollständigen Teamwerten aus. Neue Spiele ziehen sie beim Spielstart (NewGame.Create, Datei
    /// 0x439BB). Fehlen sie noch (Spielstände älterer Schemata, synthetische Aufbauten), zieht der Export sie wie das erste Spiel und
    /// stellt danach Teamwerte und Zufallszustand wieder her, damit der Spielstand unverändert bleibt (Export_IsPure).
    /// </summary>
    private void WithTeamValues(Action write)
    {
        if (Clubs.All(c => c.TeamValues is not null))
        {
            write();
            return;
        }
        var random = OriginalRandom.Capture();
        var before = Clubs.Select(c => c.TeamValues).ToArray();
        try
        {
            MatchEngine.EnsureTeamValues(this);
            write();
        }
        finally
        {
            OriginalRandom.Restore(random);
            for (var i = 0; i < Clubs.Count; i++)
                Clubs[i].TeamValues = before[i];
        }
    }
}
