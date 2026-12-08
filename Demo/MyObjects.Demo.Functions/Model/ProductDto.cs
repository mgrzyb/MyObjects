using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using MyObjects.Demo.Model.Products;

namespace MyObjects.Demo.Functions.Model;

[DtoExclude<EntityAuditProperties>]
public partial class ProductDto : IEgressDtoFor<Product>
{
    public static async Task<ProductDto> From(Product product)
    {
        return new ProductDto(product)
        {
            Ref = product.GetVersionedReference().ToDto(),
            Categories = await product.Categories.Initialized(c => c.Select(c => c.Id.Id))
        };
    }
    
    public VersionedReferenceDto<Product> Ref { get; init; }
    public IEnumerable<int> Categories { get; init; }
}

[DtoExclude<EntityAuditProperties>]
public partial class ProductProjectionDto : IEgressDtoFor<Product>
{
    public static async Task<ProductProjectionDto> From(Product product)
    {
        return new ProductProjectionDto(product)
        {
            Categories = await product.Categories.Initialized(c => c.Select(c => c.Name))
        };
    }
    
    public IEnumerable<string> Categories { get; init; }
}

public partial class ProductDraftDto : IIngressDtoFor<ProductDraft> 
{
    public OneOf<ProductDraft, ValidationResult> ToProductDraft()
    {
        var b = new DtoBinder();
        var patch = new ProductDraft()
        {
            Name = b.TryBind(Product.Metadata.Name, this.Name),
            Description = b.TryBind(Product.Metadata.Description, this.Description),
            ExternalId = b.TryBind(Product.Metadata.ExternalId, this.ExternalId),
            Categories = this.Categories
        };
        
        if (b.HasErrors)
        {
            return new ValidationResult("Invalid product draft.");
        }
        
        return patch;
    }
}

public partial class ProductPatchDto : IIngressDtoFor<ProductPatch>
{
    public OneOf<ProductPatch, ValidationResult> ToProductPatch()
    {
        var b = new DtoBinder();
        var patch = new ProductPatch()
        {
            Name = b.TryBind(Product.Metadata.Name, this.Name),
            Description = b.TryBind(Product.Metadata.Description, this.Description),
            ExternalId = b.TryBind(Product.Metadata.ExternalId, this.ExternalId),
            Categories = this.Categories
        };
        if (b.HasErrors)
        {
            return new ValidationResult("Invalid product patch.");
        }
        
        return patch;
    }
}