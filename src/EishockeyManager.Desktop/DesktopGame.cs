using System.Text;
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
    private ScreenHost? _host;
    private GameFolderNotice? _notice;
    private string? _dropped;
    private readonly Surface _surface = new();
    private readonly InputState _input = new();
    private readonly ScreenTransition _transition = ScreenTransition.ForDesktop(); // M-K9, 0x0C5CE
    private TimeSpan _now;
    private readonly byte[] _rgba = new byte[Surface.Width * Surface.Height * 4];
    private readonly StringBuilder _typed = new();
    private AudioOutput? _audio;
    private SpriteBatch? _batch;
    private Texture2D? _texture;
    private MouseState _previousMouse;
    private KeyboardState _previousKeys;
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
                _typed.Append(e.Character);
        };
    }

    protected override void LoadContent()
    {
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
        SettingsSync.Apply(_graphics, _audio.Mixer, _host.Current); // startet die Musik
    }

    protected override void Update(GameTime gameTime)
    {
        var mouse = Mouse.GetState();
        var keys = Keyboard.GetState();
        bool Pressed(XnaKeys k) => keys.IsKeyDown(k) && !_previousKeys.IsKeyDown(k);

        if (Pressed(XnaKeys.F11))
            SettingsSync.ToggleFullscreen();
        if (Pressed(XnaKeys.F8))
            _audio?.Mixer.ToggleMute();
        SettingsSync.Apply(_graphics, _audio?.Mixer, _host?.Current);

        UpdateTarget();
        _input.Reset();
        if (_target.Width > 0)
        {
            _input.MouseX = (mouse.X - _target.X) * Surface.Width / _target.Width;
            _input.MouseY = (mouse.Y - _target.Y) * Surface.Height / _target.Height;
        }
        _input.LeftClick = IsActive && mouse.LeftButton == ButtonState.Pressed && _previousMouse.LeftButton == ButtonState.Released;
        _input.LeftDown = IsActive && mouse.LeftButton == ButtonState.Pressed;
        _input.RightClick = IsActive && mouse.RightButton == ButtonState.Pressed && _previousMouse.RightButton == ButtonState.Released;
        _input.RightDown = IsActive && mouse.RightButton == ButtonState.Pressed;
        _input.Wheel = Math.Sign(mouse.ScrollWheelValue - _previousMouse.ScrollWheelValue);
        foreach (var (xna, ui) in KeyMap)
            if (Pressed(xna))
                _input.Keys.Add(ui);
        _input.Text = _typed.ToString();
        _typed.Clear();

        var held = new BugReportKeys(Pressed(XnaKeys.F12), keys.IsKeyDown(XnaKeys.LeftControl) || keys.IsKeyDown(XnaKeys.RightControl),
            keys.IsKeyDown(XnaKeys.Back), keys.GetPressedKeyCount() > 0);
        var window = new BugReportWindowInfo(Window.ClientBounds.Width, Window.ClientBounds.Height, _notice is null ? "" : _startProblem);
        if (_bugReport.Update(_input, held, _surface, _notice is null ? _host : null, window))
        {
            // Das Spiel steht: Bildschirm und Meldung bekommen weder Eingabe noch Zeit.
        }
        else if (_notice is not null)
            UpdateNotice();
        else
        {
            _host!.Update(_input);
            _bugReport.AfterScreen(_host);
            _now = gameTime.TotalGameTime;
            _transition.Observe(_host, _now);
            if (_host.ExitRequested)
                Exit();
        }

        _audio?.Pump();

        _previousMouse = mouse;
        _previousKeys = keys;
        base.Update(gameTime);
    }

    /// <summary>Meldung „Spielordner fehlt“: Wahl entgegennehmen und bei gültigem Ordner das Spiel starten.</summary>
    private void UpdateNotice()
    {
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
        _notice = new GameFolderNotice(error, FolderPicker.Pick);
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

        GraphicsDevice.Clear(Color.Black);
        _batch!.Begin(samplerState: SamplerState.PointClamp);
        _batch.Draw(_texture, _target, Color.White);
        _batch.End();
        _bugReport.AfterDraw(_surface);
        base.Draw(gameTime);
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
            _texture?.Dispose();
            _batch?.Dispose();
            _audio?.Dispose();
        }
        base.Dispose(disposing);
    }
}
