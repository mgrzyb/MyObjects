namespace MyObjects
{
    public static class EntityExtensions
    {
        public static Reference<T> GetReference<T>(this T entity) where T : IEntity
        {
            return new Reference<T>(entity);
        }

        public static VersionedReference<T> GetVersionedReference<T>(this T entity) where T : IEntity
        {
            return new VersionedReference<T>(entity);
        }
    }
}