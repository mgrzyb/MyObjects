using Autofac;
using MyObjects.Infrastructure.Setup;

namespace MyObjects.Infrastructure;

class DomainEventBus(IComponentContext scope, EventHandlerRegistrationKey handlersRegistrationKey) : IDomainEventBus
{
    // Primary constructor parameters cannot be accessed through another instance (bus.x), hence explicit fields.
    private readonly IComponentContext scope = scope;
    private readonly EventHandlerRegistrationKey handlersRegistrationKey = handlersRegistrationKey;

    private static readonly RuntimeTypeDispatch<Func<DomainEventBus, IDomainEvent, CancellationToken, Task>> Dispatch =
        RuntimeTypeDispatch<Func<DomainEventBus, IDomainEvent, CancellationToken, Task>>
            .ForPrivateStaticMethod<DomainEventBus>(nameof(PublishToHandlers));

    /// <summary>
    /// Dispatches on the event's runtime type, so events published through a base type
    /// (e.g. <see cref="IDomainEvent"/>, as the command handler decorator does) still reach their handlers.
    /// </summary>
    public Task Publish<TEvent>(TEvent e, CancellationToken cancellationToken) where TEvent : IDomainEvent
    {
        return Dispatch.For(e.GetType())(this, e, cancellationToken);
    }

    private static async Task PublishToHandlers<TEvent>(DomainEventBus bus, IDomainEvent e, CancellationToken cancellationToken)
        where TEvent : IDomainEvent
    {
        var handlers = bus.scope.ResolveKeyed<IEnumerable<IDomainEventHandler<TEvent>>>(bus.handlersRegistrationKey);
        foreach (var handler in handlers)
        {
            await handler.Handle((TEvent)e, cancellationToken);
        }
    }
}
