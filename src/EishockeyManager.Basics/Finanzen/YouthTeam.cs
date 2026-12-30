namespace EishockeyManager.Core;

/// <summary>Jugendmannschaften im Bildschirm „Jugendteams“ (Reihenfolge wie im Video: rot, grün, blau).</summary>
public enum YouthTeamKind
{
    Schueler,
    Jugend,
    Junioren,
}

/// <summary>Eine Jugendmannschaft: Stärke, Liga (1–3), Platz (1–12) und Förderung pro Monat.</summary>
/// <remarks>
/// [ORIGINAL] Managersatz DGROUP 0xA075 + 0x15 · Manager: Stärke je Team <c>+0..2</c>, Platz <c>+3..5</c> (0-basiert),
/// Liga <c>+6..8</c> (0-basiert), Förderung <c>+9</c> (3 Langwörter, Drittel-DM); Bildschirm em.exe Datei 0x3A24B,
/// Spieltag Datei 0x39DEC, Saisonwechsel Datei 0x3A13B (Doku: <c>docs/finanzen-rekonstruktion.md</c>, <c>docs/archiv/analyse/re-geld.md</c>).
/// </remarks>
public sealed class YouthTeam
{
    /// <summary>
    /// Plätze je Jugendliga. [ORIGINAL] Die Fahne steigt 2 Pixel je Platz in einem 24-Pixel-Ligaband (Datei 0x3A3B2),
    /// Folge 4 0:28:25 zeigt „12.Platz 3.Liga“ an der Unterkante.
    /// </summary>
    public const int TeamsPerLeague = 12;
    public const int Leagues = 3;

    /// <summary>Startplatz. [ORIGINAL] Spielstart Datei 0x29BAA setzt das Platzbyte auf 5 (= 6. Platz, UI-Video 8:35).</summary>
    public const int StartRank = 6;

    /// <summary>Breite des Förderbalkens in Pixeln (x 0x78–0xBE, Datei 0x3A6B3).</summary>
    public const int BarPixels = 70;

    /// <summary>Förderdeckel der Schüler; jede ältere Mannschaft das Doppelte (siehe <see cref="MaxFunding"/>).</summary>
    private const long BaseMaxFunding = 10_000;
    private const long BaseFundingStep = 500;

    /// <summary>Stärke-Grenzen. [ORIGINAL] Datei 0x39FED–0x39FFA: Klemme 0x120:0x57 (Datei 0x4BD56) auf 10 … 0x55.</summary>
    public const int MinStrength = 10;
    public const int MaxStrength = 85;

    /// <summary>Bezugsstärke je Jugendliga (1. Liga zuerst). [ORIGINAL] DGROUP 0x4EBA = 85, 70, 57 (Datei 0x1BC8A).</summary>
    public static readonly IReadOnlyList<int> LeagueReference = [85, 70, 57];

    public required YouthTeamKind Kind { get; init; }
    public int League { get; internal set; } = Leagues;

    /// <summary>Stärke der Mannschaft (10–85, <see cref="MinStrength"/>/<see cref="MaxStrength"/>).</summary>
    public int Strength { get; internal set; } = StartStrength(Core.League.Oberliga);

    /// <summary>
    /// Startstärke. [ORIGINAL] Spielstart Datei 0x29B76–0x29B98: <c>(2 − StartLiga) · 14 + 0x34</c>, also 80 (Bundesliga),
    /// 66 (2. Liga), 52 (Oberliga), für alle drei Mannschaften gleich.
    /// </summary>
    public static int StartStrength(League startLeague) => (2 - (int)startLeague) * 14 + 52;
    public int Rank { get; internal set; } = StartRank;

    /// <summary>Förderung in DM pro Monat (0 bis <see cref="MaxFunding"/> in Schritten von <see cref="FundingStep"/>).</summary>
    public long Funding { get; internal set; }

    /// <summary>Deckel der Förderung. [ORIGINAL] <c>10000 · 2^Team</c> (Datei 0x3A72F, Balken 0x39C1F; UI-Video 8:39 „Jugend : 19000“).</summary>
    public static long MaxFunding(YouthTeamKind kind) => BaseMaxFunding << (int)kind;

    /// <summary>Schritt der Förderung. [ORIGINAL] <c>500 · 2^Team</c> (Datei 0x3A6B7, LXMUL).</summary>
    public static long FundingStep(YouthTeamKind kind) => BaseFundingStep << (int)kind;

    /// <summary>
    /// Förderung nach einem Klick <paramref name="offset"/> Pixel rechts von x = 120 in den Balken (1–70).
    /// [ORIGINAL] Datei 0x3A798: <c>⌊⌊offset · 2^Team · 10000 / 70⌋ / Schritt⌋ · Schritt</c>.
    /// </summary>
    public static long BarFunding(YouthTeamKind kind, int offset)
    {
        var raw = Math.Clamp(offset, 0, BarPixels) * MaxFunding(kind) / BarPixels;
        return raw / FundingStep(kind) * FundingStep(kind);
    }

    /// <summary>Breite der Balkenfüllung in Pixeln. [ORIGINAL] <c>w = Förderung · 70 / Deckel</c>, gezeichnet ab w &gt; 2 mit w − 1 Pixeln (Datei 0x39D52).</summary>
    public int BarFill
    {
        get
        {
            var w = Funding * BarPixels / MaxFunding(Kind);
            return w > 2 ? (int)w - 1 : 0;
        }
    }

    /// <summary>Die drei Jugendmannschaften zu Spielbeginn: 6. Platz in der Start-Liga, Startstärke nach der Start-Liga.</summary>
    /// <remarks>
    /// [ORIGINAL] Spielstart Datei 0x29BBB–0x29BC1 setzt das Ligabyte auf die Start-Liga (Setup DGROUP 0x11A, 0 = Bundesliga,
    /// im Remake <see cref="ManagerSetup.StartLeague"/>), 0x29BAA den Platz 5 (= 6.), 0x29B98 die Stärke.
    /// </remarks>
    public static YouthTeam[] StartTeams(League startLeague) =>
        [.. Enum.GetValues<YouthTeamKind>().Select(kind => new YouthTeam
        {
            Kind = kind, League = (int)startLeague + 1, Strength = StartStrength(startLeague),
        })];

    public string Label => Kind switch
    {
        YouthTeamKind.Schueler => "Schüler",
        YouthTeamKind.Jugend => "Jugend",
        _ => "Junioren",
    };

    /// <summary>Gesamtposition 0 (1. Platz 1. Liga) … 35 (12. Platz 3. Liga).</summary>
    public int Position => (League - 1) * TeamsPerLeague + Rank - 1;

    internal void MoveTo(int position)
    {
        position = Math.Clamp(position, 0, Leagues * TeamsPerLeague - 1);
        League = position / TeamsPerLeague + 1;
        Rank = position % TeamsPerLeague + 1;
    }
}
