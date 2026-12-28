// Probe Unter-Namensräume. Aufruf: dotnet run -- <repo> <count|apply> [Modulordner…]   (ohne Ordner: alle)
// Besitzer eines Typs: Rahmenklassen bleiben im Namensraum des Kerns, Modulklassen nach Namen, sonst der Modulordner; bei mehreren der ohne Ablauf/Originalstand.
using System.Text; using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis; using Microsoft.CodeAnalysis.CSharp; using Microsoft.CodeAnalysis.CSharp.Syntax;
var repo = Path.GetFullPath(args[0]); var src = Path.Combine(repo, "src/EishockeyManager.Core"); var apply = args[1] == "apply";
var names = new Dictionary<string, string> { ["Ablauf"] = "", ["Saison"] = "Seasons", ["Spiel"] = "Matches", ["Kader"] = "Squads", ["Transfer"] = "Transfers", ["Finanzen"] = "Finances", ["Wettbewerbe"] = "Cups",
    ["Nationalmannschaft"] = "National", ["Statistik"] = "Statistics", ["Originalstand"] = "OriginalState", ["Spielstand"] = "Saves", ["Zufall"] = "Randomness" };
var chosen = args.Length > 2 ? args[2..].ToHashSet() : names.Keys.ToHashSet();
var frame = new HashSet<string> { "GameState", "GameModule", "Club", "Manager", "Player" };
var fixedOwner = new Dictionary<string, string> { ["StatisticsModule"] = "Statistik", ["MatchModule"] = "Spiel", ["SquadModule"] = "Kader", ["TransferModule"] = "Transfer", ["FinanceModule"] = "Finanzen", ["CompetitionModule"] = "Wettbewerbe",
    ["NationalModule"] = "Nationalmannschaft", ["SeasonModule"] = "Saison", ["TransferMarket"] = "Transfer", ["FinanceRules"] = "Finanzen", ["ManagerFinance"] = "Finanzen" };
var files = names.Keys.SelectMany(m => Directory.GetFiles(Path.Combine(src, m), "*.cs").Select(f => (Module: m, File: f, Root: CSharpSyntaxTree.ParseText(File.ReadAllText(f), new CSharpParseOptions(LanguageVersion.Preview)).GetCompilationUnitRoot()))).ToList();
static IEnumerable<MemberDeclarationSyntax> Types(CompilationUnitSyntax r) => r.Members.OfType<BaseNamespaceDeclarationSyntax>().SelectMany(n => n.Members);
static string Name(MemberDeclarationSyntax m) => m is BaseTypeDeclarationSyntax t ? t.Identifier.Text : ((DelegateDeclarationSyntax)m).Identifier.Text;
var folders = files.SelectMany(f => Types(f.Root).Select(t => (Name(t), f.Module))).Distinct().ToLookup(x => x.Item1, x => x.Module);
string Owner(string type)
{
    if (frame.Contains(type)) return "Ablauf";
    if (fixedOwner.TryGetValue(type, out var o)) return o;
    var l = folders[type].ToList(); if (l.Count > 1) l = [.. l.Where(m => m is not ("Ablauf" or "Originalstand"))];
    return l.Count == 1 ? l[0] : throw new InvalidOperationException($"{type}: {string.Join(", ", folders[type])}");
}
string Space(string type) { var o = Owner(type); return "EishockeyManager.Core" + (chosen.Contains(o) && names[o] != "" ? "." + names[o] : ""); }
int changed = 0, split = 0, parts = 0; var moved = new HashSet<string>();
foreach (var (module, file, root) in files)
{
    var groups = Types(root).GroupBy(t => Space(Name(t))).ToList();
    foreach (var t in Types(root)) if (Space(Name(t)) != "EishockeyManager.Core") moved.Add(Name(t));
    if (groups.Count == 1 && groups[0].Key == "EishockeyManager.Core") continue;
    changed++; if (groups.Count > 1) { split++; parts += groups.Count - 1; Console.WriteLine($"teilen: {module}/{Path.GetFileName(file)} → {string.Join(", ", groups.Select(g => g.Key["EishockeyManager.Core".Length..].TrimStart('.') is "" ? "(Kern)" : g.Key[22..]))}"); }
    if (!apply) continue;
    var text = File.ReadAllText(file); var ns = root.Members.OfType<BaseNamespaceDeclarationSyntax>().Single();
    var head = text[..ns.SpanStart];
    foreach (var (g, i) in groups.Select((g, i) => (g, i)))
    {
        var b = new StringBuilder(head + $"namespace {g.Key};\n"); foreach (var t in g) b.Append(t.ToFullString());
        File.WriteAllText(i == 0 ? file : file[..^3] + "." + (g.Key.Length > 22 ? g.Key[22..] : "Frame") + ".cs", b.ToString());
    }
}
Console.WriteLine($"Typen mit neuem Namensraum {moved.Count} von {folders.Count}, geänderte Dateien {changed} von {files.Count}, zu teilen {split}, neue Dateien {parts}");
