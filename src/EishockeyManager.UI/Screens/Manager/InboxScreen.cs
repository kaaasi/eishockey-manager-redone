using EishockeyManager.Core;

namespace EishockeyManager.UI.Screens.ManagerArea;

/// <summary>
/// Posteingang (Klick auf die Nachrichtenleiste): alle Nachrichten, neueste oben; Fragen (Vertragsverlängerung, Kreditanfrage)
/// mit „Ja“ / „Nein“. [APPROX] Im UI-Video gibt es zu diesem Zeitpunkt keine Nachrichten – Layout im Stil der
/// übrigen Fenster (oranger Rahmen, Knöpfe aus kb\2).
/// </summary>
/// <remarks>
/// [APPROX] Ein eigenes Posteingangsfenster hat das Original nicht belegt; die Nachrichtentexte von em.exe gehören zur
/// Nachrichtenleiste. Die Kachel „Neuer“ öffnet wie im Original die Spielvorbereitung (Datei 0x45755 → 0x28165).
/// </remarks>
public sealed class InboxScreen : Screen
{
    public static readonly Rect Window = new(6, 14, 308, 214);
    public const int PerPage = 6;
    private const int FirstY = 44;
    private const int Pitch = 29;
    private const int TextX = 18;

    public static Rect YesButton(int slot) => new(250, FirstY + Pitch * slot + 1, Widgets.ButtonWidth, Widgets.ButtonHeight);
    public static Rect NoButton(int slot) => new(250, FirstY + Pitch * slot + 14, Widgets.ButtonWidth, Widgets.ButtonHeight);

    private readonly Screen _back;
    private int _page;

    public InboxScreen(ScreenHost host, Screen back) : base(host) => _back = back;

    /// <summary>Nachrichten der aktuellen Seite, neueste zuerst.</summary>
    public IReadOnlyList<Message> Page => PageOf(Host.View.Game, _page);

    private static List<Message> PageOf(GameState game, int page) =>
        game.Finances.Inbox(game.ActiveManager).Reverse().Skip(page * PerPage).Take(PerPage).ToList();

    public override void Update(InputState input, GameActions actions)
    {
        if (input.Pressed(Key.Escape) || input.RightClick)
        {
            Host.Show(_back);
            return;
        }
        var shown = actions.View.Game;
        var pages = Math.Max(1, (shown.Finances.Inbox(shown.ActiveManager).Count + PerPage - 1) / PerPage);
        if (input.Pressed(Key.PageDown) || input.Pressed(Key.Down) || input.Wheel < 0)
            _page = Math.Min(pages - 1, _page + 1);
        if (input.Pressed(Key.PageUp) || input.Pressed(Key.Up) || input.Wheel > 0)
            _page = Math.Max(0, _page - 1);
        if (!input.LeftClick)
            return;

        var page = PageOf(actions.View.Game, _page);
        for (var i = 0; i < page.Count; i++)
        {
            if (!page[i].IsQuestion)
                continue;
            bool? yes = input.Clicked(YesButton(i)) ? true : input.Clicked(NoButton(i)) ? false : null;
            if (yes is not { } answer)
                continue;
            var (pageIndex, slot) = (_page, i);
            // Die Nachricht in der Aktion neu auflösen (nach einem Rücksprung ist der Spielstand ein neues Objekt).
            actions.Do(game => game.Finances.Answer(game.ActiveManager, PageOf(game, pageIndex)[slot], yes: answer));
        }
        if (!Window.Contains(input.MouseX, input.MouseY))
            Host.Show(_back);
    }

    public override void Draw(Surface s, GameView view)
    {
        var game = view.Game;
        var mini = Assets.Mini;
        s.Palette = Assets.Palette;
        s.Blit(Assets.Image(MainMenuScreen.Background), 0, 0);
        Widgets.Frame(s, Assets, Window, FrameStyle.Orange, Colors.PanelFill);
        Widgets.ShadowText(s, Assets.Flow, 160, 24, "POSTEINGANG", 11, 198);

        var page = PageOf(game, _page);
        if (page.Count == 0)
        {
            s.TextCentered(mini, 160, 110, "Keine Nachricht für Sie vorhanden.", Colors.White);
            return;
        }
        for (var i = 0; i < page.Count; i++)
        {
            var m = page[i];
            var y = FirstY + Pitch * i;
            s.Text(mini, TextX, y, SeasonCalendar.Format(m.DateDay, game.Season), 32);
            for (var l = 0; l < Math.Min(3, m.Lines.Length); l++)
                s.Text(mini, TextX, y + 7 + 7 * l, ManagerText.ForFont(m.Lines[l]), m.IsQuestion ? Colors.Yellow : Colors.White);
            if (m.IsQuestion)
            {
                Widgets.Button(s, Assets, YesButton(i).X, YesButton(i).Y, "Ja");
                Widgets.Button(s, Assets, NoButton(i).X, NoButton(i).Y, "Nein");
            }
            if (i < page.Count - 1)
                s.HLine(TextX - 4, y + Pitch - 3, Window.W - 2 * (TextX - Window.X - 4), 1);
        }
    }
}
