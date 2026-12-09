using System;
using Autofac;
using Autofac.Core;
using Autofac.Extensions.DependencyInjection.AzureFunctions;
using Azure.Storage.Queues;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Azure.Functions.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MyObjects.Demo.Functions;
using MyObjects.Demo.Functions.GraphQL;
using MyObjects.Demo.Functions.GraphQL.ProductCategories;
using MyObjects.Demo.Functions.Infrastructure;
using MyObjects.Demo.Functions.Model;
using MyObjects.Demo.Model.Products;
using MyObjects.Functions;
using MyObjects.Identity;
using MyObjects.Infrastructure;
using MyObjects.Infrastructure.Setup;
using MyObjects.NHibernate;
using MyObjects.NHibernate.Setup;
using MyObjects.Testing.NHibernate;

[assembly: FunctionsStartup(typeof(Startup))]

namespace MyObjects.Demo.Functions;

public class Startup : FunctionsStartup
{
    public override void Configure(IFunctionsHostBuilder builder)
    {
        builder.UseAutofacServiceProviderFactory(ConfigureContainer);
        
        builder.AddGraphQLFunction(apiRoute: "/graphql")
            .AddType<ProductCategoryProjectionType>()
            .AddQueryType<GraphQLQueryType>()
            .AddMutationType<GraphQLMutation>(descriptor => descriptor.Name("Mutation"))
            .AddProjections()
            .AddFiltering();
    }

    public override void ConfigureAppConfiguration(IFunctionsConfigurationBuilder builder)
    {
        // this is optional and will bind IConfiguration with appsettings.json in
        // the container, like it is usually done in regular dotnet console and
        // web applications.
        builder.UseAppSettings();
    }

    private IContainer ConfigureContainer(ContainerBuilder builder)
    {
        builder.AddMyObjects([typeof(Product).Assembly, typeof(UserIdentity).Assembly], (config, commandHandler, eventHandler) =>
            {
                config.UseCommandPipeline(commandHandler
                    .EmitDomainEvents()
                    .RunInTransaction()
                    .DrainOutboxBlockingQueue(commandHandler
                        .EmitDomainEvents()
                        .RunInTransaction())
                    .WithLifetimeScope("Command")
                    .Retry());
                config.UseCommandOutbox(commandHandler);
                config.UseNHibernate(new TestPersistenceStrategy());
            });
        
        builder.RegisterModule(new HttpFunctionsModule(typeof(Api.SalesOrderFunctions).Assembly));
        
        builder.Register(_ => new DataProtectionValueProtector(DataProtectionProvider.Create("MyObjects.Demo")))
            .As<IValueProtector>()
            .SingleInstance();

        builder.RegisterType<NumberSequence>().AsImplementedInterfaces().SingleInstance();

        builder.RegisterType<EmailSender>().AsImplementedInterfaces();
        
        builder.Register(StorageQueueFactory("DurableTaskQueue", "durable-tasks")).Named<QueueClient>("durable-tasks");
        builder.Register(StorageQueueFactory("DomainEventsQueue", "domain-events")).Named<QueueClient>("domain-events");

        builder.RegisterGeneric(typeof(StorageQueueAdapter<>))
            .WithParameter(ResolvedParameter.ForNamed<IDurableQueue>("domain-events"))
            .AsImplementedInterfaces();
        
        builder.RegisterType<AutoDomainEventMessageMapper<AggregateCreated<Product>>>().AsImplementedInterfaces();        
        return builder.Build();
    }

    private Func<IComponentContext, QueueClient> StorageQueueFactory(string connectionStringName, string queueName)
    {
        return context =>
        {
            var configuration = context.Resolve<IConfiguration>();
            var queueClient = new QueueClient(configuration.GetConnectionString(connectionStringName), queueName);
            queueClient.CreateIfNotExists();
            return queueClient;
        };
    }
}