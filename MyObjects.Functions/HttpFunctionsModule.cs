using System.Reflection;
using Autofac;
using Autofac.Extras.AggregateService;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.DependencyInjection;
using Module = Autofac.Module;

namespace MyObjects.Functions;

public class HttpFunctionsModule : Module
{
    private readonly Assembly functionsAssembly;

    public HttpFunctionsModule(Assembly functionsAssembly)
    {
        this.functionsAssembly = functionsAssembly;
    }

    protected override void Load(ContainerBuilder builder)
    {
        builder.RegisterAggregateService<HttpFunctions.IDependencies>();
        builder.RegisterType<HttpBodySerializer>().AsImplementedInterfaces().SingleInstance();
        builder.RegisterType<ScopingFunctionActivator>().As<IFunctionActivator>().InstancePerDependency();
        
        builder
            .RegisterAssemblyTypes(this.functionsAssembly)
            .Where(t => typeof(IFunctions).IsAssignableFrom(t))
            .AsSelf() // Azure Functions core code resolves a function class by itself.
            .InstancePerMatchingLifetimeScope(ScopingFunctionActivator.Tag); // This will scope nested dependencies to each function execution
            

        builder.RegisterType<FunctionPipeline<HttpRequestData, IHttpFunctionResult>>().AsImplementedInterfaces();
        builder.RegisterDecorator<ConvertInvalidReferenceToNotFoundDecorator<HttpRequestData>, IFunctionPipeline<HttpRequestData, IHttpFunctionResult>>();
        builder.RegisterDecorator<ConvertConcurrencyViolationToConflictDecorator<HttpRequestData>, IFunctionPipeline<HttpRequestData, IHttpFunctionResult>>();
        builder.RegisterType<PrincipalArgumentResolver>().AsImplementedInterfaces();
    }
}

public class ScopingFunctionActivator : IFunctionActivator
{
    public static readonly string Tag = "Function";
    public object? CreateInstance(Type instanceType, FunctionContext context)
    {
        var lifetimeScope = context.InstanceServices.GetService<ILifetimeScope>().BeginLifetimeScope(Tag);
        if (lifetimeScope.IsRegistered(instanceType))
            return lifetimeScope.Resolve(instanceType);
        lifetimeScope.Dispose();
        
        return ActivatorUtilities.CreateInstance(context.InstanceServices, instanceType);
    }
}