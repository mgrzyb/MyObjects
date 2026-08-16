using System;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Autofac;
using MyObjects.Infrastructure;
using MyObjects.Infrastructure.Setup;
using NUnit.Framework;

namespace MyObjects.Tests;

[TestFixture]
public class SerializableCommandTests
{
    [Test]
    public void Test()
    {
        var serialized = new FooFoo().Serialize();
        
        var builder = new ContainerBuilder();
        var commandHandler = CommandHandlerBuilder.Create(builder, [typeof(FooFoo).Assembly]);
        builder.RegisterType<Mediator>()
            .WithParameter(TypedParameter.From(commandHandler.Key))
            .AsImplementedInterfaces();
        var container = builder.Build();
        
        var cmd = typeof(FooFoo).InvokeMember(nameof(ISerializableCommand.Deserialize), BindingFlags.InvokeMethod | BindingFlags.Public | BindingFlags.FlattenHierarchy | BindingFlags.Static, null, null, new object[] { serialized });
        
        container.Resolve<ICommandPipeline>().Send((ICommand<Unit>)cmd);
    }
}

public class SerializableCommand : ISerializableCommand
{
    public static ICommand<Unit> Deserialize(string s)
    {
        var wrapper = JsonSerializer.Deserialize<SerializationWrapper>(s);
        var commandType = Type.GetType(wrapper.TypeName);
        return (ICommand<Unit>)JsonSerializer.Deserialize(wrapper.Data, commandType);
    }
    
    public virtual string Serialize()
    {
        return JsonSerializer.Serialize(new SerializationWrapper
        {
            TypeName = this.GetType().FullName,
            Data = JsonSerializer.Serialize(this)
        });
    }

    public class SerializationWrapper
    {
        public string TypeName { get; set; }
        public string Data { get; set; }
    }
}

class FooFoo : SerializableCommand
{
    /*public static ICommand<Unit> Deserialize(string s)
    {
        return JsonSerializer.Deserialize<FooFoo>(s);
    }

    public override string Serialize()
    {
        return JsonSerializer.Serialize(this);
    }*/
    
    public class Handler : ICommandHandler<FooFoo, Unit>
    {
        public Task<Unit> Handle(FooFoo command, CancellationToken cancellationToken)
        {
            Console.WriteLine("Handling FooFoo command");
            return Task.FromResult(Unit.Value);
        }
    }
}

