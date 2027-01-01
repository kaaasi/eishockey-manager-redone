namespace EishockeyManager.UI.Screens.Live;

/// <summary>
/// Rechenzeit einer live gezeigten Spielminute. [ORIGINAL] Die Minutenschleife wartet nur im Zweig mit Anzeige und unter Geschwindigkeit 70
/// (Datei 0x37CB7, <see cref="Core.LiveClock.Minute"/>). Dazu kommt auf jeder Stufe die Zeit, die das Original für die Paarungen des Tages und die
/// Anzeigetafel braucht.
/// <para>
/// [APPROX] Ein fester Wert für alle acht Stufen und die Lampe „Schnelldurchlauf“: Die Zeit hängt im Original vom Rechner ab und schwankt je
/// Minute. Gemessen in DOSBox Staging mit 3000 Zyklen je ms, Median einer Minute ohne Ereignis und Zwinkern: 1,00 / 0,91 / 0,78 / 0,73 / 0,65 /
/// 0,54 / 0,48 / 0,22 s für 0 … 70, mit der Lampe 0,23 s. Das sind auf jeder Stufe 0,16 bis 0,21 s mehr als die Pause. Das Remake liegt mit diesem Wert
/// überall höchstens 0,04 s daneben (<c>docs/analyse/live-spieltag.md</c> §13). Auf dem Dauer-Eisfeld ist nicht gemessen.
/// </para>
/// Verlängerungsminuten zählen mit; „Spiele laufen“ hat eine eigene Dauer (<see cref="MatchDayScreen.FramesPerMinute"/>).
/// </summary>
public static class LiveComputeTime
{
    /// <summary>Dauer einer Minute ohne Pause, also bei Geschwindigkeit 70, in Sekunden; einzige Stelle des Werts.</summary>
    public const double Seconds = 0.22;

    /// <summary>
    /// Bilder der Rechenzeit ohne das Bild am Minutenende, das ohnehin gezeigt wird. Ein Bild ist ein <c>Update</c> zu 1/60 s vergangener
    /// Zeit, unabhängig davon, wie oft gezeichnet wird: MonoGame holt versäumte Schritte nach.
    /// </summary>
    public static readonly int Frames = (int)Math.Round(Seconds * ShortMessage.FramesPerSecond) - 1;
}
