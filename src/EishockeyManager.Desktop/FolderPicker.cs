using System.Diagnostics;
using System.Text;

namespace EishockeyManager.Desktop;

/// <summary>
/// Ordnerwahl des Betriebssystems für <see cref="EishockeyManager.UI.Screens.GameFolderNotice"/>, ohne zusätzliche Pakete:
/// Windows über den Explorer-Dialog im eigenen Prozess (<see cref="WindowsFolderDialog"/>), Linux über <c>zenity</c> oder
/// <c>kdialog</c>. Fehlt das Werkzeug oder bricht der Nutzer ab, ist das Ergebnis null (Ablegen per Ziehen bleibt möglich).
/// Ein Abbruch über das Token schließt den Dialog bzw. beendet das Werkzeug, damit nach dem Spiel nichts offen bleibt.
/// [REMAKE] Remake-Erweiterung, kein Bildschirm des Originals.
/// </summary>
internal static class FolderPicker
{
    private const string Title = "Ordner mit den Originaldateien (enthält KB und EM.EXE)";

    /// <param name="cancel">Schließt den Dialog.</param>
    /// <param name="window">Zeichenfläche des Spielfensters in Bildschirmpixeln; der Windows-Dialog öffnet mittig darüber.</param>
    public static string? Pick(CancellationToken cancel, UI.Rect? window)
    {
        try
        {
            if (OperatingSystem.IsWindows())
                return WindowsFolderDialog.Show(Title, window, cancel);
            return TryRun(cancel, "zenity", "--file-selection", "--directory", $"--title={Title}")
                   ?? TryRun(cancel, "kdialog", "--getexistingdirectory", ".", "--title", Title);
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or System.ComponentModel.Win32Exception
                                       or System.Runtime.InteropServices.COMException)
        {
            return null;
        }
    }

    /// <summary>
    /// Holt die offene Wahl nach vorn, wenn das Spielfenster sie verdeckt. Nur unter Windows: Unter Linux gehört das Fenster einem anderen
    /// Programm, und die Fensterverwaltung lässt das Aktivieren nicht verlässlich zu.
    /// </summary>
    public static void BringToFront()
    {
        if (OperatingSystem.IsWindows())
            WindowsFolderDialog.BringToFront();
    }

    /// <summary>Wie <see cref="Run"/>, aber ein fehlendes Programm (Win32Exception) ergibt null, damit das nächste versucht wird.</summary>
    private static string? TryRun(CancellationToken cancel, string program, params string[] arguments)
    {
        if (cancel.IsCancellationRequested)
            return null;
        try
        {
            return Run(cancel, program, arguments);
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }

    private static string? Run(CancellationToken cancel, string program, params string[] arguments)
    {
        var start = new ProcessStartInfo(program)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
        };
        foreach (var argument in arguments)
            start.ArgumentList.Add(argument);
        using var process = Process.Start(start);
        if (process is null)
            return null;
        using var kill = cancel.Register(() =>
        {
            try
            {
                process.Kill(entireProcessTree: true);
            }
            catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                // schon beendet
            }
        });
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        var line = output.Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.Length > 0);
        return process.ExitCode == 0 && !cancel.IsCancellationRequested ? line : null;
    }
}
