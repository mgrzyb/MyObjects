using System.Reflection;
using Autofac;
using Autofac.Builder;
using Autofac.Core;
using Autofac.Features.OpenGenerics;
using MyObjects.CRUD;
using MyObjects.Infrastructure.Commands;
using MyObjects.NHibernate;

namespace MyObjects.Infrastructure.Setup;

public class MyObjectsRegistration(ContainerBuilder builder, IEnumerable<Assembly> assemblies)
{
    public readonly ContainerBuilder Builder = builder;
    public readonly IEnumerable<Assembly> Assemblies = assemblies;

    private readonly List<Type> entityTypes = [];
    public IEnumerable<Type> EntityTypes => this.entityTypes;

    public MyObjectsRegistration AddEntityType<T>()
    {
        this.AddEntityType(typeof(T));
        return this;
    }

    public MyObjectsRegistration AddEntityType(Type type)
    {
        this.entityTypes.Add(type);
        return this;
    }

    public MyObjectsRegistration UseCommandPipeline(CommandHandlerBuilder commandHandlerRegistration)
    {
        this.Builder.RegisterType<Mediator>().AsImplementedInterfaces()
            .WithParameter(TypedParameter.From(commandHandlerRegistration.Key))
            .InstancePerLifetimeScope();
        
        return this;
    }

    public MyObjectsRegistration UseCommandOutbox(CommandHandlerBuilder commandHandlerRegistration)
    {
        this.Builder.RegisterType<CommandOutbox>()
            .AsSelf()
            .AsImplementedInterfaces()
            .InstancePerLifetimeScope();
        
        this.Builder.RegisterType<Mediator>()
            .WithParameter(TypedParameter.From(commandHandlerRegistration.Key))
            .Keyed<ICommandPipeline>(CommandOutbox.PipelineKey)
            .InstancePerLifetimeScope();
        
        return this;
    }

    public MyObjectsRegistration UseDomainEventBus(DomainEventHandlerBuilder domainEventHandlerBuilder)
    {
        this.Builder.RegisterType<DomainEventBus>()
            .WithParameter(TypedParameter.From(domainEventHandlerBuilder.Key))
            .AsImplementedInterfaces();
        return this;
    }
}

public class MyObjectsRegistration<TAdvancedSession> : MyObjectsRegistration
{
    private readonly MyObjectsRegistration r;

    public MyObjectsRegistration(MyObjectsRegistration r) : base(r.Builder, r.Assemblies)
    {
        this.r = r;
    }

    public new MyObjectsRegistration<TAdvancedSession> AddEntityType<T>()
    {
        this.r.AddEntityType<T>();
        return this;
    }
    
    public new MyObjectsRegistration<TAdvancedSession> AddEntityType(Type type)
    {
        this.r.AddEntityType(type);
        return this;
    }
}

public sealed class CommandHandlerRegistrationKey(string name)
{
    public string Name { get; } = name;

    public override string ToString()
    {
        return this.Name;
    }
}

public class CommandHandlerBuilder(ContainerBuilder builder, CommandHandlerRegistrationKey registrationKey)
{
    public static CommandHandlerBuilder Create(ContainerBuilder builder, IEnumerable<Assembly> assemblies)
    {
        var rootRegistrationKey = new CommandHandlerRegistrationKey("Root");
        
        builder.RegisterAssemblyTypes(assemblies.ToArray())
            .Where(type => type.IsClosedTypeOf(typeof(ICommandHandler<,>)))
            .As(type => type.GetInterfaces()
                .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(ICommandHandler<,>))
                .Select(i => new KeyedService(rootRegistrationKey, i)));

        // Generic CRUD handlers; Autofac prefers an explicitly registered closed handler (e.g. for Create<Product>) over these.
        builder.RegisterGeneric(typeof(Create<>.Handler)).Keyed(rootRegistrationKey, typeof(ICommandHandler<,>));
        builder.RegisterGeneric(typeof(Update<>.Handler)).Keyed(rootRegistrationKey, typeof(ICommandHandler<,>));

        return new CommandHandlerBuilder(builder, rootRegistrationKey);
    }

    public CommandHandlerRegistrationKey Key => registrationKey;
    public ContainerBuilder Advanced => builder;
    
    public CommandHandlerBuilder WrapWith(Type decoratorType, Action<IRegistrationBuilder<object,OpenGenericDecoratorActivatorData,DynamicRegistrationStyle>>? configure = null)
    {
        var nextRegistrationKey = new CommandHandlerRegistrationKey($"{registrationKey.Name} -> {decoratorType.Name}");
        var registration = builder.RegisterGenericDecorator(decoratorType, typeof(ICommandHandler<,>), registrationKey, nextRegistrationKey);
        configure?.Invoke(registration);
        return new CommandHandlerBuilder(builder, nextRegistrationKey);
    }

    public CommandHandlerBuilder WithLifetimeScope(string tag = null)
    {
        var nextRegistrationKey = new CommandHandlerRegistrationKey($"{registrationKey.Name} -> Scope:{tag}");

        builder.RegisterGeneric(typeof(ScopingCmdHandler<,>))
            .WithParameter(new NamedParameter("fromKey", registrationKey))
            .WithParameter(new NamedParameter("tag", tag))
            .Keyed(nextRegistrationKey, typeof(ICommandHandler<,>));
        
        return new CommandHandlerBuilder(builder, nextRegistrationKey);
    }
    
    class ScopingCmdHandler<TCmd, TResult>(ILifetimeScope scope, CommandHandlerRegistrationKey fromKey, string tag) : ICommandHandler<TCmd, TResult> where TCmd : ICommand<TResult>
    {
        public async Task<TResult> Handle(TCmd command, CancellationToken cancellationToken)
        {
            using var lifetimeScope = String.IsNullOrEmpty(tag) ? scope.BeginLifetimeScope() : scope.BeginLifetimeScope(tag);
            Console.WriteLine("Entering lifetime scope");
            var handler = lifetimeScope.ResolveKeyed<ICommandHandler<TCmd, TResult>>(fromKey);
            var result = await handler.Handle(command, cancellationToken);
            Console.WriteLine("Exiting lifetime scope");
            return result;
        }
    }
}


public sealed class EventHandlerRegistrationKey
{
}

public class DomainEventHandlerBuilder(ContainerBuilder builder, EventHandlerRegistrationKey registrationKey)
{
    public static DomainEventHandlerBuilder Create(ContainerBuilder builder, IEnumerable<Assembly> assemblies)
    {
        var rootRegistrationKey = new EventHandlerRegistrationKey();

        builder.RegisterAssemblyTypes(assemblies.ToArray())
            .Where(type => type.IsClosedTypeOf(typeof(IDomainEventHandler<>)))
            .As(type => type.GetInterfaces()
                .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IDomainEventHandler<>))
                .SelectMany(i => new[] { new KeyedService(rootRegistrationKey, type), new KeyedService(rootRegistrationKey, i) }));
        
        return new DomainEventHandlerBuilder(builder, rootRegistrationKey);
    }

    public EventHandlerRegistrationKey Key => registrationKey;
    
    public DomainEventHandlerBuilder WrapWith(Type decoratorType, Action<IRegistrationBuilder<object,OpenGenericDecoratorActivatorData,DynamicRegistrationStyle>>? configure = null)
    {
        var nextRegistrationKey = new EventHandlerRegistrationKey();

        var registration = builder.RegisterGenericDecorator(decoratorType, typeof(IDomainEventHandler<>), registrationKey, nextRegistrationKey);
        configure?.Invoke(registration);
        return new DomainEventHandlerBuilder(builder, nextRegistrationKey);
    }

    public DomainEventHandlerBuilder WithLifetimeScope(string tag)
    {
        var nextRegistrationKey = new EventHandlerRegistrationKey();

        builder.RegisterGeneric(typeof(ScopingEventHandler<>))
            .WithParameter(new NamedParameter("fromKey", registrationKey))
            .WithParameter(new NamedParameter("tag", tag))
            .Keyed(nextRegistrationKey, typeof(IDomainEventHandler<>));
        
        return new DomainEventHandlerBuilder(builder, nextRegistrationKey);
    }
    
    class ScopingEventHandler<TEvent>(ILifetimeScope scope, EventHandlerRegistrationKey fromKey, string tag) : IDomainEventHandler<TEvent> where TEvent : IDomainEvent
    {
        public async Task Handle(TEvent domainEvent, CancellationToken cancellationToken)
        {
            using var lifetimeScope = scope.BeginLifetimeScope(tag);
            Console.WriteLine("Entering lifetime scope");
            var handler = lifetimeScope.ResolveKeyed<IDomainEventHandler<TEvent>>(fromKey);
            await handler.Handle(domainEvent, cancellationToken);
            Console.WriteLine("Exiting lifetime scope");
        }
    }
}
public static class CommandHandlerRegistrationExtensions
{
    public static CommandHandlerBuilder EmitDomainEvents(this CommandHandlerBuilder builder)
    {
        return builder.WrapWith(typeof(DomainEventEmittingCommandHandlerDecorator<,>));
    }

    public static CommandHandlerBuilder RunInTransaction(this CommandHandlerBuilder builder)
    {
        return builder.WrapWith(typeof(TransactionalCommandHandlerDecorator<,>));
    }
    
    public static CommandHandlerBuilder Retry(this CommandHandlerBuilder builder)
    {
        return builder.WrapWith(typeof(RetryCommandHandlerDecorator<,>));
    }
    
    public static CommandHandlerBuilder Trace(this CommandHandlerBuilder builder)
    {
        return builder; // TODO
    }

    public static CommandHandlerBuilder DrainOutboxBlockingQueue(this CommandHandlerBuilder builder, CommandHandlerBuilder drainOutboxCommandRegistration)
    {
        builder.Advanced.RegisterType<Mediator>()
            .WithParameter(TypedParameter.From(drainOutboxCommandRegistration.Key))
            .Named<ICommandPipeline>("DrainOutboxBlockingQueuePipeline")
            .InstancePerLifetimeScope();

        return builder.WrapWith(typeof(CommandOutboxDrainingDecorator<,>), r => r
            .WithParameter(ResolvedParameter.ForNamed<ICommandPipeline>("DrainOutboxBlockingQueuePipeline")));
    }
}

