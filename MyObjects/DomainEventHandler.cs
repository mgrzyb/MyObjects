using System;
using System.Threading;
using System.Threading.Tasks;

namespace MyObjects
{
    public interface IDomainEventHandler<in T> where T : IDomainEvent
    {
        Task Handle(T domainEvent, CancellationToken cancellationToken);
    }

    public abstract class DomainEventHandler
    {
        protected ISession Session { get; }
        protected TimeProvider TimeProvider { get; }

        protected DomainEventHandler(IDependencies dependencies)
        {
            this.Session = dependencies.Session;
            this.TimeProvider = dependencies.TimeProvider;
        }

        public interface IDependencies
        {
            ISession Session { get; }
            TimeProvider TimeProvider { get; }
        }
    }

    public abstract class DomainEventHandler<T> : DomainEventHandler, IDomainEventHandler<T> where T : IDomainEvent
    {
        protected DomainEventHandler(IDependencies dependencies) : base(dependencies)
        {
        }

        protected virtual bool CanHandle(T domainEvent)
        {
            return true;
        }

        public Task Handle(T domainEvent, CancellationToken cancellationToken)
        {
            if (this.CanHandle(domainEvent))
                return this.Handle(domainEvent);
            return Task.CompletedTask;
        }

        protected abstract Task Handle(T domainEvent);
    }
    
    public class DomainEventHandlerWithAdvancedSession<TAdvancedSession>
    {
        protected ISession<TAdvancedSession> Session { get; }
        protected TimeProvider TimeProvider { get; }

        protected DomainEventHandlerWithAdvancedSession(IDependencies dependencies)
        {
            this.Session = dependencies.Session;
            this.TimeProvider = dependencies.TimeProvider;
        }

        public interface IDependencies
        {
            ISession<TAdvancedSession> Session { get; }
            TimeProvider TimeProvider { get; }
        }
    }

    public abstract class DomainEventHandlerWithAdvancedSession<TAdvancedSession, T> : DomainEventHandlerWithAdvancedSession<TAdvancedSession>, IDomainEventHandler<T> where T : IDomainEvent
    {
        protected DomainEventHandlerWithAdvancedSession(IDependencies dependencies) : base(dependencies)
        {
        }

        protected virtual bool CanHandle(T domainEvent)
        {
            return true;
        }

        public Task Handle(T domainEvent, CancellationToken cancellationToken)
        {
            if (this.CanHandle(domainEvent))
                return this.Handle(domainEvent);
            return Task.CompletedTask;
        }

        protected abstract Task Handle(T domainEvent);
    }
}