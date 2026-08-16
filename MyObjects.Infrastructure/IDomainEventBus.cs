using Autofac;
using MyObjects.Infrastructure.Setup;

namespace MyObjects.Infrastructure;

class DomainEventBus(IComponentContext scope, EventHandlerRegistrationKey handlersRegistrationKey) : IDomainEventBus
{
    public async Task Publish<TEvent>(TEvent e, CancellationToken cancellationToken) where TEvent : IDomainEvent
    {
        var handlers = scope.ResolveKeyed<IEnumerable<IDomainEventHandler<TEvent>>>(handlersRegistrationKey);
        foreach (var handler in handlers)
        {
            await handler.Handle(e, cancellationToken);
        }
    }
}