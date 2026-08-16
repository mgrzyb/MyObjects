using System.Threading.Tasks;
using MyObjects.Demo.Model.Orders;
using MyObjects.Infrastructure;

namespace MyObjects.Demo;

public class SendEmailWhenSalesOrderCreated(DomainEventHandler.IDependencies dependencies, ICommandOutbox outbox) : DomainEventHandler<AggregateCreated<SalesOrder>>(dependencies)
{
    protected override Task Handle(AggregateCreated<SalesOrder> domainEvent)
    {
        return outbox.Enqueue(new SendEmail
        {
            Subject = "Order created",
            Body = $"Order {domainEvent.Root.Id} has been created."
        });
    }
}