using System.Reflection;
using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using Xunit.Abstractions;

namespace EishockeyManager.UI.Tests.Architektur;

/// <summary>
/// Architekturtest nach <c>docs/analyse/p8-session.md</c> F2 D/F3 B, zunächst als Bericht: Er listet die Bildschirme, die noch die
/// alten Signaturen <c>Update(InputState)</c>/<c>Draw(Surface)</c> überschreiben (Arbeitsliste der Gruppenspuren), ohne daran zu
/// scheitern. Als Fehler prüft er nur, was die Umstellung trägt: die Musterbildschirme stehen auf den neuen Signaturen, und kein
/// Typ der Oberfläche legt <see cref="GameActions"/> oder <see cref="GameSession"/> in einem Feld ab (sonst könnte <c>Draw</c>
/// Aktionen erreichen, ohne dass der Compiler es sieht).
/// </summary>
public sealed class SignaturBerichtTests(ITestOutputHelper output)
{
    private const BindingFlags Declared = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    private static bool Overrides(Type type, string name, params Type[] parameters) =>
        type.GetMethod(name, Declared, parameters) is { } m && m.GetBaseDefinition().DeclaringType == typeof(Screen);

    private static bool OnOldSignature(Type t) =>
        Overrides(t, nameof(Screen.Update), typeof(InputState)) || Overrides(t, nameof(Screen.Draw), typeof(Surface));

    private static bool OnNewSignature(Type t) =>
        Overrides(t, nameof(Screen.Update), typeof(InputState), typeof(GameActions))
        || Overrides(t, nameof(Screen.Draw), typeof(Surface), typeof(GameView));

    /// <summary>Bericht: Bildschirme mit alter Signatur (Liste in der Testausgabe, kein Fehler).</summary>
    [Fact]
    public void Bericht_BildschirmeMitAlterSignatur()
    {
        var screens = ScreenReflection.AllScreenTypes();
        var old = screens.Where(OnOldSignature).Select(t => t.FullName!).ToList();
        var migrated = screens.Where(t => OnNewSignature(t) && !OnOldSignature(t)).Select(t => t.FullName!).ToList();
        output.WriteLine($"Bildschirme: {screens.Count}, neue Signatur: {migrated.Count}, alte Signatur: {old.Count}");
        foreach (var name in old)
            output.WriteLine("alt: " + name);
        Assert.NotEmpty(screens);
    }

    /// <summary>Die Musterbildschirme überschreiben nur die neuen Signaturen.</summary>
    [Theory]
    [InlineData(typeof(Screens.ManagerArea.YouthScreen))]
    [InlineData(typeof(Screens.Team.TrainingScreen))]
    public void Musterbildschirme_NurNeueSignatur(Type screen)
    {
        Assert.False(OnOldSignature(screen));
        Assert.True(Overrides(screen, nameof(Screen.Update), typeof(InputState), typeof(GameActions)));
        Assert.True(Overrides(screen, nameof(Screen.Draw), typeof(Surface), typeof(GameView)));
    }

    /// <summary>Kein Typ der Oberfläche hält Aktionen oder die Session in einem Feld (auch nicht in Hilfsklassen und Lambdas).</summary>
    [Fact]
    public void KeinFeldMitAktionenOderSession()
    {
        Type[] forbidden = [typeof(GameActions), typeof(GameSession)];
        var fields = typeof(Screen).Assembly.GetTypes()
            .Where(t => t != typeof(ScreenHost))
            .SelectMany(t => t.GetFields(Declared | BindingFlags.Static))
            .Where(f => forbidden.Contains(f.FieldType))
            .Select(f => $"{f.DeclaringType!.FullName}.{f.Name}")
            .ToList();
        Assert.True(fields.Count == 0, string.Join(", ", fields));
    }
}
