using System.Collections;
using NHibernate.Collection;
using NHibernate.Collection.Generic;
using NHibernate.Engine;
using NHibernate.Persister.Collection;
using NHibernate.UserTypes;
using NHibernate.Util;

namespace MyObjects.NHibernate;

public class PersistentAsyncLazyBagType<T> : IUserCollectionType
{
    public IPersistentCollection Instantiate(
        ISessionImplementor session,
        ICollectionPersister persister)
    {
        return new PersistentLazyLoadedBag<T>(session);
    }

    public object Instantiate(int anticipatedSize)
    {
        return anticipatedSize > 0
            ? (object)new LazyLoadedCollection<T>(anticipatedSize + 1)
            : new LazyLoadedCollection<T>();
    }

    public IPersistentCollection Wrap(ISessionImplementor session, object collection)
    {
        return new PersistentLazyLoadedBag<T>(session, (IEnumerable<T>)collection);
    }

    public IEnumerable GetElements(object collection)
    {
        return (IEnumerable)collection;
    }

    public bool Contains(object collection, object entity)
    {
        return ((ICollection<T>)collection).Contains((T)entity);
    }

    public object IndexOf(object collection, object entity)
    {
        return ((IList<T>)collection).IndexOf((T)entity);
    }

    public object ReplaceElements(object original, object target, ICollectionPersister persister, object owner,
        IDictionary copyCache, ISessionImplementor session)
    {
        var targetPc = target as PersistentLazyLoadedBag<T>;
        var originalPc = original as PersistentLazyLoadedBag<T>;
        var original1 = (IEnumerable)original;
        bool flag = this.ShouldTargetsDirtyFlagBeCleared(targetPc, originalPc, original1);
        (target as ICollection<T>).Clear();
        foreach (var original2 in original1)
            (target as ICollection<T>).Add((T)persister.ElementType.Replace(original2, (object)null, session, owner,
                copyCache));
        if (flag)
            targetPc.ClearDirty();
        return target;
    }

    private bool ShouldTargetsDirtyFlagBeCleared(
        IPersistentCollection targetPc,
        IPersistentCollection originalPc,
        IEnumerable original)
    {
        if (targetPc == null)
            return false;
        if (originalPc == null)
        {
            if (!targetPc.IsDirty && this.AreCollectionElementsEqual(original, (IEnumerable)targetPc))
                return true;
        }
        else if (!originalPc.IsDirty)
            return true;

        return false;
    }

    private bool AreCollectionElementsEqual(IEnumerable original, IEnumerable target)
    {
        return CollectionHelper.BagEquals<T>((IEnumerable<T>)original, (IEnumerable<T>)target);
    }
}

class PersistentLazyLoadedBag<T> : PersistentGenericBag<T>, ILazyLoadedCollection<T>
{
    public PersistentLazyLoadedBag()
    {
    }

    public PersistentLazyLoadedBag(ISessionImplementor session) : base(session)
    {
    }

    public PersistentLazyLoadedBag(ISessionImplementor session, IEnumerable<T> coll) : base(session, coll)
    {
    }

    public new async Task Add(T item)
    {
        if (!base.IsOperationQueueEnabled)
            await this.InitializeAsync(true, CancellationToken.None);
        base.Add(item);
    }

    public new async Task Remove(T item)
    {
        if (!this.WasInitialized && base.IsInverseCollection)
        {
            await ((global::NHibernate.ISession)base.Session).DeleteAsync(item);
        }
        else
        {
            await this.InitializeAsync(true, CancellationToken.None);
            base.Remove(item);
            if (base.InverseCollectionNoOrphanDelete)
                await ((global::NHibernate.ISession)base.Session).DeleteAsync(item);
        }
    }

    public new async Task Clear()
    {
        if (!this.ClearQueueEnabled)
        {
            await this.InitializeAsync(true, CancellationToken.None);
        }

        base.Clear();
    }

    async Task<IReadOnlyCollection<T>> ILazyLoadedEnumerable<T>.Initialized()
    {
        await this.InitializeAsync(false, CancellationToken.None);
        return this;
    }

    public async Task<ICollection<T>> Initialized()
    {
        await this.InitializeAsync(false, CancellationToken.None);
        return this;
    }

    public async Task<K> Initialized<K>(Func<IReadOnlyCollection<T>, Task<K>> func)
    {
        await this.InitializeAsync(false, CancellationToken.None);
        return await func(this);
    }
    
    public async Task<K> Initialized<K>(Func<IReadOnlyCollection<T>, K> func)
    {
        await this.InitializeAsync(false, CancellationToken.None);
        return func(this);
    }
}