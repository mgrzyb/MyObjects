using System.Threading.Tasks;

namespace MyObjects;

public interface ICommandOutbox
{
    Task Enqueue(ISerializableCommand command, CommandExecutionMode executionMode = CommandExecutionMode.Background);
}

public enum CommandExecutionMode
{
    Background,
    Blocking
}