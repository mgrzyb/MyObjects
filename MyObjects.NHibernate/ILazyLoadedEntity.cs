using NHibernate;

namespace MyObjects.NHibernate;

public interface ILazyLoadedEntity
{
}

public static class LazyLoadedEntityExtensions
{
    public static async Task<T> Initialized<T>(this T entity) where T : ILazyLoadedEntity
    {
        await NHibernateUtil.InitializeAsync(entity);
        return entity;
    }
}