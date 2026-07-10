using Autofac;
using MediatR;
using Module = Autofac.Module;

namespace MyObjects
{
    public class MyObjectsModule : Module
    {
        protected override void Load(ContainerBuilder builder)
        {
            builder.Register(c =>
            {
                var componentCtx = c.Resolve<IComponentContext>();
                return new Mediator(new ServiceProviderAdapter(componentCtx));
            }).AsImplementedInterfaces().InstancePerLifetimeScope();

            builder.RegisterDecorator<EventEmittingSessionDecorator, ISession>();
            builder.RegisterGenericDecorator(typeof(EventEmittingSessionDecorator<>), typeof(ISession<>));
        }
        
        class ServiceProviderAdapter(IComponentContext componentContext) : IServiceProvider
        {
            public object? GetService(Type serviceType)
            {
                if (componentContext.IsRegistered(serviceType))
                {
                    return componentContext.Resolve(serviceType);
                }

                return null;
            }
        }
    }
}