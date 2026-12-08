using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using MyObjects.Demo.Functions.Model;
using MyObjects.Demo.Model.Products;
using MyObjects.Functions;
using NHibernate.Linq;


namespace MyObjects.Demo.Functions.Api;

[Route("api")]
public partial class ProductCategoryFunctions(HttpFunctions.IDependencies dependencies) : HttpFunctions(dependencies)
{
    [HttpGet][Route("product-categories")]
    public async Task<HttpOk<List<ProductCategoryDto>>> GetProductCategories()
    {
        var c = await ProductCategoryDto.From(this.Session.Query<ProductCategory>()
            .Where(c => c.Parent == null))
            .ToListAsync();
        
        return Http.Ok(c);
    }
    
}