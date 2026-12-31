namespace EishockeyManager.UI;

/// <summary>
/// [REMAKE] Entscheidet je <c>Update</c>, ob beendete Klicks und Tasten verfallen (<see cref="InputQueue{TKey}.DropCompleted"/>): nach einem
/// Bild, das zu lange gedauert oder den Bildschirm gewechselt hat. Sie galten dem Bild davor und träfen sonst einen Bildschirm, den der
/// Spieler noch nicht gesehen hat.
/// </summary>
/// <remarks>
/// MonoGame holt Eingaben einmal je Durchlauf ab, ruft danach bei Rückstand mehrmals <c>Update</c> auf und zeichnet einmal. Was während eines
/// <c>Update</c> ankam, liegt deshalb erst im ersten <c>Update</c> nach dem Zeichnen vor: Bis dahin bleibt der Verfall bestehen. Er gilt
/// auch schon davor, für Eingaben, die beim Abholen bereits warteten.
/// </remarks>
public sealed class InputExpiry
{
    /// <summary>So lange dürfen zwei Aufrufe von <c>Update</c> auseinanderliegen, ehe Eingaben verfallen.</summary>
    public static readonly TimeSpan StallLimit = TimeSpan.FromMilliseconds(250);

    private TimeSpan? _lastUpdate;
    private object? _lastView;
    private bool _stale;
    private bool _drawn;

    /// <summary>Am Anfang jedes <c>Update</c> aufrufen, vor <see cref="InputQueue{TKey}.Next"/>; true: beendete Eingaben verwerfen.</summary>
    /// <param name="now">Laufende Uhr, nicht die Spielzeit (die läuft beim Nachholen in festen Schritten).</param>
    /// <param name="view">Was die Eingaben jetzt bekommt (Bildschirm, Meldung, Berichtsfenster); verglichen wird das Objekt.</param>
    public bool Update(TimeSpan now, object? view)
    {
        if (_lastUpdate is { } last)
            _stale |= now - last > StallLimit || !ReferenceEquals(view, _lastView);
        _lastUpdate = now;
        _lastView = view;
        var drop = _stale;
        if (_drawn)
            _stale = _drawn = false;
        return drop;
    }

    /// <summary>Nach jedem Zeichnen aufrufen: Vor dem nächsten <see cref="Update"/> werden neue Eingaben abgeholt.</summary>
    public void Drawn() => _drawn = true;
}
