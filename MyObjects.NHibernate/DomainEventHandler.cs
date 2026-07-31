

namespace MyObjects.NHibernate;

public abstract class DomainEventHandler<TEvent> : DomainEventHandlerWithAdvancedSession<global::NHibernate.ISession, TEvent> where TEvent : IDomainEvent
{
    protected DomainEventHandler(IDependencies dependencies) : base(dependencies)
    {
    }
}