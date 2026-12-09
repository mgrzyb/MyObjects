using Autofac;
using MyObjects.Infrastructure.Setup;

namespace MyObjects.Infrastructure
{
    public class Mediator(IComponentContext scope, CommandHandlerRegistrationKey commandHandlerKey) : IMediator
    {
        // Primary constructor parameters cannot be accessed through another instance (m.x), hence explicit fields.
        private readonly IComponentContext scope = scope;
        private readonly CommandHandlerRegistrationKey commandHandlerKey = commandHandlerKey;

        /// <summary>Dispatches on the command's runtime type to the handler registered under the pipeline's key.</summary>
        public Task<TResult> Send<TResult>(ICommand<TResult> cmd, CancellationToken cancellationToken)
        {
            return Dispatch<TResult>.Instance.For(cmd.GetType())(this, cmd, cancellationToken);
        }

        // One cache per TResult; only the command type is resolved at runtime.
        private static class Dispatch<TResult>
        {
            public static readonly RuntimeTypeDispatch<Func<Mediator, ICommand<TResult>, CancellationToken, Task<TResult>>> Instance =
                RuntimeTypeDispatch<Func<Mediator, ICommand<TResult>, CancellationToken, Task<TResult>>>
                    .ForPrivateStaticMethod<Mediator>(nameof(SendTyped), commandType => [commandType, typeof(TResult)]);
        }

        // async so that resolution failures (e.g. no handler registered) surface through the returned task, as before.
        private static async Task<TResult> SendTyped<TCommand, TResult>(Mediator mediator, ICommand<TResult> cmd, CancellationToken cancellationToken)
            where TCommand : ICommand<TResult>
        {
            var handler = mediator.scope.ResolveKeyed<ICommandHandler<TCommand, TResult>>(mediator.commandHandlerKey);
            return await handler.Handle((TCommand)cmd, cancellationToken);
        }
    }
}
