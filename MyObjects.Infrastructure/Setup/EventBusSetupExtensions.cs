using Autofac;

namespace MyObjects.Infrastructure.Setup;

public static class EventBusSetupExtensions
{
    public static MyObjectsRegistration UseDomainEventBus(this MyObjectsRegistration registration)
    {
        registration.Builder.RegisterType<DomainEventBus>().AsImplementedInterfaces().InstancePerLifetimeScope();
        return registration;
    }
}