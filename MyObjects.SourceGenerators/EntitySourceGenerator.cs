using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace MyObjects.SourceGenerators;

[Generator]
public class EntitySourceGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var entityClasses = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: (syntaxNode, _) => IsEntityClassCandidate(syntaxNode),
                transform: (syntaxContext, _) => TransformToEntityClass(syntaxContext))
            .Where(result => result is not null);

        context.RegisterSourceOutput(entityClasses, (sourceProductionContext, entityClass) =>
        {
            if (entityClass != null)
                GenerateSource(sourceProductionContext, entityClass);
        });
    }

    private static bool IsEntityClassCandidate(SyntaxNode syntaxNode)
    {
        if (syntaxNode is not ClassDeclarationSyntax classDeclaration)
            return false;

        // Accept any partial class with a base type; semantic analysis will verify it derives from Entity
        return classDeclaration.IsPartial() && classDeclaration.BaseList != null;
    }

    private static EntityClassInfo? TransformToEntityClass(GeneratorSyntaxContext context)
    {
        var classDeclaration = context.Node as ClassDeclarationSyntax;
        if (classDeclaration == null)
            return null;

        var semanticModel = context.SemanticModel;
        var classSymbol = semanticModel.GetDeclaredSymbol(classDeclaration) as ITypeSymbol;

        if (classSymbol == null)
            return null;

        if (!DerivesFromEntity(classSymbol))
            return null;

        var propertyFields = ExtractPropertyFields(classSymbol);
        var partialAutoProperties = ExtractPartialAutoProperties(classDeclaration, semanticModel, classSymbol);

        var namespaceName = string.Join(".", classSymbol.ContainingNamespace.ConstituentNamespaces);
        return new EntityClassInfo(classSymbol.Name, namespaceName, propertyFields, partialAutoProperties);
    }

    private static List<PropertyFieldInfo> ExtractPropertyFields(ITypeSymbol classSymbol)
    {
        var propertyFields = new List<PropertyFieldInfo>();

        foreach (var member in classSymbol.GetMembers())
        {
            if (member is not IFieldSymbol field)
                continue;

            if (!field.GetAttributes().Any(attr =>
                    attr.AttributeClass?.Name is "PropertyAttribute" or "Property" &&
                    attr.AttributeClass.ContainingNamespace.Name == "MyObjects"))
                continue;

            var propertyName = char.ToUpper(field.Name[0]) + field.Name.Substring(1);

            // Skip if a property with this name already exists
            if (classSymbol.GetMembers().OfType<IPropertySymbol>().Any(p => p.Name == propertyName))
                continue;

            propertyFields.Add(new PropertyFieldInfo(
                field.Name, 
                field.Type.GetFullName(), 
                field.GetAttributes().Where(attr => attr.AttributeClass?.Name is not "PropertyAttribute" and not "Property"), 
                classSymbol.GetCustomValidatorForMember(field.Name, field.Type)));
        }

        return propertyFields;
    }

    private static List<PartialAutoPropertyInfo> ExtractPartialAutoProperties(
        ClassDeclarationSyntax classDeclaration,
        SemanticModel semanticModel,
        ITypeSymbol classSymbol)
    {
        var properties = new List<PartialAutoPropertyInfo>();

        foreach (var propertySyntax in classDeclaration.Members.OfType<PropertyDeclarationSyntax>())
        {
            if (!propertySyntax.Modifiers.Any(m => m.IsKind(SyntaxKind.PublicKeyword)))
                continue;
            if (!propertySyntax.Modifiers.Any(m => m.IsKind(SyntaxKind.PartialKeyword)))
                continue;
            if (!propertySyntax.Modifiers.Any(m => m.IsKind(SyntaxKind.VirtualKeyword)))
                continue;
            if (propertySyntax.AccessorList == null)
                continue;

            var getAccessor = propertySyntax.AccessorList.Accessors
                .FirstOrDefault(a => a.IsKind(SyntaxKind.GetAccessorDeclaration));
            var setAccessor = propertySyntax.AccessorList.Accessors
                .FirstOrDefault(a => a.IsKind(SyntaxKind.SetAccessorDeclaration));

            // Both must be declared; neither can have a body (auto-property only)
            if (getAccessor == null || setAccessor == null)
                continue;
            if (getAccessor.Body != null || getAccessor.ExpressionBody != null ||
                setAccessor.Body != null || setAccessor.ExpressionBody != null)
                continue;

            var propertySymbol = semanticModel.GetDeclaredSymbol(propertySyntax);
            if (propertySymbol == null)
                continue;

            var propertyName = propertySymbol.Name;
            var customValidator = classSymbol.GetCustomValidatorForMember(propertyName, propertySymbol.Type);
            var setterAccessibility = string.Join(" ", setAccessor.Modifiers.Select(m => m.Text));

            properties.Add(new PartialAutoPropertyInfo(
                propertyName,
                propertySymbol.Type.GetFullName(),
                setterAccessibility,
                customValidator));
        }

        return properties;
    }

    private static bool DerivesFromEntity(ITypeSymbol? typeSymbol)
    {
        return typeSymbol.GetBaseTypes()
            .Any(t => t.Name == "Entity" && t.ContainingNamespace.Name == "MyObjects");
    }

    private static void GenerateSource(SourceProductionContext context, EntityClassInfo entityClass)
    {
        var sourceCode = BuildSourceCode(entityClass);
        context.AddSource($"{entityClass.ClassName}.Entity.Generated.cs", sourceCode);
    }

    private static string BuildSourceCode(EntityClassInfo entityClass)
    {
        var sb = new StringBuilder();

        sb.AppendLine("#nullable enable");
        sb.AppendLine("using System;");
        sb.AppendLine("using System.Collections.Generic;");
        sb.AppendLine("using System.ComponentModel.DataAnnotations;");
        sb.AppendLine("using System.Linq;");
        sb.AppendLine("using System.Reflection;");
        sb.AppendLine("using MyObjects;");
        sb.AppendLine($"namespace {entityClass.Namespace};");
        sb.AppendLine();
        sb.AppendLine($"public partial class {entityClass.ClassName}");
        sb.AppendLine("{");

        sb.AppendLine();
        sb.AppendLine($"    protected {entityClass.ClassName}() {{}}");
        
        foreach (var field in entityClass.PropertyFields)
        {
            GenerateFieldBasedProperty(sb, field);
        }

        foreach (var property in entityClass.PartialAutoProperties)
        {
            GenerateAutoPropertySetter(sb, property);
        }

        GenerateEntityMetadataClass(sb, entityClass);
        
        sb.AppendLine("}");
        return sb.ToString();
    }

    private static void GenerateEntityMetadataClass(StringBuilder sb, EntityClassInfo entityClass)
    {
        sb.AppendLine();
        sb.AppendLine($"    public static readonly {entityClass.ClassName}Metadata Metadata = new {entityClass.ClassName}Metadata();");
        sb.AppendLine();
        sb.AppendLine($"    public sealed class {entityClass.ClassName}Metadata : EntityMetadata<{entityClass.ClassName}>");
        sb.AppendLine("    {");
        sb.AppendLine($"        public {entityClass.ClassName}Metadata()");
        sb.AppendLine($"            : base(\"{entityClass.ClassName}\")");
        sb.AppendLine("        {");
        sb.AppendLine("        }");

        // Generate readonly fields for each property
        foreach (var field in entityClass.PropertyFields)
        {
            sb.AppendLine();
            sb.AppendLine($"        public readonly EntityPropertyMetadata<{field.TypeName}> {field.PropertyName} = EntityPropertyMetadata.FromPrivateField<{field.TypeName}>(");
            sb.AppendLine($"            typeof({entityClass.ClassName})");
            sb.AppendLine($"            ,\"{field.FieldName}\"");
            if (field.CustomValidator != null)
                sb.AppendLine($"            ,{field.CustomValidator.Name}");
            sb.AppendLine($"        );");
        }

        foreach (var property in entityClass.PartialAutoProperties)
        {
            sb.AppendLine();
            sb.AppendLine($"        public readonly EntityPropertyMetadata<{property.TypeName}> {property.PropertyName} = EntityPropertyMetadata.FromPublicProperty<{property.TypeName}>(");
            sb.AppendLine($"            typeof({entityClass.ClassName})");
            sb.AppendLine($"            ,\"{property.PropertyName}\"");
            if (property.CustomValidator != null)
                sb.AppendLine($"            ,{property.CustomValidator.Name}");
            sb.AppendLine($"        );");
        }

        sb.AppendLine("    }");
        sb.AppendLine();
    }

    private static void GenerateFieldBasedProperty(StringBuilder sb, PropertyFieldInfo field)
    {
        sb.AppendLine();
        sb.AppendLine($"    {string.Join(" ", field.Attributes.Select(attr => $"[{attr.AttributeClass?.Name.Replace("Attribute", "")}({string.Join(", ", attr.ConstructorArguments.Select(arg => arg.Value?.ToString() ?? "null"))})]"))}");
        sb.AppendLine($"    public virtual {field.TypeName} {field.PropertyName}");
        sb.AppendLine("    {");
        sb.AppendLine($"        get => {field.FieldName};");
        sb.AppendLine("        protected internal set");
        sb.AppendLine("        {");
        sb.AppendLine($"            Metadata.{field.PropertyName}.ValidateAndThrow(value);");
        sb.AppendLine($"            {field.FieldName} = value;");
        sb.AppendLine("        }");
        sb.AppendLine("    }");
    }

    private static void GenerateAutoPropertySetter(StringBuilder sb, PartialAutoPropertyInfo property)
    {
        sb.AppendLine();
        sb.AppendLine($"    public virtual partial {property.TypeName} {property.PropertyName}");
        sb.AppendLine("    {");
        sb.AppendLine("        get;");
        if (string.IsNullOrWhiteSpace(property.SetterAccessibility))
            sb.AppendLine("        set");
        else
            sb.AppendLine($"        {property.SetterAccessibility} set");
        sb.AppendLine("        {");
        sb.AppendLine($"            Metadata.{property.PropertyName}.ValidateAndThrow(value);");
        sb.AppendLine("            field = value;");
        sb.AppendLine("        }");
        sb.AppendLine("    }");
    }
    
    // ─── Data model ────────────────────────────────────────────────────────────

    private sealed class EntityClassInfo
    {
        public EntityClassInfo(
            string className,
            string namespaceName,
            List<PropertyFieldInfo>? propertyFields = null,
            List<PartialAutoPropertyInfo>? partialAutoProperties = null)
        {
            ClassName = className;
            Namespace = namespaceName;
            PropertyFields = propertyFields ?? new List<PropertyFieldInfo>();
            PartialAutoProperties = partialAutoProperties ?? new List<PartialAutoPropertyInfo>();
        }

        public string ClassName { get; }
        public string Namespace { get; }
        public List<PropertyFieldInfo> PropertyFields { get; }
        public List<PartialAutoPropertyInfo> PartialAutoProperties { get; }
    }

    private sealed class PropertyFieldInfo
    {
        public string FieldName { get; }
        public string TypeName { get; }
        public IEnumerable<AttributeData> Attributes { get; }
        public string PropertyName { get; }
        public IMethodSymbol? CustomValidator { get; }

        public PropertyFieldInfo(string fieldName, string typeName, IEnumerable<AttributeData> attributes,
            IMethodSymbol? customValidator)
        {
            this.FieldName = fieldName;
            this.TypeName = typeName;
            this.Attributes = attributes;
            this.CustomValidator = customValidator;
            this.PropertyName = char.ToUpper(fieldName[0]) + fieldName.Substring(1);
        }
    }

    private sealed class PartialAutoPropertyInfo
    {
        public string PropertyName { get; }
        public string TypeName { get; }
        public string SetterAccessibility { get; }
        public IMethodSymbol? CustomValidator { get; }

        public PartialAutoPropertyInfo(
            string propertyName,
            string typeName,
            string setterAccessibility,
            IMethodSymbol? customValidator = null)
        {
            this.PropertyName = propertyName;
            this.TypeName = typeName;
            this.SetterAccessibility = setterAccessibility;
            this.CustomValidator = customValidator;
        }
    }
}
