using EishockeyManager.Desktop;
using EishockeyManager.Formats;
using EishockeyManager.UI.BugReport;

var report = BugReportControl.ForDesktop();
new CrashReport(report, CrashNotice.Show).Install();

// Ohne Spielordner kein stummes Ende (WinExe hat keine Konsole): das Fenster zeigt die Meldung mit Ordnerwahl.
var game = GameData.TryLocate(args.FirstOrDefault(), out var problem, check: GameFolderCheck.Problem);
if (game is null)
    Console.Error.WriteLine(problem);

using var window = new DesktopGame(game, report, problem);
window.Run();
return 0;
