using System.Globalization;
using System.Text;
using System.Text.Json;
using EishockeyManager.Core;

namespace EishockeyManager.UI.BugReport;

/// <summary>[REMAKE] Gesicherter Stand am Anfang eines Tages (unmittelbar vor dem Aufbau seines ersten Hauptmenüs).</summary>
public sealed record DayStart(int Season, int Day, byte[] Save);

/// <summary>
/// [REMAKE] Protokoll für den Fehlerbericht: die letzten Eingaben und der Spielstand am Anfang des laufenden und des vorigen Tages, nur im
/// Speicher. Liest den Spielstand, ändert nichts und zieht keinen Zufall.
/// </summary>
/// <remarks>
/// Ein Tag beginnt hier mit seinem ersten Hauptmenü: Von dort führen die folgenden Eingaben zum selben Bildschirm, weil auch das Laden
/// im Hauptmenü endet. Gesichert wird vor dessen Aufbau: Er löscht das Kennzeichen „neue Nachricht“, und das geladene Hauptmenü hätte
/// sonst keine Nachrichtenleiste. Bildschirme zwischen „Tag weiter“ und dem nächsten Hauptmenü gehören deshalb noch zum alten Tag.
/// Zeitgesteuerte Bildschirme (Live-Spiel, Kurzmeldungen) zählen Bilder, keine Uhrzeit; die Bildnummer je Eingabe macht das
/// Nachspielen genau.
/// </remarks>
public sealed class InputRecorder
{
    /// <summary>Höchstzahl der gemerkten Eingaben.</summary>
    public const int Capacity = 200;

    /// <summary>Höchstzahl der Stellen auf dem Weg einer gehaltenen Maustaste.</summary>
    private const int MaxPath = 2000;

    private sealed class Entry
    {
        public required long Frame { get; init; }
        public required string Screen { get; init; }
        public required (int Season, int Day)? Date { get; init; }
        public required int X { get; init; }
        public required int Y { get; init; }
        public required string What { get; init; }

        /// <summary>Anfang eines Tages statt einer Eingabe.</summary>
        public DayStart? Start { get; init; }

        /// <summary>Bilder, die eine Maustaste gedrückt blieb.</summary>
        public int Held { get; set; } = 1;

        /// <summary>Weg der Maus bei gedrückter Taste (Überstreichen im Training): Bilder nach dem Klick und neue Stelle.</summary>
        public List<(int After, int X, int Y)> Path { get; } = [];
    }

    private readonly LinkedList<Entry> _entries = [];
    private int _inputs;
    private long _frame;
    private Entry? _left, _right;
    private ((GameSession? Session, int Replacements) Game, int Season, int Day)? _day;
    private ScreenHost? _host;

    /// <summary>Stand am Anfang des laufenden Tages; null vor dem ersten Hauptmenü.</summary>
    public DayStart? Today { get; private set; }

    /// <summary>Stand am Anfang des vorigen Tages desselben Spiels; null am ersten Tag nach Spielstart oder Laden.</summary>
    public DayStart? Yesterday { get; private set; }

    /// <summary>Meldung, wenn sich der Tagesanfang nicht sichern ließ.</summary>
    public string? SaveError { get; private set; }

    /// <summary>Beginnen die gemerkten Eingaben spätestens mit dem laufenden Tag?</summary>
    public bool CoversToday => Today is { } today && _entries.Any(e => ReferenceEquals(e.Start, today));

    /// <summary>Merkt die Eingaben eines Bilds; vor <see cref="ScreenHost.Update"/> aufrufen.</summary>
    public void Record(InputState input, string screen, GameState? game)
    {
        _frame++;
        _left = Hold(_left, input.LeftDown, input.LeftClick, input);
        _right = Hold(_right, input.RightDown, input.RightClick, input);
        if (input.LeftClick)
            _left = Add("links");
        if (input.RightClick)
            _right = Add("rechts");
        if (input.Wheel != 0)
            Add("rad " + input.Wheel.ToString(CultureInfo.InvariantCulture));
        foreach (var key in input.Keys)
            Add("taste " + key);
        if (input.Text.Length > 0)
            Add("text " + JsonSerializer.Serialize(input.Text, TextJson));

        Entry Add(string what)
        {
            var entry = new Entry
            {
                Frame = _frame, Screen = screen, Date = game is null ? null : (game.Season, game.Day), X = input.MouseX, Y = input.MouseY,
                What = what,
            };
            _entries.AddLast(entry);
            _inputs++;
            Trim();
            return entry;
        }
    }

    private static readonly JsonSerializerOptions TextJson = new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private static Entry? Hold(Entry? entry, bool down, bool clicked, InputState input)
    {
        if (entry is null || clicked)
            return null;
        var (x, y) = entry.Path.Count > 0 ? (entry.Path[^1].X, entry.Path[^1].Y) : (entry.X, entry.Y);
        if ((x, y) != (input.MouseX, input.MouseY) && entry.Path.Count < MaxPath)
            entry.Path.Add((entry.Held, input.MouseX, input.MouseY));
        if (!down)
            return null; // auch die Stelle des Loslassens zählt: Knöpfe wirken erst dann
        entry.Held++;
        return entry;
    }

    /// <summary>Älteste Eingaben fallen weg; ein Tagesanfang bleibt nur, solange alle Eingaben danach noch da sind.</summary>
    private void Trim()
    {
        while (_inputs > Capacity)
        {
            if (_entries.First!.Value.Start is null)
                _inputs--;
            _entries.RemoveFirst();
        }
    }

    /// <summary>Beobachtet die Bildschirme von <paramref name="host"/>, um den Tagesanfang vor dem Aufbau des Hauptmenüs zu sichern.</summary>
    public void Attach(ScreenHost host)
    {
        if (ReferenceEquals(_host, host))
            return;
        if (_host is not null)
            _host.Showing -= OnShowing;
        _host = host;
        host.Showing += OnShowing;
    }

    private void OnShowing(Screen screen) => ObserveDay(_host!, screen);

    /// <summary>
    /// Vergisst Tagesanfang und Vortag, wenn sie nicht zum laufenden Spiel gehören (Spiel beendet, oder ein neues hatte noch kein
    /// Hauptmenü); vor dem Bericht aufrufen.
    /// </summary>
    public void DropOtherGame(ScreenHost? host)
    {
        if (host?.View.GameOrNull is not null && _day?.Game == host.GameKey)
            return;
        _day = null;
        Today = Yesterday = null;
        SaveError = null;
    }

    /// <summary>
    /// Sichert beim ersten Hauptmenü eines Tages den Stand. Ein anderes Spiel (Laden, Import, neues Spiel) beginnt von vorn, ein
    /// Rücksprung der Session nicht.
    /// </summary>
    /// <param name="screen">Bildschirm, der gerade sichtbar wird oder schon steht.</param>
    public void ObserveDay(ScreenHost host, Screen? screen)
    {
        if (screen is not Screens.MainMenuScreen || host.Session is not { Ended: false, InTransaction: false } session)
            return;
        var game = session.Game;
        var day = (host.GameKey, game.Season, game.Day);
        if (_day == day)
            return;
        var sameGame = _day?.Game == host.GameKey;
        _day = day;
        Yesterday = sameGame ? Today : null;
        Today = null;
        SaveError = null;
        try
        {
            Today = new DayStart(game.Season, game.Day, SaveGame.Save(game));
        }
        catch (Exception e) // ein nicht speicherbarer Stand darf das Spiel nicht anhalten, er steht im Bericht
        {
            SaveError = $"{e.GetType().Name}: {e.Message}";
            return;
        }
        _entries.AddLast(new Entry
        {
            Frame = _frame, Screen = nameof(Screens.MainMenuScreen), Date = (game.Season, game.Day), X = -1, Y = -1, What = "", Start = Today,
        });
    }

    /// <summary>
    /// Inhalt von <c>eingaben.txt</c>, älteste Eingabe zuerst; die letzte Zeile nennt Bild und Mausstelle beim Öffnen des Berichts bzw. beim Absturz.
    /// </summary>
    public string Format(string screen, GameState? game, int mouseX, int mouseY, string end = "Bericht geöffnet")
    {
        var text = new StringBuilder();
        text.Append(CultureInfo.InvariantCulture, $"# Letzte Eingaben (höchstens {Capacity}), älteste zuerst. Spalten mit Tabulator getrennt:\n");
        text.Append("# Bildnummer, Saison, Tag, Bildschirm, Maus x, Maus y, Eingabe. 60 Bilder = 1 Sekunde, Pausen im Berichtsfenster zählen nicht.\n");
        text.Append("# \"gehalten n\": Maustaste blieb n Bilder gedrückt; dahinter der Weg der Maus als Bilder nach dem Klick:x,y (n: beim Loslassen).\n");
        foreach (var e in _entries)
        {
            var date = Date(e.Date);
            var what = e.Start is { } start
                ? "= Tagesanfang" + (ReferenceEquals(start, Today) ? " (tagesanfang.ems)" : ReferenceEquals(start, Yesterday) ? " (vortag.ems)" : "")
                : e.What;
            text.Append(CultureInfo.InvariantCulture, $"{e.Frame}\t{date}\t{e.Screen}\t{e.X}\t{e.Y}\t{what}");
            if (e.Held > 1 || e.Path.Count > 0)
                text.Append(CultureInfo.InvariantCulture, $" gehalten {e.Held}");
            foreach (var (after, x, y) in e.Path)
                text.Append(CultureInfo.InvariantCulture, $" {after}:{x},{y}");
            text.Append('\n');
        }
        text.Append(CultureInfo.InvariantCulture,
            $"{_frame}\t{Date(game is null ? null : (game.Season, game.Day))}\t{screen}\t{mouseX}\t{mouseY}\t= {end}\n");
        return text.ToString();

        static string Date((int Season, int Day)? date) =>
            date is { } d ? string.Create(CultureInfo.InvariantCulture, $"{d.Season}\t{d.Day}") : "-\t-";
    }
}
