using System;
using System.Threading;
using System.Threading.Tasks;

namespace MyObjects
{
    public interface ICommandHandler<in TCommand, TResult>
        where TCommand : ICommand<TResult>
    {
        Task<TResult> Handle(TCommand command, CancellationToken cancellationToken);
    }

    public abstract class CommandHandlerBase
    {
        protected CommandHandlerBase(IDependencies dependencies)
        {
            Session = dependencies.Session;
            TimeProvider = dependencies.TimeProvider;
        }

        protected ISession Session { get; }

        protected TimeProvider TimeProvider { get; }

        public interface IDependencies
        {
            ISession Session { get; }
            TimeProvider TimeProvider { get; }
        }
    }

    public abstract class CommandHandler<TCommand> : CommandHandlerBase, ICommandHandler<TCommand, Unit>
        where TCommand : ICommand<Unit>
    {
        protected CommandHandler(IDependencies dependencies) : base(dependencies)
        {
        }

        async Task<Unit> ICommandHandler<TCommand, Unit>.Handle(TCommand command,
            CancellationToken cancellationToken)
        {
            await this.Handle(command, cancellationToken).ConfigureAwait(false);
            return Unit.Value;
        }

        public async Task Handle(TCommand command)
        {
            await this.Handle(command, CancellationToken.None).ConfigureAwait(false);;
        }

        public abstract Task Handle(TCommand command, CancellationToken cancellationToken);
    }

    public abstract class CommandHandler<TCommand, TResponse> : CommandHandlerBase, ICommandHandler<TCommand, TResponse>
        where TCommand : ICommand<TResponse>
    {
        protected CommandHandler(IDependencies dependencies) : base(dependencies)
        {
        }

        async Task<TResponse> ICommandHandler<TCommand, TResponse>.Handle(TCommand command,
            CancellationToken cancellationToken)
        {
            return await this.Handle(command, cancellationToken).ConfigureAwait(false);
        }

        public Task<TResponse> Handle(TCommand command)
        {
            return this.Handle(command, CancellationToken.None);
        }

        public abstract Task<TResponse> Handle(TCommand command, CancellationToken cancellationToken);
    }

    public abstract class CommandHandlerWithAdvancedSession<TAdvancedSession>
    {
        protected readonly ISession<TAdvancedSession> Session;
        protected readonly TimeProvider TimeProvider;

        protected CommandHandlerWithAdvancedSession(IDependencies dependencies)
        {
            this.Session = dependencies.Session;
            this.TimeProvider = dependencies.TimeProvider;
        }

        public interface IDependencies
        {
            ISession<TAdvancedSession> Session { get; }
            TimeProvider TimeProvider { get; }
        }
    }

    public abstract class CommandHandlerWithAdvancedSession<TAdvancedSession, TCommand> : CommandHandlerWithAdvancedSession<TAdvancedSession>,
        ICommandHandler<TCommand, Unit>
        where TCommand : ICommand<Unit>
    {
        protected CommandHandlerWithAdvancedSession(IDependencies dependencies) : base(dependencies)
        {
        }

        async Task<Unit> ICommandHandler<TCommand, Unit>.Handle(TCommand command,
            CancellationToken cancellationToken)
        {
            await this.Handle(command, cancellationToken).ConfigureAwait(false);
            return Unit.Value;
        }

        public Task Handle(TCommand command)
        {
            return this.Handle(command, CancellationToken.None);
        }

        public abstract Task Handle(TCommand command, CancellationToken cancellationToken);
    }

    public abstract class CommandHandlerWithAdvancedSession<TAdvancedSession, TResponse, TCommand> : CommandHandlerWithAdvancedSession<TAdvancedSession>, ICommandHandler<TCommand, TResponse>
        where TCommand : ICommand<TResponse>
    {
        protected CommandHandlerWithAdvancedSession(IDependencies dependencies) : base(dependencies)
        {
        }

        async Task<TResponse> ICommandHandler<TCommand, TResponse>.Handle(TCommand command,
            CancellationToken cancellationToken)
        {
            return await this.Handle(command, cancellationToken).ConfigureAwait(false);
        }

        public Task<TResponse> Handle(TCommand command)
        {
            return this.Handle(command, CancellationToken.None);
        }

        public abstract Task<TResponse> Handle(TCommand command, CancellationToken cancellationToken);
    }
}