using EishockeyManager.UI;
using EishockeyManager.UI.BugReport;

/// <summary>
/// Programm, das wirklich abstürzt: Der Test startet diese Assembly in einem eigenen Prozess, die Laufzeit ruft vor ihrem <c>Main</c>
/// <see cref="StartupHook.Initialize"/> auf. Ohne <see cref="KindVariable"/> ohne Wirkung.
/// </summary>
internal static class AbsturzProbe
{
    public const string KindVariable = "EM_ABSTURZPROBE", FolderVariable = "EM_ABSTURZPROBE_ORDNER";

    public static void Run(string kind, string folder)
    {
        var control = new BugReportControl(new BugReportWriter(folder), () => new DateTime(2026, 12, 25, 10, 11, 12));
        new CrashReport(control, Console.Error.WriteLine).Install();
        Crash("start");
        var input = new InputState();
        var surface = new Surface();
        control.Scene = () => (input, null, "Spielordner fehlt");
        for (byte frame = 1; frame <= 3; frame++)
        {
            control.Update(input, default, surface, null, new BugReportWindowInfo(960, 720, "Spielordner fehlt"));
            if (frame == 3)
                Crash("update");
            surface.Fill(new Rect(0, 0, Surface.Width, frame == 3 ? 100 : Surface.Height), frame);
            if (frame == 3)
                Crash("draw");
            if (frame < 3)
                control.AfterDraw(surface);
        }
        Crash("ton");
        if (kind == "thread")
            OnThread().Join();
        if (kind == "mehrere")
        {
            for (var i = 0; i < 4; i++)
                OnThread();
            Crash("mehrere");
        }
        if (kind == "gefangen")
        {
            try
            {
                throw new InvalidOperationException();
            }
            catch (InvalidOperationException)
            {
                // gefangen: kein Absturz
            }
        }
        Console.WriteLine("Probe beendet");

        void Crash(string at)
        {
            if (kind == at)
                throw new InvalidOperationException("Absturzprobe " + kind);
        }

        Thread OnThread()
        {
            var thread = new Thread(() => throw new InvalidOperationException("Absturzprobe " + kind));
            thread.Start();
            return thread;
        }
    }
}

/// <summary>Einstieg der Laufzeit (<c>DOTNET_STARTUP_HOOKS</c>); Name und Signatur sind vorgegeben, ohne Namensraum.</summary>
internal static class StartupHook
{
    public static void Initialize()
    {
        if (Environment.GetEnvironmentVariable(AbsturzProbe.KindVariable) is { } kind)
            AbsturzProbe.Run(kind, Environment.GetEnvironmentVariable(AbsturzProbe.FolderVariable)!);
    }
}
