using System.Threading;
using System.Threading.Tasks;

namespace MyObjects.CRUD;

public class Create<T> : Command<Reference<T>> where T : AggregateRoot
{
    public IAggregateRootDraft<T> Draft { get; }

    public Create(IAggregateRootDraft<T> draft)
    {
        this.Draft = draft;
    }

    public class Handler(CommandHandlerBase.IDependencies dependencies) : CommandHandler<Create<T>, Reference<T>>(dependencies)
    {
        public override async Task<Reference<T>> Handle(Create<T> command, CancellationToken cancellationToken)
        {
            var entity = await command.Draft.CreateEntity(this.Session);
            return await this.Session.Save(entity);
        }
    }
}