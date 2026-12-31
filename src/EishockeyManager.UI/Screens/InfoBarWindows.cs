using EishockeyManager.Core;
using EishockeyManager.UI.Screens.Competitions;

namespace EishockeyManager.UI.Screens;

/// <summary>
/// Info-Fenster aus der Infoleiste des Hauptmenüs (UM-2): Klick auf den Gegnernamen oder auf den
/// eigenen Vereinsnamen öffnet das Gegner-/Vereinsfenster 0x128:0x2A (Datei 0x4D385) mit Seite 2.
/// </summary>
/// <remarks>
/// [ORIGINAL] Hauptmenüschleife, vor dem Infofile (Datei 0x453E5), nur linke Maustaste (DGROUP 0x5A16 = 1):
/// <list type="bullet">
/// <item>Datei 0x45375–0x453AE: 34 &lt; y &lt; 44, 137 &lt; x &lt; 231 und Gegner-Zwischenspeicher DGROUP 0xE1A6 ≠ 0xFF → Fenster
///   für den Gegner (Name in Zeile 1 der Infoleiste).</item>
/// <item>Datei 0x453B4–0x453DF: 21 &lt; y &lt; 31, x &gt; 229 → Fenster für den eigenen Verein ([bp−9]; Bundestrainer: das
///   Nationalteam) – das ist der Vereinsname oben rechts, nicht das Logo („Tag weiter“, <see cref="MainMenuScreen.ContinueLogo"/>).</item>
/// </list>
/// Länder zeigt <see cref="TeamInfoWindow"/>, Vereine und Europapokal-Gegner <see cref="ClubInfoWindow"/>. Öffnen und Schließen
/// ändern keinen Spielzustand; nur der Klick auf den dritten Knopf schaltet die Markierung zum Zusehen um.
/// </remarks>
public sealed class InfoBarWindows
{
    public static readonly Rect OpponentName = new(138, 35, 93, 9);
    public static readonly Rect OwnClubName = new(230, 22, 90, 9);

    public TeamInfoWindow Nation { get; } = new();
    public ClubInfoWindow Club { get; } = new();

    public bool Visible => Nation.Visible || Club.Visible;

    /// <summary>Öffnet das Fenster zu <paramref name="team"/>; <paramref name="page"/> ist die Seite des Vereinsfensters.</summary>
    public void Show(int team, TableView page = TableView.Gesamt)
    {
        if (team is >= NationalTeams.First and <= NationalTeams.Last)
            Nation.Show(team);
        else
            Club.Show(team, page);
    }

    /// <summary>
    /// Öffnet oder bedient ein Fenster; true, wenn die Eingabe verbraucht ist. Die Markierung zum Zusehen läuft als Aktion über
    /// <paramref name="actions"/>.
    /// </summary>
    public bool Update(InputState input, GameActions actions)
    {
        var game = actions.View.Game;
        if (Nation.Update(input, actions) | Club.Update(input, actions))
            return true;
        if (input.Clicked(OpponentName) && game.Seasons.UpcomingMatch(NationalMenu.Team(game)) is { } next)
        {
            Show(next.Opponent.Index);
            return true;
        }
        if (input.Clicked(OwnClubName))
        {
            Show(NationalMenu.Team(game));
            return true;
        }
        return false;
    }

    public void Draw(Surface s, Assets a, GameState game)
    {
        Nation.Draw(s, a, game);
        Club.Draw(s, a, game);
    }
}
