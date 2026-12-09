using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;

namespace MyObjects;

public interface ILazyLoadedCollection<T> : ILazyLoadedEnumerable<T>
{
    Task Add(T item);
    Task Remove(T item);
    Task Clear();
    new Task<ICollection<T>> Initialized();
}

public class LazyLoadedCollection<T> : List<T>, ILazyLoadedCollection<T>
{
    public LazyLoadedCollection()
    {
    }

    public LazyLoadedCollection(int capacity) : base(capacity)
    {
    }

    public new Task Add(T item)
    {
        base.Add(item);
        return Task.CompletedTask;
    }

    public new Task Remove(T item)
    {
        base.Remove(item);
        return Task.CompletedTask;
    }

    public new Task Clear()
    {
        base.Clear();
        return Task.CompletedTask;
    }

    Task<ICollection<T>> ILazyLoadedCollection<T>.Initialized()
    {
        return Task.FromResult((ICollection<T>)this);
    }

    Task<IReadOnlyCollection<T>> ILazyLoadedEnumerable<T>.Initialized()
    {
        return Task.FromResult((IReadOnlyCollection<T>)this);
    }

    public async Task<K> Initialized<K>(Func<IReadOnlyCollection<T>, Task<K>> func)
    {
        return await func(this);
    }

    public async Task<K> Initialized<K>(Func<IReadOnlyCollection<T>, K> func)
    {
        return await Task.FromResult(func(this));
    }
    
    private IQueryable<T>? innerQueryable;
    private IQueryable<T> InnerQueryable => this.innerQueryable ??= new EnumerableQuery<T>(this);
    
    public Type ElementType => this.InnerQueryable.ElementType;
    public Expression Expression => this.InnerQueryable.Expression;
    public IQueryProvider Provider => this.InnerQueryable.Provider;
}