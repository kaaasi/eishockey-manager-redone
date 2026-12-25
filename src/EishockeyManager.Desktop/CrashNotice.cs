using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace EishockeyManager.Desktop;

/// <summary>
/// [REMAKE] Meldung des Betriebssystems nach einem Absturz, ohne zusätzliche Pakete: Windows über <c>MessageBoxW</c>, Linux über <c>zenity</c>
/// oder <c>kdialog</c>; immer auch auf der Konsole. Schließt sich spätestens nach <see cref="Limit"/>, damit das Programm endet.
/// </summary>
internal static class CrashNotice
{
    private const string Title = "Eishockey Manager Redone";
    private const uint IconError = 0x10, SetForeground = 0x10000, TopMost = 0x40000;

    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(60);

    public static void Show(string text)
    {
        Console.Error.WriteLine(text);
        if (OperatingSystem.IsWindows())
        {
            // Eigener Thread: Das Fenster des Spiels nimmt keine Nachrichten mehr an, und die Meldung darf das Ende nicht aufhalten.
            var thread = new Thread(() => MessageBox(IntPtr.Zero, text, Title, IconError | SetForeground | TopMost)) { IsBackground = true };
            thread.Start();
            thread.Join(Limit);
        }
        else if (!TryRun("zenity", "--error", "--no-markup", "--title=" + Title, "--text=" + text))
            TryRun("kdialog", "--title", Title, "--error", text);
    }

    /// <summary>Zeigt die Meldung mit <paramref name="program"/>; false, wenn es fehlt.</summary>
    private static bool TryRun(string program, params string[] arguments)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo(program, arguments) { UseShellExecute = false });
            if (process is not null && !process.WaitForExit(Limit))
                process.Kill();
            return process is not null;
        }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException or IOException)
        {
            return false;
        }
    }

    [DllImport("user32.dll", EntryPoint = "MessageBoxW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int MessageBox(IntPtr owner, string text, string caption, uint type);
}
