using Autofac.Features.Indexed;
using MyObjects.Model;

namespace MyObjects.Infrastructure.Commands;

public class ProcessCommandOutboxMessage(Reference<CommandOutboxMessage> message) : Command
{
    public readonly Reference<CommandOutboxMessage> Message = message;
    
    public class Handler(CommandHandlerBase.IDependencies dependencies, IIndex<CommandOutboxPipelineKey, ICommandPipeline> commandPipelines)
        : CommandHandler<ProcessCommandOutboxMessage>(dependencies)
    {
        private readonly ICommandPipeline commandPipeline = commandPipelines[CommandOutbox.PipelineKey];

        public override async Task Handle(ProcessCommandOutboxMessage command, CancellationToken cancellationToken)
        {
            var message = await this.Session.Resolve(command.Message);
            await this.commandPipeline.Send(message.GetCommand(), cancellationToken);
            await this.Session.Delete(message);
        }
    }
}