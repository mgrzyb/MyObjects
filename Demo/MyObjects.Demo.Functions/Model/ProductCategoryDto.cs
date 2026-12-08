using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MyObjects.Demo.Model.Products;
using MyObjects.Demo.Model.Products.Commands;
using NHibernate.Linq;

namespace MyObjects.Demo.Functions.Model;

[DtoExclude<EntityAuditProperties>]
public partial class ProductCategoryProjectionDto : IEgressDtoFor<ProductCategory>
{
    public static async Task<ProductCategoryProjectionDto> From(ProductCategory category)
    {
        return new ProductCategoryProjectionDto(category)
        {
            Children = await category.Children.Initialized(children => children.Select(c => new ProductCategoryProjectionDto(c)))
        };
    }
    
    public IEnumerable<ProductCategoryProjectionDto> Children { get; set; }
}

[DtoExclude<EntityAuditProperties>]
public partial class ProductCategoryDto : IEgressDtoFor<ProductCategory>
{
    public static async Task<ProductCategoryDto> From(ProductCategory category)
    {
        return new ProductCategoryDto(category)
        {
            Ref = category.GetVersionedReference().ToDto(),
            Children = await category.Children.Initialized(children => children.GetReferences())
        };
    }

    public static async IAsyncEnumerable<ProductCategoryDto> From(IQueryable<ProductCategory> categories)
    {
        foreach (var category in await categories.ToListAsync())
        {
            yield return await From(category);
        }
    }

    public required VersionedReferenceDto<ProductCategory> Ref { get; init; }
    public required IEnumerable<Reference<ProductCategory>> Children { get; init; }

}

public partial class CreateProductCategoryDto : IIngressDtoFor<CreateProductCategory>
{
}