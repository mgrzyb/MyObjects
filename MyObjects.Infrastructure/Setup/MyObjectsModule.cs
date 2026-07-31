using Autofac;

using Module = Autofac.Module;

namespace MyObjects
{
    public class Mediator(IComponentContext scope, string pipelineName) : IMediator
    {
        private readonly Dictionary<Type, object> typedHandlerCache = new Dictionary<Type, object>();
        
        public async Task<TResult> Send<TResult>(ICommand<TResult> cmd, CancellationToken cancellationToken)
        {
            var handlerType = typeof(ICommandHandler<,>).MakeGenericType(
                cmd.GetType(), 
                typeof(TResult));
        
            var handler = scope.ResolveKeyed(pipelineName, handlerType);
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
    
    public class MyObjectsModule : Module
    {
        protected override void Load(ContainerBuilder builder)
        {
            builder.Register(c =>
            {
                var componentCtx = c.Resolve<IComponentContext>();
                return new Mediator(componentCtx, "CommandHandler");
            }).AsImplementedInterfaces().InstancePerLifetimeScope();

            builder.RegisterDecorator<EventEmittingSessionDecorator, ISession>();
            builder.RegisterGenericDecorator(typeof(EventEmittingSessionDecorator<>), typeof(ISession<>));
        }
        
        class ServiceProviderAdapter(IComponentContext componentContext) : IServiceProvider
        {
            public object? GetService(Type serviceType)
            {
                if (componentContext.IsRegistered(serviceType))
                {
                    return componentContext.Resolve(serviceType);
                }

                return null;
            }
        }
    }
}