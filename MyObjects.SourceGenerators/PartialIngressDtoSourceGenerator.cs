using Microsoft.CodeAnalysis;

namespace MyObjects.SourceGenerators;

/// <summary>
/// Generates Optional&lt;T&gt; properties for partial classes implementing IPartialIngressDtoFor&lt;T&gt;.
/// </summary>
[Generator]
public class PartialIngressDtoSourceGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context) =>
        IngressDtoSourceGenerator.Initialize(context, "IPartialIngressDtoFor", optional: true);
}
