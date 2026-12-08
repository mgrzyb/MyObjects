using System.Linq;
using System.Threading.Tasks;
using HotChocolate;
using MediatR;
using MyObjects.CRUD;
using MyObjects.Demo.Functions.Model;
using MyObjects.Demo.Model;
using MyObjects.Demo.Model.Orders.Commands;
using MyObjects.Demo.Model.Products;
using MyObjects.Demo.Model.Products.Commands;

namespace MyObjects.Demo.Functions.GraphQL;

public class GraphQLMutation
{
    public async Task<ProductDto> CreateProduct([Service] IReadonlySession session, [Service] IMediator mediator,
        ProductDraftDto body)
    {
        var draftOrError = body.ToProductDraft();
        return await draftOrError.SwitchAsync(
            async draft =>
            {
                var productRef = await mediator.Send(new Create<Product>(draft));
                return await ProductDto.From(await session.Resolve(productRef));
            },
            async error => throw new GraphQLException(error.ErrorMessage ?? "Invalid request."));
    }

    public async Task<ProductDto> UpdateProduct([Service] IReadonlySession session, [Service] IMediator mediator,
        VersionedReferenceDto<Product> @ref, ProductPatchDto product)
    {
        var patchOrError = product.ToProductPatch();
        return await patchOrError.SwitchAsync(async patch =>
            {
                var updatedRef = await mediator.Send(new Update<Product>(@ref, patch));
                return await ProductDto.From(await session.Resolve(updatedRef.WithoutVersion));
            },
            async error => throw new GraphQLException(error.ErrorMessage ?? "Invalid request."));
    }

    public async Task<ProductCategoryDto> CreateProductCategory([Service] IReadonlySession session,
        [Service] IMediator mediator, CreateProductCategoryDto product)
    {
        var @ref = await mediator.Send(new CreateProductCategory
        {
            Name = product.Name,
            ExternalId = product.ExternalId
        });
        return await ProductCategoryDto.From(await session.Resolve(@ref));
    }

    public async Task<SalesOrderDto> CreateSalesOrder([Service] IReadonlySession session, [Service] IMediator mediator,
        CreateSalesOrderDto order)
    {
        var @ref = await mediator.Send(new CreateSalesOrder
        {
            Lines = order.Lines.Select(l => (l.Product, l.Price, l.Quantity))
        });
        return await SalesOrderDto.From(await session.Resolve(@ref));
    }
}