

using Autofac;

namespace MyObjects;

class DomainEventBus(IComponentContext scope) : IDomainEventBus
{
    public async Task Publish<TEvent>(TEvent e, CancellationToken cancellationToken) where TEvent : IDomainEvent
    {
        var handlers = scope.Resolve<IEnumerable<IDomainEventHandler<TEvent>>>();
        foreach (var handler in handlers)
        {
            await handler.Handle(e, cancellationToken);
        }
    }
}