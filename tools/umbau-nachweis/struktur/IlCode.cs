using System.Reflection;
using System.Reflection.Emit;

namespace EishockeyManager.UmbauNachweis;

/// <summary>Ein IL-Befehl aus <see cref="OpCodes"/> mit Name, Operandenart und Stapelwirkung (−1 nie: Aufrufe rechnet das Abbild selbst).</summary>
internal sealed record IlCode(string Name, OperandType Operand, int Pop, int Push)
{
    private static readonly Dictionary<int, IlCode> All = typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
        .Select(f => (OpCode)f.GetValue(null)!)
        .ToDictionary(o => (int)(ushort)o.Value, o => new IlCode(o.Name!, o.OperandType, Count(o.StackBehaviourPop), Count(o.StackBehaviourPush)));

    public static IlCode Of(int value) => All.TryGetValue(value, out var code) ? code
        : throw new InvalidOperationException($"Unbekannter IL-Befehl 0x{value:X}.");

    // Popi_popi8 → 2, Push1_push1 → 2, Pop0/Push0/Varpop/Varpush → 0
    private static int Count(StackBehaviour b) =>
        b is StackBehaviour.Pop0 or StackBehaviour.Push0 or StackBehaviour.Varpop or StackBehaviour.Varpush ? 0 : b.ToString().Split('_').Length;
}
