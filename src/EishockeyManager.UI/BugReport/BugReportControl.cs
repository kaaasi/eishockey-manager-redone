namespace EishockeyManager.UI.BugReport;

/// <summary>
/// [REMAKE] Fehlerbericht im laufenden Spiel: F12 hält das Spiel an und öffnet <see cref="BugReportWindow"/>. Verbindet Protokoll, Fenster und
/// Ablage; das Desktop-Programm ruft je Bild <see cref="Update"/> vor dem Bildschirm und <see cref="AfterScreen"/> danach auf.
/// </summary>
/// <remarks>
/// Solange <see cref="Update"/> true liefert, darf der Bildschirm keine Eingabe und keine Zeit bekommen. Spielstand und Zufall bleiben
/// unberührt: Der Bericht liest nur (<see cref="Core.SaveGame.Save(Core.GameState)"/>).
/// </remarks>
public sealed class BugReportControl
{
    private readonly BugReportWriter _writer;
    private readonly Func<DateTime> _clock;
    private BugReportCapture? _capture;
    private bool _muteMouse, _muteText;

    /// <param name="writer">Ablage; siehe <see cref="ForDesktop"/>.</param>
    /// <param name="clock">Uhr für den Ordnernamen (Tests); Standard: Ortszeit.</param>
    public BugReportControl(BugReportWriter writer, Func<DateTime>? clock = null)
    {
        _writer = writer;
        _clock = clock ?? (() => DateTime.Now);
    }

    /// <summary>Ablage im Programmordner, sonst im Benutzerprofil neben den Spielständen.</summary>
    public static BugReportControl ForDesktop() =>
        new(new BugReportWriter(AppContext.BaseDirectory, Path.GetDirectoryName(Screens.SaveLoad.SaveContext.UserDirectory)!));

    public InputRecorder Recorder { get; } = new();

    /// <summary>Das offene Fenster oder null.</summary>
    public BugReportWindow? Window { get; private set; }

    /// <summary>
    /// Verarbeitet ein Bild. Liefert true, wenn es dem Berichtsfenster gehört (auch das Bild, in dem es öffnet oder schließt); sonst ist die
    /// Eingabe protokolliert und geht an den Bildschirm.
    /// </summary>
    /// <param name="shown">Zuletzt gezeichnetes Bild.</param>
    /// <param name="host">Oberfläche oder null, solange der Spielordner fehlt.</param>
    public bool Update(InputState input, BugReportKeys keys, Surface shown, ScreenHost? host, BugReportWindowInfo info)
    {
        if (host is not null)
            Recorder.Attach(host);
        if (Window is { } window)
        {
            window.Update(input, keys, text => _writer.Write(_clock(), _capture!.Files(text)));
            if (window.Closed)
            {
                Window = null;
                _capture = null;
                _muteMouse = _muteText = true;
            }
            return true;
        }
        if (keys.Open)
        {
            Recorder.DropOtherGame(host);
            _capture = new BugReportCapture(shown, input, host, Recorder, info, _clock());
            Window = new BugReportWindow(shown, host?.Assets);
            return true;
        }
        Mute(input, keys);
        Recorder.Record(input, BugReportCapture.ScreenName(host), host?.View.GameOrNull);
        return false;
    }

    /// <summary>
    /// Nach dem Bildschirm aufrufen: hält den Tagesanfang fest, falls das Hauptmenü schon vor dem ersten <see cref="Update"/> stand.
    /// </summary>
    public void AfterScreen(ScreenHost host) => Recorder.ObserveDay(host, host.Current);

    /// <summary>Was beim Schließen noch gedrückt ist, wirkt erst nach dem Loslassen wieder (gehaltene Maustaste, Tastenwiederholung).</summary>
    private void Mute(InputState input, BugReportKeys keys)
    {
        _muteMouse &= input.LeftDown || input.RightDown;
        _muteText &= keys.Any;
        if (_muteMouse)
            input.LeftClick = input.LeftDown = input.RightClick = input.RightDown = false;
        if (_muteText)
            input.Text = "";
    }
}
