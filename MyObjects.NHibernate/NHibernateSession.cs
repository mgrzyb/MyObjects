using NHibernate.Linq;

namespace MyObjects.NHibernate
{
    public interface ISession : ISession<global::NHibernate.ISession>
    {
    }
    
    public class NHibernateSession : ISession, IDisposable
    {
        private readonly global::NHibernate.ISession session;

        public NHibernateSession(global::NHibernate.ISession session)
        {
            this.session = session;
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
            if (entityRef == Reference<T>.Invalid)
                throw new InvalidReferenceException(entityRef);
                
            var entity = await this.session.GetAsync<T>(entityRef);
            if (entity == null)
                throw new InvalidReferenceException(entityRef);
            return entity;
        }
        
        public async Task<T> Resolve<T>(VersionedReference<T> entityRef) where T : IEntity
        {
            var entity = await this.Resolve(entityRef.WithoutVersion);
            if (entity.Version != entityRef.Version)
                throw new EntityVersionMismatchException(entity);
            return entity;
        }

        public async Task<IReadOnlyList<T>> ResolveMany<T>(IEnumerable<Reference<T>> entityRefs) where T : IEntity
        {
            var result = await this.TryResolveMany(entityRefs);

            if (result.Count != entityRefs.Count())
                throw new InvalidReferenceException(entityRefs.First(r => !result.Any(x => x.Id.Equals(r))));
            
            return result;
        }
        
        public async Task<IReadOnlyList<T>> TryResolveMany<T>(IEnumerable<Reference<T>> entityRefs) where T : IEntity
        {
            var refs = entityRefs.Select(IReference (r) => r).ToList();
            var result = await this.session.Query<T>()
                .Where(e => refs.Contains(e.Id))
                .ToListAsync();
            
            // Make sure returned entities follow the order of references passed in as an argument
            return refs
                .Select((id, index) => (id, index))    
                .Join(result, idIndex => idIndex.id, entity => entity.Id, (idIndex, entity) => (idIndex.index, entity))
                .OrderBy(indexEntity => indexEntity.index)
                .Select(indexEntity => indexEntity.entity)
                .ToList();
        }

        public async Task<T?> TryResolve<T>(Reference<T> entityRef) where T : IEntity
        {
            return await this.session.GetAsync<T>(entityRef);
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