using System;
using System.Reflection;
using System.Threading.Tasks;
using Autofac;
using Microsoft.Extensions.Logging;
using MyObjects.Infrastructure.Setup;

namespace MyObjects.Testing;

public abstract class IntegrationTestFixtureBase<TAdvancedSession> : ContainerBasedTestFixture
{
    private readonly ITestCodeRunner<TAdvancedSession> runner;
    private readonly Assembly[] assemblies;

    protected IntegrationTestFixtureBase(ITestCodeRunner<TAdvancedSession> runner, params Assembly[] assemblies)
        : base()
    {
        this.runner = runner;
        this.assemblies = assemblies;
    }

    protected override IContainer CreateContainer(ContainerBuilder builder)
    {
        builder.AddMyObjects(this.assemblies, (config, commandHandler, eventHandlers) =>
        {
            config.UseCommandPipeline(commandHandler
                .EmitDomainEvents()
                .RunInTransaction()
                .DrainOutboxBlockingQueue(commandHandler
                    .EmitDomainEvents()
                    .RunInTransaction()
                    .WithLifetimeScope()
                    .Retry())
                .WithLifetimeScope()
                .Retry());
            config.UseDomainEventBus(eventHandlers);
            config.UseCommandOutbox(commandHandler);
            
            this.ConfigureMyObjects(config);
        });
        
        builder.RegisterInstance(LoggerFactory.Create(logging =>
            {
                logging.AddConsole();
            }))
            .As<ILoggerFactory>();

        builder.RegisterGeneric(typeof(Logger<>))
            .As(typeof(ILogger<>))
            .SingleInstance();
        
        return builder.Build();
    }

    protected abstract void ConfigureMyObjects(MyObjectsRegistration config);

    protected Task When(Command command)
    {
        return this.Context.Resolve<IMediator>().Send(command);
    }

    protected Task<TResponse> When<TResponse>(Command<TResponse> command)
    {
        return this.Context.Resolve<IMediator>().Send(command);
    }

    protected Task Then(Func<IReadonlySession<TAdvancedSession>, Task> then)
    {
        return this.RunInLifetimeScope(scope => this.runner.Run(scope, async session =>
        {
            await then(session);
            return string.Empty;
        }));
    }
}