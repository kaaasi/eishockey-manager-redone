using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace EishockeyManager.UmbauModul;

/// <summary>Findet Mitglieder von Rahmen und Modulen, die <c>internal</c> sind, obwohl nur die eigene Klasse sie benutzt.</summary>
internal static class Visibility
{
    public static IReadOnlyList<string> Closable(Workspace workspace, IEnumerable<string> classes)
    {
        var candidates = new Dictionary<string, ISymbol>(StringComparer.Ordinal);
        foreach (var type in classes.Select(c => workspace.Core.GetTypeByMetadataName($"{Workspace.CoreAssembly}.{c}")).OfType<INamedTypeSymbol>())
            foreach (var member in type.GetMembers().Where(m => !m.IsImplicitlyDeclared && m.DeclaredAccessibility == Accessibility.Internal))
                if (member is IMethodSymbol { MethodKind: MethodKind.PropertyGet or MethodKind.PropertySet, AssociatedSymbol.DeclaredAccessibility: Accessibility.Internal }
                    or IMethodSymbol { MethodKind: MethodKind.Constructor })
                    continue; // folgt der Eigenschaft bzw. gehört dem Rahmen
                else
                    candidates[member.GetDocumentationCommentId()!] = member;
        var names = candidates.Values.Select(m => m is IMethodSymbol { AssociatedSymbol: { } p } ? p.Name : m.Name).ToHashSet(StringComparer.Ordinal);
        foreach (var compilation in workspace.Compilations)
            foreach (var tree in compilation.SyntaxTrees)
            {
                SemanticModel? model = null;
                foreach (var name in tree.GetRoot().DescendantNodes().OfType<SimpleNameSyntax>().Where(n => names.Contains(n.Identifier.ValueText)))
                {
                    model ??= compilation.GetSemanticModel(tree);
                    var info = model.GetSymbolInfo(name);
                    var home = compilation.AssemblyName == Workspace.CoreAssembly
                        ? name.Ancestors().OfType<TypeDeclarationSyntax>().LastOrDefault()?.Identifier.Text : null;
                    foreach (var symbol in info.Symbol is { } found ? [found] : info.CandidateSymbols)
                    {
                        if (symbol.ContainingType?.Name == home)
                            continue;
                        candidates.Remove(symbol.OriginalDefinition.GetDocumentationCommentId() ?? "");
                        // Eigener Zugriff einer Eigenschaft („internal set“): Eine Schreibstelle von außen hält ihn offen, Lesen nicht.
                        if (symbol is IPropertySymbol { SetMethod: { } setter } && !IsRead(name))
                            candidates.Remove(setter.OriginalDefinition.GetDocumentationCommentId() ?? "");
                    }
                }
            }
        return [.. candidates.Values.Select(m => Describe(workspace, m)).Order(StringComparer.Ordinal)];
    }

    /// <summary>Sicher nur gelesen; im Zweifel (Initialisierer, <c>ref</c>, Zuweisung) gilt die Stelle als Schreibstelle.</summary>
    private static bool IsRead(SimpleNameSyntax name)
    {
        SyntaxNode node = name;
        while (node.Parent is MemberAccessExpressionSyntax access && access.Name == node || node.Parent is MemberBindingExpressionSyntax
               or PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression })
            node = node.Parent!;
        return node.Parent is not (AssignmentExpressionSyntax or PostfixUnaryExpressionSyntax or PrefixUnaryExpressionSyntax or ArgumentSyntax)
            || node.Parent is AssignmentExpressionSyntax assignment && assignment.Right == node
            || node.Parent is PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.LogicalNotExpression or (int)SyntaxKind.UnaryMinusExpression }
            || node.Parent is ArgumentSyntax { Parent: not TupleExpressionSyntax } argument && argument.RefKindKeyword.IsKind(SyntaxKind.None);
    }

    private static string Describe(Workspace workspace, ISymbol member)
    {
        var place = member.DeclaringSyntaxReferences[0].GetSyntax().GetLocation().GetLineSpan();
        var name = member is IMethodSymbol { AssociatedSymbol: { } property }
            ? $"{property.Name}.{(member.Name.StartsWith("set", StringComparison.Ordinal) ? "set" : "get")}" : member.Name;
        return $"{member.ContainingType.Name}.{name}: {workspace.Relative(place.Path)}:{place.StartLinePosition.Line + 1}";
    }
}
