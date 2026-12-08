using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using HotChocolate;
using Microsoft.AspNetCore.Mvc;
using MyObjects.CRUD;
using MyObjects.Demo.Functions.Model;
using MyObjects.Demo.Model;
using MyObjects.Demo.Model.Products;
using MyObjects.Demo.Model.Products.Commands;
using MyObjects.Functions;
using MyObjects.NHibernate;

namespace MyObjects.Demo.Functions.Api;

[Route("api")]
[OpenApi("Product")]
public partial class ProductFunctions(HttpFunctions.IDependencies dependencies) : HttpFunctions(dependencies)
{
    /// <summary>
    /// Returns all products
    /// </summary>
    /// <remarks>
    /// Remarks Foo
    /// </remarks>
    /// <param name="skip">Number of products to skip (optional)</param>
    /// <param name="take">Number of products to return (optional, defaults to 1000)</param>
    /// <returns>List of products Bar</returns>
    [HttpGet]
    [Route("products")]
    public async Task<HttpOk<List<ProductProjectionDto>>> GetProducts(int? skip, int? take = 1000)
    {
        var products = await this.Session.Query<Product>()
            .Paginate(skip, take)
            .SelectAsync(ProductProjectionDto.From)
            .ToListAsync();

        return Http.Ok(products);
    }

    [HttpPost]
    [Route("products")]
    public async Task<OneOf<HttpCreated, HttpBadRequest>> CreateProduct(ProductDraftDto body)
    {
        var draftOrError = body.ToProductDraft();
        return await draftOrError.SwitchAsync(async draft =>
            {
                var productRef = await this.Execute(new Create<Product>(draft));
                return new HttpCreated($"api/products/{productRef.Id}");
            },
            async error => Http.BadRequest(error.ErrorMessage ?? "Invalid request."));
    }

    [HttpGet]
    [Route("products/{id}")]
    public async Task<HttpOk<ProductDto>> GetProduct(Reference<Product> id)
    {
        return Http.Ok(await ProductDto.From(await this.Session.Resolve(id)));
    }

    [HttpPatch]
    [Route("products/{id},{version:int}")]
    public async Task<OneOf<HttpOk<ProductDto>, HttpBadRequest>> PatchProduct(Reference<Product> id, int version,
        ProductPatchDto body)
    {
        var patchOrError = body.ToProductPatch();
        return await patchOrError.SwitchAsync(async patch =>
            {
                await this.Execute(new Update<Product>(id.WithVersion(version), patch));
                return Http.Ok(await ProductDto.From(await this.Session.Resolve(id)));
            },
            async error => Http.BadRequest(error.ErrorMessage ?? "Invalid request."));
    }
}