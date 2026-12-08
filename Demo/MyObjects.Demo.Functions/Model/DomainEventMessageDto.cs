using MyObjects.Demo.Functions.Infrastructure;

namespace MyObjects.Demo.Functions.Model;

internal class ProductCreatedDto : DomainEventMessageDto
{
    public string EventType { get; } = "product-created";
    public int ProductId { get; set; } 
}