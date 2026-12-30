using EishockeyManager.UmbauNachweis;

// umbau-struktur – Hilfsprogramm von tools/umbau-nachweis/nachweis.py
//
//   schema <dll mit SaveGame>                             SaveGame.SchemaDescription() mit Schemanummer ausgeben
//   vergleich <base.dll> <head.dll> [begründungsdatei]    Struktur zweier Assemblies vergleichen (Rückgabe 0 gleich, 1 verschieden)
//   vergleich --kern=<name,…> --name=<name> <base.dll,…> <head.dll,…> [begründungsdatei]
//                                                         dasselbe; die genannten Assemblies des Spielkerns gelten als eine
//   abbild <x.dll>                                        kanonisches Abbild ausgeben (Fehlersuche)

try
{
    switch (args)
    {
        case ["schema", var dll]:
            foreach (var line in SchemaReader.Read(dll))
                Console.WriteLine(line);
            return 0;
        case ["vergleich", var a, var b, .. { Length: <= 1 } reasons] when !a.StartsWith("--", StringComparison.Ordinal):
            return Comparison.Run(Path.GetFileNameWithoutExtension(a), [a], [b], new HashSet<string>(), reasons.FirstOrDefault());
        case ["vergleich", var core, var name, var a, var b, .. { Length: <= 1 } reasons]
            when core.StartsWith("--kern=", StringComparison.Ordinal) && name.StartsWith("--name=", StringComparison.Ordinal):
            return Comparison.Run(name["--name=".Length..], a.Split(','), b.Split(','), core["--kern=".Length..].Split(',').ToHashSet(StringComparer.Ordinal), reasons.FirstOrDefault());
        case ["abbild", var dll]:
            foreach (var (key, member) in new AssemblyImage(dll, new HashSet<string>()).Members)
            {
                Console.WriteLine($"== {key}\n{member.Text}");
                foreach (var i in member.Initializers ?? [])
                    Console.WriteLine($"-- Anfangswert {i.Field}, benutzt [{string.Join(", ", i.Reads.Order(StringComparer.Ordinal))}]\n{i.Text}");
            }
            return 0;
        default:
            Console.Error.WriteLine("Aufruf: umbau-struktur schema <dll> | vergleich [--kern=<name,…> --name=<name>] <base.dll,…> <head.dll,…> [begründungen] | abbild <dll>");
            return 2;
    }
}
catch (Exception e)
{
    Console.Error.WriteLine(e);
    return 2;
}
