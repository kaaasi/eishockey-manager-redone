namespace EishockeyManager.Core;

/// <summary>
/// [REMAKE] Vergleichsschalter „Börsentag je Manager wie im Original“ für den Verlaufsvergleich mit dem Original
/// (Szenario <c>verlauf-tag</c>, Tests). Das Original ruft den Börsentag 0x5784A im Tagesabschluss 0x3ED01 jedes Managers
/// (nach den Baufirmen, Datei 0x3ED4A), mit zwei Managern also zweimal je Kalendertag. Das Spiel rechnet ihn bewusst nur im
/// Tagesabschluss des letzten Managers (<see cref="GameState.DayClose"/>, <c>docs/finanzen-rekonstruktion.md</c>); dadurch läuft der
/// rand-Strom mit mehreren Managern ab dem ersten Tagesabschluss auseinander, und ein Verlauf mit zwei Managern lässt sich nach
/// dem ersten Tag nicht mehr Zug für Zug vergleichen. Der Schalter gilt nur innerhalb von <see cref="StockDayPerManager"/>
/// für den laufenden Ablauf (<see cref="AsyncLocal{T}"/>, parallel laufende Tests sehen sich nicht), ist kein Spielstandsfeld
/// und hat keine Einstellung im Spiel.
/// </summary>
public sealed partial class FinanceModule
{
    internal static readonly AsyncLocal<bool> s_stockDayPerManager = new();

    /// <summary>
    /// Rechnet bis zum Ende des Bereichs den Börsentag im Tagesabschluss jedes Managers wie im Original
    /// (<c>using var _ = GameState.StockDayPerManager();</c>). Verschachtelt: der äußere Bereich bleibt danach wirksam.
    /// </summary>
    public static StockDayScope StockDayPerManager()
    {
        var previous = s_stockDayPerManager.Value;
        s_stockDayPerManager.Value = true;
        return new StockDayScope(previous);
    }

    /// <summary>Gilt der Vergleichsschalter im laufenden Ablauf?</summary>
    public static bool IsStockDayPerManager => s_stockDayPerManager.Value;

    /// <summary>Börsentag im Tagesabschluss des Managers <paramref name="index"/>?</summary>
    internal bool StockDayInDayClose(int index) => index == _game.Managers.Count - 1 || s_stockDayPerManager.Value;

    /// <summary>
    /// Ende des Bereichs aus <see cref="FinanceModule.StockDayPerManager"/>. Ein bedingter Bereich nimmt <c>StockDayScope?</c> mit <c>null</c>, nicht
    /// <c>default</c>: dessen <see cref="Dispose"/> schaltet einen äußeren Bereich aus.
    /// </summary>
    public readonly struct StockDayScope : IDisposable
    {
        private readonly bool _previous;

        internal StockDayScope(bool previous) => _previous = previous;

        /// <summary>Stellt den Zustand vor dem Bereich wieder her.</summary>
        public void Dispose() => FinanceModule.s_stockDayPerManager.Value = _previous;
    }
}
