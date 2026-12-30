using System.Collections;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;

namespace EishockeyManager.UI.Tests.Architektur;

/// <summary>
/// Verfolgt im IL einer Methode, woher ein Wert kommt: aus welchem Feld (<see cref="Value.Field"/>) und über welche Parameter
/// (<see cref="Value.Roots"/>). Grundlage der Architekturtests über Schreibstellen; ohne Analysepaket. Geradeaus gelesen, Sprünge
/// bringen den Stapel ihres Ziels mit; Reflexion und Zeiger sieht die Auswertung nicht.
/// </summary>
internal abstract class IlFlow
{
    protected const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    /// <summary>Wurzel „statischer Zustand“ bzw. „über einen Delegaten“ neben den Parametern (Bit 0 = <c>this</c> oder erster Parameter).</summary>
    protected const int StaticRoot = 1 << 30;

    /// <param name="Field">Feld, aus dem die Sammlung oder Adresse stammt; <c>null</c> = keines.</param>
    /// <param name="Roots">Bitmaske der Parameter, über die der Wert erreichbar ist.</param>
    /// <param name="Local">Lokale Variable, aus der der Wert geladen ist (−1 = keine).</param>
    /// <param name="Own">Die Sammlung bzw. Adresse selbst gehört der Methode (neu angelegt, lokale Kopie); nur ihr Inhalt hat Wurzeln.</param>
    protected readonly record struct Value(FieldInfo? Field, int Roots, int Local, bool Own)
    {
        public static readonly Value None = new(null, 0, -1, false);
    }

    private static readonly Dictionary<short, OpCode> OpCodesByValue = typeof(OpCodes)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Select(f => (OpCode)f.GetValue(null)!)
        .ToDictionary(o => o.Value);

    private static readonly HashSet<string> Mutators =
    [
        "Add", "AddRange", "Remove", "RemoveAt", "RemoveAll", "RemoveRange", "Clear", "Insert", "InsertRange", "Sort", "Reverse", "set_Item",
        "TryAdd", "UnionWith", "ExceptWith", "IntersectWith", "SymmetricExceptWith", "RemoveWhere", "Enqueue", "Dequeue", "Push", "Pop", "EnsureCapacity",
    ];

    /// <summary>Felder erzeugter Klassen (Lambda-Umgebung, Iterator), in die auch schon eine fremde Sammlung gelegt wurde.</summary>
    private readonly HashSet<FieldInfo> _sharedCaptures = [];

    /// <summary>Untersuchte Assemblies; ein Mitglied außerhalb gilt als fremd.</summary>
    protected IReadOnlyCollection<Assembly> Core { get; }

    /// <summary>Typen der Assemblies mit eigenem Namensraum samt ihren eingebetteten.</summary>
    protected IReadOnlyList<Type> Types { get; }

    /// <summary>Zugriffsmethode einer automatischen Eigenschaft und Lesemethode, die nur ein Feld zurückgibt → dieses Feld.</summary>
    protected Dictionary<MethodBase, FieldInfo> AutoFields { get; } = [];

    protected IlFlow(IReadOnlyCollection<Assembly> core)
    {
        Core = core;
        Types = [.. core.SelectMany(a => a.GetTypes()).Where(t => Outermost(t).Namespace?.StartsWith("EishockeyManager", StringComparison.Ordinal) == true)];
        var accessors = Types.SelectMany(t => t.GetProperties(All)).SelectMany(p => p.GetAccessors(true).Select(a => (Property: p, Accessor: a))).ToList();
        foreach (var (property, accessor) in accessors.Where(a => a.Accessor.IsDefined(typeof(CompilerGeneratedAttribute), false)))
            if (property.DeclaringType!.GetField($"<{property.Name}>k__BackingField", All) is { } field)
                AutoFields[accessor] = field;
        foreach (var (_, accessor) in accessors)
            if (ReturnedField(accessor) is { } field)
                AutoFields.TryAdd(accessor, field);
    }

    /// <summary>Feld, wenn die Methode genau <c>return _feld;</c> oder <c>return AutomatischeEigenschaft;</c> ist (Lesesicht).</summary>
    private FieldInfo? ReturnedField(MethodInfo getter)
    {
        if (getter is not { IsStatic: false, IsVirtual: false, DeclaringType.IsGenericType: false } || getter.GetParameters().Length != 0
            || getter.GetMethodBody()?.GetILAsByteArray() is not [0x02, _, _, _, _, _, 0x2A] il)
            return null;
        var token = BitConverter.ToInt32(il, 2);
        return il[1] switch
        {
            0x7B => getter.Module.ResolveField(token),
            0x28 => AutoFields.GetValueOrDefault(getter.Module.ResolveMethod(token)!),
            _ => null,
        };
    }

    protected static IEnumerable<MethodBase> Methods(Type type) => type.GetMethods(All).Cast<MethodBase>().Concat(type.GetConstructors(All));

    protected static bool IsGenerated(MemberInfo member) => member.Name.Contains('<') || member.IsDefined(typeof(CompilerGeneratedAttribute), false);

    protected static bool IsContainer(Type type) =>
        type.IsArray || type.IsGenericType && type.Namespace?.StartsWith("System.Collections", StringComparison.Ordinal) == true;

    /// <summary>Ausschnitt, der in die Sammlung des Aufrufers schreibt, statt sie zu kopieren.</summary>
    protected static bool IsWindow(Type type) =>
        type.IsGenericType && type.GetGenericTypeDefinition() is var window
        && (window == typeof(ArraySegment<>) || window == typeof(Span<>) || window == typeof(Memory<>));

    protected static Type Outermost(Type type)
    {
        while (type.DeclaringType is { } outer)
            type = outer;
        return type;
    }

    /// <summary>Mitglied ohne Typargumente, damit alle Ausprägungen dasselbe Mitglied sind.</summary>
    protected static T Definition<T>(T member) where T : MemberInfo
    {
        MemberInfo result = member is MethodInfo { IsGenericMethod: true, IsGenericMethodDefinition: false } generic ? generic.GetGenericMethodDefinition() : member;
        if (result.DeclaringType is { IsGenericType: true, IsGenericTypeDefinition: false } type)
            result = type.GetGenericTypeDefinition().Module.ResolveMember(result.MetadataToken)!;
        return (T)result;
    }

    protected virtual void OnLoad(FieldInfo field, int offset)
    {
    }

    protected virtual void OnStore(FieldInfo field, Value target, int offset)
    {
    }

    /// <summary>Eine Sammlung, die aus einem Feld, einem Parameter oder einer Variablen stammt, wird geändert.</summary>
    protected virtual void OnMutate(Value container, int offset)
    {
    }

    /// <summary>
    /// Aufruf eines Mitglieds des Kerns; liefert Wurzeln des Ergebnisses und ob eine Sammlung darin neu angelegt ist.
    /// <paramref name="arguments"/> beginnt mit <c>this</c>.
    /// </summary>
    protected virtual (int Roots, bool Own) OnCall(MethodBase callee, Value[] arguments, bool creates, int offset) => (0, false);

    /// <summary>Delegat auf eine Methode des Kerns.</summary>
    protected virtual void OnDelegate(MethodBase callee, Value target, int offset)
    {
    }

    protected virtual void OnReturn(Value value)
    {
    }

    /// <summary>
    /// Liest <paramref name="method"/> einmal; <paramref name="repeat"/> liest vorher schon einmal mit, damit Wurzeln, die eine Schleife
    /// erst weiter hinten in eine Variable legt, von Anfang an bekannt sind (die Meldungen kommen dann doppelt).
    /// </summary>
    protected void Walk(MethodBase method, bool repeat = false)
    {
        var localRoots = new Dictionary<int, int>();
        if (repeat)
            Pass(method, localRoots);
        Pass(method, localRoots);
    }

    private void Pass(MethodBase method, Dictionary<int, int> localRoots)
    {
        var body = method.GetMethodBody();
        if (body?.GetILAsByteArray() is not { } il)
            return;
        var typeArguments = method.DeclaringType is { IsGenericType: true } generic ? generic.GetGenericArguments() : null;
        var methodArguments = method.IsGenericMethod ? method.GetGenericArguments() : null;
        var parameters = method.GetParameters();
        var locals = new Dictionary<int, Value>();
        var stacks = new Dictionary<int, List<Value>>();
        foreach (var clause in body.ExceptionHandlingClauses)
            stacks[clause.HandlerOffset] = clause.Flags is ExceptionHandlingClauseOptions.Clause ? [Value.None] : [];
        var stack = new List<Value>();
        var dead = false;
        for (var position = 0; position < il.Length;)
        {
            var start = position;
            if (stacks.TryGetValue(start, out var incoming) && (dead || incoming.Count > stack.Count))
                stack = [.. incoming];
            dead = false;
            short code = il[position++];
            if (code == 0xFE)
                code = (short)(0xFE00 | il[position++]);
            var op = OpCodesByValue[code];
            var operand = position;
            var size = op.OperandType switch
            {
                OperandType.InlineNone => 0,
                OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
                OperandType.InlineVar => 2,
                OperandType.InlineI8 or OperandType.InlineR => 8,
                OperandType.InlineSwitch => 4 + 4 * BitConverter.ToInt32(il, position),
                _ => 4,
            };
            var argument = size switch
            {
                1 => op.OperandType == OperandType.ShortInlineVar ? il[operand] : (sbyte)il[operand],
                2 => BitConverter.ToUInt16(il, operand),
                >= 4 => BitConverter.ToInt32(il, operand),
                _ => 0,
            };
            position += size;
            if (op.OperandType == OperandType.InlineField)
                Field(op, method.Module.ResolveField(argument, typeArguments, methodArguments)!, start);
            else if (op.OperandType == OperandType.InlineMethod)
                Call(op, method.Module.ResolveMethod(argument, typeArguments, methodArguments)!, start);
            else
                Other(op, argument, start);
            if (op.OperandType is OperandType.InlineBrTarget or OperandType.ShortInlineBrTarget)
                Branch(position + argument, start);
            if (op.OperandType == OperandType.InlineSwitch)
                for (var i = 0; i < argument; i++)
                    Branch(position + BitConverter.ToInt32(il, operand + 4 + 4 * i), start);
            if (op.FlowControl is FlowControl.Branch or FlowControl.Return or FlowControl.Throw)
            {
                stack = [];
                dead = true;
            }
        }

        Value Pop()
        {
            if (stack.Count == 0)
                return Value.None;
            var value = stack[^1];
            stack.RemoveAt(stack.Count - 1);
            return value;
        }

        void Branch(int target, int start)
        {
            if (target > start && (!stacks.TryGetValue(target, out var known) || known.All(v => v == Value.None)))
                stacks[target] = [.. stack];
        }

        void Field(OpCode op, FieldInfo field, int start)
        {
            var own = Core.Contains(field.DeclaringType!.Assembly);
            var definition = own ? Definition(field) : field;
            var tracked = IsContainer(field.FieldType) || op == OpCodes.Ldflda || op == OpCodes.Ldsflda;
            if (op == OpCodes.Ldfld || op == OpCodes.Ldflda)
            {
                var from = Pop();
                if (own)
                    OnLoad(definition, start);
                var source = tracked ? own ? definition : null : field.FieldType.IsValueType && field.DeclaringType.IsValueType ? from.Field : null;
                var holds = op == OpCodes.Ldflda || !own && from.Own || own && IsGenerated(field.DeclaringType) && !_sharedCaptures.Contains(definition);
                stack.Add(new(source, Carries(field.FieldType) || op == OpCodes.Ldflda ? from.Roots : 0, -1, holds && (op != OpCodes.Ldflda || from.Own)));
            }
            else if (op == OpCodes.Ldsfld || op == OpCodes.Ldsflda)
            {
                if (own)
                    OnLoad(definition, start);
                stack.Add(new(own ? definition : null, own && !field.IsInitOnly ? StaticRoot : 0, -1, false));
            }
            else if (op == OpCodes.Stfld)
            {
                var value = Pop();
                var target = Pop();
                if (own)
                    OnStore(definition, target, start);
                if (field.DeclaringType.IsValueType && target.Field is not null)
                    OnMutate(target, start);
                Absorb(target, value);
                if (own && IsGenerated(field.DeclaringType) && !value.Own && value.Roots != 0)
                    _sharedCaptures.Add(definition);
            }
            else if (op == OpCodes.Stsfld)
            {
                Pop();
                if (own)
                    OnStore(definition, new(null, StaticRoot, -1, false), start);
            }
            else
                stack.Add(Value.None);
        }

        void Call(OpCode op, MethodBase callee, int start)
        {
            var own = Core.Contains(callee.DeclaringType!.Assembly) && !callee.DeclaringType.IsArray;
            if (op == OpCodes.Ldftn || op == OpCodes.Ldvirtftn)
            {
                if (op == OpCodes.Ldvirtftn)
                    Pop();
                // Vor ldftn steht das Ziel des Delegaten; newobj des Delegaten nimmt beide vom Stapel.
                if (own)
                    OnDelegate(Definition(callee), stack.Count > 0 ? stack[^1] : Value.None, start);
                stack.Add(Value.None);
                return;
            }
            var creates = op == OpCodes.Newobj;
            var instance = !callee.IsStatic && !creates;
            var arguments = new Value[callee.GetParameters().Length + (instance ? 1 : 0)];
            for (var i = arguments.Length - 1; i >= 0; i--)
                arguments[i] = Pop();
            var self = instance ? arguments[0] : Value.None;
            var all = arguments.Aggregate(0, (mask, a) => mask | a.Roots);
            var type = callee is MethodInfo { } info ? info.ReturnType : callee.DeclaringType;
            var result = Value.None;
            if (own)
            {
                var definition = Definition(callee);
                if (AutoFields.TryGetValue(definition, out var field))
                {
                    if (definition.Name.StartsWith("get_", StringComparison.Ordinal))
                    {
                        OnLoad(field, start);
                        result = new(IsContainer(field.FieldType) ? field : null, field.IsStatic ? field.IsInitOnly ? 0 : StaticRoot : self.Roots, -1, false);
                    }
                    else
                    {
                        OnStore(field, field.IsStatic ? new(null, StaticRoot, -1, false) : self, start);
                        Absorb(self, arguments[^1]);
                    }
                }
                else
                {
                    var (roots, fresh) = OnCall(definition, arguments, creates, start);
                    result = new(null, roots, -1, fresh);
                }
            }
            else
            {
                if (instance && (Mutators.Contains(callee.Name) || callee.DeclaringType.IsArray && callee.Name == "Set"))
                {
                    OnMutate(self, start);
                    foreach (var value in arguments.Skip(1))
                        Absorb(self, value);
                }
                else if (callee.DeclaringType == typeof(Array) && callee.Name is "Clear" or "Fill" or "Resize" or "Reverse" or "Sort")
                    OnMutate(arguments[0], start);
                else if (callee.DeclaringType == typeof(Array) && callee.Name is "Copy" && arguments.Length >= 3)
                    OnMutate(arguments[arguments.Length == 3 ? 1 : 2], start);
                var inner = instance && (callee.DeclaringType.IsArray && callee.Name == "Address" || callee.Name == "get_Item" && IsContainer(type))
                    ? self.Field : callee.DeclaringType.FullName == "System.Runtime.InteropServices.CollectionsMarshal" ? arguments[0].Field : null;
                var view = inner is not null || callee.Name is "get_Item" or "get_Values" or "get_Value" or "get_Current" or "AsSpan" or "Slice" or "AsReadOnly" or "op_Implicit" or "TryGetValue";
                // Ein Element, das selbst ein Objekt ist, gehört nicht der Methode, auch wenn die Sammlung oder der Durchlauf ihr gehört.
                var element = view && !type!.IsValueType && !type.IsByRef && callee.Name is "get_Item" or "get_Current" or "get_Value";
                result = creates && IsWindow(type!) && arguments.Length > 0 ? arguments[0] with { Local = -1 }
                    : new(inner, all, -1, view ? self.Own && !element : creates || IsContainer(type!) || type is { IsInterface: true });
                if (callee.Name == "TryGetValue" && arguments.Length == 3)
                    Absorb(arguments[2], new(null, self.Roots, -1, false));
            }
            if (creates || type != typeof(void))
                stack.Add(Carries(type) ? result : result with { Roots = 0 });
        }

        void Other(OpCode op, int argument, int start)
        {
            var name = op.Name!;
            if (name == "dup")
            {
                var top = Pop();
                stack.Add(top);
                stack.Add(top);
            }
            else if (name.StartsWith("ldarg", StringComparison.Ordinal))
            {
                var index = Number(name, argument);
                var parameter = method.IsStatic ? parameters[index].ParameterType : index == 0 ? method.DeclaringType! : parameters[index - 1].ParameterType;
                // Schreiben auf einen Verweisparameter ändert die Stelle des Aufrufers; ob sie Zustand ist, zeigt dessen Argument.
                // Ein Ausschnitt ist zwar eine Kopie, zeigt aber in die Sammlung des Aufrufers.
                var address = parameter.IsByRef || name.StartsWith("ldarga", StringComparison.Ordinal) && !IsWindow(parameter);
                stack.Add(new(null, Carries(parameter) ? 1 << Math.Min(index, 29) : 0, -1, address));
            }
            else if (name.StartsWith("ldloc", StringComparison.Ordinal))
            {
                var index = Number(name, argument);
                var address = name.StartsWith("ldloca", StringComparison.Ordinal) && !IsWindow(body.LocalVariables[index].LocalType);
                var value = locals.GetValueOrDefault(index, Value.None);
                stack.Add(value with { Roots = localRoots.GetValueOrDefault(index), Local = index, Own = value.Own || address && value.Field is null });
            }
            else if (name.StartsWith("stloc", StringComparison.Ordinal))
            {
                var index = Number(name, argument);
                var value = Pop();
                locals[index] = value with { Local = -1 };
                localRoots[index] = localRoots.GetValueOrDefault(index) | value.Roots;
            }
            else if (name is "castclass" or "isinst" or "readonly." or "unbox.any" or "box" or "constrained." or "volatile." or "ldobj")
            {
            }
            else if (name.StartsWith("stelem", StringComparison.Ordinal))
            {
                var value = Pop();
                Pop();
                var array = Pop();
                OnMutate(array, start);
                Absorb(array, value);
            }
            else if (name.StartsWith("ldelem", StringComparison.Ordinal))
            {
                Pop();
                var array = Pop();
                var nested = name == "ldelema" || name == "ldelem.ref" && array.Field?.FieldType is { IsArray: true } type && type.GetElementType()!.IsArray;
                var primitive = name is not ("ldelema" or "ldelem.ref" or "ldelem");
                stack.Add(new(nested ? array.Field : null, primitive ? 0 : array.Roots, -1, name == "ldelema" && array.Own));
            }
            else if (name.StartsWith("stind", StringComparison.Ordinal) || name is "stobj")
            {
                var value = Pop();
                var address = Pop();
                OnMutate(address, start);
                Absorb(address, value);
            }
            else if (name == "initobj")
                OnMutate(Pop(), start);
            else if (op == OpCodes.Ret)
            {
                if (stack.Count > 0)
                    OnReturn(Pop());
            }
            else
            {
                var pops = op.StackBehaviourPop switch
                {
                    StackBehaviour.Pop0 or StackBehaviour.Varpop => 0,
                    StackBehaviour.Pop1 or StackBehaviour.Popi or StackBehaviour.Popref => 1,
                    StackBehaviour.Pop1_pop1 or StackBehaviour.Popi_pop1 or StackBehaviour.Popi_popi or StackBehaviour.Popi_popi8 or StackBehaviour.Popi_popr4
                        or StackBehaviour.Popi_popr8 or StackBehaviour.Popref_pop1 or StackBehaviour.Popref_popi => 2,
                    _ => 3,
                };
                for (var i = 0; i < pops; i++)
                    Pop();
                var pushes = op.StackBehaviourPush switch
                {
                    StackBehaviour.Push0 or StackBehaviour.Varpush => 0,
                    StackBehaviour.Push1_push1 => 2,
                    _ => 1,
                };
                for (var i = 0; i < pushes; i++)
                    stack.Add(Value.None);
            }
        }

        // Was in eine eigene Variable gelegt wird, macht deren Inhalt über dieselben Parameter erreichbar.
        void Absorb(Value target, Value value)
        {
            if (target.Local >= 0 && value.Roots != 0)
                localRoots[target.Local] = localRoots.GetValueOrDefault(target.Local) | value.Roots;
        }

        static int Number(string name, int argument) => char.IsDigit(name[^1]) ? name[^1] - '0' : argument;
    }

    /// <summary>Kann ein Wert dieses Typs auf Zustand verweisen?</summary>
    private static bool Carries(Type type) =>
        !type.IsPrimitive && !type.IsEnum && type != typeof(string) && type != typeof(void) && type != typeof(decimal);
}
