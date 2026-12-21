using System.Reflection;
using System.Runtime.CompilerServices;
using EishockeyManager.Core;
using Xunit.Abstractions;

namespace EishockeyManager.UI.Tests.Architektur;

/// <summary>
/// Sperre der Schreibrechte nach <c>docs/analyse/p8-session.md</c> F2 D: Die Setter der Zustandstypen des Kerns sind <c>internal</c>;
/// die Oberfläche (eigene Assembly ohne Werkzeugzugang) ändert den Spielstand über Methoden des Kerns in Aktionen der Session.
/// Öffentlich bleiben nur die Setter der Liste <see cref="Allowed"/>: Spielvorbereitung (<see cref="GameSetup"/>), Pflichtmitglieder
/// (<c>required</c>, Objektinitialisierer) und die Felder, die Aktionen der Oberfläche direkt setzen (<c>actions.Do</c>).
/// </summary>
public sealed class SperreTests(ITestOutputHelper output)
{
    /// <summary>Öffentliche Setter, die bleiben (Typ.Eigenschaft).</summary>
    private static readonly HashSet<string> Allowed =
    [
        // Aktionen der Oberfläche (actions.Do in Taktik, Stadion, Spieloptionen, Aufstellung, Training)
        "Tactics.LineChange", "Tactics.EffortMode", "Tactics.AttackMode", "Stadium.TicketPrice", "GameOptions.ShowDebCup",
        "GameOptions.ShowEuropeanCup", "GameOptions.ManagerDayMinuteLoop", "Club.AutoLineupEnabled", "TrainingPlan.Item",
    ];

    private static bool IsSetup(Type t) => t == typeof(GameSetup) || t == typeof(ManagerSetup);

    private static bool IsRequired(PropertyInfo p) => p.GetCustomAttribute<RequiredMemberAttribute>() is not null;

    [Fact]
    public void SetterDesKerns_NichtOeffentlich()
    {
        var open = typeof(GameState).Assembly.GetExportedTypes()
            .Where(t => !IsSetup(t) && !t.IsEnum)
            .SelectMany(t => t.GetProperties(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.DeclaredOnly))
            .Where(p => p.SetMethod is { IsPublic: true } set && !set.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(IsExternalInit)))
            .Where(p => !IsRequired(p))
            .Select(p => $"{p.DeclaringType!.Name}.{p.Name}")
            .Where(name => !Allowed.Contains(name))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();
        foreach (var name in open)
            output.WriteLine(name);
        Assert.True(open.Count == 0, string.Join(", ", open));
    }

    /// <summary>Die Oberfläche hat keinen Werkzeugzugang zum Kern (sonst wäre die Sperre wirkungslos).</summary>
    [Fact]
    public void OberflaecheOhneWerkzeugzugang()
    {
        var visibleTo = typeof(GameState).Assembly.GetCustomAttributes<InternalsVisibleToAttribute>().Select(a => a.AssemblyName).ToList();
        Assert.DoesNotContain(typeof(Screen).Assembly.GetName().Name, visibleTo);
        Assert.DoesNotContain("EishockeyManager.Desktop", visibleTo);
    }
}
