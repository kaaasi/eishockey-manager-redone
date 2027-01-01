using System.Reflection;
using System.Runtime.CompilerServices;

namespace EishockeyManager.Core;

/// <summary>
/// [REMAKE] Modul des Spielkerns: eigener Zustand, Bezug auf andere Module nur über den Rahmen <see cref="GameState"/>.
/// <para>
/// Der Spielstand kennt keine Module: <c>SaveGame</c> schreibt die Felder jedes Moduls flach neben die des Rahmens. Diese
/// Klasse trägt deshalb nur den Rückverweis; ein weiteres Feld hier stünde in keinem Spielstand.
/// </para>
/// </summary>
public abstract class GameModule
{
    private protected GameState _game;

    private protected GameModule(GameState game) => _game = game;

    /// <summary>Felder von <see cref="GameState"/>, die ein Modul halten.</summary>
    private static readonly FieldInfo[] Slots = typeof(GameState)
        .GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
        .Where(f => typeof(GameModule).IsAssignableFrom(f.FieldType)).ToArray();

    /// <summary>Legt beim Laden leere Module an, ohne Konstruktor wie jedes Zustandsobjekt des Lesers.</summary>
    internal static void CreateShells(GameState game)
    {
        foreach (var slot in Slots)
        {
            var module = (GameModule)RuntimeHelpers.GetUninitializedObject(slot.FieldType);
            module._game = game;
            slot.SetValue(game, module);
        }
    }

    /// <summary>Das Objekt, das <paramref name="field"/> trägt: ein Modul des Rahmens oder <paramref name="owner"/> selbst.</summary>
    internal static object Holder(object owner, FieldInfo field) =>
        owner is GameState && typeof(GameModule).IsAssignableFrom(field.DeclaringType)
            ? Slots.Single(s => field.DeclaringType!.IsAssignableFrom(s.FieldType)).GetValue(owner)!
            : owner;
}

public sealed partial class GameState
{
    /// <summary>[REMAKE] Legt die Module an; ihre Reihenfolge ist ohne Bedeutung, kein Modul greift beim Anlegen auf ein anderes zu.</summary>
    public GameState() : this(originalValue: false)
    {
    }

    /// <param name="originalValue">Torhüterwert mit Gegentoren wie im Original (<see cref="OriginalPlayerValueRule"/>), nur für Vergleiche.</param>
    internal GameState(bool originalValue)
    {
        ValueRule = PlayerValueRule.Create(this, originalValue);
        Statistics = new StatisticsModule(this);
        Matches = new MatchModule(this);
        Squads = new SquadModule(this);
        Transfers = new TransferModule(this);
        Finances = new FinanceModule(this);
        Cups = new CompetitionModule(this);
        National = new NationalModule(this);
        Seasons = new SeasonModule(this);
    }

    /// <summary>Regel für den Wert der Torhüter; ohne Zustand.</summary>
    internal PlayerValueRule ValueRule { get; }

    /// <summary>Statistik: Ewige Tabelle, Bilanzen, Verlauf, Serien, Fair-Play.</summary>
    public StatisticsModule Statistics { get; }

    /// <summary>Spiel: Spielberechnung, Live-Spiel, Anzeigetafel, Zuschauer.</summary>
    public MatchModule Matches { get; }

    /// <summary>Kader: Aufstellung, Taktik, Training, Verträge.</summary>
    public SquadModule Squads { get; }

    /// <summary>Transfer: Transfermarkt, Pool, Angebote, Vertragsverhandlung.</summary>
    public TransferModule Transfers { get; }

    /// <summary>Finanzen: Konten, Verträge mit Partnern, Bank, Börse, Stadion.</summary>
    public FinanceModule Finances { get; }

    /// <summary>Wettbewerbe: Ligatabellen, Pokale, Playoffs, Spielplan.</summary>
    public CompetitionModule Cups { get; }

    /// <summary>Nationalmannschaft: Bundestrainer, Nationalkader, Weltmeisterschaft.</summary>
    public NationalModule National { get; }

    /// <summary>Saison: Kalender, Saisonwechsel, Auf- und Abstieg.</summary>
    public SeasonModule Seasons { get; }
}

/// <summary>[REMAKE] Modul Statistik: Ewige Tabelle, Bilanzen, Verlauf, Serien, Fair-Play.</summary>
public sealed partial class StatisticsModule : GameModule
{
    internal StatisticsModule(GameState game) : base(game)
    {
    }
}

/// <summary>[REMAKE] Modul Spiel: Spielberechnung, Live-Spiel, Anzeigetafel, Zuschauer.</summary>
public sealed partial class MatchModule : GameModule
{
    internal MatchModule(GameState game) : base(game)
    {
    }
}

/// <summary>[REMAKE] Modul Kader: Aufstellung, Taktik, Training, Verträge.</summary>
public sealed partial class SquadModule : GameModule
{
    internal SquadModule(GameState game) : base(game)
    {
    }
}

/// <summary>[REMAKE] Modul Transfer: Transfermarkt, Pool, Angebote, Vertragsverhandlung.</summary>
public sealed partial class TransferModule : GameModule
{
    internal TransferModule(GameState game) : base(game)
    {
    }
}

/// <summary>[REMAKE] Modul Finanzen: Konten, Verträge mit Partnern, Bank, Börse, Stadion.</summary>
public sealed partial class FinanceModule : GameModule
{
    internal FinanceModule(GameState game) : base(game)
    {
    }
}

/// <summary>[REMAKE] Modul Wettbewerbe: Ligatabellen, Pokale, Playoffs, Spielplan.</summary>
public sealed partial class CompetitionModule : GameModule
{
    internal CompetitionModule(GameState game) : base(game)
    {
    }
}

/// <summary>[REMAKE] Modul Nationalmannschaft: Bundestrainer, Nationalkader, Weltmeisterschaft.</summary>
public sealed partial class NationalModule : GameModule
{
    internal NationalModule(GameState game) : base(game)
    {
    }
}

/// <summary>[REMAKE] Modul Saison: Kalender, Saisonwechsel, Auf- und Abstieg.</summary>
public sealed partial class SeasonModule : GameModule
{
    internal SeasonModule(GameState game) : base(game)
    {
    }
}
