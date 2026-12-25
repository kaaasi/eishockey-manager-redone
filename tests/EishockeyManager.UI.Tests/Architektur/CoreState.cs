using EishockeyManager.Core;

namespace EishockeyManager.UI.Tests.Architektur;

/// <summary>Zustandstypen des Kerns: was der Spielstand erreicht, samt den Modulen, deren Felder er flach schreibt.</summary>
internal static class CoreState
{
    public static IReadOnlyCollection<Type> Types { get; } =
        [.. SaveGame.StateTypes().Concat(typeof(GameState).Assembly.GetTypes().Where(typeof(GameModule).IsAssignableFrom)).Where(t => t.Assembly == typeof(GameState).Assembly)];
}
