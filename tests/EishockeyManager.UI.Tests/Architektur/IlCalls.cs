using System.Reflection;
using System.Reflection.Emit;

namespace EishockeyManager.UI.Tests.Architektur;

/// <summary>
/// Liest die direkten Aufrufe (<c>call</c>, <c>callvirt</c>, <c>newobj</c>) und Umwandlungen aus dem IL einer Methode. Für Architekturtests ohne
/// Analysepaket: Lambdas und lokale Funktionen liegen in eigenen Methoden und zählen nicht als direkter Aufruf.
/// </summary>
internal static class IlCalls
{
    private static readonly Dictionary<short, OpCode> OpCodesByValue = typeof(OpCodes)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Select(f => (OpCode)f.GetValue(null)!)
        .ToDictionary(o => o.Value);

    public static IEnumerable<MethodBase> Of(MethodBase method) => Members(method, _ => true).OfType<MethodBase>();

    /// <summary>Zieltypen der Umwandlungen: <c>(T)x</c>, <c>x as T</c>, <c>x is T</c>, auch über <c>Cast</c>, <c>OfType</c> und <c>Unsafe.As</c>.</summary>
    public static IEnumerable<Type> Casts(MethodBase method) =>
        Members(method, op => op == OpCodes.Castclass || op == OpCodes.Isinst || op == OpCodes.Unbox_Any).OfType<Type>()
            .Concat(Of(method).Where(m => m is { IsGenericMethod: true, Name: "Cast" or "OfType" or "As" }).SelectMany(m => m.GetGenericArguments()));

    private static IEnumerable<MemberInfo> Members(MethodBase method, Func<OpCode, bool> typesOf)
    {
        var il = method.GetMethodBody()?.GetILAsByteArray();
        if (il is null)
            yield break;
        var module = method.Module;
        var typeArgs = method.DeclaringType?.IsGenericType == true ? method.DeclaringType.GetGenericArguments() : null;
        var methodArgs = method.IsGenericMethod ? method.GetGenericArguments() : null;
        var pos = 0;
        while (pos < il.Length)
        {
            short value = il[pos++];
            if (value == 0xFE)
                value = (short)(0xFE00 | il[pos++]);
            var op = OpCodesByValue[value];
            var size = op.OperandType switch
            {
                OperandType.InlineNone => 0,
                OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
                OperandType.InlineVar => 2,
                OperandType.InlineI8 or OperandType.InlineR => 8,
                OperandType.InlineSwitch => 4 + 4 * BitConverter.ToInt32(il, pos),
                _ => 4,
            };
            if (op.OperandType == OperandType.InlineMethod || op.OperandType == OperandType.InlineType && typesOf(op))
            {
                MemberInfo? member = null;
                try
                {
                    member = module.ResolveMember(BitConverter.ToInt32(il, pos), typeArgs, methodArgs);
                }
                catch (ArgumentException)
                {
                }
                if (member is not null)
                    yield return member;
            }
            pos += size;
        }
    }
}
