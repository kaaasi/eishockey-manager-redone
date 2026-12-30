using System.Reflection;

namespace EishockeyManager.UI.Tests.Architektur;

/// <summary>
/// Welche Methoden des Kerns ändern Spielzustand, der vor dem Aufruf schon da war? Verfolgt Schreibstellen auf Zustandstypen des
/// Spielstands über Aufrufe, Lambdas und Iteratoren hinweg bis zu dem Parameter, über den der Zustand hereinkam. Objekte, die eine Methode
/// selbst anlegt, zählen nicht. Grenze: Reflexion, Umwege über Felder zustandsfremder Objekte und Schreiben durch Bibliotheksmethoden
/// außer den in <see cref="IlFlow"/> genannten sieht die Auswertung nicht.
/// </summary>
internal sealed class StateWrites : IlFlow
{
    private readonly HashSet<Type> _state;
    private readonly Dictionary<MethodBase, int> _writes = [];
    private readonly Dictionary<MethodBase, int> _returns = [];
    private readonly HashSet<MethodBase> _returnsShared = [];
    private readonly Dictionary<MethodBase, List<MethodBase>> _overrides = [];
    private readonly Dictionary<MethodBase, string> _causes = [];
    private MethodBase _current = null!;
    private bool _changed;

    public StateWrites(IReadOnlyCollection<Assembly> core, IEnumerable<Type> stateTypes) : base(core)
    {
        _state = [.. stateTypes];
        var methods = Types.SelectMany(Methods).ToList();
        foreach (var type in Types.Where(t => t is { IsInterface: false }))
        {
            foreach (var method in type.GetMethods(All).Where(m => m.IsVirtual && m.GetBaseDefinition() != m))
                Override(method.GetBaseDefinition(), method);
            foreach (var contract in type.GetInterfaces().Where(i => core.Contains(i.Assembly) && !type.IsGenericTypeDefinition))
            {
                var map = type.GetInterfaceMap(contract);
                for (var i = 0; i < map.InterfaceMethods.Length; i++)
                    Override(map.InterfaceMethods[i], map.TargetMethods[i]);
            }
        }
        do
        {
            _changed = false;
            foreach (var method in methods)
            {
                _current = method;
                Walk(method, repeat: true);
            }
        }
        while (_changed);
    }

    /// <summary>Ändert die Methode Zustand, der ihr übergeben wurde oder der statisch gehalten wird?</summary>
    public bool Writes(MethodBase method) => (_writes.GetValueOrDefault(method) & (method.IsConstructor && !method.IsStatic ? ~1 : ~0)) != 0;

    /// <summary>Gibt die Methode eine Sammlung heraus, die nicht sie selbst angelegt hat?</summary>
    public bool ReturnsShared(MethodBase method) => _returnsShared.Contains(method);

    /// <summary>Weg zur ersten gefundenen Schreibstelle (für Fehlermeldungen).</summary>
    public string Cause(MethodBase method) => _causes.GetValueOrDefault(method, "");

    private void Override(MethodBase contract, MethodBase method)
    {
        if (!_overrides.TryGetValue(contract, out var list))
            _overrides[contract] = list = [];
        list.Add(method);
    }

    private int AllParameters => (1 << Math.Min(29, _current.GetParameters().Length + (_current.IsStatic ? 0 : 1))) - 1;


    private void Write(int roots, MemberInfo? place)
    {
        var known = _writes.GetValueOrDefault(_current);
        if ((known | roots) == known)
            return;
        _writes[_current] = known | roots;
        _changed = true;
        var further = place is MethodBase called ? Cause(called) : "";
        _causes.TryAdd(_current, $"{place?.DeclaringType?.Name}.{place?.Name}{(further.Length is > 0 and < 300 ? " > " + further : "")}");
    }

    protected override void OnStore(FieldInfo field, Value target, int offset)
    {
        if (!target.Own && _state.Contains(field.DeclaringType!))
            Write(target.Roots, field);
    }

    protected override void OnMutate(Value container, int offset)
    {
        // Was eine Lambda oder ein Iterator eingefangen hat, kommt vom Aufrufer; das Feld der erzeugten Klasse sagt darüber nichts.
        if (!container.Own && (container.Field is null || IsGenerated(container.Field.DeclaringType!) || _state.Contains(container.Field.DeclaringType!)))
            Write(container.Roots, container.Field);
    }

    protected override void OnReturn(Value value)
    {
        var known = _returns.GetValueOrDefault(_current);
        _changed |= (known | value.Roots) != known;
        _returns[_current] = known | value.Roots;
        if (!value.Own && (value.Roots != 0 || value.Field is not null))
            _changed |= _returnsShared.Add(_current);
    }

    protected override (int Roots, bool Own) OnCall(MethodBase callee, Value[] arguments, bool creates, int offset)
    {
        var result = 0;
        foreach (var target in _overrides.TryGetValue(callee, out var overriding) ? overriding.Append(callee) : [callee])
        {
            // Der Konstruktor bekommt sein neues Objekt nicht als Argument.
            var writes = creates ? _writes.GetValueOrDefault(target) >> 1 : _writes.GetValueOrDefault(target);
            var returns = _returns.GetValueOrDefault(target);
            if ((_writes.GetValueOrDefault(target) & StaticRoot) != 0)
                Write(StaticRoot, callee);
            var parameters = callee.GetParameters();
            for (var i = 0; i < arguments.Length; i++)
            {
                var parameter = i - (arguments.Length - parameters.Length);
                if (parameter >= 0 && parameters[parameter] is { ParameterType.IsByRef: true, IsIn: false })
                    OnMutate(arguments[i], offset);
                if ((writes >> i & 1) != 0 && !OwnContainer(arguments[i], i))
                    Write(arguments[i].Roots, callee);
                if ((returns >> i & 1) != 0)
                    result |= arguments[i].Roots;
            }
            result |= returns & StaticRoot;

            bool OwnContainer(Value value, int index)
            {
                var offsetOfThis = arguments.Length - parameters.Length;
                if (!value.Own || index < offsetOfThis)
                    return value.Own && callee.DeclaringType!.IsValueType;
                var type = parameters[index - offsetOfThis].ParameterType;
                // Umgebung einer lokalen Funktion (Struktur als Verweis): hält, was die Methode hineinlegt.
                if (type.IsByRef && IsGenerated(type.GetElementType()!))
                    return false;
                return type.IsByRef || IsContainer(type) || type.IsValueType;
            }
        }
        if (!creates)
            return (result, !_returnsShared.Contains(callee));
        var type = callee.DeclaringType!;
        if (IsGenerated(type))
        {
            // Umgebung einer Lambda oder Iterator: hält, was die Methode hineinlegt.
            if (type.GetMethod("MoveNext", All) is { } next && (_writes.GetValueOrDefault(next) & 1) != 0)
                Write(AllParameters, callee);
            return (AllParameters, false);
        }
        return (_state.Contains(type) ? 0 : arguments.Aggregate(0, (mask, a) => mask | a.Roots), false);
    }

    protected override void OnDelegate(MethodBase callee, Value target, int offset)
    {
        var writes = _writes.GetValueOrDefault(callee);
        if (!callee.IsStatic && (writes & 1) != 0)
            Write(target.Roots, callee);
        // Zustand, den der Delegat über seine Argumente bekommt, stammt im Zweifel aus den Parametern dieser Methode.
        if ((writes & ~1 & ~StaticRoot) != 0 || callee.IsStatic && (writes & 1) != 0)
            Write(AllParameters, callee);
        if ((writes & StaticRoot) != 0)
            Write(StaticRoot, callee);
    }
}
