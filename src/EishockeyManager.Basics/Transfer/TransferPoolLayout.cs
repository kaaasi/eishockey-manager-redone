using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>Besitzer eines Platzes im Spielerpool (Pool +0x1A).</summary>
public enum PoolOwner
{
    /// <summary>Frei (Besitzer 6): kann vom Listenwechsel gezogen werden.</summary>
    Free,

    /// <summary>Auf dem Transfermarkt (Besitzer 4, Kaderplatz-Satz 4).</summary>
    Market,

    /// <summary>
    /// Vergeben: Spieler eines Managerkaders (Startkader, gekauft, geliehen, Talent) oder nach Vertragsende verloren.
    /// [ORIGINAL] Besitzer = Nummer des Managers (0–3; Datei 0x5B1E9, 0x479DA, 0x06ED7). auch die Startkader
    /// stehen im Pool (<see cref="TransferMarket.SeatManagerSquads"/>). [APPROX] Das Original gibt den Platz beim Verkauf an
    /// einen Computerverein sofort frei (Datei 0x46FCA); das Remake erst beim Saisonwechsel
    /// (<see cref="TransferMarket.AgePool"/>), weil der Spieler im Kader des Computervereins weiterlebt.
    /// </summary>
    Taken,
}

/// <summary>
/// Aufteilung des Spielerpools nach Index: Ligaspieler (Torhüter, Verteidiger, Stürmer) und Nationalspieler (ebenso).
/// [ORIGINAL] <see cref="Original"/> = 200 Plätze (Index 0 leer): 1–20 Torhüter, 21–96 Verteidiger, 97–179 Stürmer,
/// 180–183 Torhüter, 184–190 Verteidiger, 191–199 Stürmer (Rollenwerte Datei 0x5B391–0x5B4A9, Ziehung 0x495D8, Namen
/// 0x5ACA0 mit Satz DGROUP 0x55F4). Andere Größen (<see cref="For"/>) teilen im selben Verhältnis auf – Vorbereitung für
/// größere Pools (Wunsch z. B. 400), nicht Teil des Originals.
/// </summary>
public sealed record TransferPoolLayout(
    int Size, int LeagueGoalkeepers, int LeagueDefenders, int LeagueForwards,
    int NationalGoalkeepers, int NationalDefenders, int NationalForwards)
{
    /// <summary>Pool des Originals: 200 × 33 Byte (far:8253).</summary>
    public static readonly TransferPoolLayout Original = new(200, 20, 76, 83, 4, 7, 9);

    /// <summary>Aufteilung für <paramref name="size"/> Plätze (Index 0 leer): 200 wie im Original, sonst im Verhältnis des Originals.</summary>
    public static TransferPoolLayout For(int size)
    {
        if (size == Original.Size)
            return Original;
        if (size < 8)
            throw new ArgumentOutOfRangeException(nameof(size), size, "Der Pool braucht mindestens je einen Platz jeder Art.");
        var factor = (size - 1) / (double)(Original.Size - 1);
        int Part(int n) => Math.Max(1, (int)Math.Round(n * factor));
        var (lg, ld, ng, nd, nf) = (Part(20), Part(76), Part(4), Part(7), Part(9));
        var lf = size - 1 - lg - ld - ng - nd - nf;
        return new TransferPoolLayout(size, lg, ld, Math.Max(1, lf), ng, nd, nf);
    }

    /// <summary>Letzter Index der Ligaspieler (Original 179).</summary>
    public int LeagueLast => LeagueGoalkeepers + LeagueDefenders + LeagueForwards;

    /// <summary>Erster Index der Nationalspieler (Original 180).</summary>
    public int FirstNational => LeagueLast + 1;

    /// <summary>Letzter Index (Original 199).</summary>
    public int Last => Size - 1;

    /// <summary>Art nach Index.</summary>
    public PlayerRole RoleOf(int index)
    {
        if (index <= LeagueGoalkeepers)
            return PlayerRole.Goalkeeper;
        if (index <= LeagueGoalkeepers + LeagueDefenders)
            return PlayerRole.Defender;
        if (index <= LeagueLast)
            return PlayerRole.Forward;
        if (index <= LeagueLast + NationalGoalkeepers)
            return PlayerRole.Goalkeeper;
        if (index <= LeagueLast + NationalGoalkeepers + NationalDefenders)
            return PlayerRole.Defender;
        return PlayerRole.Forward;
    }

    /// <summary>Wechsel der Kaderart beim Benennen der Ligaspieler (Original 21, 97; DGROUP 0x382).</summary>
    public (int Defenders, int Forwards) LeagueRoleStarts => (LeagueGoalkeepers + 1, LeagueGoalkeepers + LeagueDefenders + 1);

    /// <summary>
    /// Nationalspieler beim Benennen: ab dem letzten Ligaindex (Original 179, Satz DGROUP 0x55F4 – der Platz 179 bekommt so
    /// einen Nationalspielernamen), Wechsel der Kaderart bei 184 und 191.
    /// </summary>
    public (int Start, int Defenders, int Forwards) NationalNaming =>
        (LeagueLast, FirstNational + NationalGoalkeepers, FirstNational + NationalGoalkeepers + NationalDefenders);
}

/// <summary>Spieler auf einem Kaderplatz der Datenbank (kb\23), vor dem Aufbau der Kader festgehalten.</summary>
public sealed class PoolDatabaseName
{
    /// <summary>Verein (Index in <see cref="GameState.Clubs"/>).</summary>
    public required int Club { get; init; }

    /// <summary>Kaderplatz 0–24 (0–1 Torhüter, 2–11 Verteidiger, 12–24 Stürmer).</summary>
    public required int Slot { get; init; }

    public required string Name { get; init; }
}
