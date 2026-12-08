using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace MyObjects;

public interface ILazyLoadedEnumerable<T> : IQueryable<T> 
{
    Task<IReadOnlyCollection<T>> Initialized();
    Task<K> Initialized<K>(Func<IReadOnlyCollection<T>, K> func);
    Task<K> Initialized<K>(Func<IReadOnlyCollection<T>, Task<K>> func);
}