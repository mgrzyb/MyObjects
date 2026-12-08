using NHibernate.Linq;

namespace MyObjects.NHibernate;

public static class QueryableExtensions
{
    public static async IAsyncEnumerable<K> SelectAsync<T, K>(this IQueryable<T> queryable, Func<T, Task<K>> projector)
    {
        foreach (var item in await queryable.ToListAsync())
        {
            yield return await projector(item);
        }
    }

}