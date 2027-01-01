using System.Diagnostics;
using System.Runtime.CompilerServices;
using EishockeyManager.Formats;
using EishockeyManager.UI;
using EishockeyManager.UI.BugReport;
using EishockeyManager.UI.Screens;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using UiKey = EishockeyManager.UI.Key;
using XnaKeys = Microsoft.Xna.Framework.Input.Keys;

namespace EishockeyManager.Desktop;

/// <summary>
/// Fenster für das Spiel. Die Oberfläche rendert in einen 320×240-Palettenpuffer, der hier
/// ganzzahlig skaliert und mittig dargestellt wird (F11 = Vollbild, F8 = Ton aus/an, F12 = Fehler melden).
/// </summary>
public sealed class DesktopGame : Game
{
    private const int DefaultScale = 3;

    private static readonly (XnaKeys Xna, UiKey Ui)[] KeyMap =
    [
        (XnaKeys.Enter, UiKey.Enter), (XnaKeys.Escape, UiKey.Escape), (XnaKeys.Back, UiKey.Backspace),
        (XnaKeys.Space, UiKey.Space), (XnaKeys.Up, UiKey.Up), (XnaKeys.Down, UiKey.Down),
        (XnaKeys.Left, UiKey.Left), (XnaKeys.Right, UiKey.Right),
        (XnaKeys.PageUp, UiKey.PageUp), (XnaKeys.PageDown, UiKey.PageDown),
    ];

    private readonly GraphicsDeviceManager _graphics;
    private readonly WindowMode _windowMode = new(Surface.Width * DefaultScale, Surface.Height * DefaultScale);
    private readonly InputQueue<XnaKeys> _queue = new();
    private SdlEvents? _events;
    private readonly InputExpiry _expiry = new();
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private volatile StrongBox<Rect>? _windowArea; // für den Thread der Ordnerwahl
    private ScreenHost? _host;
    private GameFolderNotice? _notice;
    private string? _dropped;
    private readonly Surface _surface = new();
    private readonly InputState _input = new();
    private readonly ScreenTransition _transition = ScreenTransition.ForDesktop(); // M-K9, 0x0C5CE
    private TimeSpan _now;
    private readonly byte[] _rgba = new byte[Surface.Width * Surface.Height * 4];
    private AudioOutput? _audio;
    private SpriteBatch? _batch;
    private Texture2D? _texture;
    private MouseState _previousMouse;
    private Rectangle _target;

    private GameData? _game;
    private readonly BugReportControl _bugReport;
    private string _startProblem = "";

    /// <param name="game">Der Spielordner; null: zuerst die Meldung <see cref="GameFolderNotice"/> mit Ordnerwahl.</param>
    /// <param name="report">Berichte bei F12 und nach einem Absturz.</param>
    /// <param name="problem">Meldung für den Fall, dass <paramref name="game"/> fehlt.</param>
    public DesktopGame(GameData? game, BugReportControl report, string problem = "")
    {
        _bugReport = report;
        report.Scene = () => (_input, _notice is null ? _host : null, _notice is null ? "" : _startProblem);
        SettingsSync.Load();
        var error = problem;
        if (game is null || !TryBegin(game, out error))
            ShowNotice(error);
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = Surface.Width * DefaultScale,
            PreferredBackBufferHeight = Surface.Height * DefaultScale,
            IsFullScreen = GameSettings.Current.Fullscreen,
            HardwareModeSwitch = WindowMode.SwitchesDisplayMode,
        };
        IsMouseVisible = true;
        Window.AllowUserResizing = true;
        Window.Title = "Eishockey Manager Redone";
        Window.FileDrop += (_, e) =>
        {
            if (_bugReport.Window is null) // sonst wirkte der Ordner nach dem Schließen auf die Meldung darunter
                _dropped = e.Files.FirstOrDefault();
        };
        Window.TextInput += (_, e) =>
        {
            if (!char.IsControl(e.Character))
                _queue.Type(e.Character);
        };
        Window.KeyDown += (_, e) => _queue.KeyDown(e.Key, _queue.IsDown(XnaKeys.LeftControl) || _queue.IsDown(XnaKeys.RightControl));
        Window.KeyUp += (_, e) => _queue.KeyUp(e.Key);
    }

    protected override void LoadContent()
    {
        _events = SdlEvents.TryAttach(_queue);
        _batch = new SpriteBatch(GraphicsDevice);
        _texture = new Texture2D(GraphicsDevice, Surface.Width, Surface.Height);
        if (_host is not null)
            StartContent();
    }

    /// <summary>Baut die Oberfläche mit den Originaldateien auf; scheitert das (z. B. em.exe fehlt), die Meldung statt Absturz.</summary>
    private bool TryBegin(GameData game, out string error)
    {
        try
        {
            _host = new ScreenHost(new Assets(game));
            _game = game;
            error = "";
            return true;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            error = $"Die Dateien in '{game.RootDirectory}' lassen sich nicht lesen: {ex.Message}";
            return false;
        }
    }

    private void StartContent()
    {
        _host!.Show(new TitleScreen(_host));
        _audio = AudioOutput.Create(_game!);
        SettingsSync.Apply(_audio.Mixer, _host.Current); // startet die Musik
    }

    protected override void Update(GameTime gameTime)
    {
        var mouse = Mouse.GetState();
        if (_events is null)
            QueueMouseChanges(mouse);
        if (_expiry.Update(_clock.Elapsed, (object?)_bugReport.Window ?? (object?)_notice ?? _host?.Current))
            _queue.DropCompleted();
        var frame = _queue.Next(IsActive, mouse.LeftButton == ButtonState.Pressed, mouse.RightButton == ButtonState.Pressed);

        ReadInput(frame, mouse); // vor dem Umschalten: Die Mausstelle gilt für die Darstellung, die der Spieler gesehen hat
        if (frame.Pressed(XnaKeys.F11))
            SettingsSync.ToggleFullscreen();
        if (frame.Pressed(XnaKeys.F8))
            _audio?.Mixer.ToggleMute();
        SettingsSync.ApplyWindow(_graphics, Window, _windowMode);
        SettingsSync.Apply(_audio?.Mixer, _host?.Current);

        var held = new BugReportKeys(frame.Pressed(XnaKeys.F12), frame.PressedWithControl(XnaKeys.Enter), _queue.IsDown(XnaKeys.Back), frame.AnyKey,
            _bugReport.Window is not null && frame.PressedWithControl(XnaKeys.V) ? SdlEvents.ClipboardText() : "");
        var window = new BugReportWindowInfo(Window.ClientBounds.Width, Window.ClientBounds.Height, _notice is null ? "" : _startProblem);
        if (_bugReport.Update(_input, held, _surface, _notice is null ? _host : null, window))
        {
            // Das Spiel steht: Bildschirm und Meldung bekommen weder Eingabe noch Zeit.
        }
        else if (_notice is not null)
            UpdateNotice();
        else
        {
            if (!IsActive)
                _host!.CancelButton(); // ohne Fokus gilt die Taste als losgelassen, der Knopf soll dann nicht wirken
            _host!.Update(_input);
            _bugReport.AfterScreen(_host);
            _now = gameTime.TotalGameTime;
            _transition.Observe(_host, _now);
            if (_host.ExitRequested)
                Exit();
        }

        _audio?.Pump();

        _previousMouse = mouse;
        base.Update(gameTime);
    }

    /// <summary>Überträgt die Eingaben eines Bilds auf das Raster des Spiels.</summary>
    private void ReadInput(InputFrame<XnaKeys> frame, MouseState mouse)
    {
        UpdateTarget();
        _input.Reset();
        if (_target.Width > 0)
        {
            var (x, y) = frame.Position((mouse.X, mouse.Y));
            _input.MouseX = (x - _target.X) * Surface.Width / _target.Width;
            _input.MouseY = (y - _target.Y) * Surface.Height / _target.Height;
        }
        _input.LeftClick = frame.LeftClick;
        _input.LeftDown = frame.LeftDown;
        _input.RightClick = frame.RightClick;
        _input.RightDown = frame.RightDown;
        _input.Wheel = Math.Sign(mouse.ScrollWheelValue - _previousMouse.ScrollWheelValue);
        foreach (var (xna, ui) in KeyMap)
            if (frame.Pressed(xna))
                _input.Keys.Add(ui);
        _input.Text = frame.Text;
    }

    /// <summary>Ersatz ohne <see cref="SdlEvents"/>: Maustasten aus dem Vergleich mit dem vorigen Bild; sehr kurze Klicks gehen dann verloren.</summary>
    private void QueueMouseChanges(MouseState mouse)
    {
        _queue.Move(mouse.X, mouse.Y);
        Queue(MouseButton.Left, mouse.LeftButton, _previousMouse.LeftButton);
        Queue(MouseButton.Right, mouse.RightButton, _previousMouse.RightButton);

        void Queue(MouseButton button, ButtonState now, ButtonState before)
        {
            if (now == before)
                return;
            if (now == ButtonState.Pressed)
                _queue.ButtonDown(button, mouse.X, mouse.Y);
            else
                _queue.ButtonUp(button, (mouse.X, mouse.Y));
        }
    }

    /// <summary>Meldung „Spielordner fehlt“: Wahl entgegennehmen und bei gültigem Ordner das Spiel starten.</summary>
    private void UpdateNotice()
    {
        var client = Window.ClientBounds;
        _windowArea = new StrongBox<Rect>(new Rect(client.X, client.Y, client.Width, client.Height));
        if (_dropped is not null)
        {
            _notice!.Offer(_dropped);
            _dropped = null;
        }
        _notice!.Update(_input);
        if (_notice.ExitRequested)
            Exit();
        else if (_notice.Chosen is { } chosen)
        {
            _notice.Dispose();
            if (TryBegin(chosen, out var error))
            {
                _notice.Remember();
                _notice = null;
                StartContent();
            }
            else
                ShowNotice(error);
        }
    }

    private void ShowNotice(string error)
    {
        _startProblem = error;
        _notice = new GameFolderNotice(error, cancel => FolderPicker.Pick(cancel, _windowArea?.Value));
    }

    protected override void Draw(GameTime gameTime)
    {
        if (_bugReport.Window is { } report)
            report.Draw(_surface);
        else if (_notice is not null)
            _notice.Draw(_surface, _input.MouseX, _input.MouseY);
        else if (!_transition.Draw(_surface, _host!.Assets, _now))
            _host.Draw(_surface);
        _surface.ToRgba(_rgba);
        _texture!.SetData(_rgba);

        UpdateTarget(); // das Umschalten des Vollbilds hat die Zeichenfläche geändert
        GraphicsDevice.Clear(Color.Black);
        _batch!.Begin(samplerState: SamplerState.PointClamp);
        _batch.Draw(_texture, _target, Color.White);
        _batch.End();
        _bugReport.AfterDraw(_surface);
        base.Draw(gameTime);
        _expiry.Drawn();
    }

    /// <summary>Größte ganzzahlige Vergrößerung, die ins Fenster passt, mittig.</summary>
    private void UpdateTarget()
    {
        var w = GraphicsDevice.PresentationParameters.BackBufferWidth;
        var h = GraphicsDevice.PresentationParameters.BackBufferHeight;
        var scale = Math.Max(1, Math.Min(w / Surface.Width, h / Surface.Height));
        var tw = Surface.Width * scale;
        var th = Surface.Height * scale;
        _target = new Rectangle((w - tw) / 2, (h - th) / 2, tw, th);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _notice?.Dispose(); // Fenster geschlossen, während die Ordnerwahl offen ist: Dialog mitschließen
            _events?.Dispose();
            _texture?.Dispose();
            _batch?.Dispose();
            _audio?.Dispose();
        }
        base.Dispose(disposing);
    }
}
