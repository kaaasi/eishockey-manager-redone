using EishockeyManager.Core;

namespace EishockeyManager.UI.Screens;

/// <summary>
/// [REMAKE] Ersetzen und Beenden des laufenden Spielstands über die Session des Hosts (<c>docs/analyse/p8-session.md</c> F4 A:
/// Anlegen nur bei Spielstart, Laden und Import). Das Original kennt keine Session; es lädt bzw. erzeugt den Spielstand direkt im
/// Speicher. Gilt wie der Übergangsweg <see cref="ScreenHost.Game"/>: ohne Session wird eine angelegt, sonst ihr Stand ersetzt.
/// </summary>
internal static class SessionReplace
{
    /// <summary>
    /// Setzt <paramref name="game"/> als laufenden Spielstand (neues Spiel, Laden, Import) und liefert die Aktionen der Session.
    /// Die Aktionen eines Bildschirms von vorher gelten danach nicht mehr, wenn der Host bis dahin keine Session hatte.
    /// </summary>
    public static GameActions Start(ScreenHost host, GameState game)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(game);
        if (host.Session is not { } session)
            host.Session = new GameSession(game);
        else if (session.Ended || !ReferenceEquals(session.Game, game))
            session.Replace(game);
        return host.Actions;
    }

    /// <summary>Spielende: Der Host hat danach keinen laufenden Spielstand mehr (<see cref="GameSession.End"/>).</summary>
    public static void End(ScreenHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        if (host.Session is { Ended: false } session)
            session.End();
    }
}
