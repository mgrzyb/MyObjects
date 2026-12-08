using System.Threading.Tasks;

namespace MyObjects.CRUD;

public interface IAggregateRootDraft<T> where T : AggregateRoot
{
    Task<T> CreateEntity(ISession session);
}