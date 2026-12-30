using System.Reflection;
using EishockeyManager.Core;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.UI.Tests.Architektur;

/// <summary>Zustandstypen des Kerns: was der Spielstand erreicht, samt den Modulen, deren Felder er flach schreibt.</summary>
internal static class CoreState
{
    public static IReadOnlyCollection<Type> Types { get; } =
        [.. SaveGame.StateTypes().Concat(CoreAssemblies.Types.Where(typeof(GameModule).IsAssignableFrom)).Where(t => CoreAssemblies.All.Contains(t.Assembly))];

    /// <summary>Dazu der laufende Spieltag, den kein Spielstand enthält: alles, was <see cref="LiveMatchDay"/> über Felder erreicht.</summary>
    public static IReadOnlyCollection<Type> WithLiveMatch { get; } = Reachable(typeof(LiveMatchDay), [.. Types]);

    private static HashSet<Type> Reachable(Type start, HashSet<Type> known)
    {
        var open = new Stack<Type>([start]);
        while (open.TryPop(out var type))
        {
            foreach (var part in type.HasElementType ? [type.GetElementType()!] : type.IsGenericType ? type.GetGenericArguments() : Type.EmptyTypes)
                open.Push(part);
            if (!CoreAssemblies.All.Contains(type.Assembly) || type.IsEnum || type.HasElementType || typeof(Delegate).IsAssignableFrom(type) || !known.Add(type))
                continue;
            foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                open.Push(field.FieldType);
        }
        return known;
    }
}
