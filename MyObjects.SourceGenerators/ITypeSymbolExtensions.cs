using Microsoft.CodeAnalysis;

namespace MyObjects.SourceGenerators;

public static class ITypeSymbolExtensions
{
    public static string GetFullName(this ITypeSymbol type)
    {
        if (type is ITypeParameterSymbol)
            return type.Name;

        return $"{type.ContainingNamespace}.{type.GetName()}";
    }

    public static string GetName(this ITypeSymbol type)
    {
        if (type is ITypeParameterSymbol)
            return type.Name;
        
        if (type is INamedTypeSymbol namedType)
        {
            if (namedType.IsGenericType)
                return $"{type.Name}<{string.Join(", ", namedType.TypeArguments.Select(GetFullName))}>";
        }

        return type.Name;
    }

    public static bool DerivesFromEntity(this ITypeSymbol? typeSymbol)
    {
        return typeSymbol.GetBaseTypes()
            .Any(t => t.Name == "Entity" && t.ContainingNamespace.Name == "MyObjects");
    }

    public static IEnumerable<ITypeSymbol> GetBaseTypes(this ITypeSymbol? typeSymbol)
    {
        var current = typeSymbol;
        while (current != null && current.Name != "object")
        {
            yield return current;
            current = current.BaseType;
        }
    }
    
    private static IEnumerable<ITypeSymbol> GetBaseTypeAndInterfaces(ITypeSymbol type)
    {
        yield return type;

        if (type.BaseType is not null)
        {
            foreach (var t in GetBaseTypeAndInterfaces(type.BaseType))
            {
                yield return t;
            }
        }

        foreach (var i in type.Interfaces)
        {
            foreach (var t in GetBaseTypeAndInterfaces(i))
            {
                yield return t;
            }
        }
    }

    public static IEnumerable<ISymbol> GetInheritedMembers(this ITypeSymbol type)
    {
        var types = GetBaseTypeAndInterfaces(type).Distinct(SymbolEqualityComparer.Default).OfType<ITypeSymbol>();
        foreach (var t in types)
        {
            foreach (var member in t.GetMembers())
            {
                yield return member;
            }
        }
    }

    public static IMethodSymbol? GetCustomValidatorForMember(this ITypeSymbol classSymbol, string memberName, ITypeSymbol propertyType)
    {
        return classSymbol.GetMembers()
            .OfType<IMethodSymbol>()
            .FirstOrDefault(m => m is { IsStatic: true, ReturnType.SpecialType: SpecialType.System_Boolean, Parameters.Length: 1 } &&
                      SymbolEqualityComparer.Default.Equals(m.Parameters[0].Type, propertyType) &&
                      !m.IsImplicitlyDeclared &&
                      m.GetAttributes().Any(attr => 
                          (attr.AttributeClass?.Name == "PropertyValidatorAttribute" || attr.AttributeClass?.Name == "PropertyValidator") &&
                          (attr.ConstructorArguments.FirstOrDefault().Value?.ToString() == memberName || attr.ConstructorArguments.FirstOrDefault().Value?.ToString() == $"nameof({memberName})")));
    }
}

