using EishockeyManager.UmbauNachweis;

// umbau-struktur – Hilfsprogramm von tools/umbau-nachweis/nachweis.py
//
//   schema <EishockeyManager.Core.dll>                    SaveGame.SchemaDescription() mit Schemanummer ausgeben
//   vergleich <base.dll> <head.dll> [begründungsdatei]    Struktur zweier Assemblies vergleichen (Rückgabe 0 gleich, 1 verschieden)
//   abbild <x.dll>                                        kanonisches Abbild ausgeben (Fehlersuche)

try
{
    switch (args)
    {
        case ["schema", var dll]:
            foreach (var line in SchemaReader.Read(dll))
                Console.WriteLine(line);
            return 0;
        case ["vergleich", var a, var b]:
            return Comparison.Run(a, b, null);
        case ["vergleich", var a, var b, var reasons]:
            return Comparison.Run(a, b, reasons);
        case ["abbild", var dll]:
            foreach (var (key, member) in new AssemblyImage(dll).Members)
            {
                Console.WriteLine($"== {key}\n{member.Text}");
                foreach (var i in member.Initializers ?? [])
                    Console.WriteLine($"-- Anfangswert {i.Field}, benutzt [{string.Join(", ", i.Reads.Order(StringComparer.Ordinal))}]\n{i.Text}");
            }
            return 0;
        default:
            Console.Error.WriteLine("Aufruf: umbau-struktur schema <dll> | vergleich <base.dll> <head.dll> [begründungen] | abbild <dll>");
            return 2;
    }
}
catch (Exception e)
{
    Console.Error.WriteLine(e);
    return 2;
}
