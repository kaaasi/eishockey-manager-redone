using EishockeyManager.Desktop;
using EishockeyManager.Formats;

// Ohne Spielordner kein stummes Ende (WinExe hat keine Konsole): das Fenster zeigt die Meldung mit Ordnerwahl.
var game = GameData.TryLocate(args.FirstOrDefault(), out var problem);
if (game is null)
    Console.Error.WriteLine(problem);

using var window = new DesktopGame(game, problem);
window.Run();
return 0;
