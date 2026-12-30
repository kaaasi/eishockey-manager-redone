namespace EishockeyManager.Core;

/// <summary>
/// Eine der vier Aktien der Börse (kb\152: Herrenhäuser, Play Time, Software 2000, KRON Soft).
/// [ORIGINAL] Datensatz in em.exe: Kursverlauf und Kurs DGROUP <c>0xD0F4 + 0x48·Aktie</c> (36 Wörter in Drittel-DM,
/// das letzte ist der aktuelle Kurs <c>0xD13A</c>), Basiswert <c>0x1FD + 4·Aktie</c>, Restdauer der Tendenz
/// <c>0xA891 + Aktie</c>, Tendenz <c>0xA895 + Aktie</c> (<c>docs/finanzen-rekonstruktion.md</c>, Abschnitt Börse).
/// </summary>
public sealed class Stock
{
    /// <summary>[ORIGINAL] Länge des Kursverlaufs: 36 Tage (DGROUP 0xD0F4, 0x48 Byte je Aktie), letzter Wert = Kurs.</summary>
    public const int HistoryLength = 36;

    public required string Name { get; init; }

    /// <summary>Aktueller Kurs in DM (im Original Drittel-DM, immer ein Vielfaches von 3).</summary>
    public int Price { get; internal set; }

    /// <summary>
    /// [ORIGINAL] Basiswert (DGROUP 0x1FD, 32 Bit) in Hundertstel-DM: Zielkurs = Basiswert / 100. Wächst täglich um
    /// 3/10.000 und springt bei seltenen Kursereignissen.
    /// </summary>
    public long Base { get; internal set; }

    /// <summary>[ORIGINAL] Tendenz (DGROUP 0xA895): 0 = fallend (−1 DM je Tag), 2 = steigend (+1 DM); zu Programmstart 0.</summary>
    public int Direction { get; internal set; }

    /// <summary>[ORIGINAL] Restliche Tage der Tendenz (DGROUP 0xA891); bei 0 wird eine neue ausgewürfelt.</summary>
    public int Countdown { get; internal set; }

    /// <summary>Kursverlauf in DM, ältester Wert zuerst (höchstens <see cref="HistoryLength"/> Einträge, letzter = Kurs).</summary>
    public IReadOnlyList<int> History => WritableHistory;

    /// <summary>Schreibzugriff des Kerns auf <see cref="History"/>; im Spielstand steht das Feld unter dessen Namen.</summary>
    [field: StateName(nameof(History))]
    internal List<int> WritableHistory { get; } = [];

    internal void Record()
    {
        WritableHistory.Add(Price);
        if (History.Count > HistoryLength)
            WritableHistory.RemoveAt(0);
    }
}
