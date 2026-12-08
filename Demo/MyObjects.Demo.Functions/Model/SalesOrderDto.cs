using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MyObjects.Demo.Model.Orders;
using MyObjects.Demo.Model.Orders.Commands;
using NHibernate.Linq;

namespace MyObjects.Demo.Functions.Model;

[DtoExclude<EntityAuditProperties>]
public partial class SalesOrderDto : IEgressDtoFor<SalesOrder>
{
    public static async Task<SalesOrderDto> From(SalesOrder order)
    {
        return new SalesOrderDto(order)
        {
            Lines = await order.Lines.Initialized(lines => lines.Select(l => new SalesOrderLineDto(l)))
        };
    }
    
    public IEnumerable<SalesOrderLineDto> Lines { get; init; }
}

[DtoExclude<EntityAuditProperties>]
[DtoExclude<EntityIdentityProperties>]
public partial class SalesOrderLineDto : IEgressDtoFor<SalesOrderLine>
{
}

public partial class CreateSalesOrderDto : IIngressDtoFor<CreateSalesOrder>
{
    public IEnumerable<SalesOrderLineDto> Lines { get; init; }
}