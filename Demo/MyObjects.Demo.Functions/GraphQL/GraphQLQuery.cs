using System.Collections.Generic;
using System.Linq;
using HotChocolate;
using HotChocolate.Data;
using HotChocolate.Types;
using Microsoft.Extensions.DependencyInjection;
using MyObjects.Demo.Functions.GraphQL.ProductCategories;
using MyObjects.Demo.Functions.Model;
using MyObjects.Demo.Model.Orders;
using MyObjects.Demo.Model.Products;
using MyObjects.NHibernate;

namespace MyObjects.Demo.Functions.GraphQL;

public class GraphQLQuery
{
    [UseProjection]
    [UseFiltering]
    public IQueryable<ProductProjectionDto> GetProducts([Service]IReadonlySession session) => session.Query<Product>().Select(p => new ProductProjectionDto
    {
        Id = p.Id,
        Name = p.Name.ToString(),
        Description = p.Description,
        ExternalId = p.ExternalId
    });
    
    [UseProjection]
    [UseFiltering]
    public IQueryable<SalesOrderDto> GetSalesOrders([Service]IReadonlySession session) => session.Query<SalesOrder>().Select(so => new SalesOrderDto
    {
        Id = so.Id,
        Lines = so.Lines.Select(l => new SalesOrderLineDto(l)),
    });
}

public class GraphQLQueryType : ObjectType<GraphQLQuery>
{
    protected override void Configure(IObjectTypeDescriptor<GraphQLQuery> descriptor)
    {
        descriptor.ProductCategories();
    }
}