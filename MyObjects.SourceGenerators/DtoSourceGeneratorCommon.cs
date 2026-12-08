using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace MyObjects.SourceGenerators;

internal static class DtoSourceGeneratorCommon
{
    internal static readonly DiagnosticDescriptor UnsupportedTypeDescriptor = new(
        "MYOBJ_DTO001", "Unsupported property type",
        "Property '{0}' cannot be included in '{1}': type '{2}' is not supported in DTOs",
        "MyObjects.Dto", DiagnosticSeverity.Error, true);

    internal static readonly DiagnosticDescriptor UnknownPropertyDescriptor = new(
        "MYOBJ_DTO002", "Unknown property",
        "Property '{0}' was not found on the source type(s) of '{1}'",
        "MyObjects.Dto", DiagnosticSeverity.Error, true);

    internal static readonly SymbolDisplayFormat TypeFormat = SymbolDisplayFormat.FullyQualifiedFormat
        .AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    internal sealed class DiagnosticInfo
    {
        public DiagnosticInfo(DiagnosticDescriptor descriptor, Location? location, params object[] args)
        {
            Descriptor = descriptor;
            Location = location;
            Args = args;
        }

        public DiagnosticDescriptor Descriptor { get; }
        public Location? Location { get; }
        public object[] Args { get; }
    }

    internal sealed class GenerationResult
    {
        public string HintName { get; set; } = "";
        public string? Source { get; set; }
        public List<DiagnosticInfo> Diagnostics { get; } = new();
    }

    internal sealed class Property
    {
        public Property(string name, ITypeSymbol type, int entityIndex)
        {
            Name = name;
            Type = type;
            EntityIndex = entityIndex;
        }

        public string Name { get; }
        public ITypeSymbol Type { get; }
        public int EntityIndex { get; }

        /// <summary>The T of an Optional&lt;T&gt; property, or null when the property is not optional.</summary>
        public ITypeSymbol? OptionalValueType => GetOptionalValueType(Type);

        private ITypeSymbol ValueType => OptionalValueType ?? Type;

        public ITypeSymbol? RawType => GetOpaqueRawType(ValueType);

        public string DtoTypeName => OptionalValueType != null
            ? $"global::MyObjects.Optional<{GetDtoValueTypeName(ValueType)}>"
            : GetDtoValueTypeName(ValueType);

        /// <summary>DtoTypeName wrapped in Optional&lt;T&gt;, unless the property is already optional.</summary>
        public string OptionalDtoTypeName => OptionalValueType != null
            ? DtoTypeName
            : $"global::MyObjects.Optional<{DtoTypeName}>";

        public string CopyExpression(string source)
        {
            var value = $"{source}.{Name}";
            if (RawType == null)
                return value;
            if (OptionalValueType == null)
                return GetRawValueExpression(value, ValueType);
            return
                $"{value}.IsSet ? new {DtoTypeName}({GetRawValueExpression($"{value}.Value", ValueType)}) : default({DtoTypeName})";
        }

        private static bool IsNullable(ITypeSymbol type) =>
            type.NullableAnnotation == NullableAnnotation.Annotated ||
            type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T };

        private static string GetDtoValueTypeName(ITypeSymbol type) => GetOpaqueRawType(type) is { } raw
            ? raw.ToDisplayString(TypeFormat) + (IsNullable(type) ? "?" : "")
            : type.ToDisplayString(TypeFormat);

        private static string GetRawValueExpression(string value, ITypeSymbol type) =>
            $"{value}{(IsNullable(type) ? "?" : "")}.AsRawValue()";
    }

    internal static ITypeSymbol? GetOptionalValueType(ITypeSymbol type) =>
        type is INamedTypeSymbol { IsGenericType: true, Name: "Optional", TypeArguments.Length: 1 } optional &&
        optional.ContainingNamespace.ToDisplayString() == "MyObjects"
            ? optional.TypeArguments[0]
            : null;

    internal static ITypeSymbol? GetOpaqueRawType(ITypeSymbol type)
    {
        if (type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable)
            type = nullable.TypeArguments[0];
        return type.AllInterfaces
            .FirstOrDefault(i => i.Name == "IOpaqueValue" &&
                                 i.TypeArguments.Length == 2 &&
                                 i.ContainingNamespace.ToDisplayString() == "MyObjects")
            ?.TypeArguments[1];
    }

    private sealed class Candidate
    {
        public Candidate(string name, ITypeSymbol type, ISymbol symbol)
        {
            Name = name;
            Type = type;
            Symbol = symbol;
        }

        public string Name { get; }
        public ITypeSymbol Type { get; }
        public ISymbol Symbol { get; }
    }

    private sealed class NameCriterion
    {
        public NameCriterion(string name, Location? location)
        {
            Name = name;
            Location = location;
        }

        public string Name { get; }
        public Location? Location { get; }
        public bool Found { get; set; }
    }

    internal static bool IsDtoInterfaceName(TypeSyntax type, string interfaceName)
    {
        var name = type switch
        {
            QualifiedNameSyntax qualified => qualified.Right,
            AliasQualifiedNameSyntax aliasQualified => aliasQualified.Name,
            SimpleNameSyntax simple => simple,
            _ => null
        };
        return name is GenericNameSyntax generic && generic.Identifier.Text == interfaceName;
    }

    internal static bool
        IsFirstDeclaration(INamedTypeSymbol dto, ClassDeclarationSyntax syntax, CancellationToken ct) =>
        dto.DeclaringSyntaxReferences.Length == 0 || dto.DeclaringSyntaxReferences[0].GetSyntax(ct) == syntax;

    internal static List<INamedTypeSymbol> GetInterfaces(INamedTypeSymbol dto, string interfaceName) =>
        dto.AllInterfaces
            .Where(i => i.Name == interfaceName &&
                        i.ContainingNamespace.ToDisplayString() == "MyObjects" &&
                        i.TypeArguments.Length == 1)
            .ToList();

    internal static ITypeSymbol[] GetEntities(IReadOnlyList<INamedTypeSymbol> interfaces) =>
        interfaces
            .Select(dtoInterface => dtoInterface.TypeArguments[0])
            .Distinct<ITypeSymbol>(SymbolEqualityComparer.Default)
            .ToArray();

    internal static List<Property> GetProperties(
        INamedTypeSymbol dto,
        ITypeSymbol[] entities,
        bool requirePublicSetter,
        CancellationToken ct, out List<DiagnosticInfo> diagnostics)
    {
        var existingNames =
            new HashSet<string>(dto.GetBaseTypes().SelectMany(type => type.GetMembers()).Select(member => member.Name));
        var includeTags = new List<ITypeSymbol>();
        var excludeTags = new List<ITypeSymbol>();
        var includeNames = new List<NameCriterion>();
        var excludeNames = new HashSet<string>();

        foreach (var attribute in dto.GetAttributes())
        {
            if (attribute.AttributeClass is not
                    { Name: "DtoIncludeAttribute" or "DtoExcludeAttribute" } attributeClass ||
                attributeClass.ContainingNamespace.ToDisplayString() != "MyObjects")
                continue;

            var include = attributeClass.Name == "DtoIncludeAttribute";
            if (attributeClass.IsGenericType)
                (include ? includeTags : excludeTags).Add(attributeClass.TypeArguments[0]);
            else if (attribute.ConstructorArguments.Length == 1 &&
                     attribute.ConstructorArguments[0].Value is string propertyName)
            {
                if (include)
                    includeNames.Add(new NameCriterion(
                        propertyName,
                        attribute.ApplicationSyntaxReference?.GetSyntax(ct).GetLocation()));
                else
                    excludeNames.Add(propertyName);
            }
        }

        var hasIncludes = includeTags.Count > 0 || includeNames.Count > 0;
        diagnostics = new List<DiagnosticInfo>();
        var properties = new List<Property>();
        for (var entityIndex = 0; entityIndex < entities.Length; entityIndex++)
        {
            var entity = entities[entityIndex];
            foreach (var candidate in GetPropertyCandidates(entity, requirePublicSetter))
            {
                var nameInclude = includeNames.FirstOrDefault(name => name.Name == candidate.Name);
                if (nameInclude != null)
                    nameInclude.Found = true;

                if (excludeNames.Contains(candidate.Name) ||
                    excludeTags.Any(tag => HasAttribute(candidate.Symbol, tag)))
                    continue;
                if (hasIncludes && nameInclude == null &&
                    !includeTags.Any(tag => HasAttribute(candidate.Symbol, tag)))
                    continue;

                if (!IsSupportedType(candidate.Type))
                {
                    if (nameInclude != null)
                        diagnostics.Add(new DiagnosticInfo(
                            UnsupportedTypeDescriptor,
                            nameInclude.Location ?? dto.Locations.FirstOrDefault(),
                            candidate.Name,
                            dto.Name,
                            candidate.Type.ToDisplayString()));
                    continue;
                }

                if (existingNames.Add(candidate.Name))
                    properties.Add(new Property(candidate.Name, candidate.Type, entityIndex));
            }
        }

        foreach (var name in includeNames.Where(name => !name.Found))
            diagnostics.Add(new DiagnosticInfo(
                UnknownPropertyDescriptor,
                name.Location ?? dto.Locations.FirstOrDefault(),
                name.Name,
                dto.Name));

        return properties;
    }

    private static IEnumerable<Candidate> GetPropertyCandidates(ITypeSymbol entity, bool requirePublicSetter)
    {
        var types = new List<ITypeSymbol>();
        for (var type = entity; type != null && type.SpecialType != SpecialType.System_Object; type = type.BaseType)
            types.Add(type);

        var propertyNames = new HashSet<string>(
            types.SelectMany(type => type.GetMembers().OfType<IPropertySymbol>()).Select(property => property.Name));
        var seen = new HashSet<string>();
        var groups = new List<List<Candidate>>();

        foreach (var type in types)
        {
            var group = new List<Candidate>();
            foreach (var member in type.GetMembers())
            {
                switch (member)
                {
                    case IPropertySymbol property:
                        if (property.IsStatic || property.IsIndexer ||
                            (requirePublicSetter
                                ? property.SetMethod?.DeclaredAccessibility != Accessibility.Public &&
                                  property.SetMethod?.DeclaredAccessibility != Accessibility.Internal &&
                                  property.SetMethod?.DeclaredAccessibility != Accessibility.ProtectedOrInternal
                                : property.GetMethod?.DeclaredAccessibility != Accessibility.Public))
                            continue;
                        if (seen.Add(property.Name))
                            group.Add(new Candidate(property.Name, property.Type, property));
                        break;

                    case IFieldSymbol field when !requirePublicSetter:
                        if (field.IsStatic || field.Name.Length == 0 || !HasPropertyAttribute(field))
                            continue;
                        var name = char.ToUpperInvariant(field.Name[0]) + field.Name.Substring(1);
                        if (propertyNames.Contains(name) || !seen.Add(name))
                            continue;
                        group.Add(new Candidate(name, field.Type, field));
                        break;
                }
            }

            groups.Add(group);
        }

        groups.Reverse();
        return groups.SelectMany(group => group);
    }

    private static bool HasAttribute(ISymbol symbol, ITypeSymbol attribute) =>
        symbol.GetAttributes().Any(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass, attribute));

    private static bool HasPropertyAttribute(IFieldSymbol field) =>
        field.GetAttributes().Any(a => a.AttributeClass is
            { Name: "PropertyAttribute", ContainingNamespace.Name: "MyObjects" });

    private static bool IsSupportedType(ITypeSymbol type)
    {
        if (type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable)
            return IsSupportedType(nullable.TypeArguments[0]);

        if (GetOptionalValueType(type) is { } optionalValueType)
            return GetOptionalValueType(optionalValueType) == null && IsSupportedType(optionalValueType);

        if (type.TypeKind == TypeKind.Enum || GetOpaqueRawType(type) != null)
            return true;

        switch (type.SpecialType)
        {
            case SpecialType.System_Boolean:
            case SpecialType.System_Char:
            case SpecialType.System_SByte:
            case SpecialType.System_Byte:
            case SpecialType.System_Int16:
            case SpecialType.System_UInt16:
            case SpecialType.System_Int32:
            case SpecialType.System_UInt32:
            case SpecialType.System_Int64:
            case SpecialType.System_UInt64:
            case SpecialType.System_Decimal:
            case SpecialType.System_Single:
            case SpecialType.System_Double:
            case SpecialType.System_String:
            case SpecialType.System_DateTime:
                return true;
        }

        if (type is INamedTypeSymbol named)
        {
            var ns = named.ContainingNamespace.ToDisplayString();
            if (ns == "System" && named.Name is "DateTimeOffset" or "TimeSpan" or "Guid" or "DateOnly" or "TimeOnly")
                return true;
            if (ns == "MyObjects" && named.IsGenericType && named.Name == "Reference")
                return true;
            if (ns == "MyObjects" && named.Name == "IReference")
                return true;
        }

        if (type is IArrayTypeSymbol array && IsSupportedType(array.ElementType))
            return true;

        if (type is INamedTypeSymbol namedType && namedType.IsGenericType)
        {
            var genericName = namedType.ConstructedFrom.ToDisplayString();
            if ((genericName == "System.Collections.Generic.List<T>" ||
                 genericName == "System.Collections.Generic.ICollection<T>" ||
                 genericName == "System.Collections.Generic.IReadOnlyCollection<T>" ||
                 genericName == "System.Collections.Generic.IEnumerable<T>") &&
                IsSupportedType(namedType.TypeArguments[0]))
                return true;
        }

        return false;
    }
}