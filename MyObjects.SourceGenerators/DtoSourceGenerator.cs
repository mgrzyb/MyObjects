using System.Collections.Immutable;
using System.Diagnostics;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace MyObjects.SourceGenerators;

[Generator]
public class DtoSourceGenerator : ISourceGenerator
{
    public void Initialize(GeneratorInitializationContext context)
    {
        /*if (!Debugger.IsAttached)
            Debugger.Launch();*/

        context.RegisterForSyntaxNotifications(() => new DtoClassReceiver());
    }

    public void Execute(GeneratorExecutionContext context)
    {
        var syntaxReceiver = context.SyntaxReceiver as DtoClassReceiver;

        foreach (var syntax in syntaxReceiver.DtoClassSyntax)
        {
            this.Generate(context, syntax);
        }
    }
    private void Generate(GeneratorExecutionContext context, ClassDeclarationSyntax dtoClassSyntax)
    {
        var dtoClassModel = context.Compilation.GetSemanticModel(dtoClassSyntax.SyntaxTree);
        var dtoClassSymbol = ModelExtensions.GetDeclaredSymbol(dtoClassModel, dtoClassSyntax) as ITypeSymbol;

        var ingressDtoFor = dtoClassSymbol.AllInterfaces
            .Where(i => i.Name.StartsWith("IIngressDtoFor"))
            .SelectMany(i => i.TypeArguments);

        var partialIngressDtoFor = dtoClassSymbol.AllInterfaces
            .Where(i => i.Name.StartsWith("IPartialIngressDtoFor"))
            .SelectMany(i => i.TypeArguments);

        var egressDtoFor = dtoClassSymbol.AllInterfaces
            .Where(i => i.Name.StartsWith("IEgressDtoFor"))
            .SelectMany(i => i.TypeArguments)
            .ToList();
        

        IEnumerable<ISymbol> implementedMembers = dtoClassSymbol.GetMembers();
        if (dtoClassSymbol.BaseType != null && dtoClassSymbol.BaseType.Name != "object")
        {
            implementedMembers = implementedMembers.Concat(dtoClassSymbol.BaseType.GetMembers());
        }
        
        var ingressDtoMembersToImplement = ingressDtoFor.SelectMany(t =>
            t.GetMembers().Concat(t.BaseType?.GetMembers() ?? ImmutableArray<ISymbol>.Empty)
                .Where(m => m.Kind == SymbolKind.Property).OfType<IPropertySymbol>()
                .Where(p => p.Type.IsValueType || p.Type.Name.Equals("string", StringComparison.OrdinalIgnoreCase))
                .Where(p => p.SetMethod?.DeclaredAccessibility == Accessibility.Public || p.SetMethod?.IsInitOnly == true)
                .Where(p => implementedMembers.Any(m => m.Name == p.Name) == false));

        var partialIngressDtoMembers = partialIngressDtoFor.SelectMany(t =>
            t.GetMembers().Concat(t.BaseType?.GetMembers() ?? ImmutableArray<ISymbol>.Empty)
                .Where(m => m.Kind == SymbolKind.Property).OfType<IPropertySymbol>()
                .Where(p => p.Type.IsValueType || p.Type.Name.Equals("string", StringComparison.OrdinalIgnoreCase))
                .Where(p => p.SetMethod?.DeclaredAccessibility == Accessibility.Public)
                .Where(p => implementedMembers.Any(m => m.Name == p.Name) == false));
        
        var egressDtoMembersToImplement = egressDtoFor.SelectMany(t =>
            t.GetMembers()
                .Where(m => m.Kind == SymbolKind.Property).OfType<IPropertySymbol>()
                .Where(p => p.GetMethod?.DeclaredAccessibility == Accessibility.Public)
                .Where(p => p.Type.IsValueType || p.Type.Name.Equals("string", StringComparison.OrdinalIgnoreCase))
                .Where(p => implementedMembers.Any(m => m.Name == p.Name) == false));

        var membersImplementation = new string []{}.Concat(
                ingressDtoMembersToImplement.Select(p => $"public {p.Type} {p.Name} {{ get; set; }}")).Concat(
                partialIngressDtoMembers.Select(p => $"public {p.Type}{(p.Type.NullableAnnotation != NullableAnnotation.Annotated ? "?" : "")} {p.Name} {{ get; set; }}")).Concat(
                egressDtoMembersToImplement.Select(p => $"public {p.Type} {p.Name} {{ get; set; }}"));

        var userClassImplementsConstructor = dtoClassSymbol.GetMembers()
            .OfType<IMethodSymbol>()
            .Any(m => m.MethodKind == MethodKind.Constructor && !m.IsImplicitlyDeclared);
        
        var constructor = userClassImplementsConstructor ? "" : $"public {dtoClassSymbol.GetName()}({string.Join(", ", egressDtoFor.Select((e, i) => $"{e.GetFullName()} e{i}"))}) : base({String.Join(", ", egressDtoFor.Select((e, i) => $"e{i}"))}) {{}}";
        
        var baseConstructor = !egressDtoMembersToImplement.Any() ?
            "" :
            $@"public {dtoClassSymbol.GetName()}Base({string.Join(", ", egressDtoFor.Select((e, i) => $"{e.GetFullName()} e{i}"))}) {{
                {string.Join("\n", egressDtoMembersToImplement
                    .Select(p => {
                        var indexOfDto = egressDtoFor.FindIndex(e => p.ContainingType.Equals(e) || p.ContainingType.Equals(e.BaseType)); 
                        return $"this.{p.Name} = e{indexOfDto}.{p.Name};";
                    }))}
            }}";

        var applyToMethods = !ingressDtoMembersToImplement.Any() ? "" :
            String.Join("\n\n", ingressDtoFor.Select(i => $"public virtual void ApplyTo({i.GetFullName()} target) {{" +
        string.Join("\n", ingressDtoMembersToImplement.Where(p => (p.ContainingType.Equals(i)|| p.ContainingType.Equals(i.BaseType)) && p.SetMethod?.IsInitOnly == false).Select(p => $"target.{p.Name} = this.{p.Name};")) +
                                                          $"}}"));
        
        var toTargetMethods = !ingressDtoMembersToImplement.Any() ? "" :
            String.Join("\n\n", ingressDtoFor
                .Where(target => target.GetMembers().OfType<IMethodSymbol>().Any(m =>
                    m.MethodKind == MethodKind.Constructor &&
                    m.DeclaredAccessibility == Accessibility.Public &&
                    m.Parameters.IsEmpty))
                .Select(i => $"public virtual {i.GetFullName()} To{i.Name}() {{ return new {i.GetFullName()}() {{" +
                                                   string.Join("\n", ingressDtoMembersToImplement.Where(p => p.ContainingType.Equals(i) || p.ContainingType.Equals(i.BaseType)).Select(p => $"{p.Name} = this.{p.Name},")) +
                                                   $"}}; }}"));

// add the generated implementation to the compilation
        SourceText sourceText = SourceText.From($@"
#nullable enable
namespace {string.Join(".", dtoClassSymbol.ContainingNamespace.ConstituentNamespaces)};
public partial class {dtoClassSymbol.GetName()} : {dtoClassSymbol.GetName()}Base
{{
    {constructor}
}}

    public class {dtoClassSymbol.GetName()}Base
    {{
    {String.Join("\n", membersImplementation)}
    {baseConstructor}
    {applyToMethods}
    {toTargetMethods}
    }}

", Encoding.UTF8);
        context.AddSource(dtoClassSyntax.Identifier + ".Generated.cs", sourceText);
    }

    public class DtoClassReceiver : ISyntaxReceiver
    {
        public List<ClassDeclarationSyntax> DtoClassSyntax { get; } = new();

        public void OnVisitSyntaxNode(SyntaxNode syntaxNode)
        {
            if (syntaxNode is ClassDeclarationSyntax classDeclarationSyntax)
            {
                if (classDeclarationSyntax.Modifiers.Any(m => m.IsKind(SyntaxKind.PartialKeyword)))
                {
                    if (classDeclarationSyntax.BaseList?.Types.Any(t => t.Type is GenericNameSyntax { Identifier.Text: "IIngressDtoFor" or "IPartialIngressDtoFor" or "IEgressDtoFor" }) == true)
                    {
                        this.DtoClassSyntax.Add(classDeclarationSyntax);
                    }
                }
            }

        }
    }
}