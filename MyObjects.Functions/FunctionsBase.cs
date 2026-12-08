using Autofac;
using MediatR;
using MyObjects.Infrastructure;
using Newtonsoft.Json;

namespace MyObjects.Functions;

public interface IFunctions
{
}

public class FunctionsBase<TContext, TResult> : IFunctions
{
    protected readonly IMediator Mediator;
    protected readonly IReadonlySession Session;
    protected readonly IFunctionPipeline<TContext, TResult> Pipeline;
    protected readonly IEnumerable<IFunctionArgumentResolver<TContext>> ArgumentResolvers;
    protected readonly ILifetimeScope LifetimeScope;
    
    public FunctionsBase(IDependencies dependencies)
    {
        this.Pipeline = dependencies.Pipeline;
        this.Mediator = dependencies.Mediator;
        this.Session = dependencies.Session;
        this.ArgumentResolvers = dependencies.ArgumentResolvers;
        this.LifetimeScope = dependencies.LifetimeScope;
    }

    public interface IDependencies
    {
        IMediator Mediator { get; }
        IReadonlySession Session { get; }
        IFunctionPipeline<TContext, TResult> Pipeline { get; }
        IEnumerable<IFunctionArgumentResolver<TContext>> ArgumentResolvers { get; }
        ILifetimeScope LifetimeScope { get; set; }
    }
    
    protected async Task<R> Execute<R>(Command<R> command)
    {
        var result = await this.Mediator.Send(command);
        this.Session.Clear();
        return result;
    }

    protected async Task<T> ResolveParameterValue<T>(TContext context, string name)
    {
        foreach (var resolver in this.ArgumentResolvers)
        {
            var value = await resolver.TryResolve<T>(name, context);
            if (!Equals(value, default(T)))
            {
                return value;
            }
        }
        return default;
    }
}