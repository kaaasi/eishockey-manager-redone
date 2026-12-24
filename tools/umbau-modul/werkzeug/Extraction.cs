using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace EishockeyManager.UmbauModul;

/// <summary>Ergebnis eines Laufs; geschrieben wird erst danach.</summary>
internal sealed record ExtractionResult(string Summary, IReadOnlyList<string> Reports, IReadOnlyList<string> ErrorsAfter,
    IReadOnlyDictionary<string, SourceText> NewTexts);

/// <summary>
/// Macht aus den <c>GameState</c>-Teilen eines Modulordners eine eigene Klasse: Klassenköpfe, Zugriffe in beide Richtungen,
/// Kommentarverweise, Sichtbarkeit und der Eintrag in <c>GameModule.cs</c>. Jede Änderung hängt am aufgelösten Symbol, nie am Text.
/// </summary>
internal sealed class Extraction(Workspace workspace, ModuleSpec module)
{
    private const string Frame = "GameState";
    private const string Back = "_game";

    private readonly Dictionary<string, Dictionary<TextSpan, string>> _edits = new(StringComparer.Ordinal);
    private readonly SortedDictionary<string, int> _counts = new(StringComparer.Ordinal);
    private readonly SortedSet<string> _reports = new(StringComparer.Ordinal);
    private readonly SortedSet<string> _unresolved = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ISymbol> _open = new(StringComparer.Ordinal);
    private readonly string _folder = Path.Combine(workspace.Root, "src", Workspace.CoreAssembly, module.Folder) + Path.DirectorySeparatorChar;
    private readonly HashSet<string> _movedIds = new(StringComparer.Ordinal);
    private readonly HashSet<string> _movedNames = new(StringComparer.Ordinal);

    public ExtractionResult Run()
    {
        var before = workspace.Errors();
        if (before.Count > 0)
            throw new AbortException($"{before.Count} Fehler im Semantikmodell:\n{string.Join('\n', before.Take(20))}");
        FindMembers();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var compilation in workspace.Compilations)
            foreach (var tree in compilation.SyntaxTrees.Where(t => workspace.Contains(t.FilePath)))
            {
                Rewrite(compilation, tree);
                if (seen.Add(tree.FilePath))
                    Report(compilation, tree);
            }
        if (_unresolved.Count > 0)
            throw new AbortException($"{_unresolved.Count} nicht aufgelöste Namen umziehender Mitglieder (zuerst berichtigen):\n"
                + $"{string.Join('\n', _unresolved)}\nMeldungen bis hierher:\n{string.Join('\n', _reports)}");
        OpenAccess();
        var perArea = _edits.GroupBy(e => string.Join('/', workspace.Relative(e.Key).Split('/').Take(2)))
            .OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => $"{g.Key} {g.Count()}").ToList();
        var files = _edits.Count;
        var changes = _edits.Values.Sum(e => e.Count);
        AddToFrame();
        var texts = _edits.ToDictionary(e => e.Key, e => Apply(workspace.Text(e.Key), e.Value), StringComparer.Ordinal);
        var result = workspace.With(texts);
        var after = result.Errors();
        foreach (var error in after)
            _reports.Add($"HAND Übersetzung: {error}");
        var dead = workspace.DeadReferences();
        foreach (var reference in result.DeadReferences().Except(dead))
            _reports.Add($"HAND Kommentarverweis läuft ins Leere: {reference}");
        var summary = $"""
            {module.Class}: {_movedIds.Count} Mitglieder, {files} Dateien ({string.Join(", ", perArea)}), {changes} Änderungen, {_open.Count} Mitglieder geöffnet, {_reports.Count} Meldungen
              {string.Join("; ", _counts.Select(c => $"{c.Key} {c.Value}"))}
              geöffnet: {string.Join(", ", _open.Values.Select(OpenName).Order(StringComparer.Ordinal))}
            """;
        return new(summary, [.. _reports], after, texts);
    }

    // ---- Umziehende Mitglieder ----------------------------------------------------------------------------------------------

    private void FindMembers()
    {
        var frame = workspace.Core.GetTypeByMetadataName($"{Workspace.CoreAssembly}.{Frame}") ?? throw new AbortException($"{Frame} fehlt.");
        if (!workspace.Contains(FramePath))
            throw new AbortException($"{workspace.Relative(FramePath)} fehlt.");
        if (workspace.Core.GetTypeByMetadataName($"{Workspace.CoreAssembly}.{module.Class}") is not null || frame.GetMembers(module.Property).Length > 0)
            throw new AbortException($"{module.Class} oder {Frame}.{module.Property} gibt es schon.");
        foreach (var member in frame.GetMembers().Where(m => !m.IsImplicitlyDeclared && m.DeclaringSyntaxReferences.Any(r => InFolder(r.SyntaxTree))))
        {
            if (member is IMethodSymbol { AssociatedSymbol: not null })
                continue;
            if (member is IMethodSymbol { MethodKind: MethodKind.Constructor or MethodKind.StaticConstructor })
                throw new AbortException($"Konstruktor von {Frame} im Ordner {module.Folder}.");
            if (member is IMethodSymbol { IsPartialDefinition: true })
                continue; // Teilmethode, siehe unten
            _movedIds.Add(Id(member));
            _movedNames.Add(member.Name);
        }
        // Kopf und Rumpf einer Teilmethode können nicht in zwei Klassen stehen: sie bleibt beim Rahmen, den Rumpf versetzt man von Hand.
        foreach (var method in frame.GetMembers().OfType<IMethodSymbol>().Where(m => m.IsPartialDefinition))
            foreach (var reference in method.DeclaringSyntaxReferences.Concat(method.PartialImplementationPart?.DeclaringSyntaxReferences ?? []))
                if (InFolder(reference.SyntaxTree))
                    Hand(reference.GetSyntax(), "Teilmethode");
        if (_movedIds.Count == 0)
            throw new AbortException($"Keine Mitglieder von {Frame} im Ordner {module.Folder}.");
    }

    private string FramePath => Path.Combine(workspace.Root, "src", Workspace.CoreAssembly, "Ablauf", "GameModule.cs");

    private bool InFolder(SyntaxTree tree) => tree.FilePath.StartsWith(_folder, StringComparison.Ordinal);

    private static string Id(ISymbol symbol) => symbol.OriginalDefinition.GetDocumentationCommentId()!;

    private bool IsMoved(ISymbol symbol) => _movedIds.Contains(Id(symbol));

    /// <summary>Das Mitglied von <c>GameState</c>, für das ein Name steht, sonst null.</summary>
    private static ISymbol? FrameMember(ISymbol? symbol)
    {
        if (symbol is IMethodSymbol { AssociatedSymbol: { } associated })
            symbol = associated;
        return symbol is IFieldSymbol or IPropertySymbol or IEventSymbol or INamedTypeSymbol
                or IMethodSymbol { MethodKind: not (MethodKind.LocalFunction or MethodKind.AnonymousFunction or MethodKind.Constructor) }
            && symbol.ContainingType is { Name: Frame, ContainingType: null } type && type.ContainingAssembly.Name == Workspace.CoreAssembly
                ? symbol : null;
    }

    // ---- Zugriffe -----------------------------------------------------------------------------------------------------------

    private void Rewrite(CSharpCompilation compilation, SyntaxTree tree)
    {
        var model = compilation.GetSemanticModel(tree);
        var root = tree.GetRoot();
        var inFolder = compilation.AssemblyName == Workspace.CoreAssembly && InFolder(tree);
        foreach (var node in root.DescendantNodes(descendIntoTrivia: true))
            switch (node)
            {
                case ClassDeclarationSyntax { Parent: not TypeDeclarationSyntax, Identifier.Text: Frame } declaration when inFolder:
                    Edit(tree, declaration.Identifier.Span, module.Class, "Klassenkopf");
                    break;
                case ThisExpressionSyntax self when inFolder && NearestTypeIsFrame(self):
                    if (self.Parent is not MemberAccessExpressionSyntax access || access.Expression != self)
                        Edit(tree, self.Span, Back, "this");
                    else if (FrameMember(Resolve(model, access.Name)) is { } own && !IsMoved(own))
                    {
                        Edit(tree, self.Span, Back, "this");
                        Open(own, access.Name);
                    }
                    break;
                case SimpleNameSyntax name:
                    RewriteName(model, tree, name, inFolder && InsideFrame(name));
                    break;
            }
    }

    private void RewriteName(SemanticModel model, SyntaxTree tree, SimpleNameSyntax name, bool inside)
    {
        if (!inside && !_movedNames.Contains(name.Identifier.ValueText))
            return;
        if (FrameMember(Resolve(model, name)) is not { } member)
            return;
        var moved = IsMoved(member);
        if (!moved && !inside)
            return;
        if (name.IsPartOfStructuredTrivia())
        {
            RewriteCref(tree, name, moved, inside);
            return;
        }
        // Muster „{ Mitglied: … }“ beziehen sich auf den geprüften Spielstand, nicht auf die umgebende Klasse.
        if (IsPatternStart(name))
        {
            if (moved)
                Insert(tree, name, module.Property + ".", "Muster");
            Crossing(member, name, moved, inside && moved);
            return;
        }
        if (name.Parent is AssignmentExpressionSyntax { Parent: InitializerExpressionSyntax } assignment && assignment.Left == name)
        {
            if (moved)
                Hand(name, "Objektinitialisierer");
            return;
        }
        var target = name.Parent switch
        {
            MemberAccessExpressionSyntax access when access.Name == name => access.Expression,
            QualifiedNameSyntax qualified when qualified.Right == name => qualified.Left,
            _ => null,
        };
        if (target is ThisExpressionSyntax && inside)
            return; // oben behandelt
        Crossing(member, name, moved, inside);
        if (target is not null || name.Parent is MemberBindingExpressionSyntax)
        {
            if (!moved)
                return;
            if (target is not null && model.GetSymbolInfo(target).Symbol is INamedTypeSymbol)
                Edit(tree, target.Span, module.Class, "statisch");
            else
                Insert(tree, name, module.Property + ".", "Zugriff");
        }
        else if (moved != inside)
        {
            var viaType = member.IsStatic || member is INamedTypeSymbol;
            var prefix = moved ? viaType ? module.Class : module.Property : viaType ? Frame : Back;
            Insert(tree, name, prefix + ".", (moved ? "Zugriff" : "Modul→Rahmen") + (viaType ? " statisch" : ""));
        }
    }

    /// <summary>Kommentarverweis; steht der Name als Typ vor einem Mitglied (<c>GameState.Typ.Wert</c>), gilt dieselbe Regel.</summary>
    private void RewriteCref(SyntaxTree tree, SimpleNameSyntax name, bool moved, bool inside)
    {
        var container = name.Parent switch
        {
            QualifiedNameSyntax plain when plain.Right == name => plain.Left,
            MemberCrefSyntax { Parent: QualifiedCrefSyntax qualified } => qualified.Container,
            _ => null,
        };
        if (container is not null)
        {
            if (moved)
                Edit(tree, container.Span, module.Class, "Kommentarverweis");
        }
        else if (moved != inside)
            Insert(tree, name, (moved ? module.Class : Frame) + ".", "Kommentarverweis");
    }

    /// <summary>Löst einen Namen auf; bei mehreren Kandidaten (nameof, cref) müssen alle zur selben Seite gehören.</summary>
    private ISymbol? Resolve(SemanticModel model, SimpleNameSyntax name)
    {
        var info = model.GetSymbolInfo(name);
        if (info.Symbol is null && name.Parent is MemberCrefSyntax cref)
            info = model.GetSymbolInfo(cref);
        if (info.Symbol is { } symbol)
            return symbol;
        var candidates = info.CandidateSymbols;
        var relevant = candidates.Select(c => FrameMember(c) is { } m && IsMoved(m)).Distinct().ToList();
        if (relevant.Count == 1)
            return candidates[0];
        if (_movedNames.Contains(name.Identifier.ValueText) && !IsDeclaredByItself(name))
            _unresolved.Add($"{Place(name)}: {name.Identifier.ValueText} ({(relevant.Count > 1 ? "mehrdeutig" : "nicht gefunden")}): {Line(name)}");
        return null;
    }

    /// <summary>Namen, die kein Mitglied bezeichnen: Eigenschaft eines anonymen Typs, Verweis auf einen Parameter im Kommentar.</summary>
    private static bool IsDeclaredByItself(SimpleNameSyntax name) => name.Parent is NameEqualsSyntax or XmlNameAttributeSyntax;

    /// <summary>Privates, auf das künftig eine andere Klasse zugreift, wird geöffnet.</summary>
    private void Crossing(ISymbol member, SimpleNameSyntax name, bool moved, bool inside)
    {
        if (moved != inside)
            Open(member, name);
    }

    private void Open(ISymbol member, SimpleNameSyntax name)
    {
        if (member.DeclaredAccessibility == Accessibility.Private)
            _open.TryAdd(Id(member), member.OriginalDefinition);
        if (member is not IPropertySymbol property)
            return;
        if (property.SetMethod is { DeclaredAccessibility: Accessibility.Private } setter && property.DeclaredAccessibility != Accessibility.Private && IsWritten(name))
            _open.TryAdd(Id(setter), setter.OriginalDefinition);
        if (property.GetMethod is { DeclaredAccessibility: Accessibility.Private } getter && property.DeclaredAccessibility != Accessibility.Private)
            _open.TryAdd(Id(getter), getter.OriginalDefinition);
    }

    private static bool IsWritten(SimpleNameSyntax name)
    {
        SyntaxNode node = name;
        while (node.Parent is MemberAccessExpressionSyntax access && access.Name == node || node.Parent is MemberBindingExpressionSyntax
               || node.Parent is ConditionalAccessExpressionSyntax conditional && conditional.WhenNotNull == node
               || node.Parent is ArgumentSyntax { Parent: TupleExpressionSyntax } or TupleExpressionSyntax)
            node = node.Parent!;
        return node.Parent is AssignmentExpressionSyntax assignment && assignment.Left == node
            || node.Parent is PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.PostIncrementExpression or (int)SyntaxKind.PostDecrementExpression }
                or PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.PreIncrementExpression or (int)SyntaxKind.PreDecrementExpression };
    }

    private static bool IsPatternStart(SimpleNameSyntax name)
    {
        ExpressionSyntax start = name;
        while (start.Parent is MemberAccessExpressionSyntax access && access.Expression == start)
            start = access;
        return start.Parent is BaseExpressionColonSyntax { Parent: SubpatternSyntax };
    }

    private static bool InsideFrame(SyntaxNode node) =>
        node.AncestorsAndSelf(ascendOutOfTrivia: true).OfType<TypeDeclarationSyntax>().LastOrDefault()?.Identifier.Text == Frame;

    private static bool NearestTypeIsFrame(SyntaxNode node) => node.Ancestors().OfType<TypeDeclarationSyntax>().First().Identifier.Text == Frame;

    // ---- Sichtbarkeit und Rahmen --------------------------------------------------------------------------------------------

    private void OpenAccess()
    {
        foreach (var symbol in _open.Values)
            foreach (var reference in symbol.DeclaringSyntaxReferences)
            {
                var node = reference.GetSyntax();
                if (node is VariableDeclaratorSyntax)
                    node = node.Parent!.Parent!;
                var modifiers = node switch
                {
                    MemberDeclarationSyntax member => member.Modifiers,
                    AccessorDeclarationSyntax accessor => accessor.Modifiers,
                    _ => throw new AbortException($"Sichtbarkeit von {symbol} nicht zu ändern."),
                };
                var privateWord = modifiers.FirstOrDefault(m => m.IsKind(SyntaxKind.PrivateKeyword));
                if (privateWord.IsKind(SyntaxKind.PrivateKeyword))
                    Edit(reference.SyntaxTree, privateWord.Span, "internal", "Sichtbarkeit");
                else if (modifiers.Count > 0)
                    Edit(reference.SyntaxTree, new(modifiers[0].SpanStart, 0), "internal ", "Sichtbarkeit");
                else
                    Hand(node, "Sichtbarkeit ohne Schlüsselwort");
            }
    }

    private static string OpenName(ISymbol symbol) =>
        symbol is IMethodSymbol { AssociatedSymbol: { } property } ? $"{property.Name}.{(symbol.Name.StartsWith("set", StringComparison.Ordinal) ? "set" : "get")}" : symbol.Name;

    /// <summary>Eintrag in <c>GameModule.cs</c>: Anlegen im Konstruktor, Eigenschaft des Rahmens, Klassenkopf mit Konstruktor.</summary>
    private void AddToFrame()
    {
        var tree = workspace.Core.SyntaxTrees.Single(t => t.FilePath == FramePath);
        var root = tree.GetRoot();
        var constructor = root.DescendantNodes().OfType<ConstructorDeclarationSyntax>().SingleOrDefault(c => c.Identifier.Text == Frame)
            ?? throw new AbortException($"Konstruktor {Frame}() fehlt in {workspace.Relative(FramePath)}.");
        var frame = (ClassDeclarationSyntax)constructor.Parent!;
        Edit(tree, new(LineStart(tree, constructor.Body!.CloseBraceToken.SpanStart), 0), $"        {module.Property} = new {module.Class}(this);\n", "Rahmen");
        Edit(tree, new(LineStart(tree, frame.CloseBraceToken.SpanStart), 0),
            $"\n    /// <summary>{module.Folder}: {module.Content}.</summary>\n    public {module.Class} {module.Property} {{ get; }}\n", "Rahmen");
        Edit(tree, new(root.FullSpan.End, 0), $$"""

            /// <summary>[REMAKE] Modul {{module.Folder}}: {{module.Content}}.</summary>
            public sealed partial class {{module.Class}} : GameModule
            {
                internal {{module.Class}}(GameState game) : base(game)
                {
                }
            }

            """.ReplaceLineEndings("\n"), "Rahmen");
    }

    private static int LineStart(SyntaxTree tree, int position) => tree.GetText().Lines.GetLineFromPosition(position).Start;

    // ---- Meldungen für die Änderungen von Hand -------------------------------------------------------------------------------

    private void Report(CSharpCompilation compilation, SyntaxTree tree)
    {
        var names = string.Join('|', _movedNames.Select(Regex.Escape));
        var qualified = new Regex($@"\b{Frame}\.({names})\b");
        SemanticModel? model = null;
        foreach (var token in tree.GetRoot().DescendantTokens(descendIntoTrivia: true))
        {
            if (token.IsKind(SyntaxKind.XmlTextLiteralToken))
            {
                if (qualified.IsMatch(token.Text))
                    Comment(tree, token.Span, token.Text);
                continue;
            }
            if (token.Kind() is SyntaxKind.StringLiteralToken or SyntaxKind.SingleLineRawStringLiteralToken or SyntaxKind.MultiLineRawStringLiteralToken
                or SyntaxKind.InterpolatedStringTextToken or SyntaxKind.Utf8StringLiteralToken or SyntaxKind.Utf8SingleLineRawStringLiteralToken
                or SyntaxKind.Utf8MultiLineRawStringLiteralToken)
            {
                if (_movedNames.Contains(token.ValueText) || qualified.IsMatch(token.ValueText))
                    Hand(token.Parent!, "Zeichenkette");
            }
        }
        foreach (var trivia in tree.GetRoot().DescendantTrivia().Where(t => t.Kind() is SyntaxKind.SingleLineCommentTrivia or SyntaxKind.MultiLineCommentTrivia))
            if (qualified.IsMatch(trivia.ToString()))
                Comment(tree, trivia.Span, trivia.ToString());
        foreach (var call in tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>())
            if (call.Expression is IdentifierNameSyntax { Identifier.Text: "nameof" } && call.ArgumentList.Arguments is [var argument]
                && argument.Expression.DescendantNodesAndSelf().OfType<SimpleNameSyntax>().Last() is var last && _movedNames.Contains(last.Identifier.ValueText))
            {
                model ??= compilation.GetSemanticModel(tree);
                var symbol = Resolve(model, last);
                Hand(call, FrameMember(symbol) is { } m && IsMoved(m) ? "nameof" : $"nameof (anderer Typ: {symbol?.ContainingType?.Name})");
            }
    }

    private void Comment(SyntaxTree tree, TextSpan span, string text) =>
        _reports.Add($"HAND Kommentar: {workspace.Relative(tree.FilePath)}:{tree.GetLineSpan(span).StartLinePosition.Line + 1}: {text.Trim()}");

    private void Hand(SyntaxNode node, string reason) => _reports.Add($"HAND {reason}: {Place(node)}: {Line(node)}");

    private string Place(SyntaxNode node) =>
        $"{workspace.Relative(node.SyntaxTree.FilePath)}:{node.GetLocation().GetLineSpan().StartLinePosition.Line + 1}";

    private static string Line(SyntaxNode node) =>
        node.SyntaxTree.GetText().Lines.GetLineFromPosition(node.SpanStart).ToString().Trim();

    // ---- Textänderungen -----------------------------------------------------------------------------------------------------

    private void Insert(SyntaxTree tree, SyntaxNode before, string text, string kind) => Edit(tree, new(before.SpanStart, 0), text, kind);

    private void Edit(SyntaxTree tree, TextSpan span, string text, string kind)
    {
        if (!_edits.TryGetValue(tree.FilePath, out var edits))
            _edits[tree.FilePath] = edits = [];
        if (edits.TryGetValue(span, out var known))
        {
            // Verknüpfte Dateien laufen je Projekt einmal durch und müssen dasselbe ergeben.
            if (known != text)
                throw new AbortException($"{workspace.Relative(tree.FilePath)}: zwei Änderungen an einer Stelle („{known}“, „{text}“).");
            return;
        }
        if (edits.Keys.FirstOrDefault(s => s.OverlapsWith(span)) is { IsEmpty: false } other)
            throw new AbortException($"{workspace.Relative(tree.FilePath)}: Änderungen überschneiden sich ({other}, {span}).");
        edits.Add(span, text);
        _counts[kind] = _counts.GetValueOrDefault(kind) + 1;
    }

    private static SourceText Apply(SourceText text, Dictionary<TextSpan, string> edits) =>
        text.WithChanges(edits.OrderBy(e => e.Key.Start).ThenBy(e => e.Key.Length).Select(e => new TextChange(e.Key, e.Value)));
}
