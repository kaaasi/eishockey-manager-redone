using System.Reflection;
using System.Runtime.CompilerServices;
using EishockeyManager.Core;
using Xunit.Abstractions;

namespace EishockeyManager.UI.Tests.Architektur;

/// <summary>
/// Sperre der Schreibwege nach <c>docs/analyse/p8-session.md</c> F2 D: Setter und ändernde Methoden des Kerns sind höchstens
/// <c>internal</c>; die Oberfläche (eigene Assembly ohne Werkzeugzugang) ändert den Spielstand nur über Session und Aktionskatalog.
/// Öffentlich bleiben die Spielvorbereitung (<see cref="GameSetup"/>), die Pflichtmitglieder der Liste <see cref="AllowedRequired"/>
/// und die Methoden der Liste <see cref="AllowedWrites"/>. Öffentliche Felder, die sich beschreiben lassen, gibt es nicht.
/// </summary>
public sealed class SperreTests(ITestOutputHelper output)
{
    /// <summary>
    /// Öffentliche Methoden, die Zustand ändern (oder für die Auswertung so aussehen) und trotzdem bleiben, je mit Grund. Die Schreibwege
    /// der Oberfläche selbst (<see cref="IsWriteAccess"/>) stehen nicht hier.
    /// </summary>
    private static readonly Dictionary<string, string> AllowedWrites = new()
    {
        ["NewGame.Create"] = "legt ein neues Spiel an",
        ["OriginalImport.TryImport"] = "legt aus einem Original-Spielstand ein neues Spiel an",
        ["HighscoreRules.Update"] = "ändert nur die übergebene Bestenliste; der Weg, der die Werbebewertung speichert, ist der des Saisonwechsels",
        ["LeagueTable.ExchangeSort"] = "sortiert nur die übergebene Folge",
        ["SquadModule.PlayerValueOf"] = "zieht nur aus der übergebenen Zufallsquelle",
        ["LiveClock.Minute"] = "Zwinkern je live gezeigter Minute",
        ["LRandom.Next"] = "Zwinkern je live gezeigter Minute",
    };

    /// <summary>
    /// Pflichtmitglieder (<c>required</c>) mit öffentlichem Setter: C# lässt für sie in öffentlichen Typen keinen <c>internal</c>-Setter
    /// zu. Einzeln genannt, damit kein weiteres unbemerkt dazukommt; die Oberfläche schreibt keines davon.
    /// </summary>
    private static readonly HashSet<string> AllowedRequired =
    [
        "TransferListing.Price", "PoolSlot.Player", "PoolSlot.Club", "TalentSearch.TicksLeft",
    ];

    private static readonly Lazy<StateWrites> Flow = new(() => new(typeof(GameState).Assembly, CoreState.Types));

    private const BindingFlags PublicDeclared = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.DeclaredOnly;

    private static bool IsSetup(Type t) => t == typeof(GameSetup) || t == typeof(ManagerSetup);

    /// <summary>Session, Aktionskatalog und laufender Live-Tag: die Schreibwege der Oberfläche.</summary>
    private static bool IsWriteAccess(Type t) =>
        t == typeof(GameSession) || t == typeof(GameActions) || t == typeof(LiveRun)
        || typeof(GameActions).GetProperties(PublicDeclared).Any(p => p.PropertyType == t && t.Name.EndsWith("Actions", StringComparison.Ordinal));

    private static bool IsRequired(PropertyInfo p) => p.GetCustomAttribute<RequiredMemberAttribute>() is not null;

    [Fact]
    public void SetterDesKerns_NichtOeffentlich()
    {
        var open = typeof(GameState).Assembly.GetExportedTypes()
            .Where(t => !IsSetup(t) && !t.IsEnum)
            .SelectMany(t => t.GetProperties(PublicDeclared))
            .Where(p => p.SetMethod is { IsPublic: true } set && !set.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(IsExternalInit)))
            .Select(p => (Name: $"{p.DeclaringType!.Name}.{p.Name}", Required: IsRequired(p)))
            .Where(p => !p.Required || !AllowedRequired.Contains(p.Name))
            .Select(p => p.Name)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();
        foreach (var name in open)
            output.WriteLine(name);
        Assert.True(open.Count == 0, string.Join(", ", open));
    }

    /// <summary>
    /// Keine öffentliche Methode des Kerns ändert Spielzustand außer Session, Katalog und <see cref="AllowedWrites"/> (Soll = Ist). Ob
    /// eine Methode ändert, liest <see cref="StateWrites"/> aus dem IL, auch über gerufene Methoden hinweg.
    /// </summary>
    [Fact]
    public void AenderndeMethodenDesKerns_NichtOeffentlich()
    {
        var core = typeof(GameState).Assembly;
        var open = core.GetExportedTypes()
            .Where(t => !IsSetup(t) && !IsWriteAccess(t))
            .SelectMany(t => t.GetMethods(PublicDeclared))
            .Where(m => !m.Name.StartsWith("set_", StringComparison.Ordinal) && Flow.Value.Writes(m))
            .ToLookup(m => $"{m.DeclaringType!.Name}.{m.Name}", Flow.Value.Cause);
        var unexpected = open.Where(m => !AllowedWrites.ContainsKey(m.Key)).Select(m => $"{m.Key} ({m.First()})").Order(StringComparer.Ordinal).ToList();
        Assert.True(unexpected.Count == 0, string.Join("\n", unexpected));
        Assert.Equal(AllowedWrites.Keys.Order(StringComparer.Ordinal), open.Select(m => m.Key).Order(StringComparer.Ordinal));
    }

    /// <summary>
    /// Gegenprobe zur Auswertung: Sie erkennt gesperrte Methoden über jeden Weg, den der Kern benutzt (Feld, Sammlung, Lambda, Aufruf,
    /// Zufall), und hält reine Leser für Leser.
    /// </summary>
    [Fact]
    public void Auswertung_ErkenntSchreibwege()
    {
        bool Of(Type type, string name) => type.GetMethods(PublicDeclared | BindingFlags.NonPublic).Where(m => m.Name == name).Any(Flow.Value.Writes);
        Assert.True(Of(typeof(GameState), nameof(GameState.Continue)));
        Assert.True(Of(typeof(GameState), nameof(GameState.OnMainMenu)));
        Assert.True(Of(typeof(GameState), nameof(GameState.Book)));
        Assert.True(Of(typeof(Lineup), nameof(Lineup.Assign)));
        Assert.True(Of(typeof(TransferMarket), nameof(TransferMarket.Offer)));
        Assert.True(Of(typeof(TransferActions), nameof(TransferActions.Offer)));
        Assert.True(Of(typeof(OriginalRandom), nameof(OriginalRandom.Next)));
        Assert.False(Of(typeof(LeagueTable), nameof(LeagueTable.Compute)));
        Assert.False(Of(typeof(GameState), nameof(GameState.RankHistory)));
        Assert.False(Of(typeof(SaveGame), nameof(SaveGame.Save)));
    }

    /// <summary>
    /// Kein öffentliches Feld und keine Eigenschaft des Kerns gibt eine veränderbare Sammlung heraus (Liste, Zuordnung, Menge, Array), auch
    /// nicht verschachtelt; Methoden höchstens eine, die sie selbst angelegt haben.
    /// </summary>
    [Fact]
    public void SammlungenDesKerns_NurLesend()
    {
        var open = typeof(GameState).Assembly.GetExportedTypes()
            .Where(t => !IsSetup(t) && !t.IsEnum && !typeof(Delegate).IsAssignableFrom(t))
            .SelectMany(t => t.GetProperties(PublicDeclared).Where(p => p.GetMethod is { IsPublic: true }).Select(p => (Member: (MemberInfo)p, Type: p.PropertyType))
                .Concat(t.GetFields(PublicDeclared).Select(f => (Member: (MemberInfo)f, Type: f.FieldType)))
                .Concat(t.GetMethods(PublicDeclared).Where(m => !m.IsSpecialName && Flow.Value.ReturnsShared(m)).Select(m => (Member: (MemberInfo)m, Type: m.ReturnType))))
            .Where(m => IsMutableCollection(m.Type))
            .Select(m => $"{m.Member.DeclaringType!.Name}.{m.Member.Name}: {m.Type}")
            .Order(StringComparer.Ordinal).ToList();
        Assert.True(open.Count == 0, string.Join("\n", open));
    }

    /// <summary>
    /// <see cref="Manager"/> und <see cref="Club"/> ändern sich nur über ihre Methoden: Jeder Setter ist privat oder gilt nur beim Anlegen
    /// (<c>init</c>), Felder sind privat. Dass nur der Teil des besitzenden Moduls schreibt, prüft <see cref="ModulzugriffeTests"/>.
    /// </summary>
    [Fact]
    public void ManagerUndVerein_SetterPrivat()
    {
        const BindingFlags all = PublicDeclared | BindingFlags.NonPublic;
        Type[] types = [typeof(Manager), typeof(Club)];
        var open = types.SelectMany(t => t.GetProperties(all))
            .Where(p => p.SetMethod is { IsPrivate: false } set && !set.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(IsExternalInit)))
            .Select(p => $"{p.DeclaringType!.Name}.{p.Name}")
            .Concat(types.SelectMany(t => t.GetFields(all)).Where(f => f is { IsPrivate: false, IsLiteral: false, IsInitOnly: false }).Select(f => $"{f.DeclaringType!.Name}.{f.Name}"))
            .ToList();
        Assert.True(open.Count == 0, string.Join(", ", open));
    }

    private static bool IsMutableCollection(Type type) =>
        type.IsArray
        || type.IsGenericType && (typeof(System.Collections.ICollection).IsAssignableFrom(type) || type.GetInterfaces().Append(type).Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(ICollection<>))
            || type.GetGenericArguments().Any(IsMutableCollection));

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
