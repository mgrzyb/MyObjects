using System.Threading;
using System.Threading.Tasks;

namespace MyObjects;

public interface IDomainEventBus
{
    Task Publish<TEvent>(TEvent e, CancellationToken cancellationToken) where TEvent : IDomainEvent;
    Task Publish<TEvent>(TEvent e) where TEvent : IDomainEvent => this.Publish(e, CancellationToken.None);
}