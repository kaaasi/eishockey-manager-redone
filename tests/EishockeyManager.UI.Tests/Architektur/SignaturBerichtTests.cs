using System.Reflection;
using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using Xunit.Abstractions;

namespace EishockeyManager.UI.Tests.Architektur;

/// <summary>
/// Architekturtest nach <c>docs/analyse/p8-session.md</c> F2 D/F3 B: Bildschirme haben nur noch die Signaturen
/// <c>Update(InputState, GameActions)</c>/<c>Draw(Surface, GameView)</c>, der Host hält den Spielstand nur über die Session, kein Typ
/// der Oberfläche legt <see cref="GameActions"/> oder <see cref="GameSession"/> in einem Feld ab, und <c>Draw</c>, <c>Enter</c> und
/// Konstruktoren der Bildschirme rufen keine Aktion der Session auf (sonst könnte Zeichnen oder Öffnen den Spielstand ändern, ohne
/// dass der Compiler es sieht).
/// </summary>
public sealed class SignaturBerichtTests(ITestOutputHelper output)
{
    private const BindingFlags Declared = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    private static bool Overrides(Type type, string name, params Type[] parameters) =>
        type.GetMethod(name, Declared, parameters) is { } m && m.GetBaseDefinition().DeclaringType == typeof(Screen);

    /// <summary>Die alten Signaturen und <c>ScreenHost.Game</c> gibt es nicht mehr; der Host ruft nur die neuen.</summary>
    [Fact]
    public void AlteSignaturenUndHostSpielstandEntfernt()
    {
        const BindingFlags all = Declared | BindingFlags.Static;
        Assert.Null(typeof(Screen).GetMethod(nameof(Screen.Update), all, [typeof(InputState)]));
        Assert.Null(typeof(Screen).GetMethod(nameof(Screen.Draw), all, [typeof(Surface)]));
        Assert.Null(typeof(ScreenHost).GetProperty("Game", all));
        var screens = ScreenReflection.AllScreenTypes();
        var old = screens
            .Where(t => t.GetMethods(Declared).Any(m => m.Name is nameof(Screen.Update) or nameof(Screen.Draw)
                && m.GetBaseDefinition().DeclaringType == typeof(Screen) && m.GetParameters().Length == 1))
            .Select(t => t.FullName!)
            .ToList();
        output.WriteLine($"Bildschirme: {screens.Count}");
        Assert.True(old.Count == 0, string.Join(", ", old));
    }

    /// <summary>Aktionskatalog je Modul: die Typen der Eigenschaften von <see cref="GameActions"/>, deren Name auf „Actions“ endet.</summary>
    private static readonly Type[] Catalogs = typeof(GameActions).GetProperties()
        .Select(p => p.PropertyType)
        .Where(t => t.Name.EndsWith("Actions", StringComparison.Ordinal))
        .ToArray();

    /// <summary>
    /// Aufrufe, die den Spielstand über die Session ändern oder ersetzen. <c>Draw</c>, <c>Enter</c> und Konstruktoren eines Bildschirms
    /// dürfen sie nicht direkt enthalten (AGENTS.md §4: Öffnen und Zeichnen ändern nichts).
    /// </summary>
    private static bool IsSessionAction(MethodBase callee) =>
        (callee.DeclaringType == typeof(GameActions) && callee.Name is "Do" or "Continue" or "StartLive")
        || Catalogs.Contains(callee.DeclaringType)
        || (callee.DeclaringType == typeof(GameSession) && callee.Name is "Do" or "Continue" or "ContinueLive" or "StartLive" or "Replace" or "End")
        || (callee.DeclaringType == typeof(ScreenHost) && callee.Name is "get_Actions" or "get_Session" or "set_Session" or "Start" or "EndGame");

    /// <summary>
    /// Bekannte Ausnahmen (Ereignisse des Spielkerns nach AGENTS.md §4 bzw. Übernahme eines neuen Spielstands): je Bildschirm und Methode.
    /// </summary>
    private static readonly HashSet<string> Allowed = [];

    [Fact]
    public void ZeichnenOeffnenKonstruktor_OhneSessionAktion()
    {
        var hits = new List<string>();
        foreach (var type in ScreenReflection.AllScreenTypes())
        {
            IEnumerable<MethodBase> methods = type.GetConstructors(Declared);
            methods = methods.Concat(type.GetMethods(Declared).Where(m =>
                m.Name == nameof(Screen.Enter) && m.GetParameters().Length == 0
                || m.Name == nameof(Screen.Draw) && m.GetParameters().Select(p => p.ParameterType).SequenceEqual([typeof(Surface), typeof(GameView)])));
            foreach (var method in methods)
                foreach (var callee in IlCalls.Of(method).Where(IsSessionAction))
                {
                    var key = $"{type.FullName}.{method.Name} → {callee.DeclaringType!.Name}.{callee.Name}";
                    if (!Allowed.Contains(key))
                        hits.Add(key);
                }
        }
        foreach (var hit in hits)
            output.WriteLine(hit);
        Assert.True(hits.Count == 0, string.Join(Environment.NewLine, hits));
    }

    /// <summary>Gegenprobe des IL-Lesers: <c>TrainingScreen.Update</c> ruft eine Aktion direkt auf und wird erkannt.</summary>
    [Fact]
    public void IlLeser_FindetAktionInUpdate()
    {
        var update = typeof(Screens.Team.TrainingScreen).GetMethod(nameof(Screen.Update), Declared, [typeof(InputState), typeof(GameActions)])!;
        Assert.Contains(IlCalls.Of(update), IsSessionAction);
    }

    /// <summary>Die Musterbildschirme überschreiben nur die neuen Signaturen.</summary>
    [Theory]
    [InlineData(typeof(Screens.ManagerArea.YouthScreen))]
    [InlineData(typeof(Screens.Team.TrainingScreen))]
    public void Musterbildschirme_NurNeueSignatur(Type screen)
    {
        Assert.True(Overrides(screen, nameof(Screen.Update), typeof(InputState), typeof(GameActions)));
        Assert.True(Overrides(screen, nameof(Screen.Draw), typeof(Surface), typeof(GameView)));
    }

    /// <summary>Kein Typ der Oberfläche hält Aktionen oder die Session in einem Feld (auch nicht in Hilfsklassen, Lambdas und als <c>GameActions?</c>).</summary>
    [Fact]
    public void KeinFeldMitAktionenOderSession()
    {
        Type[] forbidden = [typeof(GameActions), typeof(GameSession), .. Catalogs];
        var fields = typeof(Screen).Assembly.GetTypes()
            .Where(t => t != typeof(ScreenHost))
            .SelectMany(t => t.GetFields(Declared | BindingFlags.Static))
            .Where(f => forbidden.Contains(Nullable.GetUnderlyingType(f.FieldType) ?? f.FieldType))
            .Select(f => $"{f.DeclaringType!.FullName}.{f.Name}")
            .ToList();
        Assert.True(fields.Count == 0, string.Join(", ", fields));
    }
}
