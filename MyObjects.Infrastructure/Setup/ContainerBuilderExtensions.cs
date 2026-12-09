using System.Reflection;
using Autofac;
using Autofac.Extras.AggregateService;
using MyObjects.Model;

namespace MyObjects.Infrastructure.Setup;

public static class ContainerBuilderExtensions
{
    public static MyObjectsRegistration AddMyObjects(this ContainerBuilder builder, Assembly[] userAssemblies, Action<MyObjectsRegistration, CommandHandlerBuilder, DomainEventHandlerBuilder> configure = null)
    {
        Assembly[] assemblies = [typeof(Entity).Assembly, typeof(CommandOutboxMessage).Assembly, ..userAssemblies];
        
        builder.RegisterDecorator<EventEmittingSessionDecorator, ISession>();
        builder.RegisterGenericDecorator(typeof(EventEmittingSessionDecorator<>), typeof(ISession<>));

        // Apps and test fixtures may register their own TimeProvider; this default does not override it.
        builder.RegisterInstance(TimeProvider.System).As<TimeProvider>().SingleInstance().PreserveExistingDefaults();

        builder.RegisterAggregateService(typeof(CommandHandlerBase.IDependencies));
        builder.RegisterAggregateService(typeof(DomainEventHandler.IDependencies));

        var registration = new MyObjectsRegistration(builder, assemblies);
        
        var commandHandlerBuilder = CommandHandlerBuilder.Create(builder, assemblies);
        var domainEventHandlerBuilder = DomainEventHandlerBuilder.Create(builder, assemblies);
        
        configure?.Invoke(registration, commandHandlerBuilder, domainEventHandlerBuilder);
        
        return registration;
    }
    
    public static MyObjectsRegistration AddMyObjects(this ContainerBuilder builder, Assembly[] userAssemblies, Type[] entityTypes, Action<MyObjectsRegistration, CommandHandlerBuilder, DomainEventHandlerBuilder> configure = null)
    {
        var r = builder.AddMyObjects(userAssemblies, (registration, commandHandlers, eventHandlers) =>
        {
            foreach (var entityType in entityTypes)
            {
                registration.AddEntityType(entityType);
            }
            
            configure?.Invoke(registration, commandHandlers, eventHandlers);
        });

        return r;
    }
    
}