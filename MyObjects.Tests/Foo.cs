using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Autofac;
using Autofac.Builder;
using Autofac.Core;
using Autofac.Features.OpenGenerics;
using MyObjects.Infrastructure;
using MyObjects.Infrastructure.Setup;
using NUnit.Framework;

namespace MyObjects.Tests;

[TestFixture]
public class FooTests
{
    [Test]
    public async Task Test()
    {
        var builder = new ContainerBuilder();
        var a = CommandHandlerBuilder
            .Create(builder, [typeof(FooCmd).Assembly])
            .WrapWith(typeof(LoggingCmdHandlerDecorator<,>), c => c.WithParameter(new NamedParameter("level", "INNER")));
        
        var b = a.WithLifetimeScope("CommandHandler");
            
        var c = b.WrapWith(typeof(LoggingCmdHandlerDecorator<,>), c => c.WithParameter(new NamedParameter("level", "OUTER")));
        
        builder.RegisterType<Mediator>()
            .WithParameter(TypedParameter.From(c.Key))
            .AsImplementedInterfaces();
        
        var container = builder.Build();
        
        var mediator = container.Resolve<ICommandPipeline>();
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

