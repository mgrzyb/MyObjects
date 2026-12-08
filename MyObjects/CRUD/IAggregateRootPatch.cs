using System.Threading.Tasks;

namespace MyObjects.CRUD;

public interface IAggregateRootPatch<in T> where T : AggregateRoot
{
    Task ApplyToEntity(T entity, ISession session);
}