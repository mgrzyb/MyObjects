using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace MyObjects.SourceGenerators;

/// <summary>
/// Generates properties for partial classes implementing IIngressDtoFor&lt;T&gt;.
/// </summary>
[Generator]
public class IngressDtoSourceGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context) =>
        Initialize(context, "IIngressDtoFor", optional: false);

    /// <param name="optional">When true, every generated property is wrapped in Optional&lt;T&gt;.</param>
    internal static void Initialize(IncrementalGeneratorInitializationContext context, string interfaceName, bool optional)
    {
        var sources = context.SyntaxProvider
            .CreateSyntaxProvider(
                (node, _) => node is ClassDeclarationSyntax c && c.IsPartial() && c.BaseList != null &&
                             c.BaseList.Types.Any(t => DtoSourceGeneratorCommon.IsDtoInterfaceName(t.Type, interfaceName)),
                (ctx, ct) => Transform(ctx, interfaceName, optional, ct))
            .Where(static result => result != null);

        context.RegisterSourceOutput(sources, static (spc, result) =>
        {
            foreach (var diagnostic in result!.Diagnostics)
                spc.ReportDiagnostic(Diagnostic.Create(diagnostic.Descriptor, diagnostic.Location, diagnostic.Args));
            if (result.Source != null)
                spc.AddSource(result.HintName, SourceText.From(result.Source, Encoding.UTF8));
        });
    }

    private static DtoSourceGeneratorCommon.GenerationResult? Transform(
        GeneratorSyntaxContext context, string interfaceName, bool optional, CancellationToken ct)
    {
        var syntax = (ClassDeclarationSyntax)context.Node;
        if (context.SemanticModel.GetDeclaredSymbol(syntax, ct) is not INamedTypeSymbol dto ||
            !DtoSourceGeneratorCommon.IsFirstDeclaration(dto, syntax, ct))
            return null;

        var interfaces = DtoSourceGeneratorCommon.GetInterfaces(dto, interfaceName);
        if (interfaces.Count == 0)
            return null;

        var properties = DtoSourceGeneratorCommon.GetProperties(
            dto, DtoSourceGeneratorCommon.GetEntities(interfaces), requirePublicSetter: true, ct: ct, diagnostics: out var diagnostics);

        var dtoName = dto.Name;
        var accessibility = dto.DeclaredAccessibility == Accessibility.Internal ? "internal" : "public";
        var ns = dto.ContainingNamespace.IsGlobalNamespace ? null : dto.ContainingNamespace.ToDisplayString();
        var source = new StringBuilder();
        source.AppendLine("#nullable enable");
        if (ns != null)
            source.AppendLine($"namespace {ns}\n{{");

        source.AppendLine($"{accessibility} partial class {dtoName}");
        source.AppendLine("{");
        foreach (var property in properties)
            source.AppendLine($"    public {(optional ? property.OptionalDtoTypeName : property.DtoTypeName)} {property.Name} {{ get; set; }}");
        source.AppendLine("}");

        if (ns != null)
            source.AppendLine("}");

        var result = new DtoSourceGeneratorCommon.GenerationResult
        {
            HintName = (ns == null ? dtoName : ns + "." + dtoName) + "." + interfaceName.Substring(1) + ".g.cs",
            Source = source.ToString()
        };
        result.Diagnostics.AddRange(diagnostics);
        return result;
    }
}
