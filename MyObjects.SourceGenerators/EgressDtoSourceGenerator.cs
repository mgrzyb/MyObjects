using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace MyObjects.SourceGenerators;

/// <summary>
/// Generates a base class (with properties copied from the entity) for partial classes
/// implementing IEgressDtoFor&lt;T&gt;.
/// </summary>
[Generator]
public class EgressDtoSourceGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var sources = context.SyntaxProvider
            .CreateSyntaxProvider(
                static (node, _) => node is ClassDeclarationSyntax c && c.IsPartial() && c.BaseList != null &&
                                    c.BaseList.Types.Any(t => DtoSourceGeneratorCommon.IsDtoInterfaceName(t.Type, "IEgressDtoFor")),
                static (ctx, ct) => Transform(ctx, ct))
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
        if (context.SemanticModel.GetDeclaredSymbol(syntax, ct) is not INamedTypeSymbol dto ||
            !DtoSourceGeneratorCommon.IsFirstDeclaration(dto, syntax, ct))
            return null;

        var interfaces = DtoSourceGeneratorCommon.GetInterfaces(dto, "IEgressDtoFor");
        if (interfaces.Count == 0)
            return null;

        var properties = DtoSourceGeneratorCommon.GetProperties(
            dto, DtoSourceGeneratorCommon.GetEntities(interfaces), requirePublicSetter: false, ct: ct, diagnostics: out var diagnostics);

        var entities = DtoSourceGeneratorCommon.GetEntities(interfaces);

        var dtoName = dto.Name;
        var accessibility = dto.DeclaredAccessibility == Accessibility.Internal ? "internal" : "public";
        var parameters = string.Join(", ", entities.Select((entity, index) =>
            $"{entity.ToDisplayString(DtoSourceGeneratorCommon.TypeFormat)} e{index}"));
        var arguments = string.Join(", ", entities.Select((_, index) => $"e{index}"));
        var hasCtor = dto.Constructors.Any(ctor => !ctor.IsImplicitlyDeclared && !ctor.IsStatic);

        var source = new StringBuilder();
        source.AppendLine("#nullable enable");
        var ns = dto.ContainingNamespace.IsGlobalNamespace ? null : dto.ContainingNamespace.ToDisplayString();
        if (ns != null)
            source.AppendLine($"namespace {ns}\n{{");

        source.AppendLine($"{accessibility} partial class {dtoName} : {dtoName}Base");
        source.AppendLine("{");
        if (!hasCtor)
        {
            source.AppendLine($"    public {dtoName}() : base() {{}}");
            source.AppendLine($"    public {dtoName}({parameters}) : base({arguments}) {{}}");
        }

        source.AppendLine("}");
        source.AppendLine();
        source.AppendLine($"{accessibility} class {dtoName}Base");
        source.AppendLine("{");
        foreach (var property in properties)
            source.AppendLine($"    public {property.DtoTypeName} {property.Name} {{ get; set; }}");
        source.AppendLine($"    public {dtoName}Base() {{}}");
        source.AppendLine($"    public {dtoName}Base({parameters}) {{");
        foreach (var property in properties)
            source.AppendLine($"        this.{property.Name} = {property.CopyExpression($"e{property.EntityIndex}")};");
        source.AppendLine("    }");
        source.AppendLine("}");

        if (ns != null)
            source.AppendLine("}");

        var result = new DtoSourceGeneratorCommon.GenerationResult
        {
            HintName = (ns == null ? dtoName : ns + "." + dtoName) + ".Dto.g.cs",
            Source = source.ToString()
        };
        result.Diagnostics.AddRange(diagnostics);
        return result;
    }
}
