using System.Linq;

namespace MyObjects;

public static class QueryableExtensions
{
    public static IQueryable<T> Paginate<T>(this IQueryable<T> queryable, int? skip, int? take)
    {
        if (skip.HasValue)
        {
            queryable = queryable.Skip(skip.Value);
        }
        if (take.HasValue)
        {
            queryable = queryable.Take(take.Value);
        }
        return queryable;
    }
}