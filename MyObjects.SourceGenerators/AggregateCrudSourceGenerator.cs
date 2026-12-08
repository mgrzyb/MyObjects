using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace MyObjects.SourceGenerators;

/// <summary>
/// Generates {Entity}Draft and {Entity}Patch classes for entities with properties marked [Editable].
/// </summary>
[Generator]
public class AggregateCrudSourceGenerator : IIncrementalGenerator
{
    private static readonly DiagnosticDescriptor NoAccessibleSetterDescriptor = new(
        "MYOBJ_CRUD001", "Editable property cannot be set",
        "Editable property '{0}' on '{1}' needs a public or internal setter, or a Via method",
        "MyObjects.Crud", DiagnosticSeverity.Error, true);

    private static readonly DiagnosticDescriptor ViaMethodNotFoundDescriptor = new(
        "MYOBJ_CRUD002", "Via method not found",
        "Via method '{0}' for editable property '{1}' was not found on '{2}' or does not take exactly one parameter",
        "MyObjects.Crud", DiagnosticSeverity.Error, true);

    private static readonly DiagnosticDescriptor ViaMethodNotAccessibleDescriptor = new(
        "MYOBJ_CRUD003", "Via method is not accessible",
        "Via method '{0}' for editable property '{1}' on '{2}' must be public or internal",
        "MyObjects.Crud", DiagnosticSeverity.Error, true);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var sources = context.SyntaxProvider
            .CreateSyntaxProvider(
                (node, _) => node is ClassDeclarationSyntax c && c.IsPartial() && c.BaseList != null &&
                             c.Members.OfType<PropertyDeclarationSyntax>().Any(p => p.AttributeLists.Count > 0),
                (ctx, ct) => Transform(ctx, ct))
            .Where(static result => result != null);

        context.RegisterSourceOutput(sources, static (spc, result) =>
        {
            foreach (var diagnostic in result!.Diagnostics)
                spc.ReportDiagnostic(Diagnostic.Create(diagnostic.Descriptor, diagnostic.Location, diagnostic.Args));
            if (result.Source != null)
                spc.AddSource(result.HintName, SourceText.From(result.Source, Encoding.UTF8));
        });
    }

    private static DtoSourceGeneratorCommon.GenerationResult? Transform(GeneratorSyntaxContext context, CancellationToken ct)
    {
        var syntax = (ClassDeclarationSyntax)context.Node;
        if (context.SemanticModel.GetDeclaredSymbol(syntax, ct) is not INamedTypeSymbol entity ||
            !entity.DerivesFromEntity() ||
            !DtoSourceGeneratorCommon.IsFirstDeclaration(entity, syntax, ct))
            return null;

        var result = new DtoSourceGeneratorCommon.GenerationResult();
        var members = new List<EditableMember>();
        foreach (var property in entity.GetMembers().OfType<IPropertySymbol>())
        {
            var editable = property.GetAttributes().FirstOrDefault(IsEditableAttribute);
            if (editable == null)
                continue;

            var member = CreateMember(entity, property, editable, result.Diagnostics, ct);
            if (member != null)
                members.Add(member);
        }

        if (members.Count == 0)
            return result.Diagnostics.Count > 0 ? result : null;

        var ns = entity.ContainingNamespace.IsGlobalNamespace ? null : entity.ContainingNamespace.ToDisplayString();
        result.HintName = (ns == null ? entity.Name : ns + "." + entity.Name) + ".Crud.g.cs";
        result.Source = BuildSource(entity, ns, members);
        return result;
    }

    private static bool IsEditableAttribute(AttributeData attribute) =>
        attribute.AttributeClass is { Name: "EditableAttribute" } attributeClass &&
        attributeClass.ContainingNamespace.ToDisplayString() == "MyObjects.CRUD";

    private static EditableMember? CreateMember(INamedTypeSymbol entity, IPropertySymbol property, AttributeData editable,
        List<DtoSourceGeneratorCommon.DiagnosticInfo> diagnostics, CancellationToken ct)
    {
        var location = editable.ApplicationSyntaxReference?.GetSyntax(ct).GetLocation() ?? property.Locations.FirstOrDefault();
        var via = editable.NamedArguments.FirstOrDefault(a => a.Key == "Via").Value.Value as string;

        if (via == null)
        {
            if (!IsAccessibleFromAssembly(property.SetMethod))
            {
                diagnostics.Add(new DtoSourceGeneratorCommon.DiagnosticInfo(
                    NoAccessibleSetterDescriptor, location, property.Name, entity.Name));
                return null;
            }

            return new EditableMember(property.Name, Format(property.Type), GetInitializer(property, ct),
                isRequired: property.Type.IsReferenceType && property.Type.NullableAnnotation != NullableAnnotation.Annotated);
        }

        var method = entity.GetMembers(via).OfType<IMethodSymbol>().FirstOrDefault(m => m.Parameters.Length == 1);
        if (method == null)
        {
            diagnostics.Add(new DtoSourceGeneratorCommon.DiagnosticInfo(
                ViaMethodNotFoundDescriptor, location, via, property.Name, entity.Name));
            return null;
        }

        if (!IsAccessibleFromAssembly(method))
        {
            diagnostics.Add(new DtoSourceGeneratorCommon.DiagnosticInfo(
                ViaMethodNotAccessibleDescriptor, location, via, property.Name, entity.Name));
            return null;
        }

        var parameterType = method.Parameters[0].Type;
        var isAsync = method.ReturnType is INamedTypeSymbol { Name: "Task" or "ValueTask" } returnType &&
                      returnType.ContainingNamespace.ToDisplayString() == "System.Threading.Tasks";

        if (GetEntityCollectionItemType(parameterType) is { } itemType)
            return new EditableMember(property.Name,
                $"global::System.Collections.Generic.IEnumerable<global::MyObjects.Reference<{Format(itemType)}>>",
                null, via, isAsync, ResolveKind.Many, isNullable: false);

        if (parameterType.DerivesFromEntity())
            return new EditableMember(property.Name,
                $"global::MyObjects.Reference<{Format(parameterType.WithNullableAnnotation(NullableAnnotation.NotAnnotated))}>",
                null, via, isAsync, ResolveKind.Single, parameterType.NullableAnnotation == NullableAnnotation.Annotated);

        return new EditableMember(property.Name, Format(parameterType), null, via, isAsync, ResolveKind.None,
            isNullable: false);
    }

    private static bool IsAccessibleFromAssembly(ISymbol? symbol) =>
        symbol?.DeclaredAccessibility is Accessibility.Public or Accessibility.Internal or Accessibility.ProtectedOrInternal;

    private static ITypeSymbol? GetEntityCollectionItemType(ITypeSymbol type) =>
        type is INamedTypeSymbol
        {
            IsGenericType: true, TypeArguments.Length: 1,
            Name: "IEnumerable" or "IReadOnlyCollection" or "IReadOnlyList"
        } collection &&
        collection.ContainingNamespace.ToDisplayString() == "System.Collections.Generic" &&
        collection.TypeArguments[0].DerivesFromEntity()
            ? collection.TypeArguments[0]
            : null;

    private static string? GetInitializer(IPropertySymbol property, CancellationToken ct) =>
        property.DeclaringSyntaxReferences
            .Select(r => r.GetSyntax(ct))
            .OfType<PropertyDeclarationSyntax>()
            .Select(p => p.Initializer?.Value.ToString())
            .FirstOrDefault(i => i != null);

    private static string Format(ITypeSymbol type) => type.ToDisplayString(DtoSourceGeneratorCommon.TypeFormat);

    private static string BuildSource(INamedTypeSymbol entity, string? ns, List<EditableMember> members)
    {
        var entityType = entity.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var accessibility = entity.DeclaredAccessibility == Accessibility.Internal ? "internal" : "public";
        var sb = new StringBuilder();

        sb.AppendLine("#nullable enable");
        sb.AppendLine("#pragma warning disable CS1998");
        if (ns != null)
            sb.AppendLine($"namespace {ns}\n{{");

        // Draft
        sb.AppendLine($"{accessibility} partial class {entity.Name}Draft : global::MyObjects.CRUD.IAggregateRootDraft<{entityType}>");
        sb.AppendLine("{");
        foreach (var member in members)
            sb.AppendLine($"    {member.DraftDeclaration}");
        sb.AppendLine();
        sb.AppendLine($"    private partial {entityType} Construct();");
        sb.AppendLine();
        sb.AppendLine($"    async global::System.Threading.Tasks.Task<{entityType}> global::MyObjects.CRUD.IAggregateRootDraft<{entityType}>.CreateEntity(global::MyObjects.ISession session)");
        sb.AppendLine("    {");
        sb.AppendLine("        var entity = this.Construct();");
        foreach (var member in members.Where(m => m.Via == null))
            sb.AppendLine($"        entity.{member.Name} = this.{member.Name};");
        foreach (var member in members.Where(m => m.Via != null))
            sb.AppendLine($"        if (this.{member.Name} != null) {member.ViaCall($"this.{member.Name}")}");
        sb.AppendLine("        return entity;");
        sb.AppendLine("    }");
        sb.AppendLine("}");
        sb.AppendLine();

        // Patch
        sb.AppendLine($"{accessibility} partial class {entity.Name}Patch : global::MyObjects.CRUD.IAggregateRootPatch<{entityType}>");
        sb.AppendLine("{");
        foreach (var member in members)
            sb.AppendLine($"    public global::MyObjects.Optional<{member.PatchValueType}> {member.Name} {{ get; set; }}");
        sb.AppendLine();
        sb.AppendLine($"    async global::System.Threading.Tasks.Task global::MyObjects.CRUD.IAggregateRootPatch<{entityType}>.ApplyToEntity({entityType} entity, global::MyObjects.ISession session)");
        sb.AppendLine("    {");
        foreach (var member in members)
            sb.AppendLine(member.Via == null
                ? $"        if (this.{member.Name}.IsSet) entity.{member.Name} = this.{member.Name}.Value;"
                : $"        if (this.{member.Name}.IsSet) {member.ViaCall($"this.{member.Name}.Value")}");
        sb.AppendLine("    }");
        sb.AppendLine("}");

        if (ns != null)
            sb.AppendLine("}");
        return sb.ToString();
    }

    private enum ResolveKind
    {
        None,
        Single,
        Many
    }

    private sealed class EditableMember
    {
        public EditableMember(string name, string type, string? initializer, string? via = null, bool isAsync = false,
            ResolveKind resolve = ResolveKind.None, bool isNullable = false, bool isRequired = false)
        {
            IsRequired = isRequired;
            Name = name;
            Type = type;
            Initializer = initializer;
            Via = via;
            IsAsync = isAsync;
            Resolve = resolve;
            IsNullable = isNullable;
        }

        public string Name { get; }

        /// <summary>Type of the value passed in a Draft or Patch (references instead of entities for Via members).</summary>
        public string Type { get; }

        public string? Initializer { get; }

        /// <summary>Whether the Draft property must be set (non-nullable reference type without an initializer).</summary>
        public bool IsRequired { get; }
        public string? Via { get; }
        public bool IsAsync { get; }
        public ResolveKind Resolve { get; }

        /// <summary>Whether a Via method accepts null (only for single entity references).</summary>
        public bool IsNullable { get; }

        public string PatchValueType => IsNullable ? Type + "?" : Type;

        public string DraftDeclaration
        {
            get
            {
                if (Via != null)
                    return $"public {(Type.EndsWith("?") ? Type : Type + "?")} {Name} {{ get; set; }}";
                if (Initializer != null)
                    return $"public {Type} {Name} {{ get; set; }} = {Initializer};";
                return IsRequired
                    ? $"public required {Type} {Name} {{ get; set; }}"
                    : $"public {Type} {Name} {{ get; set; }}";
            }
        }

        public string ViaCall(string value)
        {
            var argument = Resolve switch
            {
                ResolveKind.Many => $"await session.ResolveMany({value})",
                ResolveKind.Single when IsNullable => $"{value} == null ? null : await session.Resolve({value})",
                ResolveKind.Single => $"await session.Resolve({value})",
                _ => value
            };
            return $"{(IsAsync ? "await " : "")}entity.{Via}({argument});";
        }
    }
}
