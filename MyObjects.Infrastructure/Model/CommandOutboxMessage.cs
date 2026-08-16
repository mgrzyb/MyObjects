using System;
using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace MyObjects.Model;

public class CommandOutboxMessage : AggregateRoot
{

    [MaxLength(Int32.MaxValue)]
    protected virtual string SerializedCommand { get; set; }

    protected virtual string CommandTypeAssemblyQualifiedName { get; set; }
    
    private Type? commandType;

    public virtual Type GetCommandType()
    {
        if (this.commandType is null)
        {
            var handlerType = Type.GetType(this.CommandTypeAssemblyQualifiedName);
            this.commandType = handlerType;
        }

        return this.commandType;
    }

    protected CommandOutboxMessage()
    {
    }

    public CommandOutboxMessage(ISerializableCommand command)
    {
        this.commandType = this.commandType;
        this.CommandTypeAssemblyQualifiedName = command.GetType().AssemblyQualifiedName;
        this.SerializedCommand = command.Serialize();
    }

    public virtual ICommand<Unit> GetCommand()
    {
        var bindingFlags = BindingFlags.Static | BindingFlags.Public | BindingFlags.FlattenHierarchy | BindingFlags.InvokeMethod;
        return (ICommand<Unit>) this.GetCommandType().InvokeMember(
            nameof(ISerializableCommand.Deserialize), 
            bindingFlags, null, null, 
            [this.SerializedCommand]);
    }
}