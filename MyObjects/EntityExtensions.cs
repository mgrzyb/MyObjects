using System.Collections.Generic;
using System.Linq;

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
        
        public static IEnumerable<Reference<T>> GetReferences<T>(this IEnumerable<T> entities) where T : IEntity
        {
            return entities.Select(entity => entity.GetReference());
        }
    }
}