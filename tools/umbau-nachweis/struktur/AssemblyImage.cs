using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Text.RegularExpressions;

namespace EishockeyManager.UmbauNachweis;

/// <summary>Ein verglichenes Element: kanonischer Text und, nur bei Konstruktoren, die einzelnen Feld-Anfangswerte in ihrer Reihenfolge.</summary>
internal sealed record Member(string Text, IReadOnlyList<Initializer>? Initializers = null);

/// <summary>
/// Anfangswert eines Feldes im Konstruktor; <see cref="Reads"/> sind statische Felder der Assembly, die er (auch über Aufrufe und die statischen
/// Konstruktoren anderer Typen) liest oder schreibt.
/// </summary>
internal sealed record Initializer(string Field, string Text, IReadOnlySet<string> Reads);

/// <summary>
/// Kanonisches Abbild einer Assembly: je Typ, Feld, Methode, Eigenschaft und Ereignis ein Text, der nicht von Dateizuordnung und
/// Mitgliederreihenfolge abhängt. Token stehen als Namen, Sprungziele als Befehlsnummern.
/// <para>
/// Vom Compiler erzeugte Namen (<c>&lt;M&gt;b__12_0</c>, <c>&lt;&gt;c__DisplayClass12_0</c>, <c>&lt;M&gt;d__12</c> …) enthalten die Nummer des
/// Mitglieds in der Quellreihenfolge. Sie werden deshalb nicht verglichen, sondern an der Stelle ihrer Verwendung fortlaufend
/// benannt, und ihr Inhalt wird an den Text des Verwenders angehängt. Erzeugtes ohne Verwender steht unter eigenem Schlüssel.
/// </para>
/// </summary>
internal sealed class AssemblyImage
{
    // Typen mit Nummer: Closures, Zustandsautomaten, anonyme Typen, Zwischenspeicher für Delegaten generischer Methoden.
    private static readonly Regex GeneratedType = new(@"^(<>c__DisplayClass|<>c__|<>f__AnonymousType|<>o__|<.*>d__|<.*>O__)\d+(?:_\d+)?", RegexOptions.Compiled);
    private static readonly Regex GeneratedMethod = new(@"^(<.*>(?:b__|g__[^|]*\|))[\d_]+$", RegexOptions.Compiled);
    private static readonly Regex GeneratedField = new(@"^(?:(<>9__)[\d_]+|<\d+>(__.*))$", RegexOptions.Compiled);
    // Dateilokale Typen zu [GeneratedRegex]: Die Kennung ist der Abdruck des Dateipfads und in jeder Arbeitskopie anders.
    private static readonly Regex RegexGeneratorFile = new(@"^(<RegexGenerator_g>F)[0-9A-F]{64}(?=__)", RegexOptions.Compiled);

    private readonly IReadOnlySet<string> _core;
    private readonly string _name;
    private readonly PEReader _pe;
    private readonly MetadataReader _md;
    private readonly HashSet<EntityHandle> _visited = [];
    private readonly Dictionary<TypeDefinitionHandle, Dictionary<string, List<EntityHandle>>> _membersByName = [];
    private readonly Dictionary<MethodDefinitionHandle, (HashSet<FieldDefinitionHandle> Fields, HashSet<MethodDefinitionHandle> Calls)> _effects = [];

    private readonly Dictionary<TypeDefinitionHandle, MethodDefinitionHandle?> _typeInitializers = [];

    public SortedDictionary<string, Member> Members { get; } = new(StringComparer.Ordinal);

    public int TypeCount => _md.TypeDefinitions.Count;
    public int MethodCount => _md.MethodDefinitions.Count;
    public int FieldCount => _md.FieldDefinitions.Count;
    public int BodyCount { get; private set; }

    /// <param name="core">Assemblies des Spielkerns: Verweise auf sie stehen ohne die einzelne Assembly da, damit ein Umzug zwischen ihnen keiner ist.</param>
    public AssemblyImage(string path, IReadOnlySet<string> core)
    {
        _core = core;
        _pe = new PEReader(ImmutableArray.Create(File.ReadAllBytes(path)));
        _md = _pe.GetMetadataReader();
        _name = _md.GetString(_md.GetAssemblyDefinition().Name);
        foreach (var handle in _md.TypeDefinitions)
            if (!IsGeneratedType(handle))
                AddType(handle);
        AddAssembly();
        AddUnused();
        // Jeder Methodenrumpf muss in mindestens einem Text stehen, sonst wäre „gleich“ keine Aussage über die ganze Assembly.
        var missing = _md.MethodDefinitions.Where(m => !_visited.Contains(m)).Select(m => Name(_md.GetMethodDefinition(m).Name)).ToList();
        missing.AddRange(_md.FieldDefinitions.Where(f => !_visited.Contains(f)).Select(f => Name(_md.GetFieldDefinition(f).Name)));
        if (missing.Count > 0)
            throw new InvalidOperationException($"{path}: {missing.Count} Mitglieder nicht erfasst: {string.Join(", ", missing.Take(10))}");
    }

    private string Name(StringHandle h) => RegexGeneratorFile.Replace(_md.GetString(h), "$1<Kennung>");

    /// <summary>Vorsatz eines Verweises auf eine andere Assembly; innerhalb des Kerns keiner, von außen auf den Kern immer derselbe.</summary>
    private string Scope(string assembly) => !_core.Contains(assembly) ? $"[{assembly}]" : _core.Contains(_name) ? "" : "[Kern]";

    private bool IsGeneratedType(TypeDefinitionHandle h) => GeneratedType.IsMatch(Name(_md.GetTypeDefinition(h).Name));

    private void Add(string key, Member member)
    {
        if (!Members.TryAdd(key, member))
            throw new InvalidOperationException($"Schlüssel doppelt: {key}");
    }

    // ---- Typen und Mitglieder ------------------------------------------------------------

    private void AddType(TypeDefinitionHandle handle)
    {
        var type = _md.GetTypeDefinition(handle);
        var name = new Writer(this).TypeDef(handle);
        var w = new Writer(this);
        w.TypeHeader(handle);
        Add($"Typ {name}", new Member(w.Finish()));

        foreach (var f in type.GetFields())
        {
            if (GeneratedField.IsMatch(Name(_md.GetFieldDefinition(f).Name)))
                continue; // steht beim Verwender
            w = new Writer(this);
            w.Field(f);
            Add($"Feld {name}::{Name(_md.GetFieldDefinition(f).Name)}", new Member(w.Finish()));
        }
        foreach (var m in type.GetMethods())
        {
            var method = _md.GetMethodDefinition(m);
            if (GeneratedMethod.IsMatch(Name(method.Name)))
                continue;
            var key = $"Methode {name}::{new Writer(this).MethodKey(m)}";
            Add(key, MethodMember(m, handle));
        }
        foreach (var p in type.GetProperties())
        {
            var property = _md.GetPropertyDefinition(p);
            w = new Writer(this);
            w.Property(p);
            var signature = property.DecodeSignature(w, null);
            Add($"Eigenschaft {name}::{Name(property.Name)}[{string.Join(", ", signature.ParameterTypes)}]", new Member(w.Finish()));
        }
        foreach (var e in type.GetEvents())
        {
            w = new Writer(this);
            w.Event(e);
            Add($"Ereignis {name}::{Name(_md.GetEventDefinition(e).Name)}", new Member(w.Finish()));
        }
    }

    private Member MethodMember(MethodDefinitionHandle handle, TypeDefinitionHandle owner)
    {
        var method = _md.GetMethodDefinition(handle);
        var type = _md.GetTypeDefinition(owner);
        var isStatic = Name(method.Name) == ".cctor";
        // Mit ausgeschriebenem statischem Konstruktor (kein beforefieldinit) sind Anfangswerte und Rumpf nicht zu trennen, bei Strukturen
        // ebenso: dort gilt der ganze Rumpf in fester Reihenfolge.
        var split = method.RelativeVirtualAddress != 0
            && (isStatic ? type.Attributes.HasFlag(TypeAttributes.BeforeFieldInit) : Name(method.Name) == ".ctor" && !IsValueType(type));
        var body = method.RelativeVirtualAddress == 0 ? null : _pe.GetMethodBody(method.RelativeVirtualAddress);
        if (split && body!.ExceptionRegions.Length == 0)
        {
            var code = Decode(body);
            var parts = Split(code, owner, type.BaseType, isStatic);
            if (parts.Count > 0)
            {
                var initializers = new List<Initializer>();
                foreach (var (start, end, field) in parts)
                {
                    var part = new Writer(this);
                    part.Instructions(code, start, end, body, ownLocals: true);
                    initializers.Add(new Initializer(Name(_md.GetFieldDefinition(field).Name), part.Finish(), Reachable(code, start, end, field)));
                }
                var rest = new Writer(this);
                rest.MethodHeader(handle);
                rest.Line("Rest nach den Anfangswerten:");
                rest.Instructions(code, parts[^1].End, code.Count, body, ownLocals: true);
                BodyCount++;
                return new Member(rest.Finish(), initializers);
            }
        }
        var w = new Writer(this);
        w.Method(handle);
        return new Member(w.Finish());
    }

    private bool IsValueType(TypeDefinition type)
    {
        if (type.BaseType.IsNil || type.BaseType.Kind != HandleKind.TypeReference)
            return false;
        var b = _md.GetTypeReference((TypeReferenceHandle)type.BaseType);
        return Name(b.Namespace) == "System" && Name(b.Name) is "ValueType" or "Enum";
    }

    private void AddAssembly()
    {
        var w = new Writer(this);
        w.Attributes(_md.GetAssemblyDefinition().GetCustomAttributes());
        w.Attributes(_md.GetModuleDefinition().GetCustomAttributes());
        foreach (var r in _md.ManifestResources.Select(_md.GetManifestResource).OrderBy(r => Name(r.Name), StringComparer.Ordinal))
            w.Line($"Ressource {Name(r.Name)} {r.Attributes} {ResourceContent(r)}");
        Add("Assembly", new Member(w.Finish()));
    }

    /// <summary>Länge und SHA-256 des Inhalts; eine Ressource in einer anderen Datei hat hier keinen und wird abgelehnt.</summary>
    private string ResourceContent(ManifestResource resource)
    {
        if (!resource.Implementation.IsNil)
            throw new InvalidOperationException($"Ressource {Name(resource.Name)} liegt außerhalb der Assembly.");
        var reader = _pe.GetSectionData(_pe.PEHeaders.CorHeader!.ResourcesDirectory.RelativeVirtualAddress).GetReader();
        reader.Offset = checked((int)resource.Offset);
        var content = reader.ReadBytes(reader.ReadInt32());
        return $"{content.Length} Byte {Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(content))}";
    }

    /// <summary>Vom Compiler Erzeugtes, das keine Methode verwendet: ohne Namen, nach Inhalt sortiert.</summary>
    private void AddUnused()
    {
        var texts = new List<string>();
        foreach (var t in _md.TypeDefinitions)
        {
            if (IsGeneratedType(t) && !_visited.Contains(t))
            {
                var w = new Writer(this);
                w.TypeDef(t);
                texts.Add(w.Finish());
            }
        }
        foreach (var m in _md.MethodDefinitions.Where(m => !_visited.Contains(m)))
        {
            if (_visited.Contains(m))
                continue; // inzwischen von einem anderen unbenutzten Element erreicht
            var w = new Writer(this);
            w.MethodDef(m);
            texts.Add(w.Finish());
        }
        foreach (var f in _md.FieldDefinitions.Where(f => !_visited.Contains(f)))
        {
            var w = new Writer(this);
            w.FieldDef(f);
            texts.Add(w.Finish());
        }
        texts.Sort(StringComparer.Ordinal);
        for (var i = 0; i < texts.Count; i++)
            Add($"Erzeugt ohne Verwender {i}", new Member(texts[i]));
    }

    // ---- IL ------------------------------------------------------------------------------

    private readonly record struct Instruction(int Offset, IlCode Code, long Operand, int[]? Targets)
    {
        public bool IsBranch => Targets is not null;
    }

    private static List<Instruction> Decode(MethodBodyBlock body)
    {
        var result = new List<Instruction>();
        var r = body.GetILReader();
        while (r.RemainingBytes > 0)
        {
            var offset = r.Offset;
            int value = r.ReadByte();
            if (value == 0xFE)
                value = 0xFE00 | r.ReadByte();
            var code = IlCode.Of(value);
            long operand = 0;
            int[]? targets = null;
            switch (code.Operand)
            {
                case System.Reflection.Emit.OperandType.InlineNone: break;
                case System.Reflection.Emit.OperandType.ShortInlineBrTarget: { int d = r.ReadSByte(); targets = [r.Offset + d]; break; }
                case System.Reflection.Emit.OperandType.InlineBrTarget: { var d = r.ReadInt32(); targets = [r.Offset + d]; break; }
                case System.Reflection.Emit.OperandType.InlineSwitch:
                    var deltas = new int[r.ReadInt32()];
                    for (var i = 0; i < deltas.Length; i++)
                        deltas[i] = r.ReadInt32();
                    var next = r.Offset;
                    targets = deltas.Select(d => next + d).ToArray();
                    break;
                case System.Reflection.Emit.OperandType.ShortInlineI: operand = r.ReadSByte(); break;
                case System.Reflection.Emit.OperandType.ShortInlineVar: operand = r.ReadByte(); break;
                case System.Reflection.Emit.OperandType.InlineVar: operand = r.ReadUInt16(); break;
                case System.Reflection.Emit.OperandType.InlineI8 or System.Reflection.Emit.OperandType.InlineR: operand = r.ReadInt64(); break;
                default: operand = r.ReadInt32(); break; // InlineI, ShortInlineR und alle Token
            }
            result.Add(new Instruction(offset, code, operand, targets));
        }
        return result;
    }

    /// <summary>
    /// Zerlegt den Anfang eines Konstruktors in Anfangswerte: Abschnitte, die mit leerem Stapel beginnen und mit dem Schreiben eines Feldes
    /// des eigenen Typs bei leerem Stapel enden. Beim Instanzkonstruktor nur bis zum Aufruf des Basiskonstruktors.
    /// </summary>
    private List<(int Start, int End, FieldDefinitionHandle Field)> Split(List<Instruction> code, TypeDefinitionHandle owner, EntityHandle baseType, bool isStatic)
    {
        var parts = new List<(int, int, FieldDefinitionHandle)>();
        var index = code.Select((c, i) => (c.Offset, i)).ToDictionary(x => x.Offset, x => x.i);
        var depthAt = new Dictionary<int, int>();
        var depth = 0;
        var start = 0;
        var furthest = 0; // weitestes Sprungziel: darüber hinweg wird nicht geteilt
        var baseCalled = isStatic;
        for (var i = 0; i < code.Count; i++)
        {
            if (depthAt.TryGetValue(i, out var known))
                depth = known;
            var c = code[i];
            var (pop, push) = Stack(c);
            depth += push - pop;
            foreach (var target in c.Targets ?? [])
            {
                var t = index[target];
                if (t <= i)
                    return []; // Schleife: kein reiner Anfangswertteil
                depthAt[t] = depth;
                furthest = Math.Max(furthest, t);
            }
            if (depth < 0)
                throw new InvalidOperationException("Stapeltiefe negativ.");
            if (depth != 0 || furthest > i + 1)
                continue;
            if (c.Code.Name is "stsfld" or "stfld" && c.Code.Name == (isStatic ? "stsfld" : "stfld")
                && FieldOf(MetadataTokens.EntityHandle((int)c.Operand)) is { } field
                && _md.GetFieldDefinition(field).GetDeclaringType() == owner)
            {
                parts.Add((start, i + 1, field));
                start = i + 1;
                continue;
            }
            if (!isStatic && c.Code.Name == "call" && IsConstructorOf(MetadataTokens.EntityHandle((int)c.Operand), baseType))
            {
                baseCalled = true;
                break;
            }
            break; // erste Anweisung, die kein Anfangswert ist
        }
        return baseCalled ? parts : [];
    }

    private bool IsConstructorOf(EntityHandle method, EntityHandle type)
    {
        if (method.Kind == HandleKind.MethodDefinition)
        {
            var m = _md.GetMethodDefinition((MethodDefinitionHandle)method);
            return Name(m.Name) == ".ctor" && m.GetDeclaringType() == type;
        }
        var reference = _md.GetMemberReference((MemberReferenceHandle)method);
        return Name(reference.Name) == ".ctor" && reference.Parent == type;
    }

    private (int Pop, int Push) Stack(Instruction c)
    {
        if (c.Code.Name == "ret")
            return (0, 0);
        if (c.Code.Name is "call" or "callvirt" or "newobj" or "calli")
        {
            var signature = Signature(MetadataTokens.EntityHandle((int)c.Operand));
            var pop = signature.ParameterTypes.Length + (signature.Header.IsInstance && c.Code.Name != "newobj" ? 1 : 0) + (c.Code.Name == "calli" ? 1 : 0);
            return (pop, c.Code.Name == "newobj" || signature.ReturnType != "void" ? 1 : 0);
        }
        return (c.Code.Pop, c.Code.Push);
    }

    private MethodSignature<string> Signature(EntityHandle h)
    {
        var w = new Writer(this) { Quiet = true };
        return h.Kind switch
        {
            HandleKind.MethodDefinition => _md.GetMethodDefinition((MethodDefinitionHandle)h).DecodeSignature(w, null),
            HandleKind.MemberReference => _md.GetMemberReference((MemberReferenceHandle)h).DecodeMethodSignature(w, null),
            HandleKind.MethodSpecification => Signature(_md.GetMethodSpecification((MethodSpecificationHandle)h).Method),
            HandleKind.StandaloneSignature => _md.GetStandaloneSignature((StandaloneSignatureHandle)h).DecodeMethodSignature(w, null),
            _ => throw new InvalidOperationException($"Kein Methodentoken: {h.Kind}"),
        };
    }

    // ---- Auflösung von Verweisen auf eigene Definitionen -----------------------------------

    private FieldDefinitionHandle? FieldOf(EntityHandle h) => h.Kind switch
    {
        HandleKind.FieldDefinition => (FieldDefinitionHandle)h,
        HandleKind.MemberReference when Resolve((MemberReferenceHandle)h) is { Kind: HandleKind.FieldDefinition } f => (FieldDefinitionHandle)f,
        _ => null,
    };

    private MethodDefinitionHandle? MethodOf(EntityHandle h) => h.Kind switch
    {
        HandleKind.MethodDefinition => (MethodDefinitionHandle)h,
        HandleKind.MethodSpecification => MethodOf(_md.GetMethodSpecification((MethodSpecificationHandle)h).Method),
        HandleKind.MemberReference when Resolve((MemberReferenceHandle)h) is { Kind: HandleKind.MethodDefinition } m => (MethodDefinitionHandle)m,
        _ => null,
    };

    /// <summary>Verweis auf ein Mitglied eines generischen Typs dieser Assembly; sonst null. Bei Überladungen ohne eindeutigen Namen null.</summary>
    private EntityHandle? Resolve(MemberReferenceHandle h)
    {
        var reference = _md.GetMemberReference(h);
        TypeDefinitionHandle type;
        if (reference.Parent.Kind == HandleKind.TypeDefinition)
            type = (TypeDefinitionHandle)reference.Parent;
        else if (reference.Parent.Kind == HandleKind.TypeSpecification
                 && _md.GetTypeSpecification((TypeSpecificationHandle)reference.Parent).DecodeSignature(GenericOwner.Instance, null) is { IsNil: false } owner)
            type = owner;
        else
            return null;
        if (!_membersByName.TryGetValue(type, out var names))
        {
            names = [];
            var definition = _md.GetTypeDefinition(type);
            foreach (var (name, member) in definition.GetFields().Select(f => (Name(_md.GetFieldDefinition(f).Name), (EntityHandle)f))
                         .Concat(definition.GetMethods().Select(m => (Name(_md.GetMethodDefinition(m).Name), (EntityHandle)m))))
            {
                if (!names.TryGetValue(name, out var list))
                    names[name] = list = [];
                list.Add(member);
            }
            _membersByName[type] = names;
        }
        return names.TryGetValue(Name(reference.Name), out var found) && found.Count == 1 ? found[0] : null;
    }

    // ---- Statische Felder hinter einem Anfangswert (Anhaltspunkt für die Begründung) -------

    private IReadOnlySet<string> Reachable(List<Instruction> code, int start, int end, FieldDefinitionHandle own)
    {
        var fields = new HashSet<FieldDefinitionHandle>();
        var calls = new HashSet<MethodDefinitionHandle>();
        Collect(code, start, end, fields, calls);
        var owner = _md.GetFieldDefinition(own).GetDeclaringType();
        var seen = new HashSet<MethodDefinitionHandle>();
        var queue = new Queue<MethodDefinitionHandle>(calls);
        // Der erste Zugriff auf einen anderen Typ kann dessen statischen Konstruktor auslösen; der eigene läuft bereits oder ist gelaufen.
        void EnqueueTypeInitializers(HashSet<FieldDefinitionHandle> usedFields, HashSet<MethodDefinitionHandle> usedMethods)
        {
            foreach (var type in usedFields.Select(f => _md.GetFieldDefinition(f).GetDeclaringType())
                         .Concat(usedMethods.Select(m => _md.GetMethodDefinition(m).GetDeclaringType())).Distinct())
                if (type != owner && TypeInitializer(type) is { } initializer)
                    queue.Enqueue(initializer);
        }
        EnqueueTypeInitializers(fields, calls);
        while (queue.TryDequeue(out var m))
        {
            if (!seen.Add(m))
                continue;
            if (!_effects.TryGetValue(m, out var e))
            {
                e = ([], []);
                var method = _md.GetMethodDefinition(m);
                if (method.RelativeVirtualAddress != 0)
                {
                    var body = Decode(_pe.GetMethodBody(method.RelativeVirtualAddress));
                    Collect(body, 0, body.Count, e.Fields, e.Calls);
                    // Ein statischer Konstruktor läuft einmal: Seine eigenen Felder hängen nicht an der Folge der Verwender.
                    if (Name(method.Name) == ".cctor")
                        e.Fields.RemoveWhere(f => _md.GetFieldDefinition(f).GetDeclaringType() == method.GetDeclaringType());
                }
                _effects[m] = e;
            }
            fields.UnionWith(e.Fields);
            foreach (var c in e.Calls)
                queue.Enqueue(c);
            EnqueueTypeInitializers(e.Fields, e.Calls);
        }
        fields.Remove(own);
        return fields.Select(f => new Writer(this) { Quiet = true }.FieldDef(f)).ToHashSet(StringComparer.Ordinal);
    }

    private MethodDefinitionHandle? TypeInitializer(TypeDefinitionHandle type)
    {
        if (!_typeInitializers.TryGetValue(type, out var result))
        {
            foreach (var m in _md.GetTypeDefinition(type).GetMethods())
                if (Name(_md.GetMethodDefinition(m).Name) == ".cctor")
                    result = m;
            _typeInitializers[type] = result;
        }
        return result;
    }

    private void Collect(List<Instruction> code, int start, int end, HashSet<FieldDefinitionHandle> fields, HashSet<MethodDefinitionHandle> calls)
    {
        for (var i = start; i < end; i++)
        {
            if (code[i].Code.Name is "ldsfld" or "ldsflda" or "stsfld")
            {
                if (FieldOf(MetadataTokens.EntityHandle((int)code[i].Operand)) is { } f && !Name(_md.GetFieldDefinition(f).Name).StartsWith('<'))
                    fields.Add(f);
            }
            else if (code[i].Code.Operand == System.Reflection.Emit.OperandType.InlineMethod
                     && MethodOf(MetadataTokens.EntityHandle((int)code[i].Operand)) is { } m)
                calls.Add(m);
        }
    }

    // ---- Kanonischer Text ----------------------------------------------------------------

    /// <summary>Liefert zum TypeSpec eines generischen Typs dessen Definition in dieser Assembly (sonst nil).</summary>
    private sealed class GenericOwner : ISignatureTypeProvider<TypeDefinitionHandle, object?>
    {
        public static readonly GenericOwner Instance = new();
        public TypeDefinitionHandle GetTypeFromDefinition(MetadataReader r, TypeDefinitionHandle h, byte k) => h;
        public TypeDefinitionHandle GetGenericInstantiation(TypeDefinitionHandle g, ImmutableArray<TypeDefinitionHandle> a) => g;
        public TypeDefinitionHandle GetTypeFromReference(MetadataReader r, TypeReferenceHandle h, byte k) => default;
        public TypeDefinitionHandle GetTypeFromSpecification(MetadataReader r, object? c, TypeSpecificationHandle h, byte k) => default;
        public TypeDefinitionHandle GetArrayType(TypeDefinitionHandle e, ArrayShape s) => default;
        public TypeDefinitionHandle GetByReferenceType(TypeDefinitionHandle e) => default;
        public TypeDefinitionHandle GetFunctionPointerType(MethodSignature<TypeDefinitionHandle> s) => default;
        public TypeDefinitionHandle GetGenericMethodParameter(object? c, int i) => default;
        public TypeDefinitionHandle GetGenericTypeParameter(object? c, int i) => default;
        public TypeDefinitionHandle GetModifiedType(TypeDefinitionHandle m, TypeDefinitionHandle u, bool r) => default;
        public TypeDefinitionHandle GetPinnedType(TypeDefinitionHandle e) => default;
        public TypeDefinitionHandle GetPointerType(TypeDefinitionHandle e) => default;
        public TypeDefinitionHandle GetPrimitiveType(PrimitiveTypeCode c) => default;
        public TypeDefinitionHandle GetSZArrayType(TypeDefinitionHandle e) => default;
    }

    /// <summary>
    /// Schreibt ein Element. Verweise auf Erzeugtes mit Nummer bekommen eine laufende Marke in der Reihenfolge der ersten Verwendung;
    /// <see cref="Finish"/> hängt deren Inhalt an, bis nichts Neues mehr hinzukommt.
    /// </summary>
    private sealed class Writer(AssemblyImage image) : ISignatureTypeProvider<string, object?>
    {
        private readonly StringBuilder _text = new();
        private readonly Dictionary<EntityHandle, string> _marks = [];
        private readonly Queue<EntityHandle> _pending = [];
        private MetadataReader Md => image._md;

        /// <summary>Nur Namen auflösen: nichts als erfasst vermerken (Hilfsaufrufe außerhalb des Abbilds).</summary>
        public bool Quiet { get; init; }

        public void Line(string text) => _text.Append(text).Append('\n');

        public string Finish()
        {
            while (_pending.TryDequeue(out var h))
            {
                Line($"-- {_marks[h]}");
                switch (h.Kind)
                {
                    case HandleKind.TypeDefinition: GeneratedTypeBody((TypeDefinitionHandle)h); break;
                    case HandleKind.MethodDefinition: Method((MethodDefinitionHandle)h); break;
                    case HandleKind.FieldDefinition: Field((FieldDefinitionHandle)h); break;
                }
            }
            return _text.ToString();
        }

        private string Mark(EntityHandle h, string kind)
        {
            if (!_marks.TryGetValue(h, out var mark))
            {
                _marks[h] = mark = $"erzeugt#{_marks.Count}({kind})";
                _pending.Enqueue(h);
            }
            return mark;
        }

        private void Visit(EntityHandle h)
        {
            if (!Quiet)
                image._visited.Add(h);
        }

        private string N(StringHandle h) => image.Name(h);

        // Namen

        public string TypeDef(TypeDefinitionHandle h)
        {
            var type = Md.GetTypeDefinition(h);
            var name = N(type.Name);
            if (GeneratedType.Match(name) is { Success: true } g)
                return Mark(h, g.Groups[1].Value + name[g.Length..]);
            var outer = type.GetDeclaringType();
            return !outer.IsNil ? $"{TypeDef(outer)}/{name}" : N(type.Namespace) is { Length: > 0 } ns ? $"{ns}.{name}" : name;
        }

        public string FieldDef(FieldDefinitionHandle h)
        {
            var field = Md.GetFieldDefinition(h);
            var owner = TypeDef(field.GetDeclaringType());
            return GeneratedField.Match(N(field.Name)) is { Success: true } g
                ? $"{owner}::{Mark(h, g.Groups[1].Value + g.Groups[2].Value)}"
                : $"{owner}::{N(field.Name)}";
        }

        public string MethodDef(MethodDefinitionHandle h)
        {
            var method = Md.GetMethodDefinition(h);
            var owner = TypeDef(method.GetDeclaringType());
            return GeneratedMethod.Match(N(method.Name)) is { Success: true } g
                ? $"{owner}::{Mark(h, g.Groups[1].Value)}"
                : $"{owner}::{MethodKey(h)}";
        }

        public string MethodKey(MethodDefinitionHandle h)
        {
            var method = Md.GetMethodDefinition(h);
            return $"{N(method.Name)}{SignatureText(method.DecodeSignature(this, null))}";
        }

        private static string SignatureText(MethodSignature<string> s) =>
            $"{(s.GenericParameterCount > 0 ? $"`{s.GenericParameterCount}" : "")}({string.Join(", ", s.ParameterTypes)}) : {s.ReturnType} [{s.Header}]";

        private string Token(EntityHandle h)
        {
            switch (h.Kind)
            {
                case HandleKind.TypeDefinition: return TypeDef((TypeDefinitionHandle)h);
                case HandleKind.TypeReference: return TypeRef((TypeReferenceHandle)h);
                case HandleKind.TypeSpecification: return Md.GetTypeSpecification((TypeSpecificationHandle)h).DecodeSignature(this, null);
                case HandleKind.FieldDefinition: return $"{FieldDef((FieldDefinitionHandle)h)} : {Md.GetFieldDefinition((FieldDefinitionHandle)h).DecodeSignature(this, null)}";
                case HandleKind.MethodDefinition: return MethodDef((MethodDefinitionHandle)h);
                case HandleKind.MethodSpecification:
                    var spec = Md.GetMethodSpecification((MethodSpecificationHandle)h);
                    return $"{Token(spec.Method)}<{string.Join(", ", spec.DecodeSignature(this, null))}>";
                case HandleKind.MemberReference:
                    var reference = Md.GetMemberReference((MemberReferenceHandle)h);
                    var parent = Token(reference.Parent);
                    var name = N(reference.Name);
                    if (image.Resolve((MemberReferenceHandle)h) is { } definition)
                    {
                        if (definition.Kind == HandleKind.MethodDefinition && GeneratedMethod.Match(name) is { Success: true } gm)
                            name = Mark(definition, gm.Groups[1].Value);
                        else if (definition.Kind == HandleKind.FieldDefinition && GeneratedField.Match(name) is { Success: true } gf)
                            name = Mark(definition, gf.Groups[1].Value + gf.Groups[2].Value);
                    }
                    return reference.GetKind() == MemberReferenceKind.Field
                        ? $"{parent}::{name} : {reference.DecodeFieldSignature(this, null)}"
                        : $"{parent}::{name}{SignatureText(reference.DecodeMethodSignature(this, null))}";
                case HandleKind.StandaloneSignature:
                    return SignatureText(Md.GetStandaloneSignature((StandaloneSignatureHandle)h).DecodeMethodSignature(this, null));
                default: throw new InvalidOperationException($"Token {h.Kind} nicht unterstützt.");
            }
        }

        private string TypeRef(TypeReferenceHandle h)
        {
            var type = Md.GetTypeReference(h);
            var name = N(type.Namespace) is { Length: > 0 } ns ? $"{ns}.{N(type.Name)}" : N(type.Name);
            return type.ResolutionScope.Kind switch
            {
                HandleKind.TypeReference => $"{TypeRef((TypeReferenceHandle)type.ResolutionScope)}/{name}",
                HandleKind.AssemblyReference => image.Scope(N(Md.GetAssemblyReference((AssemblyReferenceHandle)type.ResolutionScope).Name)) + name,
                _ => name,
            };
        }

        // Elemente

        public void TypeHeader(TypeDefinitionHandle h)
        {
            Visit(h);
            var type = Md.GetTypeDefinition(h);
            Line($"{type.Attributes} : {(type.BaseType.IsNil ? "-" : Token(type.BaseType))}");
            Generics(type.GetGenericParameters());
            var layout = type.GetLayout();
            if (!layout.IsDefault)
                Line($"Layout {layout.PackingSize}/{layout.Size}");
            foreach (var line in type.GetInterfaceImplementations().Select(Md.GetInterfaceImplementation)
                         .Select(i => $"Schnittstelle {Token(i.Interface)} {AttributeText(i.GetCustomAttributes())}").Order(StringComparer.Ordinal))
                Line(line);
            foreach (var line in type.GetMethodImplementations().Select(Md.GetMethodImplementation)
                         .Select(i => $"Umsetzung {Token(i.MethodDeclaration)} = {Token(i.MethodBody)}").Order(StringComparer.Ordinal))
                Line(line);
            Attributes(type.GetCustomAttributes());
            // Bei Strukturen bestimmt die Feldfolge das Speicherbild.
            if (image.IsValueType(type) && !type.Attributes.HasFlag(TypeAttributes.Sealed | TypeAttributes.ExplicitLayout))
                Line("Feldfolge " + string.Join(", ", type.GetFields().Select(Md.GetFieldDefinition)
                    .Where(f => !f.Attributes.HasFlag(FieldAttributes.Static)).Select(f => N(f.Name))));
        }

        private void GeneratedTypeBody(TypeDefinitionHandle h)
        {
            TypeHeader(h);
            var type = Md.GetTypeDefinition(h);
            foreach (var f in type.GetFields())
                Field(f);
            foreach (var m in type.GetMethods())
            {
                if (GeneratedMethod.IsMatch(N(Md.GetMethodDefinition(m).Name)))
                    MethodDef(m); // eigene Marke, Rumpf folgt
                else
                    Method(m);
            }
            foreach (var p in type.GetProperties())
                Property(p);
        }

        public void Field(FieldDefinitionHandle h)
        {
            Visit(h);
            var f = Md.GetFieldDefinition(h);
            var name = GeneratedField.IsMatch(N(f.Name)) ? "" : N(f.Name);
            Line($"Feld {name} : {f.DecodeSignature(this, null)} {f.Attributes}{(f.GetOffset() >= 0 ? $" @{f.GetOffset()}" : "")}{Constant(f.GetDefaultValue())}{Marshalling(f.GetMarshallingDescriptor())}");
            Attributes(f.GetCustomAttributes());
        }

        public void Property(PropertyDefinitionHandle h)
        {
            var p = Md.GetPropertyDefinition(h);
            var a = p.GetAccessors();
            Line($"Eigenschaft {N(p.Name)} : {SignatureText(p.DecodeSignature(this, null))} {p.Attributes}{Constant(p.GetDefaultValue())}");
            Line($"get {(a.Getter.IsNil ? "-" : MethodDef(a.Getter))}; set {(a.Setter.IsNil ? "-" : MethodDef(a.Setter))}");
            Attributes(p.GetCustomAttributes());
        }

        public void Event(EventDefinitionHandle h)
        {
            var e = Md.GetEventDefinition(h);
            var a = e.GetAccessors();
            Line($"Ereignis {N(e.Name)} : {Token(e.Type)} {e.Attributes}");
            Line($"add {(a.Adder.IsNil ? "-" : MethodDef(a.Adder))}; remove {(a.Remover.IsNil ? "-" : MethodDef(a.Remover))}; raise {(a.Raiser.IsNil ? "-" : MethodDef(a.Raiser))}");
            Attributes(e.GetCustomAttributes());
        }

        public void MethodHeader(MethodDefinitionHandle h)
        {
            Visit(h);
            var m = Md.GetMethodDefinition(h);
            Line($"{m.Attributes} | {m.ImplAttributes} | {SignatureText(m.DecodeSignature(this, null))}");
            Generics(m.GetGenericParameters());
            foreach (var p in m.GetParameters().Select(Md.GetParameter).OrderBy(p => p.SequenceNumber))
                Line($"Parameter {p.SequenceNumber} {N(p.Name)} {p.Attributes}{Constant(p.GetDefaultValue())}{Marshalling(p.GetMarshallingDescriptor())} {AttributeText(p.GetCustomAttributes())}");
            Attributes(m.GetCustomAttributes());
            if (m.Attributes.HasFlag(MethodAttributes.PinvokeImpl))
            {
                var import = m.GetImport();
                Line($"Import {N(Md.GetModuleReference(import.Module).Name)}!{N(import.Name)} {import.Attributes}");
            }
        }

        public void Method(MethodDefinitionHandle h)
        {
            MethodHeader(h);
            var m = Md.GetMethodDefinition(h);
            if (m.RelativeVirtualAddress == 0)
                return;
            var body = image._pe.GetMethodBody(m.RelativeVirtualAddress);
            image.BodyCount++;
            Line($"maxstack {body.MaxStack}, init {body.LocalVariablesInitialized}");
            if (!body.LocalSignature.IsNil)
                Line("Lokale " + string.Join(", ", Md.GetStandaloneSignature(body.LocalSignature).DecodeLocalSignature(this, null)));
            var code = Decode(body);
            Instructions(code, 0, code.Count, body, ownLocals: false);
            var index = code.Select((c, i) => (c.Offset, i)).ToDictionary(x => x.Offset, x => x.i);
            index[body.GetILReader().Length] = code.Count;
            foreach (var r in body.ExceptionRegions)
                Line($"{r.Kind} {index[r.TryOffset]}-{index[r.TryOffset + r.TryLength]} → {index[r.HandlerOffset]}-{index[r.HandlerOffset + r.HandlerLength]}" +
                     $"{(r.CatchType.IsNil ? "" : " " + Token(r.CatchType))}{(r.Kind == ExceptionRegionKind.Filter ? $" Filter {index[r.FilterOffset]}" : "")}");
        }

        /// <param name="ownLocals">Lokale in der Folge ihrer Verwendung benennen: Ihre Platznummer hängt sonst an der Folge der Anfangswerte.</param>
        public void Instructions(List<Instruction> code, int start, int end, MethodBodyBlock body, bool ownLocals)
        {
            var index = code.Select((c, i) => (c.Offset, i)).ToDictionary(x => x.Offset, x => x.i);
            var types = !ownLocals || body.LocalSignature.IsNil ? []
                : Md.GetStandaloneSignature(body.LocalSignature).DecodeLocalSignature(new Writer(image) { Quiet = true }, null);
            var locals = new Dictionary<int, int>();
            for (var i = start; i < end; i++)
            {
                var c = code[i];
                var name = c.Code.Name;
                if (ownLocals && LocalSlot(c) is var (op, slot))
                {
                    var known = locals.TryGetValue(slot, out var number);
                    if (!known)
                        locals[slot] = number = locals.Count;
                    Line($"{i - start} {op} lokal#{number}{(known ? "" : " : " + types[slot])}");
                    continue;
                }
                var operand = c.Code.Operand switch
                {
                    System.Reflection.Emit.OperandType.InlineNone => "",
                    // Kurz- und Langform eines Sprungs unterscheiden sich nur in der Entfernung; über Teilstücke hinweg nicht vergleichbar.
                    _ when c.IsBranch => string.Join(",", c.Targets!.Select(t => index[t] - start)),
                    System.Reflection.Emit.OperandType.InlineString => Quote(Md.GetUserString((UserStringHandle)MetadataTokens.Handle((int)c.Operand))),
                    System.Reflection.Emit.OperandType.InlineField or System.Reflection.Emit.OperandType.InlineMethod or System.Reflection.Emit.OperandType.InlineType
                        or System.Reflection.Emit.OperandType.InlineTok or System.Reflection.Emit.OperandType.InlineSig => Token(MetadataTokens.EntityHandle((int)c.Operand)),
                    _ => c.Operand.ToString(System.Globalization.CultureInfo.InvariantCulture),
                };
                Line($"{i - start} {(c.IsBranch ? name.Replace(".s", "") : name)} {operand}");
            }
        }

        private static (string Op, int Slot)? LocalSlot(Instruction c)
        {
            var name = c.Code.Name;
            if (!name.StartsWith("ldloc", StringComparison.Ordinal) && !name.StartsWith("stloc", StringComparison.Ordinal))
                return null;
            var parts = name.Split('.');
            return (parts[0], parts.Length > 1 && int.TryParse(parts[1], out var slot) ? slot : (int)c.Operand);
        }

        private static string Quote(string s) => "\"" + s.Replace("\\", "\\\\").Replace("\n", "\\n").Replace("\r", "\\r") + "\"";

        private string Constant(ConstantHandle h)
        {
            if (h.IsNil)
                return "";
            var c = Md.GetConstant(h);
            return $" = {c.TypeCode} {Convert.ToHexString(Md.GetBlobBytes(c.Value))}";
        }

        private string Marshalling(BlobHandle h) => h.IsNil ? "" : $" MarshalAs {Convert.ToHexString(Md.GetBlobBytes(h))}";

        private void Generics(GenericParameterHandleCollection parameters)
        {
            foreach (var p in parameters.Select(Md.GetGenericParameter))
                Line($"Typparameter {p.Index} {N(p.Name)} {p.Attributes} " +
                     string.Join(", ", p.GetConstraints().Select(Md.GetGenericParameterConstraint).Select(c => $"{Token(c.Type)} {AttributeText(c.GetCustomAttributes())}")) +
                     AttributeText(p.GetCustomAttributes()));
        }

        public void Attributes(CustomAttributeHandleCollection attributes)
        {
            if (AttributeText(attributes) is { Length: > 0 } text)
                Line(text);
        }

        private string AttributeText(CustomAttributeHandleCollection attributes) =>
            string.Join("\n", attributes.Select(Md.GetCustomAttribute).Select(a =>
            {
                var constructor = Token(a.Constructor);
                if (constructor.Contains("AssemblyInformationalVersionAttribute", StringComparison.Ordinal))
                    return null; // enthält die Commit-Kennung
                // Der eigene Name und Freigaben innerhalb des Kerns ändern sich, wenn sich der Kern auf mehr Assemblies verteilt.
                if (constructor.Contains("AssemblyTitleAttribute", StringComparison.Ordinal) && FirstString(a) == image._name
                    || constructor.Contains("InternalsVisibleToAttribute", StringComparison.Ordinal) && image._core.Contains(image._name) && image._core.Contains(FirstString(a)))
                    return null;
                // Das Argument ist der nummerierte Name des Zustandsautomaten; dessen Inhalt hängt am Rumpf der Methode.
                var argument = constructor.Contains("StateMachineAttribute", StringComparison.Ordinal) ? "" : Convert.ToHexString(Md.GetBlobBytes(a.Value));
                return $"[{constructor} {argument}]";
            }).Where(t => t is not null).Order(StringComparer.Ordinal));

        /// <summary>Erstes Argument eines Attributs, dessen Konstruktor mit einer Zeichenkette beginnt.</summary>
        private string FirstString(CustomAttribute attribute)
        {
            var reader = Md.GetBlobReader(attribute.Value);
            reader.ReadUInt16(); // Vorspann
            return reader.ReadSerializedString() ?? "";
        }

        // Signaturen

        public string GetTypeFromDefinition(MetadataReader r, TypeDefinitionHandle h, byte k) => TypeDef(h);
        public string GetTypeFromReference(MetadataReader r, TypeReferenceHandle h, byte k) => TypeRef(h);
        public string GetTypeFromSpecification(MetadataReader r, object? c, TypeSpecificationHandle h, byte k) => Token(h);
        public string GetPrimitiveType(PrimitiveTypeCode c) => c.ToString().ToLowerInvariant();
        public string GetSZArrayType(string e) => e + "[]";
        public string GetArrayType(string e, ArrayShape s) => $"{e}[{s.Rank};{string.Join(',', s.Sizes)};{string.Join(',', s.LowerBounds)}]";
        public string GetByReferenceType(string e) => e + "&";
        public string GetPointerType(string e) => e + "*";
        public string GetPinnedType(string e) => e + " pinned";
        public string GetModifiedType(string m, string u, bool required) => $"{u} mod{(required ? "req" : "opt")}({m})";
        public string GetGenericInstantiation(string g, ImmutableArray<string> a) => $"{g}<{string.Join(", ", a)}>";
        public string GetGenericTypeParameter(object? c, int i) => $"!{i}";
        public string GetGenericMethodParameter(object? c, int i) => $"!!{i}";
        public string GetFunctionPointerType(MethodSignature<string> s) => $"fnptr{SignatureText(s)}";
    }
}
