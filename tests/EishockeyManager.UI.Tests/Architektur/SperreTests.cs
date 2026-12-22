using System.Reflection;
using System.Runtime.CompilerServices;
using EishockeyManager.Core;
using Xunit.Abstractions;

namespace EishockeyManager.UI.Tests.Architektur;

/// <summary>
/// Sperre der Schreibrechte nach <c>docs/analyse/p8-session.md</c> F2 D: Die Setter der Zustandstypen des Kerns sind <c>internal</c>;
/// die Oberfläche (eigene Assembly ohne Werkzeugzugang) ändert den Spielstand über Methoden des Kerns in Aktionen der Session.
/// Öffentlich bleiben nur die Spielvorbereitung (<see cref="GameSetup"/>), die Setter der Liste <see cref="Allowed"/>, die Aktionen der
/// Oberfläche direkt setzen (<c>actions.Do</c>), und die Pflichtmitglieder der Liste <see cref="AllowedRequired"/>. Öffentliche
/// Felder, die sich beschreiben lassen, gibt es nicht.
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

    /// <summary>
    /// Pflichtmitglieder (<c>required</c>) mit öffentlichem Setter: C# lässt für sie in öffentlichen Typen keinen <c>internal</c>-Setter
    /// zu. Einzeln genannt, damit kein weiteres unbemerkt dazukommt; die Oberfläche schreibt keines davon.
    /// </summary>
    private static readonly HashSet<string> AllowedRequired =
    [
        "Manager.ClubIndex", "TransferListing.Price", "PoolSlot.Player", "PoolSlot.Club", "TalentSearch.TicksLeft",
    ];

    private const BindingFlags PublicDeclared = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.DeclaredOnly;

    private static bool IsSetup(Type t) => t == typeof(GameSetup) || t == typeof(ManagerSetup);

    private static bool IsRequired(PropertyInfo p) => p.GetCustomAttribute<RequiredMemberAttribute>() is not null;

    [Fact]
    public void SetterDesKerns_NichtOeffentlich()
    {
        var open = typeof(GameState).Assembly.GetExportedTypes()
            .Where(t => !IsSetup(t) && !t.IsEnum)
            .SelectMany(t => t.GetProperties(PublicDeclared))
            .Where(p => p.SetMethod is { IsPublic: true } set && !set.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(IsExternalInit)))
            .Select(p => (Name: $"{p.DeclaringType!.Name}.{p.Name}", Required: IsRequired(p)))
            .Where(p => !(p.Required ? AllowedRequired : Allowed).Contains(p.Name))
            .Select(p => p.Name)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();
        foreach (var name in open)
            output.WriteLine(name);
        Assert.True(open.Count == 0, string.Join(", ", open));
    }

    /// <summary>Kein öffentliches Feld des Kerns lässt sich beschreiben (Konstanten und <c>readonly</c> bleiben erlaubt).</summary>
    [Fact]
    public void FelderDesKerns_NichtOeffentlichBeschreibbar()
    {
        var open = typeof(GameState).Assembly.GetExportedTypes()
            .Where(t => !IsSetup(t) && !t.IsEnum)
            .SelectMany(t => t.GetFields(PublicDeclared))
            .Where(f => f is { IsLiteral: false, IsInitOnly: false })
            .Select(f => $"{f.DeclaringType!.Name}.{f.Name}")
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();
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
