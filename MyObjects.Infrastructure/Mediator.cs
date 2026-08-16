using Autofac;
using MyObjects.Infrastructure.Setup;

namespace MyObjects.Infrastructure
{
    public class Mediator(IComponentContext scope, CommandHandlerRegistrationKey commandHandlerKey) : IMediator
    {
        private readonly Dictionary<Type, object> typedHandlerCache = new Dictionary<Type, object>();
        
        public async Task<TResult> Send<TResult>(ICommand<TResult> cmd, CancellationToken cancellationToken)
        {
            var handlerType = typeof(ICommandHandler<,>).MakeGenericType(
                cmd.GetType(), 
                typeof(TResult));
        
            var handler = scope.ResolveKeyed(commandHandlerKey, handlerType);
            if (handler == null)
                throw new Exception($"Could not find handler for {cmd.GetType().Name}");
            
            this.typedHandlerCache.TryGetValue(cmd.GetType(), out var typedHandler);
            if (typedHandler == null)
            {
                typedHandler = Activator.CreateInstance(typeof(TypedHandler<,>).MakeGenericType(cmd.GetType(), typeof(TResult)));
                if (typedHandler == null)
                    throw new Exception($"Could not create typed handler for {cmd.GetType().Name}");
                this.typedHandlerCache[cmd.GetType()] = typedHandler;
            }

            return await ((ITypedHandler<TResult>)typedHandler).Handle(handler, cmd, cancellationToken);
        }

        interface ITypedHandler<TResult>
        {
            Task<TResult> Handle(object handler, ICommand<TResult> cmd, CancellationToken cancellationToken);
        }

        class TypedHandler<TCommand, TResponse>() : ITypedHandler<TResponse> where TCommand : ICommand<TResponse>
        {
            public Task<TResponse> Handle(object handler, ICommand<TResponse> command, CancellationToken cancellationToken)
            {
                var typedHandler = (ICommandHandler<TCommand, TResponse>) handler;
                return typedHandler.Handle((TCommand)command, cancellationToken);
            }
        }
    }
}