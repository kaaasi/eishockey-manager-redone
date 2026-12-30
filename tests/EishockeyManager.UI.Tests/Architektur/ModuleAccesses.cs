using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Text.RegularExpressions;
using EishockeyManager.Core;

namespace EishockeyManager.UI.Tests.Architektur;

/// <summary>Zugriffe eines Moduls auf ein anderes: Aufrufe von Methoden, Lesen und Schreiben von Zustandsfeldern (Stellen im IL).</summary>
internal readonly record struct AccessCount(int Calls, int Reads, int Writes)
{
    public int Total => Calls + Reads + Writes;
}

/// <summary>
/// Zählt im IL des Kerns die Zugriffe je Modulpaar (Zählregel: <c>docs/analyse/p5-module.md</c> 1.1). Modul eines Mitglieds ist der Ordner
/// der Datei, in der es steht; Anfangswerte von Feldern zählen je Befehl zu ihrer Datei. Vom Compiler erzeugte Mitglieder, Konstanten
/// und Aufzählungswerte zählen nicht, auch nicht die Suche in Lesesichten (<see cref="ReadOnlyListExtensions"/>), die kein Modul kennt.
/// </summary>
internal sealed class ModuleAccesses : IlFlow
{
    private readonly HashSet<Type> _state;
    private readonly Dictionary<(Module Module, int Token), List<(int Offset, string Module)>> _places = [];
    private readonly Dictionary<MemberInfo, string> _modules = [];
    private readonly Dictionary<(string From, string To), AccessCount> _counts = [];
    private readonly Lazy<ILookup<string, string>> _sources;
    private MethodBase _current = null!;

    public ModuleAccesses(IReadOnlyCollection<Assembly> core, IEnumerable<Type> stateTypes, IReadOnlyCollection<string> sourceRoots) : base(core)
    {
        _state = [.. stateTypes];
        _sources = new(() => sourceRoots.SelectMany(Directory.EnumerateDirectories).Where(d => Path.GetFileName(d) is not ("bin" or "obj"))
            .SelectMany(d => Directory.EnumerateFiles(d, "*.cs")).ToLookup(f => Path.GetFileName(Path.GetDirectoryName(f))!, File.ReadAllText));
        foreach (var assembly in core)
            ReadPlaces(assembly);
        foreach (var method in Types.SelectMany(Methods).Where(m => !AutoFields.ContainsKey(m)))
        {
            _current = method;
            Walk(method);
        }
    }

    public IReadOnlyDictionary<(string From, string To), AccessCount> Counts => _counts;

    /// <summary>Schreibstellen auf Felder anderer Module, ohne Anfangswerte beim Anlegen (<c>init</c>).</summary>
    public List<(FieldInfo Field, MethodBase Method)> ForeignStores { get; } = [];

    /// <summary>Datei und Zeile je Befehl aus den Symbolen der Assembly.</summary>
    private void ReadPlaces(Assembly assembly)
    {
        using var provider = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(Path.ChangeExtension(assembly.Location, ".pdb")));
        var reader = provider.GetMetadataReader();
        foreach (var handle in reader.MethodDebugInformation)
        {
            var places = reader.GetMethodDebugInformation(handle).GetSequencePoints().Where(p => !p.IsHidden)
                .Select(p => (p.Offset, Path: reader.GetString(reader.GetDocument(p.Document).Name).Replace('\\', '/').Split('/')))
                .Where(p => !p.Path.Contains("obj")).Select(p => (p.Offset, p.Path[^2])).ToList();
            if (places.Count > 0)
                _places[(assembly.ManifestModule, MetadataTokens.GetToken(handle.ToDefinitionHandle()))] = places;
        }
    }

    private string ModuleOf(MemberInfo member)
    {
        if (_modules.TryGetValue(member, out var module))
            return module;
        if (member is MethodBase && _places.TryGetValue((member.Module, member.MetadataToken), out var places))
            module = places[0].Module;
        else
        {
            var type = member.DeclaringType!;
            // Ohne eigene Stelle in den Symbolen: der einzige Ordner des Typs, sonst der Ordner mit der Deklaration im Quelltext.
            while (IsGenerated(type) && type.DeclaringType is { } outer)
                type = outer;
            var folders = DeclaringFolders(type);
            if (folders.Count > 1 && member is not ConstructorInfo)
            {
                var name = Regex.Match(member.Name, "^(?:<([^>]+)>k__BackingField|(?:get_|set_)(.+)|(.+))$").Groups.Values.Skip(1).First(g => g.Success).Value;
                var declaration = new Regex($@"^    (?:\[[^\n]*\] )?(?:public|internal|private|protected)(?:[^\n(;=]|\([^\n;=)]*\))* {Regex.Escape(name)}(?: |;|\r?$|\()", RegexOptions.Multiline);
                folders = [.. folders.Where(f => _sources.Value[f].Any(text => Bodies(text, type).Any(declaration.IsMatch)))];
            }
            else if (folders.Count > 1)
                folders = [folders.OrderBy(f => f == "Ablauf" ? 0 : 1).First()];
            module = folders.Count == 1 ? folders[0]
                : throw new InvalidOperationException($"{type.Name}.{member.Name}: Modul nicht eindeutig ({string.Join(", ", folders)}).");
        }
        return _modules[member] = module;
    }

    private readonly Dictionary<Type, List<string>> _folders = [];

    private List<string> DeclaringFolders(Type type) =>
        _folders.TryGetValue(type, out var known) ? known
            : _folders[type] = [.. _sources.Value.Where(g => g.Any(text => Bodies(text, type).Any())).Select(g => g.Key)];

    /// <summary>Deklarationen des Typs im Quelltext, von der Kopfzeile bis zur schließenden Klammer in derselben Spalte.</summary>
    private static IEnumerable<string> Bodies(string text, Type type) =>
        Regex.Matches(text, $@"^( *)[a-z][a-z ]*(?:class|struct|record|interface|enum) {Regex.Escape(type.Name.Split('`')[0])}\b.*?(?:^\1\}}|\z)",
            RegexOptions.Multiline | RegexOptions.Singleline).Select(m => m.Value);

    private bool Count(MemberInfo member, int offset, Func<AccessCount, AccessCount> add)
    {
        var from = _current.IsConstructor && _places.TryGetValue((_current.Module, _current.MetadataToken), out var places)
            ? places.LastOrDefault(p => p.Offset <= offset, places[0]).Module : ModuleOf(_current);
        var to = ModuleOf(member);
        if (from == to)
            return false;
        _counts[(from, to)] = add(_counts.GetValueOrDefault((from, to)));
        return true;
    }

    private static bool IsInit(FieldInfo field) =>
        Regex.Match(field.Name, "^<(.+)>k__BackingField$") is { Success: true } name
        && field.DeclaringType!.GetProperty(name.Groups[1].Value, All)?.SetMethod is { } set
        && set.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(System.Runtime.CompilerServices.IsExternalInit));

    /// <summary>Zustandsfeld; die Verweise zwischen Rahmen und Modulen sind keines.</summary>
    private bool IsState(FieldInfo field) =>
        !field.IsStatic && _state.Contains(field.DeclaringType!) && field.DeclaringType is { IsEnum: false } type && type != typeof(GameModule)
        && !typeof(GameModule).IsAssignableFrom(field.FieldType);

    protected override void OnLoad(FieldInfo field, int offset)
    {
        if (IsState(field))
            Count(field, offset, c => c with { Reads = c.Reads + 1 });
    }

    protected override void OnStore(FieldInfo field, Value target, int offset)
    {
        if (IsState(field) && Count(field, offset, c => c with { Writes = c.Writes + 1 }) && !IsInit(field))
            ForeignStores.Add((field, _current));
    }

    protected override void OnMutate(Value container, int offset)
    {
        if (container.Field is { } field && Core.Contains(field.DeclaringType!.Assembly) && IsState(field))
            Count(field, offset, c => c with { Writes = c.Writes + 1 });
    }

    protected override (int Roots, bool Own) OnCall(MethodBase callee, Value[] arguments, bool creates, int offset)
    {
        Call(callee, offset);
        return default;
    }

    protected override void OnDelegate(MethodBase callee, Value target, int offset) => Call(callee, offset);

    private void Call(MethodBase callee, int offset)
    {
        var generated = IsGenerated(callee.DeclaringType!) || callee.Name.Contains('<') || callee.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute), false);
        if (!generated && callee.DeclaringType != typeof(ReadOnlyListExtensions))
            Count(callee, offset, c => c with { Calls = c.Calls + 1 });
    }
}
