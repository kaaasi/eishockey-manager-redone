// P5-Umbau: löst die GameState-Teile benannter Dateien als eigene Klasse heraus (Semantikmodell, Textänderungen je Fundstelle).
// Aufruf: dotnet run -- <repo> <Klasse> <Eigenschaft> <apply|count> <Datei ohne .cs>…
using System.Text; using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis; using Microsoft.CodeAnalysis.CSharp; using Microsoft.CodeAnalysis.CSharp.Syntax; using Microsoft.CodeAnalysis.Text;
var repo = Path.GetFullPath(args[0]); var cls = args[1]; var prop = args[2]; var apply = args[3] == "apply"; var moved = args.Skip(4).ToHashSet();
string R(string p) => Path.Combine(repo, p); string Bin(string p) => Directory.GetDirectories(R(p + "/bin/Release"))[0];
var parse = new CSharpParseOptions(LanguageVersion.Preview, DocumentationMode.Diagnose);
var rt = Path.GetDirectoryName(typeof(object).Assembly.Location);
var fx = Directory.GetFiles(rt, "*.dll").Where(f => { try { System.Reflection.AssemblyName.GetAssemblyName(f); return true; } catch { return false; } }).ToArray();
const string Usings = "global using System; global using System.Collections.Generic; global using System.IO; global using System.Linq; global using System.Net.Http; global using System.Threading; global using System.Threading.Tasks;";
string[] Cs(string d) => Directory.GetFiles(R(d), "*.cs", SearchOption.AllDirectories).Where(f => !Regex.IsMatch(f, "/(bin|obj)/")).ToArray();
CSharpCompilation Comp(string asm, IEnumerable<string> files, IEnumerable<MetadataReference> refs, bool xunit)
{
    var trees = files.Distinct().Select(f => CSharpSyntaxTree.ParseText(SourceText.From(File.ReadAllText(f), Encoding.UTF8), parse, f)).ToList();
    trees.Add(CSharpSyntaxTree.ParseText(Usings + (xunit ? "global using Xunit;" : ""), parse));
    return CSharpCompilation.Create(asm, trees, refs, new CSharpCompilationOptions(asm is "emtool" or "EishockeyManager" ? OutputKind.ConsoleApplication : OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable, allowUnsafe: true));
}
var sys = fx.Select(f => (MetadataReference)MetadataReference.CreateFromFile(f)).ToList();
var formats = MetadataReference.CreateFromFile(Path.Combine(Bin("src/EishockeyManager.Core"), "EishockeyManager.Formats.dll"));
var core = Comp("EishockeyManager.Core", Cs("src/EishockeyManager.Core").Concat(Directory.GetFiles(R("src/EishockeyManager.Core/obj/Release"), "*.AssemblyInfo.cs", SearchOption.AllDirectories)), sys.Append(formats), false);
IEnumerable<MetadataReference> Dlls(string bin, params string[] skip) => Directory.GetFiles(bin, "*.dll").Where(f => !skip.Contains(Path.GetFileNameWithoutExtension(f)) && !File.Exists(Path.Combine(rt, Path.GetFileName(f)))).Where(f => { try { System.Reflection.AssemblyName.GetAssemblyName(f); return true; } catch { return false; } }).Select(f => (MetadataReference)MetadataReference.CreateFromFile(f));
var coreRef = core.ToMetadataReference();
var tests = R("tests");
var projects = new (string Name, CSharpCompilation C)[]
{
    ("Core", core),
    ("UI", Comp("EishockeyManager.UI", Cs("src/EishockeyManager.UI"), sys.Concat(Dlls(Bin("src/EishockeyManager.UI"), "EishockeyManager.UI", "EishockeyManager.Core")).Append(coreRef), false)),
    ("Tools", Comp("emtool", Cs("src/EishockeyManager.Tools"), sys.Concat(Dlls(Bin("src/EishockeyManager.Tools"), "emtool", "EishockeyManager.Core")).Append(coreRef), false)),
    ("Desktop", Comp("EishockeyManager", Cs("src/EishockeyManager.Desktop"), sys.Concat(Dlls(Bin("src/EishockeyManager.Desktop"), "EishockeyManager", "EishockeyManager.Core")).Append(coreRef), false)),
    ("Core.Tests", Comp("EishockeyManager.Core.Tests", Cs("tests/EishockeyManager.Core.Tests").Append(R("tests/EishockeyManager.UI.Tests/Support/GameDataFact.cs")).Concat(Directory.GetFiles(R("src/EishockeyManager.Tools"), "HokCompare*.cs")), sys.Concat(Dlls(Bin("tests/EishockeyManager.Core.Tests"), "EishockeyManager.Core.Tests", "EishockeyManager.Core")).Append(coreRef), true)),
    ("UI.Tests", Comp("EishockeyManager.UI.Tests", Cs("tests/EishockeyManager.UI.Tests").Concat(new[] { "ManagedSquads", "SquadKeeper" }.Select(n => R($"tests/EishockeyManager.Core.Tests/Support/{n}.cs"))), sys.Concat(Dlls(Bin("tests/EishockeyManager.UI.Tests"), "EishockeyManager.UI.Tests", "EishockeyManager.Core")).Append(coreRef), true)),
};
foreach (var (n, c) in projects) { var e = c.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error && d.Id is not ("CS8795" or "CS0757")).ToList(); if (e.Count > 0) Console.WriteLine($"{n}: {e.Count} Fehler im Semantikmodell, z. B. {e[0]}"); }

var gs = core.GetTypeByMetadataName("EishockeyManager.Core.GameState");
bool InMoved(ISymbol s) => s.DeclaringSyntaxReferences.Concat((s as IMethodSymbol)?.PartialImplementationPart?.DeclaringSyntaxReferences ?? []).Any(r => moved.Contains(Path.GetFileNameWithoutExtension(r.SyntaxTree.FilePath)));
string Id(ISymbol s) { s = s.OriginalDefinition; if (s is IMethodSymbol { PartialDefinitionPart: { } d }) s = d; return s.GetDocumentationCommentId(); }
// Teilmethoden („partial void On…“) bleiben im Rahmen
var movedIds = gs.GetMembers().Where(m => m is not INamedTypeSymbol && !m.IsImplicitlyDeclared && InMoved(m) && !(m is IMethodSymbol { IsPartialDefinition: true })).Select(Id).ToHashSet();
var movedAcc = movedIds; int partials = gs.GetMembers().OfType<IMethodSymbol>().Count(m => m.IsPartialDefinition && InMoved(m));
bool Moved(ISymbol s) { if (s is IMethodSymbol { AssociatedSymbol: { } a }) s = a; if (s is IMethodSymbol { ReducedFrom: { } r }) s = r; return s.ContainingType?.Name == "GameState" && Id(s) is { } id && movedIds.Contains(id); }
var edits = new Dictionary<string, List<(TextSpan Span, string Text)>>(); var count = new SortedDictionary<string, int>(); var manual = new List<string>(); var open = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
void Edit(SyntaxTree t, TextSpan s, string x, string kind) { if (!edits.TryGetValue(t.FilePath, out var l)) edits[t.FilePath] = l = []; if (l.Any(e => e.Span == s && e.Text == x)) return; l.Add((s, x)); count[kind] = count.GetValueOrDefault(kind) + 1; }
void Manual(SyntaxNode n, string why) { var p = n.GetLocation().GetLineSpan(); manual.Add($"{Path.GetRelativePath(repo, p.Path)}:{p.StartLinePosition.Line + 1}: {why}: {n.Parent}".Split('\n')[0]); }

foreach (var (pname, comp) in projects)
    foreach (var tree in comp.SyntaxTrees.Where(t => t.FilePath != ""))
    {
        var model = comp.GetSemanticModel(tree); var root = tree.GetRoot(); var file = Path.GetFileNameWithoutExtension(tree.FilePath);
        var text = root.ToFullString(); if (pname != "Core" && !movedIds.Any(id => text.Contains(Regex.Match(id, @"([^.(]+)(\(.*)?$").Groups[1].Value))) continue;
        foreach (var node in root.DescendantNodes(descendIntoTrivia: true))
        {
            if (node is ThisExpressionSyntax th && pname == "Core" && moved.Contains(file) && Owner(th) == "GameState" && th.Parent is not MemberAccessExpressionSyntax)
            { Edit(tree, th.Span, "_game", pname + " this"); continue; }
            if (node is not SimpleNameSyntax name) continue;
            var info = model.GetSymbolInfo(name); var sym = info.Symbol ?? (name.Parent is InvocationExpressionSyntax or MemberAccessExpressionSyntax ? null : info.CandidateSymbols.FirstOrDefault()) ?? info.CandidateSymbols.FirstOrDefault();
            if (sym is null or INamespaceOrTypeSymbol or ILocalSymbol or IParameterSymbol || sym.ContainingType?.Name != "GameState") continue;
            if (sym is IMethodSymbol { MethodKind: MethodKind.LocalFunction or MethodKind.AnonymousFunction }) continue;
            var inner = pname == "Core" && moved.Contains(file) && Owner(name) == "GameState"; var mv = Moved(sym); var doc = name.IsPartOfStructuredTrivia();
            if (!mv && !inner) continue;
            var qualified = name.Parent is MemberAccessExpressionSyntax ma && ma.Name == name || name.Parent is QualifiedCrefSyntax || name.Parent is MemberBindingExpressionSyntax || name.Parent is QualifiedNameSyntax;
            if (doc)
            {
                if (name.Parent is QualifiedCrefSyntax qc) { if (mv) Edit(tree, qc.Container.Span, cls, pname + " Kommentar"); }
                else if (name.Parent?.Parent is QualifiedCrefSyntax qc2) { if (mv) Edit(tree, qc2.Container.Span, cls, pname + " Kommentar"); }
                else if (inner && !mv) Edit(tree, new(name.SpanStart, 0), "GameState.", pname + " Kommentar");
                else if (!inner && mv) Edit(tree, new(name.SpanStart, 0), cls + ".", pname + " Kommentar");
                continue;
            }
            if (mv && !inner)
            {
                if (sym.DeclaredAccessibility == Accessibility.Private) open.Add(sym.OriginalDefinition);
                if (sym is IPropertySymbol { SetMethod.DeclaredAccessibility: Accessibility.Private } ps && IsWrite(name)) open.Add(ps.SetMethod);
                if (name.Parent is AssignmentExpressionSyntax { Parent: InitializerExpressionSyntax } asg0 && asg0.Left == name) { Manual(name, "Objektinitialisierer"); continue; }
                if (name.Parent is NameColonSyntax or SubpatternSyntax || name.Ancestors().Any(a => a is SubpatternSyntax sp && sp.NameColon?.Name == name)) { Edit(tree, new(name.SpanStart, 0), prop + ".", pname + " Muster"); continue; }
                if (qualified)
                {
                    var isType = name.Parent is MemberAccessExpressionSyntax m2 && model.GetSymbolInfo(m2.Expression).Symbol is INamedTypeSymbol;
                    if (isType) Edit(tree, ((MemberAccessExpressionSyntax)name.Parent).Expression.Span, cls, pname + " statisch");
                    else if (name.Parent is MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax } or MemberAccessExpressionSyntax or MemberBindingExpressionSyntax) Edit(tree, new(name.SpanStart, 0), prop + ".", pname + " Zugriff");
                    else Manual(name, "qualifiziert");
                }
                else Edit(tree, new(name.SpanStart, 0), (sym.IsStatic ? cls : prop) + ".", pname + (sym.IsStatic ? " statisch" : " Zugriff"));
            }
            else if (inner && !mv && !qualified)
            {
                if (name.Parent is AssignmentExpressionSyntax { Parent: InitializerExpressionSyntax } asg && asg.Left == name || name.Ancestors().Any(a => a is SubpatternSyntax sp && sp.NameColon?.Name == name)) continue;
                if (sym.DeclaredAccessibility == Accessibility.Private) open.Add(sym.OriginalDefinition);
                if (sym is IPropertySymbol { SetMethod.DeclaredAccessibility: Accessibility.Private } ps && IsWrite(name)) open.Add(ps.SetMethod);
                Edit(tree, new(name.SpanStart, 0), sym.IsStatic ? "GameState." : "_game.", pname + (sym.IsStatic ? " Modul→Rahmen statisch" : " Modul→Rahmen"));
            }
            else if (inner && !mv && sym.DeclaredAccessibility == Accessibility.Private) open.Add(sym.OriginalDefinition);
            else if (inner && mv && name.Parent is MemberAccessExpressionSyntax mm && mm.Name == name && mm.Expression is not ThisExpressionSyntax)
            {   // anderer Verweis auf denselben Spielstand innerhalb des Moduls
                var isType = model.GetSymbolInfo(mm.Expression).Symbol is INamedTypeSymbol; if (isType) Edit(tree, mm.Expression.Span, cls, pname + " statisch"); else Edit(tree, new(name.SpanStart, 0), prop + ".", pname + " Zugriff");
            }
        }
        if (pname == "Core" && moved.Contains(file))
            foreach (var d in root.DescendantNodes().OfType<ClassDeclarationSyntax>().Where(d => d.Identifier.Text == "GameState")) Edit(tree, d.Identifier.Span, cls, "Core Klassenkopf");
    }
// Zeichenketten mit Mitgliedsnamen (Reflexion) in Tests und Werkzeugen
var names = movedIds.Select(id => Regex.Match(id, @"GameState\.([^.(`]+)").Groups[1].Value).ToHashSet();
foreach (var (pname, comp) in projects) foreach (var tree in comp.SyntaxTrees) foreach (var lit in tree.GetRoot().DescendantNodes().OfType<LiteralExpressionSyntax>().Where(l => l.IsKind(SyntaxKind.StringLiteralExpression) && names.Contains(l.Token.ValueText) && l.Ancestors().OfType<InvocationExpressionSyntax>().Any(i => Regex.IsMatch(i.Expression.ToString(), "Get(Field|Method|Property)$")))) Manual(lit, "Reflexion");
// Sichtbarkeit öffnen
foreach (var s in open)
    foreach (var r in s.DeclaringSyntaxReferences)
    {
        var n = r.GetSyntax(); var decl = n is VariableDeclaratorSyntax ? n.Parent.Parent : n; var mods = decl switch { MemberDeclarationSyntax m => m.Modifiers, AccessorDeclarationSyntax a => a.Modifiers, _ => default };
        var priv = mods.FirstOrDefault(t => t.IsKind(SyntaxKind.PrivateKeyword)); if (priv.IsKind(SyntaxKind.PrivateKeyword)) Edit(r.SyntaxTree, priv.Span, "internal", "Sichtbarkeit"); else Manual(decl, "Sichtbarkeit ohne „private“");
    }
bool IsWrite(SyntaxNode n) { SyntaxNode e = n.Parent is MemberAccessExpressionSyntax ma && ma.Name == n ? ma : n; return e.Parent is AssignmentExpressionSyntax a && a.Left == e || e.Parent is PostfixUnaryExpressionSyntax or PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.PreIncrementExpression or (int)SyntaxKind.PreDecrementExpression }; }
static string Owner(SyntaxNode n) { var t = n.Ancestors().OfType<TypeDeclarationSyntax>().FirstOrDefault(); if (t is null && n.Ancestors().OfType<StructuredTriviaSyntax>().LastOrDefault()?.ParentTrivia.Token.Parent is { } p) return p.AncestorsAndSelf().OfType<TypeDeclarationSyntax>().FirstOrDefault()?.Identifier.Text; return t?.Identifier.Text; }

var byProj = edits.GroupBy(e => Regex.Match(Path.GetRelativePath(repo, e.Key), "^[^/]+/[^/]+").Value).Select(g => $"{g.Key} {g.Count()}");
Console.WriteLine($"{cls}: umziehende Mitglieder {movedIds.Count}, Teilmethoden im Rahmen {partials}, Dateien {edits.Count} ({string.Join(", ", byProj)}), Änderungen {edits.Values.Sum(l => l.Count)}, Sichtbarkeit {open.Count}, von Hand {manual.Count}");
Console.WriteLine("  " + string.Join("; ", count.Select(c => $"{c.Key} {c.Value}")));
if (apply || manual.Count < 40) foreach (var m in manual) Console.WriteLine("  HAND " + m[..Math.Min(220, m.Length)]);
if (apply)
    foreach (var (f, l) in edits) { var t = File.ReadAllText(f); var sb = new StringBuilder(t); foreach (var (s, x) in l.OrderByDescending(e => e.Span.Start).ThenByDescending(e => e.Span.Length)) { sb.Remove(s.Start, s.Length); sb.Insert(s.Start, x); } var bom = File.ReadAllBytes(f).Take(3).SequenceEqual(new byte[] { 0xEF, 0xBB, 0xBF }); File.WriteAllText(f, sb.ToString(), new UTF8Encoding(bom)); }
