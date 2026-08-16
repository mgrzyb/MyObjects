using Autofac;

using MyObjects.NHibernate;

namespace MyObjects.Infrastructure.Setup;

public class CommandHandlerRegistration
{
    public readonly ContainerBuilder Builder;

    private bool completed = false;

    public CommandHandlerRegistration(ContainerBuilder builder)
    {
        Builder = builder;
    }

    public CommandHandlerRegistration EmitDomainEvents()
    {
        this.Builder.RegisterGenericDecorator(
            typeof(DomainEventEmittingCommandHandlerDecorator<,>),
            typeof(ICommandHandler<,>));
        
        return this;
    }

    public CommandHandlerRegistration RunInTransaction()
    {
        this.Builder.RegisterGenericDecorator(
            typeof(TransactionalCommandHandlerDecorator<,>),
            typeof(ICommandHandler<,>));
        
        return this;
    }

    public CommandHandlerRegistration RunDurableTasks()
    {
        this.Builder.RegisterGenericDecorator(
            typeof(CommandOutboxDrainingDecorator<,>),
            typeof(ICommandHandler<,>));
        
        return this;
    }

    public CommandHandlerRegistration RunInLifetimeScope()
    {
        this.Builder.RegisterGeneric(typeof(LifetimeScopeCommandHandlerDecorator<,>)).AsImplementedInterfaces();

        return this.Complete(true);
    }
    
    public CommandHandlerRegistration Retry()
    {
        this.Builder.RegisterGenericDecorator(
            typeof(RetryCommandHandlerDecorator<,>),
            typeof(ICommandHandler<,>));

        return this.Complete(true);
    }

    internal CommandHandlerRegistration Complete(bool completedAlready = false)
    {
        return new CommandHandlerRegistration(this.Builder);
    }
}