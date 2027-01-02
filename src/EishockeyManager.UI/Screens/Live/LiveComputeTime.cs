namespace EishockeyManager.UI.Screens.Live;

/// <summary>
/// Rechenzeit des Originals auf dem Live-Bildschirm. [ORIGINAL] Die Minutenschleife wartet nur im Zweig mit Anzeige und unter Geschwindigkeit 70
/// (Datei 0x37CB7, <see cref="Core.LiveClock.Minute"/>). Dazu kommt auf jeder Stufe die Zeit, die das Original für die Paarungen des Tages und die
/// Anzeigetafel braucht.
/// <para>
/// [APPROX] Ein fester Wert für alle acht Stufen und die Lampe „Schnelldurchlauf“: Die Zeit hängt im Original vom Rechner ab und schwankt je
/// Minute. Gemessen in DOSBox Staging mit 3000 Zyklen je ms, Median einer Minute ohne Ereignis und Zwinkern: 1,00 / 0,91 / 0,78 / 0,73 / 0,65 /
/// 0,54 / 0,48 / 0,22 s für 0 … 70, mit der Lampe 0,23 s, also überall 0,16 bis 0,21 s mehr als die Pause. Einzelne Minuten dauern länger: Ein ganzes
/// Spiel bei 70 braucht 16,0 s. Der Wert liegt deshalb am oberen Rand: jede Stufe höchstens 0,06 s neben ihrem Median, ein Spiel bei 70 rund
/// 14,5 s (<c>docs/analyse/live-spieltag.md</c> §13). Auf dem Dauer-Eisfeld ist nicht gemessen.
/// </para>
/// Verlängerungsminuten zählen mit; „Spiele laufen“ hat eine eigene Dauer (<see cref="MatchDayScreen.FramesPerMinute"/>). Die Werte stehen nur hier.
/// </summary>
public static class LiveComputeTime
{
    /// <summary>Dauer einer Minute ohne Pause, also bei Geschwindigkeit 70, in Sekunden.</summary>
    public const double Seconds = 0.235;

    /// <summary>
    /// Wechsel zum nächsten Drittel: So lange steht die Minute 20 bzw. 40 in Sekunden. [ORIGINAL] Jeder Aufruf der Minutenschleife baut den
    /// Bildschirm neu auf und blendet ihn ein, dabei steht noch die letzte Minute (Datei 0x37B42, 0x53BEB); danach zeigt die Uhr sofort die nächste
    /// (Datei 0x37C56). [APPROX] Dauer gemessen, auf allen Stufen rund 0,3 s; ebenso vor den Minuten 61 und 66. Ohne Überblendung.
    /// </summary>
    public const double PeriodChangeSeconds = 0.3;

    /// <summary>
    /// Bilder der Rechenzeit ohne das Bild am Minutenende, das ohnehin gezeigt wird. Ein Bild ist ein <c>Update</c> zu 1/60 s vergangener
    /// Zeit, unabhängig davon, wie oft gezeichnet wird: MonoGame holt versäumte Schritte nach.
    /// </summary>
    public static readonly int Frames = FramesFor(Seconds);

    /// <summary>Bilder des Wechsels, ebenfalls ohne das Bild am Ende der vorigen Minute.</summary>
    public static readonly int PeriodChangeFrames = FramesFor(PeriodChangeSeconds);

    private static int FramesFor(double seconds) => (int)Math.Round(seconds * ShortMessage.FramesPerSecond) - 1;
}
