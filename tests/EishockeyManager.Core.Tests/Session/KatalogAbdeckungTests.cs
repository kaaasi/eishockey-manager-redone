using System.Reflection;
using Xunit.Abstractions;

namespace EishockeyManager.Core.Tests.Session;

/// <summary>Vollständigkeit des Aktionskatalogs: je Aktion genau ein Test über die Session (<see cref="CatalogActionAttribute"/>).</summary>
public sealed class KatalogAbdeckungTests(ITestOutputHelper output)
{
    /// <summary>Die Kataloge der Module: Eigenschaften von <see cref="GameActions"/>, deren Typ auf „Actions“ endet.</summary>
    private static List<Type> Catalogs() => typeof(GameActions).GetProperties()
        .Select(p => p.PropertyType)
        .Where(t => t.Name.EndsWith("Actions", StringComparison.Ordinal))
        .ToList();

    private static List<MethodInfo> Actions() => Catalogs()
        .SelectMany(t => t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
        .ToList();

    [Fact]
    public void JedeAktion_HatGenauEinenTest()
    {
        var actions = Actions().Select(m => $"{m.DeclaringType!.Name}.{m.Name}").Order(StringComparer.Ordinal).ToList();
        var tests = typeof(KatalogAbdeckungTests).Assembly.GetTypes()
            .SelectMany(t => t.GetMethods())
            .Where(m => m.IsDefined(typeof(FactAttribute)))
            .Select(m => m.GetCustomAttribute<CatalogActionAttribute>())
            .OfType<CatalogActionAttribute>()
            .Select(a => $"{a.Catalog.Name}.{a.Action}").Order(StringComparer.Ordinal).ToList();
        output.WriteLine($"Aktionen: {actions.Count}, Tests: {tests.Count}");
        foreach (var catalog in Catalogs())
            output.WriteLine($"{catalog.Name}: {Actions().Count(m => m.DeclaringType == catalog)}");
        Assert.NotEmpty(actions);
        Assert.Equal(actions, tests);
    }
}
