using System.Diagnostics;
using System.Text;

namespace EishockeyManager.Desktop;

/// <summary>
/// Ordnerwahl des Betriebssystems für <see cref="EishockeyManager.UI.Screens.GameFolderNotice"/>, ohne zusätzliche Pakete:
/// Windows über PowerShell (<c>FolderBrowserDialog</c>), Linux über <c>zenity</c> oder <c>kdialog</c>, macOS über
/// <c>osascript</c>. Fehlt das Werkzeug oder bricht der Nutzer ab, ist das Ergebnis null (Ablegen per Ziehen bleibt möglich).
/// [APPROX] Remake-Erweiterung, kein Bildschirm des Originals.
/// </summary>
internal static class FolderPicker
{
    private const string Title = "Ordner mit den Originaldateien (enthält KB und EM.EXE)";

    public static string? Pick()
    {
        try
        {
            if (OperatingSystem.IsWindows())
                return Run("powershell", "-NoProfile", "-STA", "-Command",
                    "Add-Type -AssemblyName System.Windows.Forms; $d = New-Object System.Windows.Forms.FolderBrowserDialog; " +
                    $"$d.Description = '{Title}'; if ($d.ShowDialog() -eq 'OK') {{ [Console]::OutputEncoding = [Text.Encoding]::UTF8; $d.SelectedPath }}");
            if (OperatingSystem.IsMacOS())
                return Run("osascript", "-e", $"POSIX path of (choose folder with prompt \"{Title}\")");
            return TryRun("zenity", "--file-selection", "--directory", $"--title={Title}")
                   ?? TryRun("kdialog", "--getexistingdirectory", ".", "--title", Title);
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }

    /// <summary>Wie <see cref="Run"/>, aber ein fehlendes Programm (Win32Exception) ergibt null, damit das nächste versucht wird.</summary>
    private static string? TryRun(string program, params string[] arguments)
    {
        try
        {
            return Run(program, arguments);
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }

    private static string? Run(string program, params string[] arguments)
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
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        var line = output.Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.Length > 0);
        return process.ExitCode == 0 ? line : null;
    }
}
