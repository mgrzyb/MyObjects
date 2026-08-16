

namespace MyObjects.Infrastructure;

class CommandOutboxDrainingDecorator<TRequest, TResult>(ICommandHandler<TRequest, TResult> innerHandler, CommandOutbox outbox, ICommandPipeline drainOutboxPipeline) : ICommandHandler<TRequest, TResult>
    where TRequest : ICommand<TResult>
{
    public async Task<TResult> Handle(TRequest command, CancellationToken cancellationToken)
    {
        var result = await innerHandler.Handle(command, cancellationToken);

        await outbox.DrainBlockingQueue(drainOutboxPipeline);

        return result;
    }
}