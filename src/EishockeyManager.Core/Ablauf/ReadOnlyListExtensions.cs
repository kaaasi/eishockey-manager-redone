namespace EishockeyManager.Core;

/// <summary>[REMAKE] Suche in Lesesichten; dieselben Regeln wie die gleichnamigen Methoden von <see cref="List{T}"/>.</summary>
public static class ReadOnlyListExtensions
{
    /// <summary>Erste Stelle von <paramref name="item"/> oder −1.</summary>
    public static int IndexOf<T>(this IReadOnlyList<T> list, T item) => list.FindIndex(x => EqualityComparer<T>.Default.Equals(x, item));

    /// <summary>Erste Stelle, auf die <paramref name="match"/> zutrifft, oder −1.</summary>
    public static int FindIndex<T>(this IReadOnlyList<T> list, Predicate<T> match)
    {
        ArgumentNullException.ThrowIfNull(match);
        for (var i = 0; i < list.Count; i++)
            if (match(list[i]))
                return i;
        return -1;
    }

    /// <summary>Letzte Stelle, auf die <paramref name="match"/> zutrifft, oder −1.</summary>
    public static int FindLastIndex<T>(this IReadOnlyList<T> list, Predicate<T> match)
    {
        ArgumentNullException.ThrowIfNull(match);
        for (var i = list.Count - 1; i >= 0; i--)
            if (match(list[i]))
                return i;
        return -1;
    }
}
