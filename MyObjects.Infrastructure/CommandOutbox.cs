using Microsoft.Extensions.Logging;
using MyObjects.Infrastructure.Commands;
using MyObjects.Model;

namespace MyObjects.Infrastructure;

class CommandOutbox(ISession session, ILogger<CommandOutbox> logger) : ICommandOutbox
{
    public static readonly CommandOutboxPipelineKey PipelineKey = new CommandOutboxPipelineKey();

    private readonly Queue<Reference<CommandOutboxMessage>> blockingQueue = new Queue<Reference<CommandOutboxMessage>>();

    public async Task Enqueue(ISerializableCommand command, CommandExecutionMode executionMode)
    {
        var message = new CommandOutboxMessage(command);
        await session.Save(message);
        if (executionMode == CommandExecutionMode.Blocking)
        {
            this.blockingQueue.Enqueue(message.GetReference());
        }
    }

    public async Task DrainBlockingQueue(ICommandPipeline drainOutboxPipeline)
    {
        while (this.blockingQueue.Count > 0)
        {
            var messageRef = this.blockingQueue.Dequeue();
            await this.ProcessCommandOutboxMessage(drainOutboxPipeline, messageRef);
        }
    }

    public async Task ProcessCommandOutboxMessage(ICommandPipeline pipeline, Reference<CommandOutboxMessage> messageRef)
    {
        try
        {
            await pipeline.Send(new ProcessCommandOutboxMessage(messageRef));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error during processing command outbox message");
            // It is ok to swallow the exception. The message will remain in the outbox 
        }
    }

}

public class CommandOutboxPipelineKey
{
}