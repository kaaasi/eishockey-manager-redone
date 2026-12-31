using System.Text;
using EishockeyManager.Formats;
using EishockeyManager.UI.Screens;

namespace EishockeyManager.UI.BugReport;

/// <summary>Tasten des Berichtsfensters, die <see cref="InputState"/> nicht kennt.</summary>
/// <param name="Open">F12 wurde in diesem Bild gedrückt.</param>
/// <param name="Control">Enter wurde mit Strg gedrückt.</param>
/// <param name="Backspace">Rücktaste ist gedrückt (auch gehalten).</param>
/// <param name="Any">Irgendeine Taste ist gedrückt (auch gehalten).</param>
/// <param name="Paste">Text der Zwischenablage, wenn in diesem Bild Strg+V gedrückt wurde; sonst leer oder null.</param>
public readonly record struct BugReportKeys(bool Open = false, bool Control = false, bool Backspace = false, bool Any = false, string? Paste = null);

/// <summary>
/// [REMAKE] Fenster „Fehler melden“: Textfeld mit Umbruch und Rollen, danach die Meldung mit dem Ablageort. Kein Bildschirm des Originals;
/// Rahmen und Schriften des Spiels, ohne Spielordner die eingebaute <see cref="EmergencyFont"/>.
/// </summary>
/// <remarks>
/// Gezeichnet wird mit der Standardpalette, nicht mit der des Bildschirms darunter: Manche Bildschirme färben sie um, das Fenster wäre
/// dann unlesbar. Das Bild darunter wird dafür einmal auf die ähnlichsten Farben umgerechnet; <c>bild.png</c> behält die echten Farben.
/// </remarks>
public sealed class BugReportWindow
{
    /// <summary>Höchstlänge des Textes.</summary>
    public const int MaxLength = 4000;

    /// <summary>So viele Bilder bleibt die Meldung mit dem Ablageort stehen (5 Sekunden), falls keine Taste kommt.</summary>
    public const int ConfirmationFrames = 300;

    public const string Title = "Fehler melden";
    public const string EmptyHint = "Bitte zuerst den Fehler beschreiben.";

    /// <summary>Die Tasten, wie sie im Fenster stehen.</summary>
    public static readonly IReadOnlyList<string> KeyHints = ["Strg+Enter: Speichern", "ESC: Abbrechen", "Enter: neue Zeile", "Strg+V: Einfügen"];

    /// <summary>Steht über dem Textfeld: Der Bericht wird nur abgelegt, das Spiel verschickt nichts.</summary>
    public const string LocalHint = "Der Bericht bleibt auf diesem Rechner.";

    public const string PasteCut = "Eingefügt, aber auf 4000 Zeichen gekürzt.";

    private const int RepeatDelay = 24, RepeatInterval = 3;

    private static readonly Rect Box = new(12, 16, 296, 208), Field = new(24, 52, 272, 128);
    private const int TextLeft = 29, TextTop = 56, TextWidth = 260;

    /// <summary>Farben ohne Spielordner, an denselben Stellen der Palette wie im Spiel (siehe <see cref="Colors"/>).</summary>
    private static readonly Palette EmergencyPalette = Palette.FromBytes(new byte[Palette.StoredLength])
        .WithColor(Colors.PanelFill, 40, 56, 160).WithColor(Colors.White, 243, 243, 243)
        .WithColor(Colors.Yellow, 255, 223, 32).WithColor(Colors.Red, 255, 97, 81);

    private readonly StringBuilder _text = new();
    private readonly Assets? _assets;
    private readonly byte[] _background;
    private readonly Dictionary<char, (bool Flow, int Width)> _glyphs = [];
    private int _backspaceFrames;
    private int _frames;
    private int _scroll; // Zeilen über dem Ende
    private string? _savedTo;
    private int _savedFrames;
    private bool _released; // seit dem Speichern waren alle Tasten einmal los

    /// <param name="shown">Bild beim Öffnen, bleibt unter dem Fenster stehen.</param>
    /// <param name="assets">Grafiken des Spiels oder null, solange der Spielordner fehlt.</param>
    public BugReportWindow(Surface shown, Assets? assets)
    {
        _assets = assets;
        _background = Remap(shown, assets?.Palette ?? EmergencyPalette);
    }

    public string Text => _text.ToString();

    /// <summary>Hinweis oder Fehler unter dem Textfeld.</summary>
    public string? Message { get; private set; }

    /// <summary>Ordner des geschriebenen Berichts; null, solange nicht gespeichert.</summary>
    public string? SavedTo => _savedTo;

    /// <summary>Das Fenster ist fertig (abgebrochen oder Meldung bestätigt).</summary>
    public bool Closed { get; private set; }

    /// <summary>Wertet ein Bild aus; <paramref name="send"/> schreibt den Bericht und liefert den Ordner.</summary>
    public void Update(InputState input, BugReportKeys keys, Func<string, string> send)
    {
        _frames++;
        if (_savedTo is not null)
        {
            var anyKey = input.Keys.Count > 0 || input.Text.Length > 0 || _released && keys.Any;
            _released |= !keys.Any;
            if (++_savedFrames >= ConfirmationFrames || anyKey || input.LeftClick || input.RightClick)
                Closed = true;
            return;
        }
        if (input.Pressed(Key.Escape))
        {
            Closed = true;
            return;
        }

        foreach (var c in input.Text)
            Append(c);
        Paste(keys.Paste);
        _backspaceFrames = keys.Backspace ? _backspaceFrames + 1 : 0;
        if (input.Pressed(Key.Backspace) || _backspaceFrames > RepeatDelay && _backspaceFrames % RepeatInterval == 0)
            RemoveLast();
        if (input.Pressed(Key.Enter))
        {
            if (keys.Control)
            {
                Send(send);
                return;
            }
            Append('\n');
        }
        Scroll(input);
    }

    private void Append(char c)
    {
        if (_text.Length >= MaxLength || c != '\n' && char.IsControl(c))
            return;
        _text.Append(c);
        _scroll = 0;
        Message = null;
    }

    /// <summary>Hängt den Text der Zwischenablage an: Zeilenenden vereinheitlicht, Tabulator als Leerzeichen, höchstens bis <see cref="MaxLength"/>.</summary>
    private void Paste(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return;
        text = text.Replace("\r\n", "\n").Replace('\r', '\n').Replace('\t', ' ');
        var room = MaxLength - _text.Length;
        var cut = text.Length > room;
        if (cut)
            text = text[..(room > 0 && char.IsHighSurrogate(text[room - 1]) ? room - 1 : room)]; // kein halbes Zeichen am Ende
        foreach (var c in text)
            Append(c);
        if (cut)
            Message = PasteCut;
    }

    private void RemoveLast()
    {
        if (_text.Length == 0)
            return;
        var length = _text.Length > 1 && char.IsLowSurrogate(_text[^1]) && char.IsHighSurrogate(_text[^2]) ? 2 : 1;
        _text.Remove(_text.Length - length, length);
        _scroll = 0;
        Message = null;
    }

    private void Send(Func<string, string> send)
    {
        if (string.IsNullOrWhiteSpace(Text))
        {
            Message = EmptyHint;
            return;
        }
        try
        {
            _savedTo = send(Text);
        }
        catch (Exception e) // der Text bleibt stehen, das Spiel läuft weiter
        {
            Message = "Nicht gespeichert: " + BugReportText.WriteProblem(e);
        }
    }

    private void Scroll(InputState input)
    {
        var delta = input.Wheel * 2;
        if (input.Pressed(Key.Up)) delta++;
        if (input.Pressed(Key.Down)) delta--;
        if (input.Pressed(Key.PageUp)) delta += VisibleLines - 1;
        if (input.Pressed(Key.PageDown)) delta -= VisibleLines - 1;
        if (delta != 0)
            _scroll = Math.Clamp(_scroll + delta, 0, Math.Max(0, Lines().Count - VisibleLines));
    }

    /// <summary>Umgebrochener Text.</summary>
    public IReadOnlyList<string> Lines() => BugReportText.Wrap(Text, TextWidth, Measure);

    /// <summary>Erste sichtbare Zeile des umgebrochenen Textes.</summary>
    public int FirstVisibleLine => Math.Max(0, Lines().Count - VisibleLines - _scroll);

    public int VisibleLines => (Field.H - 6) / LineHeight;

    private int LineHeight => _assets is null ? EmergencyFont.LineHeight : _assets.Flow.Height + 2;

    private int Measure(string text)
    {
        var width = 0;
        foreach (var c in text)
            width += Glyph(c).Width;
        return width;
    }

    /// <summary>Schrift und Breite eines Zeichens, gemerkt: Der Umbruch misst in jedem Bild den ganzen Text.</summary>
    private (bool Flow, int Width) Glyph(char c)
    {
        if (!_glyphs.TryGetValue(c, out var glyph))
        {
            var flow = _assets is not null && InFlow(c);
            _glyphs[c] = glyph = (flow, flow ? _assets!.Flow.Measure(c.ToString()) : EmergencyFont.Measure(Substitute(c)));
        }
        return glyph;
    }

    /// <summary>Zeichnet Text; was der Zeichensatz des Spiels nicht kennt, kommt aus <see cref="EmergencyFont"/>.</summary>
    private void Line(Surface s, int x, int y, string text, byte color)
    {
        foreach (var c in text)
            x = Glyph(c).Flow
                ? s.Text(_assets!.Flow, x, y, c.ToString(), color)
                : EmergencyFont.Draw(s, x, _assets is null ? y : y - 1, Substitute(c), color);
    }

    /// <summary>Hat der Zeichensatz des Spiels ein sichtbares Bild für das Zeichen? An einigen Stellen liegen Umlaute oder nichts.</summary>
    private bool InFlow(char c)
    {
        if (char.IsSurrogate(c)) // halbes Zeichen (Emoji): GameText.Encode wirft dafür
            return false;
        var code = GameText.Encode(c.ToString());
        return c is ' ' or '?' || code is [not (byte)'?'] && _assets!.Flow[code[0]].Pixels.Contains(true);
    }

    /// <summary>Nächstes Gegenstück für typografische Zeichen, die auch <see cref="EmergencyFont"/> fehlen; sonst zeichnet sie „?“.</summary>
    private static string Substitute(char c) => c switch
    {
        '„' or '“' or '”' or '»' or '«' => "\"",
        '‚' or '‘' or '’' or '´' => "'",
        '–' or '—' => "-",
        '…' => "...",
        '€' => "EUR",
        _ => c.ToString(),
    };

    public void Draw(Surface s)
    {
        s.Palette = _assets?.Palette ?? EmergencyPalette;
        _background.CopyTo(s.Pixels, 0);
        if (_assets is null)
        {
            s.Fill(Box, Colors.PanelFill);
            s.Outline(Box, Colors.White);
        }
        else
            Widgets.Frame(s, _assets, Box, FrameStyle.Gray);
        Line(s, Box.X + (Box.W - Measure(Title)) / 2 + 1, 28, Title, Colors.Black);
        Line(s, Box.X + (Box.W - Measure(Title)) / 2, 27, Title, Colors.Yellow);

        if (_savedTo is not null)
        {
            DrawConfirmation(s, _savedTo);
            return;
        }
        Line(s, Box.X + (Box.W - Measure(LocalHint)) / 2, 40, LocalHint, Colors.White);
        s.Fill(Field, Colors.Black);
        s.Outline(Field, Colors.White);
        var lines = Lines();
        var first = FirstVisibleLine;
        for (var i = 0; i < VisibleLines && first + i < lines.Count; i++)
        {
            var y = TextTop + i * LineHeight;
            Line(s, TextLeft, y, lines[first + i], Colors.White);
            if (first + i == lines.Count - 1 && _frames / 30 % 2 == 0)
                s.Fill(new Rect(TextLeft + Measure(lines[^1]), y, 1, LineHeight - 2), Colors.Yellow);
        }
        if (first > 0)
            Marker(s, Field.Y + 4, up: true);
        if (first + VisibleLines < lines.Count)
            Marker(s, Field.Bottom - 7, up: false);

        if (Message is { } message)
        {
            var wrapped = BugReportText.Wrap(message, TextWidth, Measure);
            for (var i = 0; i < Math.Min(2, wrapped.Count); i++)
                Line(s, TextLeft, 183 + i * LineHeight, wrapped[i], Colors.Yellow);
        }
        else
        {
            Line(s, TextLeft, 183, KeyHints[0], Colors.White);
            Line(s, TextLeft + TextWidth - Measure(KeyHints[1]), 183, KeyHints[1], Colors.White);
            Line(s, TextLeft, 183 + LineHeight, KeyHints[2], Colors.White);
            Line(s, TextLeft + TextWidth - Measure(KeyHints[3]), 183 + LineHeight, KeyHints[3], Colors.White);
        }
    }

    /// <summary>Kleines Dreieck am rechten Rand des Textfelds: davor bzw. danach steht noch Text.</summary>
    private static void Marker(Surface s, int y, bool up)
    {
        for (var i = 0; i < 3; i++)
            s.HLine(Field.Right - 7 - (up ? i : 2 - i), y + i, 2 * (up ? i : 2 - i) + 1, Colors.Yellow);
    }

    private void DrawConfirmation(Surface s, string directory)
    {
        Line(s, TextLeft, 60, "Danke! Der Bericht liegt in:", Colors.White);
        var y = 60 + 2 * LineHeight;
        // Ein Pfad steht einheitlich in einer Schrift: Der Zeichensatz des Spiels kennt weder „_“ noch den umgekehrten Schrägstrich.
        foreach (var line in BugReportText.WrapPath(directory, TextWidth / EmergencyFont.GlyphWidth).Take(8))
        {
            EmergencyFont.Draw(s, TextLeft, y, line, Colors.Yellow);
            y += EmergencyFont.LineHeight;
        }
        Line(s, TextLeft, 190, "Weiter mit einer Taste", Colors.White);
    }

    /// <summary>Rechnet das Bild auf die ähnlichsten Farben der Zielpalette um; gleiche Farben bleiben unverändert.</summary>
    private static byte[] Remap(Surface shown, Palette target)
    {
        var map = new byte[Palette.ColorCount];
        for (var i = 0; i < map.Length; i++)
        {
            var (r, g, b) = shown.Palette[i];
            var best = int.MaxValue;
            for (var j = -1; j < map.Length; j++)
            {
                var candidate = j < 0 ? i : j; // derselbe Index zuerst
                var (tr, tg, tb) = target[candidate];
                var distance = (r - tr) * (r - tr) + (g - tg) * (g - tg) + (b - tb) * (b - tb);
                if (distance < best)
                    (best, map[i]) = (distance, (byte)candidate);
            }
        }
        return Array.ConvertAll(shown.Pixels, p => map[p]);
    }
}
