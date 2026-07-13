using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace MyObjects.SourceGenerators;

internal static class ClassDeclarationSyntaxExtensions
{
    public static bool IsPartial(this ClassDeclarationSyntax classDeclaration)
    {
        return classDeclaration.Modifiers.Any(m => m.IsKind(SyntaxKind.PartialKeyword));
    }

    public static bool HasBaseType(this ClassDeclarationSyntax classDeclaration, string baseTypeName)
    {
        return classDeclaration.GetBaseTypeNames().Contains(baseTypeName, StringComparer.Ordinal);
    }

    public static IEnumerable<string> GetBaseTypeNames(this ClassDeclarationSyntax classDeclaration)
    {
        if (classDeclaration.BaseList == null)
            return Enumerable.Empty<string>();

        return classDeclaration.BaseList.Types
            .Select(t => t.Type)
            .Select(GetTypeName);
    }

    private static string GetTypeName(TypeSyntax typeSyntax)
    {
        return typeSyntax switch
        {
            IdentifierNameSyntax identifier => identifier.Identifier.Text,
            QualifiedNameSyntax qualified => qualified.Right.Identifier.Text,
            AliasQualifiedNameSyntax aliasQualified => aliasQualified.Name.Identifier.Text,
            GenericNameSyntax generic => generic.Identifier.Text,
            _ => typeSyntax.ToString().Split('.').Last()
        };
    }
}
