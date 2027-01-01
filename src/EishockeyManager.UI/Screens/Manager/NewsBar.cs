using EishockeyManager.Core;
using EishockeyManager.Formats;

namespace EishockeyManager.UI.Screens.ManagerArea;

/// <summary>
/// Nachrichtenleiste (kb\6) unten im Hauptmenü bei einer neuen Nachricht oder nach einem Klick auf den Managerkopf (Bedingung:
/// <see cref="MainMenuScreen"/>; Aussehen UI-Video 15:10) und im Fenster „Saisonende“:
/// Kopfzeile mit „Keine Nachricht für Sie vorhanden.“ bzw. der Nachricht, darunter das weiße Textfeld, rechts ▲▼ zum Blättern.
/// </summary>
/// <remarks>
/// [ORIGINAL] 0x4B5F4 ist eine eigene Warteschleife (Datei 0x4B7F6–0x4B956): Solange die Leiste steht, wirkt nur die linke Taste – auf den
/// Pfeilen blättert sie, oberhalb von y 201 schließt sie die Leiste (und tut sonst nichts), auf der Leiste selbst bleibt sie ohne Folge.
/// Danach steht wieder da, was vorher unten stand (Datei 0x4B97C–0x4B9A5). [REMAKE] Enter und Escape schließen ebenfalls, das Mausrad
/// blättert, und ein Klick auf den Text öffnet den Posteingang (die Kachel „Neuer“ dagegen die Spielvorbereitung).
/// </remarks>
public static class NewsBar
{
    public const int Graphic = 6;
    /// <summary>[ORIGINAL] 314 × 38 ab (3 | 201) (Datei 0x4B6C3–0x4B6E8).</summary>
    public static readonly Rect Area = new(3, 201, 314, 38);

    /// <summary>Klickflächen der Pfeile. [ORIGINAL] Datei 0x4B827–0x4B84F: x &gt; 300, 208 &lt; y &lt; 230; ab y 220 der untere.</summary>
    public static readonly Rect ScrollUp = new(301, 209, 19, 11);
    /// <inheritdoc cref="ScrollUp"/>
    public static readonly Rect ScrollDown = new(301, 220, 19, 10);

    private const byte TextColor = 0;
    private const byte DateColorWithNext = 0x11;

    /// <summary>Gezeigte Nachricht (Index im Posteingang) je Manager.</summary>
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ManagerFinance, StrongBox> Cursor = new();

    private sealed class StrongBox { public int Value = -1; public int Count = -1; public Message? Newest; public Message? Oldest; public readonly NewsBarArrows Arrows = new(); }

    /// <summary>
    /// Nachrichten des Zuges. [ORIGINAL] Der Bundestrainer hat keine (die Sätze nennen Manager 0–3, verglichen wird mit DGROUP 0xA70D = 5,
    /// Datei 0x4B9F0–0x4BA0B): Seine Leiste zeigt „Keine Nachricht …“, nicht die Post des Vereinsmanagers.
    /// </summary>
    private static IReadOnlyList<Message> Messages(GameState game) =>
        game.National.NationalCoachMenu ? [] : game.Finances.Inbox(game.ActiveManager);

    /// <summary>Die Leiste wird geöffnet: Sie beginnt beim ersten Satz ([ORIGINAL] Datei 0x4B68C–0x4B69C).</summary>
    public static void Open(GameState game)
    {
        if (game.National.NationalCoachMenu)
            return;
        var box = Of(game);
        box.Value = -1;
        box.Arrows.Release();
    }

    /// <summary>Schließt diese Eingabe die offene Leiste?</summary>
    public static bool Closes(InputState input) =>
        input.Pressed(Key.Escape) || input.Pressed(Key.Enter) || (input.LeftClick && input.MouseY < Area.Y);

    private static StrongBox Of(GameState game) => Cursor.GetValue(game.Finance(game.ActiveManager), _ => new StrongBox());

    /// <summary>
    /// Index der gezeigten Nachricht: zuletzt gewählte, sonst die im ersten Satz des Managers (steht im Posteingang zuletzt). [ORIGINAL]
    /// Das Hauptmenü ruft die Leiste 0x4B5F4 mit 0xFF (Datei 0x45291): Sie beginnt beim ersten Satz (Datei 0x4B69A → 0x4B9CD) und
    /// blättert von dort. Ein Feld „gelesen“ gibt es nicht. Ändert sich der Speicher, beginnt die Anzeige wieder beim ersten Satz.
    /// </summary>
    public static int Shown(GameState game)
    {
        var inbox = Messages(game);
        var box = Of(game);
        var newest = inbox.Count > 0 ? inbox[^1] : null;
        var oldest = inbox.Count > 0 ? inbox[0] : null;
        // Fällt an einem Tag eine Meldung weg und kommt eine neue hinzu, bleibt die Anzahl gleich, der
        // Index zeigte aber auf eine andere Nachricht. Deshalb gilt auch eine andere erste bzw. letzte Nachricht als „Speicher
        // geändert“.
        if (box.Value < 0 || box.Value >= inbox.Count || box.Count != inbox.Count
            || !ReferenceEquals(box.Newest, newest) || !ReferenceEquals(box.Oldest, oldest))
        {
            box.Value = inbox.Count - 1;
            box.Count = inbox.Count;
            box.Newest = newest;
            box.Oldest = oldest;
        }
        return box.Value;
    }

    /// <summary>Verarbeitet Klicks auf die Leiste; true, wenn die Eingabe verbraucht wurde.</summary>
    public static bool Update(ScreenHost host, Screen menu, InputState input)
    {
        var game = host.View.Game;
        if (Messages(game).Count == 0)
            return false;
        var arrows = Of(game).Arrows;
        if (arrows.Update(input) is var step and not 0)
            return Scroll(game, step);
        if (arrows.Pressed != 0 || !input.Clicked(Area) || NewsBarArrows.At(input) != 0)
            return false;
        host.Show(new InboxScreen(host, menu));
        return true;
    }

    private static bool Scroll(GameState game, int delta)
    {
        var count = Messages(game).Count;
        if (count > 0)
            Of(game).Value = Math.Clamp(Shown(game) + delta, 0, count - 1);
        return true;
    }

    public static void Draw(Surface s, Assets assets, GameState game)
    {
        var inbox = Messages(game);
        if (inbox.Count == 0)
            Draw(s, assets, (Message?)null);
        else
            Draw(s, assets, inbox[Shown(game)], Shown(game) > 0, Of(game).Arrows.Pressed);
    }

    /// <summary>
    /// Zeichnet die Leiste mit einer Nachricht oder „Keine Nachricht …“. <paramref name="hasNext"/>: ▲ führt zu einer weiteren Nachricht;
    /// <paramref name="pressed"/>: gedrückt gehaltener Pfeil (<see cref="NewsBarArrows.Pressed"/>).
    /// </summary>
    public static void Draw(Surface s, Assets assets, Message? message, bool hasNext = false, int pressed = 0)
    {
        var mini = assets.Mini;
        s.Blit(assets.Image(Graphic), new Rect(0, 0, Area.W, Area.H), Area.X, Area.Y);
        // [ORIGINAL] Datei 0x4B852–0x4B88B: gedrückter Pfeil aus kb\6 (24 + 12 · unten | 39), 12 × 9, nach (303 | 209 + 10 · unten).
        if (pressed != 0)
            s.Blit(assets.Image(Graphic), new Rect(pressed > 0 ? 36 : 24, 39, 12, 9), 303, pressed > 0 ? 219 : 209);
        const int center = 159; // [ORIGINAL] Mitte der Zeilen x ≈ 158 (`file37a_1`: Zeile 1 x 95–221, Zeile 2 x 133–183 → Mitte 159 bei zentrierter Abrundung), nicht die Mitte der Leiste
        if (message is null)
        {
            s.TextCentered(mini, center, 207, "Keine Nachricht für Sie vorhanden.", TextColor);
            return;
        }
        // Zeichnen und Öffnen des Posteingangs ändern nichts (AGENTS.md §4): kein Feld „gelesen“ im Original.
        // [ORIGINAL] Oberes Feld = Datum der Nachricht („6. Dez. 1993“), weißes Feld = Text in zwei zentrierten Zeilen (7 Zeilen
        // Abstand); DOSBox-Sitzung 2, `file37a_1`, A321: Datum Zeilen 208–212, Text 220–224 und 227–231, Mitte x ≈ 158.
        // [ORIGINAL] Datei 0x4B6F0–0x4B76D: Das Original bricht nicht um, sondern zeichnet die Zeilen der Nachricht (getrennt durch „^“)
        // je zentriert im Bereich x 0x10 … 0x12F (Mitte 159), erste Zeile Grundlinie 212 (Datum), danach + 12, dann + 7. Die Leiste
        // (Fläche bis y 238) fasst daher nur zwei Textzeilen (Grundlinien 224, 231).
        // [ORIGINAL] B07 (A779, A780): Die Zeilen der Nachricht (im Remake Message.Lines, im Original die „^“-Teile nach dem
        // Datum) stehen ohne Umbruch je zentriert untereinander, + 12 nach dem Datum, dann je + 7 (Datei 0x4B6F0–0x4B76D). Die
        // Texte des Spiels haben höchstens zwei Zeilen; mehr zeichnet das Original wie hier ohne Abschnitt. Einen Hinweis bei
        // einer Frage und einen Zähler „n/m“ zeichnet die Schleife nicht (`file37a_1`, `file46_6`: nur Datum, Zeilen, Pfeile).
        // [ORIGINAL] Datei 0x4B6FB–0x4B73C: Nur die erste Zeile wechselt die Farbe; sie ist 0x11, wenn der Manager einen Satz weiter hinten im
        // Speicher hat (Suche 0x4B9CD aufwärts), sonst 0.
        s.TextCentered(mini, center, DateY, SeasonCalendar.FormatShort(message.DateDay, message.Season), hasNext ? DateColorWithNext : TextColor);
        var y = TextY;
        foreach (var line in message.Lines)
        {
            s.TextCentered(mini, center, y, ManagerText.ForFont(line), TextColor);
            y += LineStep;
        }
    }

    private const int DateY = 207;
    private const int TextY = 220;
    private const int LineStep = 7;
}

/// <summary>
/// Pfeile ▲▼ der Nachrichtenleiste. [ORIGINAL] Datei 0x4B827–0x4B944: Beim Drücken erscheint der gedrückte Pfeil; die Leiste mit der nächsten
/// Nachricht wird erst neu gezeichnet, wenn die Taste losgelassen ist oder die Maus den Pfeil verlässt (x ≤ 300 oder außerhalb y 209–218 bzw.
/// 220–229, Datei 0x4B8CB–0x4B8F4). Auf Zeile 219 trifft der Klick ▲, gehalten wird er dort nicht. Danach blättert erst ein neues Drücken.
/// </summary>
public sealed class NewsBarArrows
{
    private static readonly Rect HoldUp = NewsBar.ScrollUp with { H = 10 };

    /// <summary>Gedrückt gehaltener Pfeil: −1 = ▲, +1 = ▼, 0 = keiner.</summary>
    public int Pressed { get; private set; }

    /// <summary>Pfeil unter der Maus: −1 = ▲, +1 = ▼, 0 = keiner.</summary>
    public static int At(InputState input) => input.Hover(NewsBar.ScrollUp) ? -1 : input.Hover(NewsBar.ScrollDown) ? 1 : 0;

    /// <summary>Vergisst einen gehaltenen Pfeil (die Leiste wird neu geöffnet).</summary>
    public void Release() => Pressed = 0;

    /// <summary>
    /// Blättern dieser Eingabe im Posteingang: −1 = ▲, +1 = ▼, 0 = keins. [ORIGINAL] ▲ sucht den nächsten Satz des Managers nach oben, ▼ nach
    /// unten (Datei 0x4B893–0x4B8AC → 0x4B9CD); der Posteingang steht in umgekehrter Satzfolge. [REMAKE] Das Mausrad blättert ebenso.
    /// </summary>
    public int Update(InputState input)
    {
        var step = 0;
        if (Pressed != 0)
        {
            if (input.LeftDown && !input.LeftClick && Holds(Pressed, input))
                return 0;
            (step, Pressed) = (Pressed, 0);
        }
        if (input.LeftClick && At(input) is var arrow and not 0)
        {
            // [REMAKE] Ein Klick, der im selben Bild schon wieder losgelassen ist, wirkt sofort.
            if (input.LeftDown && Holds(arrow, input))
                Pressed = arrow;
            else
                step += arrow;
        }
        return input.Wheel != 0 && Pressed == 0 && input.Hover(NewsBar.Area) ? step - Math.Sign(input.Wheel) : step;
    }

    private static bool Holds(int arrow, InputState input) => input.Hover(arrow < 0 ? HoldUp : NewsBar.ScrollDown);
}
