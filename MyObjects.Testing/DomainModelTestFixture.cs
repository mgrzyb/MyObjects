using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Autofac;
using MyObjects.Infrastructure;
using MyObjects.Infrastructure.Setup;

namespace MyObjects.Testing;

public abstract class DomainModelTestFixture<TAdvancedSession> : ContainerBasedTestFixture, IDomainEventBus
{
    private IList<IDomainEvent> domainEvents;
    protected IEnumerable<IDomainEvent> DomainEvents => this.domainEvents;

    private readonly Type[] entityTypes;
    private readonly Assembly[] assemblies;
    private readonly ITestCodeRunner<TAdvancedSession> runner;

    protected DomainModelTestFixture(ITestCodeRunner<TAdvancedSession> runner, params Assembly[] assemblies)
    {
        this.runner = runner;
        this.assemblies = assemblies;
        this.entityTypes = [];
    }

    protected DomainModelTestFixture(ITestCodeRunner<TAdvancedSession> runner, params Type[] entityTypes)
    {
        this.runner = runner;
        this.assemblies = [];
        this.entityTypes = entityTypes;
    }
    
    protected override IContainer CreateContainer(ContainerBuilder builder)
    {
        builder.AddMyObjects(this.assemblies, this.entityTypes, (registration, commandHandlers, eventHandlers) =>
        {
            // Commands run in a transaction and emit domain events; the events are captured by this fixture
            // (see Publish/DomainEvents) instead of being dispatched, so tests can assert on them.
            registration.UseCommandPipeline(commandHandlers
                .EmitDomainEvents()
                .RunInTransaction());

            // Lets EventHandlerRunner resolve event handlers explicitly (When(event).IsHandledBy<THandler>()).
            builder.RegisterInstance(eventHandlers.Key);

            this.ConfigureMyObjects(registration);
        });

        builder.RegisterInstance(this).As<IDomainEventBus>();
        builder.RegisterGeneric(typeof(EventHandlerRunner<>));
        this.domainEvents = new List<IDomainEvent>();

        return builder.Build();
    }

    protected abstract void ConfigureMyObjects(
        MyObjectsRegistration registration);
    
    protected Task<K> Given<K>(Func<ISession<TAdvancedSession>, Task<K>> given)
    {
        return this.RunInLifetimeScope(scope => this.runner.Run(scope, given));
    }

    protected Task When(Func<ISession<TAdvancedSession>, Task> when)
    {
        return this.RunInLifetimeScope(scope => this.runner.Run(scope, when));
    }

    protected Task<K> When<K>(Func<ISession<TAdvancedSession>, Task<K>> when)
    {
        return this.RunInLifetimeScope(scope => this.runner.Run(scope, when));
    }

    protected Task<K> When<K>(Func<IComponentContext, ISession<TAdvancedSession>, Task<K>> when)
    {
        return this.RunInLifetimeScope(scope => this.runner.Run(scope, session => when(scope, session)));
    }

    protected Task When(Command command)
    {
        return this.RunInLifetimeScope(scope => scope.Resolve<ICommandPipeline>().Send(command));
    }

    protected Task<TResponse> When<TResponse>(Command<TResponse> command)
    {
        return this.RunInLifetimeScope(scope => scope.Resolve<ICommandPipeline>().Send(command));
    }

    protected EventHandlerRunner<TEvent> When<TEvent>(Func<IReadonlySession, Task<TEvent>> e) where TEvent : IDomainEvent
    {
        return this.Context.Resolve<EventHandlerRunner<TEvent>>(
            TypedParameter.From(this),
            TypedParameter.From(e));
    }

    protected Task Then(Func<IReadonlySession<TAdvancedSession>, Task> then)
    {
        return this.RunInLifetimeScope(scope => this.runner.Run(scope, async session =>
        {
            await then(session);
            return string.Empty;
        }));
    }

    protected class EventHandlerRunner<TEvent>(DomainModelTestFixture<TAdvancedSession> fixture, Func<IReadonlySession, Task<TEvent>> eventFactory, EventHandlerRegistrationKey eventHandlerRegistrationKey)
        where TEvent : IDomainEvent
    {
        public async Task IsHandledBy<THandler>() where THandler : IDomainEventHandler<TEvent>
        {
            await fixture.When(async (c, s) =>
            {
                var e = await eventFactory(s);
                await c.ResolveKeyed<THandler>(eventHandlerRegistrationKey).Handle(e, CancellationToken.None);
                return string.Empty;
            });
        }
    }

    public Task Publish<TEvent>(TEvent e, CancellationToken cancellationToken) where TEvent : IDomainEvent
    {
        this.domainEvents.Add(e);
        return Task.CompletedTask;
    }
}