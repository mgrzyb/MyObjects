using System;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Autofac;
using Autofac.Builder;
using Autofac.Core;
using Autofac.Features.OpenGenerics;
using NUnit.Framework;

namespace MyObjects.Tests;

class CommandHandlerPipelineBuilder(ContainerBuilder builder, int registrationKey)
{
    public static CommandHandlerPipelineBuilder Create(ContainerBuilder builder, Assembly assembly)
    {

        builder.RegisterAssemblyTypes(assembly)
            .Where(type => type.IsClosedTypeOf(typeof(ICommandHandler<,>)))
            .As(type => type.GetInterfaces()
                .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(ICommandHandler<,>))
                .Select(i => new KeyedService(1, i)));
        
        return new CommandHandlerPipelineBuilder(builder, 1);
    }

    public CommandHandlerPipelineBuilder WrapWith(Type decoratorType, Action< IRegistrationBuilder<object,OpenGenericDecoratorActivatorData,DynamicRegistrationStyle>>? configure = null)
    {
        var registration = builder.RegisterGenericDecorator(decoratorType, typeof(ICommandHandler<,>), registrationKey, registrationKey + 1);
        configure?.Invoke(registration);
        return new CommandHandlerPipelineBuilder(builder, registrationKey + 1);
    }

    public CommandHandlerPipelineBuilder WithLifetimeScope(string tag)
    {
        builder.RegisterGeneric(typeof(ScopingCmdHandler<,>))
            .WithParameter(new NamedParameter("fromKey", registrationKey))
            .WithParameter(new NamedParameter("tag", tag))
            .Keyed(registrationKey + 1, typeof(ICommandHandler<,>));
        return new CommandHandlerPipelineBuilder(builder, registrationKey + 1);
    }

    public void RegisterAs(string key)
    {
        builder.RegisterGenericDecorator(typeof(PassThroughHandler<,>), typeof(ICommandHandler<,>), registrationKey, key);
    }

    class PassThroughHandler<TCmd, TResult>(ICommandHandler<TCmd, TResult> inner) : ICommandHandler<TCmd, TResult> where TCmd : ICommand<TResult>
    {
        public Task<TResult> Handle(TCmd command, CancellationToken cancellationToken)
        {
            return inner.Handle(command, cancellationToken);
        }
    }
    
    class ScopingCmdHandler<TCmd, TResult>(ILifetimeScope scope, int fromKey, string tag) : ICommandHandler<TCmd, TResult> where TCmd : ICommand<TResult>
    {
        public async Task<TResult> Handle(TCmd command, CancellationToken cancellationToken)
        {
            using var lifetimeScope = scope.BeginLifetimeScope(tag);
            Console.WriteLine("Entering lifetime scope");
            var handler = lifetimeScope.ResolveKeyed<ICommandHandler<TCmd, TResult>>(fromKey);
            var result = await handler.Handle(command, cancellationToken);
            Console.WriteLine("Exiting lifetime scope");
            return result;
        }
    }
}

[TestFixture]
public class FooTests
{
    [Test]
    public async Task Test()
    {
        var builder = new ContainerBuilder();
        var a = CommandHandlerPipelineBuilder
            .Create(builder, typeof(FooCmd).Assembly)
            .WrapWith(typeof(LoggingCmdHandlerDecorator<,>), c => c.WithParameter(new NamedParameter("level", "INNER")));
        
        var b = a.WithLifetimeScope("CommandHandler");
            
        var c = b.WrapWith(typeof(LoggingCmdHandlerDecorator<,>), c => c.WithParameter(new NamedParameter("level", "OUTER")));
        c.RegisterAs("CommandHandler");
        
        builder.RegisterType<Mediator>()
            .WithParameter(new NamedParameter("pipelineName", "CommandHandler"))
            .AsImplementedInterfaces();
        
        var container = builder.Build();
        
        var mediator = container.Resolve<ICommandSender>();
        var result = await mediator.Send(new FooCmd("World"));
        
        Assert.That(result, Is.EqualTo("Hello, World!"));
    }
}

public class FooCmd(string name) : ICommand<string>
{
    public string Name { get; } = name;
    
    public class Handler : ICommandHandler<FooCmd, string>
    {
        public async Task<string> Handle(FooCmd command, CancellationToken cancellationToken)
        {
            Console.WriteLine($"Handler: Handling command: {command.GetType().Name}");
            return $"Hello, {command.Name}!";
        }
    }
}

class LoggingCmdHandlerDecorator<TCmd, TResult>(ICommandHandler<TCmd, TResult> inner, string level) : ICommandHandler<TCmd, TResult>
    where TCmd : ICommand<TResult>
{

    public async Task<TResult> Handle(TCmd command, CancellationToken cancellationToken)
    {
        Console.WriteLine($"{level}: Handling command: {command.GetType().Name}");
        var result = await inner.Handle(command, cancellationToken);
        Console.WriteLine($"{level}: Command handled: {command.GetType().Name}");
        return result;
    }
}

