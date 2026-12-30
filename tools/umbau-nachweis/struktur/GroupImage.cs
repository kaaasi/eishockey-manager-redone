namespace EishockeyManager.UmbauNachweis;

/// <summary>
/// Abbilder mehrerer Assemblies als eines: So ist ein Typ, der in ein anderes Projekt des Spielkerns zieht, kein Unterschied. Alles
/// andere bleibt einer. Doppelt darf nur sein, was der Compiler je Assembly gleich erzeugt.
/// </summary>
internal sealed class GroupImage
{
    private const string AssemblyKey = "Assembly";
    private const string UnusedKey = "Erzeugt ohne Verwender ";

    public SortedDictionary<string, Member> Members { get; } = new(StringComparer.Ordinal);
    public int TypeCount { get; }
    public int MethodCount { get; }
    public int FieldCount { get; }
    public int BodyCount { get; }

    public GroupImage(IReadOnlyList<string> paths, IReadOnlySet<string> core)
    {
        var assembly = new SortedSet<string>(StringComparer.Ordinal);
        var unused = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var path in paths)
        {
            var image = new AssemblyImage(path, core);
            TypeCount += image.TypeCount;
            MethodCount += image.MethodCount;
            FieldCount += image.FieldCount;
            BodyCount += image.BodyCount;
            foreach (var (key, member) in image.Members)
            {
                if (key == AssemblyKey)
                    assembly.UnionWith(member.Text.Split('\n', StringSplitOptions.RemoveEmptyEntries));
                else if (key.StartsWith(UnusedKey, StringComparison.Ordinal))
                    unused.Add(member.Text);
                else if (!Members.TryAdd(key, member) && (Members[key].Text != member.Text || Members[key].Initializers is not null || member.Initializers is not null))
                    throw new InvalidOperationException($"{path}: {key} steht mit anderem Inhalt schon in einer anderen Assembly der Gruppe.");
            }
        }
        Members.Add(AssemblyKey, new Member(string.Join('\n', assembly)));
        foreach (var (text, i) in unused.Select((t, i) => (t, i)))
            Members.Add(UnusedKey + i, new Member(text));
    }
}
