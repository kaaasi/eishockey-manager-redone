using System.Reflection;
using System.Runtime.CompilerServices;

namespace EishockeyManager.Core;

/// <summary>
/// [REMAKE] Modul des Spielkerns: eigener Zustand, Bezug auf andere Module nur über den Rahmen <see cref="GameState"/>. Der Rückverweis
/// steht nicht im Spielstand; <see cref="SaveGame"/> schreibt die Felder eines Moduls flach neben die des Rahmens.
/// </summary>
public abstract class GameModule
{
    private protected GameState _game;

    private protected GameModule(GameState game) => _game = game;

    /// <summary>Legt beim Laden die leeren Module eines Spielstands an (ohne Konstruktor, wie der Leser alle Zustandsobjekte).</summary>
    internal static void CreateShells(object owner)
    {
        if (owner is not GameState game)
            return;
        foreach (var field in ModuleFields(typeof(GameState)))
        {
            var module = (GameModule)RuntimeHelpers.GetUninitializedObject(field.FieldType);
            module._game = game;
            field.SetValue(game, module);
        }
    }

    internal static IEnumerable<FieldInfo> ModuleFields(Type type) =>
        type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
            .Where(f => typeof(GameModule).IsAssignableFrom(f.FieldType));

    /// <summary>Objekt, das <paramref name="field"/> trägt: das Modul des Rahmens oder <paramref name="value"/> selbst.</summary>
    internal static object Holder(object value, FieldInfo field) =>
        value is GameState && typeof(GameModule).IsAssignableFrom(field.DeclaringType)
            ? ModuleFields(typeof(GameState)).First(f => f.FieldType == field.DeclaringType).GetValue(value)!
            : value;
}

public sealed partial class GameState
{
    public GameState()
    {
        Statistics = new StatisticsModule(this);
        Transfers = new TransferModule(this);
        Finances = new FinanceModule(this);
        Cups = new CompetitionModule(this);
        National = new NationalModule(this);
        Squads = new SquadModule(this);
        Matches = new MatchModule(this);
        Seasons = new SeasonModule(this);
    }

    /// <summary>Statistik: Ewige Tabelle, Bilanzen, Verlauf, Serien, Fair-Play.</summary>
    public StatisticsModule Statistics { get; }
    public SeasonModule Seasons { get; }
    public MatchModule Matches { get; }
    public SquadModule Squads { get; }
    public NationalModule National { get; }
    public CompetitionModule Cups { get; }
    public FinanceModule Finances { get; }
    public TransferModule Transfers { get; }
}

public sealed partial class StatisticsModule : GameModule
{
    internal StatisticsModule(GameState game) : base(game)
    {
    }
}

public sealed partial class TransferModule : GameModule
{
    internal TransferModule(GameState game) : base(game)
    {
    }
}

public sealed partial class FinanceModule : GameModule
{
    internal FinanceModule(GameState game) : base(game)
    {
    }
}

public sealed partial class CompetitionModule : GameModule
{
    internal CompetitionModule(GameState game) : base(game)
    {
    }
}

public sealed partial class NationalModule : GameModule
{
    internal NationalModule(GameState game) : base(game)
    {
    }
}

public sealed partial class SquadModule : GameModule
{
    internal SquadModule(GameState game) : base(game)
    {
    }
}

public sealed partial class MatchModule : GameModule
{
    internal MatchModule(GameState game) : base(game)
    {
    }
}

public sealed partial class SeasonModule : GameModule
{
    internal SeasonModule(GameState game) : base(game)
    {
    }
}
