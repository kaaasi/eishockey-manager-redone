// Abhängigkeiten des Kerns auf Quelltextebene (Semantikmodell). Aufruf: dotnet run -- <repo> [typen]
// Kante: ein Typ nennt einen anderen oder benutzt ein Mitglied oder einen Ausdruck dieses Typs. Verweise in Kommentaren zählen nicht.
using System.Text;
using Microsoft.CodeAnalysis; using Microsoft.CodeAnalysis.CSharp; using Microsoft.CodeAnalysis.CSharp.Syntax; using Microsoft.CodeAnalysis.Text;
var repo = Path.GetFullPath(args[0]); var src = Path.Combine(repo, "src/EishockeyManager.Core"); var verbose = args.Contains("typen");
string[] mods = ["Ablauf", "Saison", "Spiel", "Kader", "Transfer", "Finanzen", "Wettbewerbe", "Nationalmannschaft", "Statistik", "Originalstand", "Spielstand", "Zufall"];
string Mod(SyntaxTree t) => Path.GetFileName(Path.GetDirectoryName(t.FilePath));
var parse = new CSharpParseOptions(LanguageVersion.Preview);
var trees = mods.SelectMany(m => Directory.GetFiles(Path.Combine(src, m), "*.cs")).Order(StringComparer.Ordinal)
    .Select(f => CSharpSyntaxTree.ParseText(SourceText.From(File.ReadAllText(f), Encoding.UTF8), parse, f)).ToList();
var own = trees.ToHashSet();
var usings = CSharpSyntaxTree.ParseText("global using System; global using System.Collections.Generic; global using System.IO; global using System.Linq; global using System.Threading; global using System.Threading.Tasks;", parse);
var rt = Path.GetDirectoryName(typeof(object).Assembly.Location);
var refs = Directory.GetFiles(rt, "*.dll").Where(f => { try { System.Reflection.AssemblyName.GetAssemblyName(f); return true; } catch { return false; } })
    .Append(Directory.GetFiles(Path.Combine(repo, "src/EishockeyManager.Formats/bin/Release"), "EishockeyManager.Formats.dll", SearchOption.AllDirectories)[0])
    .Select(f => (MetadataReference)MetadataReference.CreateFromFile(f));
var comp = CSharpCompilation.Create("EishockeyManager.Core", trees.Append(usings), refs, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable, allowUnsafe: true));
var errors = comp.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error && d.Id != "CS8795").ToList();
if (errors.Count > 0) { Console.Error.WriteLine($"{errors.Count} Fehler im Semantikmodell: {errors[0]}"); return 1; }

INamedTypeSymbol Top(ISymbol s) { var t = s as INamedTypeSymbol ?? s?.ContainingType; while (t?.ContainingType is { } o) t = o; t = t?.OriginalDefinition; return t is not null && t.DeclaringSyntaxReferences.Any(r => own.Contains(r.SyntaxTree)) ? t : null; }
string[] Folders(ISymbol s) => [.. s.DeclaringSyntaxReferences.Select(r => Mod(r.SyntaxTree)).Distinct().OrderBy(m => Array.IndexOf(mods, m))];
var edges = new Dictionary<(INamedTypeSymbol From, INamedTypeSymbol To), int>(); // Stellen je Typpaar
var types = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default); var lines = new Dictionary<INamedTypeSymbol, int>(SymbolEqualityComparer.Default);
var pair = new Dictionary<(string, string), int>(); var crossInternal = new HashSet<ISymbol>(SymbolEqualityComparer.Default); var crossInternalUses = 0;
var fileUses = new HashSet<(string, string)>();
var uses = new List<(INamedTypeSymbol From, ISymbol To, bool Write)>();
foreach (var tree in trees)
{
    var model = comp.GetSemanticModel(tree);
    foreach (var decl in tree.GetRoot().DescendantNodes(n => n is not MemberDeclarationSyntax || n is BaseNamespaceDeclarationSyntax).OfType<MemberDeclarationSyntax>().Where(d => d is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax))
    {
        var from = (INamedTypeSymbol)model.GetDeclaredSymbol(decl); types.Add(from);
        var sp = decl.GetLocation().GetLineSpan(); lines[from] = lines.GetValueOrDefault(from) + sp.EndLinePosition.Line - sp.StartLinePosition.Line + 1;
        void Use(ISymbol s, bool direct, bool write = false)
        {
            if (s is IArrayTypeSymbol a) { Use(a.ElementType, false); return; }
            if (s is INamedTypeSymbol { IsGenericType: true } g && !direct) foreach (var x in g.TypeArguments) Use(x, false);
            if (s is IMethodSymbol { ReducedFrom: { } r }) s = r;
            if (s is IMethodSymbol { AssociatedSymbol: { } p }) s = p;
            s = s?.OriginalDefinition;
            var to = Top(s); if (to is null) return;
            if (!SymbolEqualityComparer.Default.Equals(from, to)) { edges[(from, to)] = edges.GetValueOrDefault((from, to)) + 1; }
            if (Folders(to) is [var only] && only != "Ablauf" && only != Mod(tree)) fileUses.Add((tree.FilePath, only));
            if (!direct) return;
            uses.Add((from, s, write));
            var target = s is INamedTypeSymbol ? null : s.DeclaringSyntaxReferences.FirstOrDefault(q => own.Contains(q.SyntaxTree));
            var folders = target is null ? Folders(to) : [Mod(target.SyntaxTree)];
            if (s is not INamedTypeSymbol && !folders.Contains(Mod(tree)))
            {
                pair[(Mod(tree), folders[0])] = pair.GetValueOrDefault((Mod(tree), folders[0])) + 1;
                if (Hidden(s) || write && HiddenSetter(s)) { crossInternal.Add(s); crossInternalUses++; }
            }
        }
        foreach (var node in decl.DescendantNodes())
        {
            if (node is SimpleNameSyntax name && model.GetSymbolInfo(name).Symbol is { } s and not (ILocalSymbol or IParameterSymbol or INamespaceSymbol or ITypeParameterSymbol or IRangeVariableSymbol or ILabelSymbol)
                && s is not IMethodSymbol { MethodKind: MethodKind.LocalFunction }) Use(s, true, IsWrite(name));
            else if (node is ImplicitObjectCreationExpressionSyntax or ConstructorInitializerSyntax or ElementAccessExpressionSyntax or ObjectCreationExpressionSyntax && model.GetSymbolInfo(node).Symbol is { } c) Use(c, node is not ObjectCreationExpressionSyntax || !c.IsImplicitlyDeclared);
            if (node is ExpressionSyntax e and not TypeSyntax && model.GetTypeInfo(e).Type is { } t) Use(t, false);
        }
    }
}
bool HiddenSetter(ISymbol s) => s is IPropertySymbol { SetMethod.DeclaredAccessibility: Accessibility.Internal };
bool IsWrite(SimpleNameSyntax n) { SyntaxNode e = n.Parent is MemberAccessExpressionSyntax a && a.Name == n || n.Parent is MemberBindingExpressionSyntax ? n.Parent : n; return e.Parent is AssignmentExpressionSyntax x && x.Left == e || e.Parent is PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.PreIncrementExpression or (int)SyntaxKind.PreDecrementExpression } or PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.PostIncrementExpression or (int)SyntaxKind.PostDecrementExpression }; }
bool Hidden(ISymbol s) { for (; s is not null and not INamespaceSymbol; s = s.ContainingSymbol) if (s.DeclaredAccessibility is Accessibility.Internal or Accessibility.ProtectedAndInternal) return true; return false; }

// Starke Zusammenhangskomponenten (Kreise) über die Typen
var next = types.ToDictionary(t => t, t => edges.Keys.Where(k => SymbolEqualityComparer.Default.Equals(k.From, t)).Select(k => k.To).ToList(), (IEqualityComparer<INamedTypeSymbol>)SymbolEqualityComparer.Default);
HashSet<INamedTypeSymbol> Reach(INamedTypeSymbol s) { var seen = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default); var st = new Stack<INamedTypeSymbol>([s]); while (st.TryPop(out var x)) foreach (var y in next[x]) if (seen.Add(y)) st.Push(y); return seen; }
var reach = types.ToDictionary(t => t, Reach, (IEqualityComparer<INamedTypeSymbol>)SymbolEqualityComparer.Default);
var game = types.Single(t => t.Name == "GameState");
var knot = types.Where(t => reach[game].Contains(t) && reach[t].Contains(game)).ToHashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
var below = types.Where(t => !knot.Contains(t) && !reach[t].Overlaps(knot)).ToHashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
var above = types.Where(t => !knot.Contains(t) && reach[t].Overlaps(knot)).ToHashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
int Lines(IEnumerable<INamedTypeSymbol> l) => l.Sum(t => lines[t]);
Console.WriteLine($"Typen {types.Count} ({Lines(types)} Zeilen), Kreis {knot.Count} ({Lines(knot)}), darunter {below.Count} ({Lines(below)}), darüber {above.Count} ({Lines(above)})");
Console.WriteLine("\nBenutzte Mitglieder anderer Module (Stellen), von \\ nach");
Console.WriteLine("von;" + string.Join(";", mods)); foreach (var f in mods) Console.WriteLine(f + ";" + string.Join(";", mods.Select(t => pair.GetValueOrDefault((f, t)))));
var dirs = pair.Keys.Count; Console.WriteLine($"Stellen {pair.Values.Sum()}, Richtungen {dirs} von 132, gegenseitige Paare {pair.Keys.Count(k => pair.ContainsKey((k.Item2, k.Item1))) / 2}");
Console.WriteLine("\nGeteilte Typen (mehrere Modulordner)");
foreach (var t in types.Where(t => Folders(t).Length > 1).OrderBy(t => t.Name)) Console.WriteLine($"{t.Name}: {string.Join(", ", Folders(t))} ({lines[t]} Zeilen, {(knot.Contains(t) ? "Kreis" : below.Contains(t) ? "darunter" : "darüber")})");
Console.WriteLine("\nTypen je Modul (nur ein Ordner): Kreis / darunter / darüber, Zeilen");
foreach (var m in mods) { var l = types.Where(t => Folders(t) is [var o] && o == m).ToList(); Console.WriteLine($"{m}: {l.Count(knot.Contains)} / {l.Count(below.Contains)} / {l.Count(above.Contains)}; {Lines(l.Where(knot.Contains))} / {Lines(l.Where(below.Contains))} / {Lines(l.Where(above.Contains))}"); }
Console.WriteLine($"\ninternal über Modulgrenzen: {crossInternal.Count} Mitglieder, {crossInternalUses} Stellen");
foreach (var g in crossInternal.GroupBy(s => Folders(s).FirstOrDefault() ?? "?").OrderBy(g => Array.IndexOf(mods, g.Key))) Console.WriteLine($"  {g.Key}: {g.Count()}");
foreach (var (n, set) in new[] { ("darunter", below), ("darüber", above) })
{
    var hid = uses.Where(u => set.Contains(u.From) != set.Contains(Top(u.To)) && (Hidden(u.To) || u.Write && HiddenSetter(u.To))).ToList();
    Console.WriteLine($"Schnitt {n}: {hid.Select(u => u.To).Distinct(SymbolEqualityComparer.Default).Count()} internal-Mitglieder, {hid.Count} Stellen über die Grenze");
    if (verbose) Console.WriteLine("  " + string.Join(" ", set.OrderBy(t => t.Name).Select(t => $"{t.Name}[{string.Join("+", Folders(t))},{lines[t]}]")));
}

// Was hält den Kreis zusammen? Größter Kreis, wenn die genannten Typen wegfallen
int Biggest(HashSet<INamedTypeSymbol> gone)
{
    var left = knot.Where(t => !gone.Contains(t)).ToList(); var done = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default); var best = new List<INamedTypeSymbol>();
    HashSet<INamedTypeSymbol> R(INamedTypeSymbol s) { var seen = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default); var st = new Stack<INamedTypeSymbol>([s]); while (st.TryPop(out var x)) foreach (var y in next[x]) if (!gone.Contains(y) && seen.Add(y)) st.Push(y); return seen; }
    var r = left.ToDictionary(t => t, R, (IEqualityComparer<INamedTypeSymbol>)SymbolEqualityComparer.Default);
    foreach (var t in left) if (done.Add(t)) { var c = left.Where(u => SymbolEqualityComparer.Default.Equals(u, t) || r[t].Contains(u) && r[u].Contains(t)).ToList(); foreach (var u in c) done.Add(u); if (c.Count > best.Count) best = c; }
    Console.WriteLine($"  größter Kreis {best.Count} Typen, {Lines(best)} Zeilen" + (verbose ? ": " + string.Join(" ", best.Select(t => t.Name).Order()) : "")); return best.Count;
}
HashSet<INamedTypeSymbol> Named(params string[] n) => types.Where(t => n.Contains(t.Name)).ToHashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
var moduleNames = types.Where(t => t.BaseType?.Name == "GameModule").Select(t => t.Name).ToArray();
Console.WriteLine("\nKreis ohne GameState:"); Biggest(Named("GameState"));
Console.WriteLine("Kreis ohne GameState und die acht Modulklassen:"); Biggest(Named(["GameState", "GameModule", .. moduleNames]));
Console.WriteLine("Kreis ohne GameState, Modulklassen, Club, Manager, Player:"); Biggest(Named(["GameState", "GameModule", "Club", "Manager", "Player", .. moduleNames]));
foreach (var n in new[] { "Club", "Manager", "Player" }) { var t = Named(n).Single(); Console.WriteLine($"{n} benutzt im Kreis: " + string.Join(" ", edges.Where(k => SymbolEqualityComparer.Default.Equals(k.Key.From, t) && knot.Contains(k.Key.To)).OrderByDescending(k => k.Value).Select(k => $"{k.Key.To.Name}:{k.Value}"))); }
var hub = edges.Where(k => k.Key.To.Name == "GameState" && knot.Contains(k.Key.From)).ToList(); Console.WriteLine($"Stellen im Kreis, die GameState benutzen: {hub.Sum(k => k.Value)} aus {hub.Count} Typen");
//Console.WriteLine("\nDateien mit Typen verschiedener Besitzer (Modul des Namens, sonst Ordner)");
//string Owner(INamedTypeSymbol t) => t.Name switch { "GameState" or "Club" or "Manager" or "Player" or "ManagerFinance" => "Rahmen", _ when t.BaseType?.Name == "GameModule" => t.Name, _ => Folders(t).Where(f => f is not ("Originalstand" or "Ablauf")).FirstOrDefault() ?? Folders(t)[0] };
// Namensräume ohne „global using“: so viele using-Zeilen bräuchte der Kern (Datei × fremder Modulordner, Rahmen ausgenommen)
Console.WriteLine($"using-Zeilen im Kern ohne global using: {fileUses.Count} in {fileUses.Select(f => f.Item1).Distinct().Count()} Dateien");
if (args.SkipWhile(a => a != "unten").Skip(1).FirstOrDefault() is { } target)
{   // Probe des unteren Schnitts: Typen unter dem Kreis (ohne die des Spielstands) in ein eigenes Projekt schreiben
    int whole = 0, splits = 0; Directory.CreateDirectory(target);
    foreach (var tree in trees.Where(t => Mod(t) != "Spielstand" || Path.GetFileName(t.FilePath) == "StateNameAttribute.cs"))
    {
        var model = comp.GetSemanticModel(tree); var root = tree.GetCompilationUnitRoot(); var ns = root.Members.OfType<BaseNamespaceDeclarationSyntax>().Single();
        var down = ns.Members.Where(m => below.Contains((INamedTypeSymbol)model.GetDeclaredSymbol(m))).ToList(); if (down.Count == 0) continue;
        var text = root.ToFullString(); var head = text[..ns.SpanStart] + "namespace EishockeyManager.Core;\n";
        File.WriteAllText(Path.Combine(target, Path.GetFileName(tree.FilePath)), head + string.Concat(down.Select(d => d.ToFullString())));
        if (down.Count == ns.Members.Count) { whole++; File.Delete(tree.FilePath); } else { splits++; File.WriteAllText(tree.FilePath, head + string.Concat(ns.Members.Except(down).Select(d => d.ToFullString()))); }
    }
    Console.WriteLine($"Schnitt unten: {whole} Dateien ganz, {splits} Dateien geteilt");
}
return 0;
