using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using MyObjects.Demo.Functions.Model;
using MyObjects.Demo.Model.Orders;
using MyObjects.Demo.Model.Orders.Commands;
using MyObjects.Functions;
using MyObjects.NHibernate;

namespace MyObjects.Demo.Functions.Api;

[Route("api")]
public partial class SalesOrderFunctions(HttpFunctions.IDependencies dependencies) : HttpFunctions(dependencies)
{
    [HttpGet][Route("sales-orders")]
    public async Task<HttpOk<List<SalesOrderDto>>> GetSalesOrders(string? number)
    {
        var query = this.Session.Query<SalesOrder>();
        if (string.IsNullOrEmpty(number) == false)
            query = query.Where(o => o.Number == number);

        return Http.Ok(await query.SelectAsync(SalesOrderDto.From).ToListAsync());
    }

    [HttpGet][Route("sales-orders/{orderRef:int}")]
    public async Task<HttpOk<SalesOrderDto>> GetSalesOrder(Reference<SalesOrder> orderRef)
    {
        return Http.Ok(await SalesOrderDto.From(await this.Session.Resolve(orderRef)));    
    }
    
    [HttpPost][Route("sales-orders")]
    public async Task<HttpCreated> CreateSalesOrder(CreateSalesOrderDto body)
    {
        var orderRef = await this.Mediator.Send(new CreateSalesOrder
        {
            Lines = body.Lines.Select(l => (l.Product, l.Quantity, l.Price))
        });
        return Http.Created($"api/sales-order/{orderRef.Id}");
    }
}