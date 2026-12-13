using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NHibernate.Linq;

namespace MyObjects.NHibernate
{
    public interface ISession : ISession<global::NHibernate.ISession>
    {
    }
    
    public class NHibernateSession : ISession, IDisposable
    {
        private static readonly ConcurrentDictionary<Type, bool> MappedTypes = new();

        private readonly global::NHibernate.ISession session;

        public NHibernateSession(global::NHibernate.ISession session)
        {
            this.session = session;
        }

        /// <summary>
        /// Rejects types NHibernate does not map, such as "...Base" classes and interfaces. Querying one makes
        /// NHibernate search each mapped subclass's table, and those tables number their ids independently,
        /// so a lookup by id can return rows of the wrong type.
        /// </summary>
        private void EnsureMapped<T>()
        {
            var isMapped = MappedTypes.GetOrAdd(typeof(T),
                t => this.session.SessionFactory.GetClassMetadata(t) != null);
            if (!isMapped)
                throw new UnmappedEntityTypeException(typeof(T));
        }

        public async Task<Reference<T>> Save<T>(T entity) where T : AggregateRoot
        {
            await this.session.SaveAsync(entity);
            return entity.GetReference();
        }

        public Task Delete<T>(T entity) where T : AggregateRoot
        {
            return this.session.DeleteAsync(entity);
        }

        public async Task<T> Resolve<T>(Reference<T> entityRef) where T : IEntity
        {
            this.EnsureMapped<T>();
            if (entityRef == Reference<T>.Invalid)
                throw new InvalidReferenceException(entityRef);
                
            var entity = await this.session.GetAsync<T>(entityRef.Id);
            if (entity == null)
                throw new InvalidReferenceException(entityRef);
            return entity;
        }
        
        public async Task<T> Resolve<T>(VersionedReference<T> entityRef) where T : IEntity
        {
            var entity = await this.Resolve(entityRef.WithoutVersion);
            if (entity.Version != entityRef.Version)
                throw new ConcurrencyViolationException(entity);
            return entity;
        }

        public async Task<IReadOnlyList<T>> ResolveMany<T>(IEnumerable<Reference<T>> entityRefs) where T : IEntity
        {
            var result = await this.TryResolveMany(entityRefs);

            if (result.Count != entityRefs.Count())
                throw new InvalidReferenceException(entityRefs.First(r => result.Any(x => x.Id == r.Id) == false));
            
            return result;
        }
        
        public async Task<IReadOnlyList<T>> TryResolveMany<T>(IEnumerable<Reference<T>> entityRefs) where T : IEntity
        {
            // Checked before the empty shortcut, so a wrong type fails even when the list happens to be empty.
            this.EnsureMapped<T>();
            if (entityRefs.Any() == false)
                return [];
            
            var ids = entityRefs.Where(r => r != Reference<T>.Invalid).Select(r => r.Id).ToArray();
            var result = await this.session.Query<T>()
                .Where(e => ids.Contains(e.Id))
                .ToListAsync();
            
            // Make sure returned entities follow the order of references passed in as an argument
            return ids
                .Select((id, index) => (id, index))    
                .Join(result, idIndex => idIndex.id, entity => entity.Id, (idIndex, entity) => (idIndex.index, entity))
                .OrderBy(indexEntity => indexEntity.index)
                .Select(indexEntity => indexEntity.entity)
                .ToList();
        }

        public async Task<T?> TryResolve<T>(Reference<T> entityRef) where T : IEntity
        {
            this.EnsureMapped<T>();
            if (entityRef == Reference<T>.Invalid)
                return default(T);
            
            return await this.session.GetAsync<T>(entityRef.Id);
        }
        
        public async Task<T?> TryResolve<T>(VersionedReference<T> entityRef) where T : IEntity
        {
            var entity = await this.TryResolve(entityRef.WithoutVersion);
            if (entity?.Version != entityRef.Version)
                return default(T);
            return entity;
        }

        public IQueryable<T> Query<T>() where T : IEntity
        {
            this.EnsureMapped<T>();
            return this.session.Query<T>();
        }

        public void Clear()
        {
            this.session.Clear();
        }

        public global::NHibernate.ISession Advanced => this.session;

        public void Dispose()
        {
            this.session.Dispose();
        }
    }
}