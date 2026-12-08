using System.Threading;
using System.Threading.Tasks;

namespace MyObjects.CRUD;

public class Update<T> : Command<VersionedReference<T>> where T : AggregateRoot
{
    public VersionedReference<T> EntityRef { get; }
    public IAggregateRootPatch<T> Patch { get; init; }
    
    public Update(VersionedReference<T> entityRef, IAggregateRootPatch<T> patch)
    {
        this.EntityRef = entityRef;
        this.Patch = patch;
    }

    public class Handler(CommandHandlerBase.IDependencies dependencies) : CommandHandler<Update<T>, VersionedReference<T>>(dependencies)
    {
        public override async Task<VersionedReference<T>> Handle(Update<T> command, CancellationToken cancellationToken)
        {
            var entity = await this.Session.Resolve(command.EntityRef);
            await entity.Update(() => command.Patch.ApplyToEntity(entity, this.Session));
            return entity.GetVersionedReference();
        }
    }
}