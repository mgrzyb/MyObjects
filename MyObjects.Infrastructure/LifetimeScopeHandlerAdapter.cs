using Autofac;


namespace MyObjects.Infrastructure;

public class LifetimeScopeCommandHandlerDecorator<TCommand, TResult>(ILifetimeScope context, object commandHandlerKey) : ICommandHandler<TCommand, TResult>
    where TCommand : ICommand<TResult>
{

    public async Task<TResult> Handle(TCommand request, CancellationToken cancellationToken)
    {
        await using var scope = context.BeginLifetimeScope();
        var commandHandler = scope.ResolveKeyed<ICommandHandler<TCommand, TResult>>(commandHandlerKey);
        return await commandHandler.Handle(request, cancellationToken);
    }
}