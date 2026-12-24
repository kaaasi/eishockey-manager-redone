using System.Reflection;
using EishockeyManager.Core;
using Xunit.Abstractions;

namespace EishockeyManager.UI.Tests.Architektur;

/// <summary>
/// Die Oberfläche ändert den Spielstand nur über den Aktionskatalog (<see cref="GameActions"/>, je Modul eine Struktur): Sie ruft
/// <see cref="GameSession.Do(Action{GameState})"/> und <see cref="GameActions.Do(Action{GameState})"/> nirgends selbst auf, auch nicht in
/// Lambdas, Hilfsmethoden oder als Delegat. Eine Methode des Katalogs ist genau eine Aktion der Session.
/// </summary>
public sealed class AktionskatalogTests(ITestOutputHelper output)
{
    private const BindingFlags All = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    private static bool IsDo(MethodBase callee) =>
        callee.Name == nameof(GameSession.Do) && (callee.DeclaringType == typeof(GameSession) || callee.DeclaringType == typeof(GameActions));

    /// <summary>Fundstellen in allen Methoden der Typen, vom Compiler erzeugte (Lambdas, Iteratoren) eingeschlossen.</summary>
    private static List<string> Calls(IEnumerable<Type> types) => types
        .SelectMany(t => t.GetMethods(All).Cast<MethodBase>().Concat(t.GetConstructors(All)))
        .SelectMany(m => IlCalls.Of(m).Where(IsDo).Select(_ => $"{m.DeclaringType!.FullName}.{m.Name}"))
        .ToList();

    [Fact]
    public void Oberflaeche_OhneEigenesDo()
    {
        var hits = Calls(typeof(Screen).Assembly.GetTypes());
        output.WriteLine($"Aufrufe von Do in der Oberfläche: {hits.Count}");
        Assert.True(hits.Count == 0, string.Join(Environment.NewLine, hits));
    }

    private static class Sample
    {
        public static void Direct(GameActions actions) => actions.Do(_ => { });
        public static Action Lambda(GameSession session) => () => session.Do(_ => 1);
        public static Action<Action<GameState>> MethodGroup(GameActions actions) => actions.Do;
    }

    /// <summary>Gegenprobe der Suche: direkter Aufruf, Aufruf in einem Lambda und Delegat werden gefunden.</summary>
    [Fact]
    public void Suche_FindetAufrufLambdaUndDelegat() =>
        Assert.Equal(3, Calls(typeof(AktionskatalogTests).Assembly.GetTypes().Where(t => t.FullName!.Contains($"+{nameof(Sample)}", StringComparison.Ordinal))).Count);

    [Fact]
    public void JedeAktion_IstGenauEinDo()
    {
        var catalogs = typeof(GameActions).GetProperties().Select(p => p.PropertyType)
            .Where(t => t.Name.EndsWith("Actions", StringComparison.Ordinal)).ToList();
        Assert.Equal(8, catalogs.Count);
        var wrong = catalogs.SelectMany(t => t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
            .Where(m => IlCalls.Of(m).Count(IsDo) != 1).Select(m => $"{m.DeclaringType!.Name}.{m.Name}").ToList();
        Assert.True(wrong.Count == 0, string.Join(", ", wrong));
    }
}
