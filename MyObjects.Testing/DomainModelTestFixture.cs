using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Autofac;

using MyObjects.Demo.Functions;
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
        var myObjectsRegistration = this.entityTypes.Length > 0
            ? builder.AddMyObjects(this.entityTypes)
            : builder.AddMyObjects(this.assemblies);
        
        this.SetupMyObjectsRegistration(myObjectsRegistration)
            .AddCommandHandlers(c => c
                .EmitDomainEvents()
                .RunInTransaction())
            .AddDomainEventHandlers();

        this.domainEvents = new List<IDomainEvent>();
        builder.RegisterInstance(this).As<IDomainEventBus>();
        
        return builder.Build();
    }

    protected abstract MyObjectsRegistration<TAdvancedSession> SetupMyObjectsRegistration(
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
        return this.RunInLifetimeScope(scope => this.runner.Run<K>(scope, when));
    }

    protected Task<K> When<K>(Func<IComponentContext, ISession<TAdvancedSession>, Task<K>> when)
    {
        return this.RunInLifetimeScope(scope => this.runner.Run<K>(scope, session => when(scope, session)));
    }

    protected Task When(Command command)
    {
        return this.RunInLifetimeScope(scope => scope.Resolve<IMediator>().Send(command));
    }

    protected Task<TResponse> When<TResponse>(Command<TResponse> command)
    {
        return this.RunInLifetimeScope(scope => scope.Resolve<IMediator>().Send(command));
    }

    protected EventHandlerRunner<TEvent> When<TEvent>(Func<IReadonlySession, Task<TEvent>> e) where TEvent : IDomainEvent
    {
        return new EventHandlerRunner<TEvent>(this, e);
    }

    protected Task Then(Func<IReadonlySession<TAdvancedSession>, Task> then)
    {
        return this.RunInLifetimeScope(scope => this.runner.Run(scope, async session =>
        {
            await then(session);
            return string.Empty;
        }));
    }

    protected class EventHandlerRunner<TEvent> where TEvent : IDomainEvent
    {
        private readonly DomainModelTestFixture<TAdvancedSession> fixture;
        private readonly Func<IReadonlySession, Task<TEvent>> e;

        public EventHandlerRunner(DomainModelTestFixture<TAdvancedSession> fixture, Func<IReadonlySession, Task<TEvent>> e)
        {
            this.fixture = fixture;
            this.e = e;
        }

        public async Task IsHandledBy<THandler>() where THandler : IDomainEventHandler<TEvent>
        {
            await this.fixture.When(async (c, s) =>
            {
                var e = await this.e(s);
                await c.Resolve<THandler>().Handle(e, CancellationToken.None);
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