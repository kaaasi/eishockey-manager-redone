namespace EishockeyManager.Core;

/// <summary>
/// Energie der Reihen im Vereinssatz (Vereinsfelder 0x1E–0x25: 0x1E + 4 · Teil + Reihe; Abwehr = Teil null, Sturm = eins; Reihe 0–3).
/// </summary>
/// <remarks>
/// [ORIGINAL] Die Bytes gehören zum Vereinsplatz und bleiben zwischen den Spielen stehen:
/// <list type="bullet">
/// <item>Spielstart: 0 (FILE01, FILE02, FILE09 vor dem ersten Spieltag).</item>
/// <item>Spieltagsablauf 0x36B5D ruft zu Beginn 0x84D7(0) für alle 150 Vereinsplätze (Datei 0x36C4F; Schleife bis 0x96, Datei
///   0x8654): je Byte 0x5B (Datei 0x85B4), dann herunterzählen, solange der alte Wert über 0x5B liegt (Datei 0x860B–0x8637),
///   also 90 (<see cref="MatchEngine.PreparedEnergy"/>).</item>
/// <item>Drittelpause 0x84D7(1) (Datei 0x37A86): + 20, höchstens 90 (<see cref="MatchEngine.RecoveredEnergy"/>); nur in
///   Managerpaarungen weicht ein Wert von 90 ab, sonst bleibt er 90.</item>
/// <item>Managerpaarung: die Minuten ändern die Energie der Reihen auf dem Eis (0x87F7); sie bleibt nach dem Spiel im Satz
///   stehen (FILE03: Managerverein Satz 2 0x1F–0x25 = 48/89/30/69/39/87/0, Gegner Satz 9).</item>
/// <item>Wanderung der Teamwerte 0x9D1B: die Schleife der Form läuft bis k &lt; 3 und schreibt den dritten Wurf
///   random(45, 55) nach 0x1C + 2 = 0x1E (Datei 0x09F02–0x09F3C, Schreiber 0x09F31), also in die Energie der ersten Abwehrreihe. Auf den Plätzen ab
///   64 (Europapokal-Gegner, ohne Wanderung) steht dort darum nach dem ersten Spieltag 90.</item>
/// </list>
/// Das Remake rechnet die Minuten weiter mit <see cref="LiveTeam"/>; hier steht nur, was im Satz zwischen den Spielen bleibt.
/// </remarks>
public sealed partial class Club
{
    /// <summary>Anzahl der Energiebytes je Vereinssatz (2 Teile · 4 Reihen).</summary>
    public const int LineEnergyFields = 8;

    private readonly int[] _lineEnergy = new int[LineEnergyFields];

    /// <summary>Energiebyte <paramref name="field"/> (0–7, Vereinsfeld 0x1E + field).</summary>
    public int StoredLineEnergy(int field) => _lineEnergy[field];

    /// <summary>Setzt ein Energiebyte (Import, Wanderung).</summary>
    internal void SetStoredLineEnergy(int field, int value) => _lineEnergy[field] = value & 0xFF;

    /// <summary>[ORIGINAL] 0x84D7(0) zu Beginn eines Spieltagsablaufs: alle Bytes 90 (siehe Klasse).</summary>
    internal void PrepareLineEnergy() => Array.Fill(_lineEnergy, MatchEngine.PreparedEnergy);

    /// <summary>[ORIGINAL] Energie der Reihen nach dem Spiel bleibt im Satz stehen (siehe Klasse).</summary>
    internal void KeepLineEnergy(LiveTeam team)
    {
        for (var part = 0; part < 2; part++)
            for (var line = 0; line < 4; line++)
                _lineEnergy[4 * part + line] = team.LineEnergy(part, line) & 0xFF;
    }

    /// <summary>Platztausch: die Energiebytes bleiben am Vereinsplatz (wie die Teamwerte 0x17–0x33).</summary>
    internal static void SwapLineEnergy(Club a, Club b) => SwapContents(a._lineEnergy, b._lineEnergy);

    /// <summary>[ORIGINAL] 0x84D7(0) für alle Vereinsplätze (Datei 0x36C4F, Schleife bis 0x96).</summary>
    internal static void PrepareLineEnergy(GameState game)
    {
        foreach (var club in game.Clubs)
            club.PrepareLineEnergy();
    }
}
