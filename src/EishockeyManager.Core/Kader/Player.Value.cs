using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>Was die Spielerwert-Funktion 0x118:0x70 liefert (Bit 0 ihres zweiten Arguments).</summary>
public enum PlayerValueKind
{
    /// <summary>Wert/Kaufpreis (Bit 0 = 0): Kaderplatz +0x2C, Highscore, Werbebewertung, Angebote, Versicherung.</summary>
    Price = 0,

    /// <summary>Monatliches Gehalt (Bit 0 = 1): Kaderplatz +0x28, Vertragsverhandlung.</summary>
    Salary = 1,
}

/// <summary>
/// Eingänge der Spielerwert-Funktion in den Feldern des Originals: Kaderplatz (0x34 Byte, DGROUP 0x5DC3 + 0x618 · Satz +
/// 0x34 · Platz), Spielerpool (33 Byte, <c>far:8253</c>) und DGROUP 0xED8. Bytes werden als 0–255, Wörter als 0–65535
/// erwartet; größere Werte schneidet <see cref="PlayerValue.Compute"/> wie das Original ab.
/// </summary>
public readonly record struct PlayerValueInputs
{
    /// <summary>5-Minuten-Strafen, Kaderplatz +0x00 (Byte).</summary>
    public int Penalties5 { get; init; }

    /// <summary>2-Minuten-Strafen, Kaderplatz +0x01 (Byte).</summary>
    public int Penalties2 { get; init; }

    /// <summary>Tore im ersten Wettbewerb (Liga), Kaderplatz +0x03 (Byte), Gewicht 30.</summary>
    public int Goals0 { get; init; }

    /// <summary>Tore im zweiten Wettbewerb, Kaderplatz +0x04 (Byte), Gewicht 30.</summary>
    public int Goals1 { get; init; }

    /// <summary>Tore im dritten Wettbewerb, Kaderplatz +0x05 (Byte), Gewicht 40.</summary>
    public int Goals2 { get; init; }

    /// <summary>Tendenz 30–68 (Kaderplatz +0x0E; Anzeige (Wert − 30) / 13: Fallend, Konstant, Steigend).</summary>
    public int Trend { get; init; }

    /// <summary>Erste Stärke (Kondition), Kaderplatz +0x10 (Byte).</summary>
    public int Condition { get; init; }

    /// <summary>Zweite Stärke (Technik), Kaderplatz +0x11 (Byte). Die Form (+0x12) geht nicht ein.</summary>
    public int Technique { get; init; }

    /// <summary>
    /// Kaderplatz +0x1C (Wort), Gewicht 50: laut <c>docs/formate/spielstand-original.md</c> (FILE07) die Spiele für den
    /// jetzigen Verein (nach einem Kauf 0) – nicht „Spiele im ersten Wettbewerb“ (die stehen in +0x06–+0x08; SW-02).
    /// </summary>
    public int Games0 { get; init; }

    /// <summary>Kaderplatz +0x1E (Wort), Gewicht 20: Pokalspiele beim jetzigen Verein ([ORIGINAL] A135, FILE38 → FILE39).</summary>
    public int Games1 { get; init; }

    /// <summary>Kaderplatz +0x20 (Wort), Gewicht 30: Europapokalspiele beim jetzigen Verein ([ORIGINAL] A135, Feldfolge).</summary>
    public int Games2 { get; init; }

    /// <summary>
    /// Verein, der ein Angebot für den Spieler abgegeben hat (Kaderplatz +0x09 Bit 0x80 gesetzt, Verein in +0x16), oder null.
    /// </summary>
    public int? OfferClub { get; init; }

    /// <summary>Alter, Spielerpool +0x14 (Byte).</summary>
    public int Age { get; init; }

    /// <summary>Torhüter (Rollenwert Spielerpool +0x18 = 0).</summary>
    public bool Goalkeeper { get; init; }

    /// <summary>Spielklasse des Vereins (Spielerpool +0x1D über 0x34FD5, <see cref="CupClass.Of"/>): 1, 2 oder 4.</summary>
    public int ClubClass { get; init; }

    /// <summary>„5 − Level“ (DGROUP 0xED8); nur beim Gehalt von Belang.</summary>
    public int LevelValue { get; init; }
}

/// <summary>
/// Wert und Gehalt eines Spielers – einzige Quelle im Remake. [ORIGINAL] em.exe Datei 0x49D36–0x4A1DA (Overlay 0x118 +
/// 0x3D36, Einsprung 0x118:0x70, 1189 Byte), Ergebnis in <b>Drittel-DM</b> (vorzeichenbehaftete 32-Bit-Zahl). Im Emulator
/// gegen die Originalfunktion geprüft (<c>SpielerwertTests</c>, 2.000 Zufallsfälle gleich).
/// <para>Rechnung (alle Teilungen ganzzahlig, zur Null hin; „Zeile“ = Tabelle DGROUP 0x5312, 6 Byte je Art):</para>
/// <code>
/// Zeile Preis 58, 4, 4, 5, 4, 25 · Zeile Gehalt 70, 8, 7, 5, 8, 2
/// v  = (KO + TE) / 2 · z0 / 100                                                (0x49D6D)
///    + z1 · (T · 100 / 20) / 100,  T = clamp((30·T0 + 30·T1 + 40·T2) / 100, 0, 20)  (0x49DA6, 0x49E42)
///    + z2 · (S · 100 / 200) / 100, S = clamp(((50·S0 + 20·S1 + 30·S2) mod 2^16) / 100, 0, 200) (0x49DE6, 0x49E73)
///    + Tendenz · z3 / 100                                                      (0x49EA4)
///    + z4 · (P · 100 / 20) / 100,  P = clamp(6 · 5-Min + 2-Min, 0, 20)          (0x49ED0)
///    + z5 · (A · 100 / 27) / 100,  A = clamp(45 − Alter, 0, 27)                 (0x49F2D)
/// Preis:  v = v · 5000; über 55.000 → − 50.000 (0x4A079); Bit 1 → / 3 (0x4A0A7, von keinem Aufrufer gesetzt);
///         Angebot (+0x09 Bit 0x80): Verein &gt; 63 → · 160 / 100, sonst · random(95, 100) / 100 (0x4A0C5)
/// Gehalt: v = v³ / (200 · [0xED8] + 1400) (0x49F96); E = KO + TE, über 100 → (E − 100) / 2 + 100, dann über 135
///         → v · (E − 35) / 100 (0x49FD2); mindestens 2; · 85 (0x4A066)
/// beide:  v = v · 10 / 3 (0x4A11D); Torhüter (Rollenwert 0) → (v · 16) / 10 (0x4A141)
/// Preis:  v / 3000 · 3000 (0x4A1AA) · Gehalt: (v + Grundgehalt) / 300 · 300 mit Grundgehalt 2400 / 1800 / 990
///         nach Spielklasse 1 / 2 / 4 (DGROUP 0x52C2, Index Klasse &gt;&gt; 1, 0x4A176)
/// </code>
/// Zufall: nur Preis mit Angebot eines Vereins mit Index ≤ 63 zieht random(95, 100) (0x4A0F9).
/// </summary>
public static class PlayerValue
{
    /// <summary>Gewichte je Art (DGROUP 0x5312, vorzeichenbehaftete Bytes).</summary>
    private static readonly int[][] Weights = [[58, 4, 4, 5, 4, 25], [70, 8, 7, 5, 8, 2]];

    /// <summary>Grundgehalt in Drittel-DM nach Spielklasse &gt;&gt; 1 (DGROUP 0x52C2, Dwords).</summary>
    private static readonly int[] BaseSalary = [2400, 1800, 990];

    /// <summary>Quelle für Rechnungen ohne Zufall (Gehalt): jeder Zug wirft.</summary>
    public static readonly Func<int, int, int> NoDraw = (_, _) =>
        throw new InvalidOperationException("Das Gehalt nach 0x118:0x70 zieht keinen Zufall.");

    /// <summary>
    /// Die Originalrechnung. <paramref name="third"/> ist Bit 1 des Arguments (nur beim Preis wirksam);
    /// <paramref name="random"/> liefert random(a, b) mit beiden Grenzen inklusive.
    /// </summary>
    public static int Compute(in PlayerValueInputs x, PlayerValueKind kind, Func<int, int, int> random, bool third = false)
    {
        var salary = kind == PlayerValueKind.Salary;
        var z = Weights[salary ? 1 : 0];
        int s0 = (byte)x.Condition, s1 = (byte)x.Technique;

        int v = (s0 + s1) / 2 * z[0] / 100;

        var goals = (short)((byte)x.Goals0 * 30 + (byte)x.Goals1 * 30 + (byte)x.Goals2 * 40) / 100;
        var games = (ushort)((ushort)x.Games0 * 50 + (ushort)x.Games1 * 20 + (ushort)x.Games2 * 30) / 100;
        goals = Math.Clamp(goals, 0, 20);
        games = Math.Clamp(games, 0, 200);
        v += z[1] * (goals * 100 / 20) / 100;
        v += z[2] * (games * 100 / 200) / 100;
        v += (byte)x.Trend * z[3] / 100;

        var penalties = Math.Clamp((byte)x.Penalties5 * 6 + (byte)x.Penalties2, 0, 20);
        v += z[4] * (penalties * 100 / 20) / 100;
        var youth = Math.Clamp(45 - (byte)x.Age, 0, 27);
        v += z[5] * (youth * 100 / 27) / 100;

        if (salary)
        {
            var divisor = (int)(short)((sbyte)x.LevelValue * 200 + 1400);
            v = unchecked(v * v * v) / divisor;
            var e = s0 + s1;
            if (e > 100)
            {
                e = ((e - 100) >> 1) + 100;
                if (e > 135)
                    v = unchecked(v * (e - 35)) / 100;
            }
            if (v < 2)
                v = 2;
            v = unchecked(v * 85);
        }
        else
        {
            v = unchecked(v * 5000);
            if (v > 55_000)
                v -= 50_000;
            if (third)
                v /= 3;
            if (x.OfferClub is { } club)
            {
                if ((byte)club > 63)
                    v = unchecked(v * 160) / 100;
                else
                    v = unchecked(v * random(95, 100)) / 100;
            }
        }

        v = unchecked(v * 10) / 3;
        if (x.Goalkeeper)
            v = unchecked(v << 4) / 10;

        return salary
            ? unchecked((v + BaseSalary[ClassIndex(x.ClubClass)]) / 300 * 300)
            : unchecked(v / 3000 * 3000);
    }

    /// <summary>Index in die Grundgehälter: Spielklasse &gt;&gt; 1 (1 → 0, 2 → 1, 4 → 2).</summary>
    private static int ClassIndex(int clubClass) => Math.Clamp(clubClass >> 1, 0, BaseSalary.Length - 1);

    /// <summary>
    /// Tendenz einer Stufe ohne <see cref="Player.TrendScore"/> (alte Spielstände, Spieler ohne neuen Kaderplatz). [APPROX] Mitte der Spannen
    /// 30–42, 43–55, 56–68 (Anzeige (Wert − 30) / 13, Datei 0x41AE0).
    /// </summary>
    public static int TrendValue(PlayerTrend trend) => trend switch
    {
        PlayerTrend.Falling => 36,
        PlayerTrend.Rising => 62,
        _ => 49,
    };

    /// <summary>
    /// Eingänge eines Spielers des Remakes. <paramref name="club"/> ist der Verein, in dessen Kader er steht (null =
    /// vertragslos; Original 0xFF → Spielklasse 1); <paramref name="offer"/> der Verein mit einem offenen Angebot.
    /// [ORIGINAL] A135 (re-runde-14.md): Saisontore je Wettbewerb +0x03/+0x04/+0x05 (<see cref="Player.SeasonGoals"/>)
    /// und Spiele beim jetzigen Verein je Wettbewerb +0x1C/+0x1E/+0x20 (<see cref="Player.ClubGames"/>), Beleg FILE38 → FILE40;
    /// Gewichte 30/30/40 und 50/20/30 in <see cref="PlayerValue.Compute"/>.
    /// Tendenz: <see cref="Player.TrendScore"/>, ohne Wert die Mitte der Stufe (<see cref="TrendValue"/>); der Level ist im Remake je Manager.
    /// </summary>
    public static PlayerValueInputs Inputs(Player player, Club? club, Club? offer = null, int level = 3) => new()
    {
        Penalties5 = Math.Min(player.Penalties5, 255),
        Penalties2 = Math.Min(player.Penalties2, 255),
        Goals0 = Math.Min(player.SeasonGoals(CompetitionSlot.League), 255),
        Goals1 = Math.Min(player.SeasonGoals(CompetitionSlot.Cup), 255),
        Goals2 = Math.Min(player.SeasonGoals(CompetitionSlot.Europe), 255),
        Trend = player.TrendScore != 0 ? player.TrendScore : TrendValue(player.Trend),
        Condition = Math.Clamp(player.Condition, 0, 255),
        Technique = Math.Clamp(player.Technique, 0, 255),
        Games0 = Math.Min(player.ClubGames(CompetitionSlot.League), 0xFFFF),
        Games1 = Math.Min(player.ClubGames(CompetitionSlot.Cup), 0xFFFF),
        Games2 = Math.Min(player.ClubGames(CompetitionSlot.Europe), 0xFFFF),
        OfferClub = offer?.Index,
        Age = Math.Clamp(player.Age, 0, 255),
        Goalkeeper = player.Role == Formats.PlayerRole.Goalkeeper,
        ClubClass = club is null ? 1 : CupClass.Of(club),
        LevelValue = TrainingRules.LevelValue(level),
    };

    /// <summary>
    /// Eingänge eines Spielers auf einem neu angelegten Kaderplatz (Kauf, Datei 0x477E7 → 0x42CB1), bevor der Platz angelegt ist:
    /// Startgehalt und Verhandlung des Kaufs rechnen damit (A951). [ORIGINAL] 0x4786A ruft den Dialog 0x4A1DB mit
    /// dem neuen Kaderplatz; Wert 0x4A0A7 liest dessen Felder: Tendenz +0x0E aus <paramref name="start"/>, Spiele beim Verein
    /// +0x1C/+0x1E/+0x20 = 0 (memset 0x42E3A), Ligatore +0x03 aus dem Pool (beim Torhüter 0), Pokal- und Europapokaltore 0,
    /// Kondition und Technik aus dem Pool (0x42EC9), Strafen 0 – auch beim Kauf von einem Manager: Die Kopie von +0x00/+0x01 vom
    /// Verkäuferplatz (Datei 0x47877, 0x4787D–0x478CB) liegt hinter dem Dialog 0x4786A (VR-01). Wie
    /// <see cref="Player.ApplyNewSlot"/> mit <c>fromManager: false</c>, ohne den Spieler zu ändern.
    /// Kein Angebot (+0x09 Bit 0x80 geht nur in den Preis ein, 0x4A0C5).
    /// </summary>
    public static PlayerValueInputs NewSlotInputs(Player player, SlotStart start, Club? club, int level = 3)
    {
        ArgumentNullException.ThrowIfNull(player);
        var (condition, technique) = player.PoolStrengths;
        var goalkeeper = player.Role == Formats.PlayerRole.Goalkeeper;
        return Inputs(player, club, null, level) with
        {
            Penalties5 = 0,
            Penalties2 = 0,
            Goals0 = goalkeeper ? 0 : Math.Min(player.SeasonGoals(CompetitionSlot.League), SquadSlotRules.CounterMax),
            Goals1 = 0,
            Goals2 = 0,
            Trend = start.TrendScore,
            Condition = Math.Clamp(condition, 0, 255),
            Technique = Math.Clamp(technique, 0, 255),
            Games0 = 0,
            Games1 = 0,
            Games2 = 0,
        };
    }
}

public sealed partial class SquadModule
{
    /// <summary>
    /// Wert (bzw. Gehalt) eines Kaderspielers in Drittel-DM nach 0x118:0x70. Ein offenes Angebot eines Computervereins
    /// (<see cref="TransferMarket.Bids"/>, erstes Gebot) gilt als Kaderplatz +0x09 Bit 0x80 / +0x16. [ORIGINAL] Bit 0x80 setzt nur
    /// der Tagesablauf für die selbst angebotenen Marktplätze (Datei 0x07358, Verein Datei 0x0736E); Kaderspieler bekommen nur
    /// Bit 0x40 (Datei 0x07A5C/0x07A8F), das nicht in den Wert eingeht (0x4A0C8) – (A136,
    /// <c>docs/archiv/analyse/re-nachtrag.md</c>, Abschnitt 2).
    /// <paramref name="random"/> wird nur beim Preis eines Spielers mit Angebot benutzt.
    /// </summary>
    public int PlayerValueOf(Player player, Club? club, PlayerValueKind kind, RandomSource random, int level = 3)
    {
        var offer = _game.Transfers.TransferMarket.Bids.FirstOrDefault(b => b.Listing.Player == player)?.Buyer;
        var inputs = PlayerValue.Inputs(player, club, offer, level);
        return PlayerValue.Compute(inputs, kind, (a, b) => SquadSetup.Between(random, a, b));
    }

    /// <summary>
    /// Gehalt (Art 1) eines Kaderspielers in Drittel-DM nach 0x118:0x70 wie <see cref="PlayerValueOf"/>. [ORIGINAL] Art 1 zieht
    /// keinen Zufall (der einzige Zug 0x4A0F9 gehört zum Preis); ein Zug wäre ein Fehler (<see cref="PlayerValue.NoDraw"/>).
    /// </summary>
    public int SalaryValueOf(Player player, Club? club, int level = 3)
    {
        var offer = _game.Transfers.TransferMarket.Bids.FirstOrDefault(b => b.Listing.Player == player)?.Buyer;
        return PlayerValue.Compute(PlayerValue.Inputs(player, club, offer, level), PlayerValueKind.Salary, PlayerValue.NoDraw);
    }
}

public sealed partial class Player
{
    /// <summary>Kein gewürfelter Rollenwert (Spieler außerhalb des Pools, Spielstände vor Schema 65).</summary>
    public const int NoRoleValue = -1;

    /// <summary>Gewürfelter Rollenwert oder <see cref="NoRoleValue"/> (Spielstand: <c>_roleValue</c>, ab Schema 65).</summary>
    private int _roleValue = NoRoleValue;

    /// <summary>
    /// Rollenwert Pool +0x18 (Aufräumkonzept K11). [ORIGINAL] Datei 0x5B3BB–0x5B49D: einmal beim
    /// Poolaufbau je Poolplatz gewürfelt (Torhüter 0, Verteidiger 25 + random(0, 16), Stürmer 75 + random(0, 16);
    /// <see cref="TransferPoolRules.RollRoleValue"/>) und danach nie geändert – der Wert gehört dem Poolplatz (ein neuer Spieler
    /// des Platzes übernimmt ihn, <see cref="PoolSlot.Player"/>). Leser: Torschützen und Vorlagen Datei 0x5077–0x52CB
    /// (<see cref="MatchEngine.CreditSkaters"/>) und der Export (Pool +0x18). Beleg <c>k11_rollenwert.py</c>,
    /// <c>docs/archiv/analyse/re-abweichungen.md</c> K11.
    /// [REMAKE] Spieler, die nie auf einem Poolplatz standen (Kader der Computervereine des Remakes, Talente), und Spielstände vor
    /// Schema 65 haben keinen gewürfelten Wert: dann gilt die Mitte der Spanne (<see cref="DefaultRoleValue"/>), ohne Zufall –
    /// das Original führt diese Spieler nicht, ein Wurf verschöbe den gemeinsamen Strom.
    /// </summary>
    public int RoleValue
    {
        get => _roleValue >= 0 ? _roleValue : DefaultRoleValue(Role);
        private set => _roleValue = value;
    }

    internal void SetRoleValue(int value) => RoleValue = value;

    /// <summary>Hat der Spieler einen gewürfelten bzw. aus einem Originalstand gelesenen Rollenwert?</summary>
    public bool HasRoleValue => _roleValue >= 0;

    /// <summary>
    /// Mitte der Spanne je Art: Torhüter 0, Verteidiger 33 (25 … 41), Stürmer 83 (75 … 91). [REMAKE] für Spieler ohne Poolplatz
    /// (<see cref="RoleValue"/>).
    /// </summary>
    public static int DefaultRoleValue(PlayerRole role) => role switch
    {
        PlayerRole.Goalkeeper => 0,
        PlayerRole.Defender => TransferPoolRules.DefenderRoleBase + TransferPoolRules.RoleValueSpread / 2,
        _ => TransferPoolRules.ForwardRoleBase + TransferPoolRules.RoleValueSpread / 2,
    };

    /// <summary>Übernimmt den Rollenwert eines Poolplatzes (auch „keiner“) von seinem bisherigen Spieler.</summary>
    internal void TakeRoleValueOf(Player previous) => _roleValue = previous._roleValue;
}
