using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace MyObjects;

public interface ILazyLoadedEnumerable<T> : IEnumerable<T>, IQueryable<T>   // HACK: Need IEnumerable<T> for NHibernate Mapper to detect collection element type 
{
    Task<IEnumerable<T>> Initialized();
    Task<K> Initialized<K>(Func<IEnumerable<T>, K> func);
    Task<K> Initialized<K>(Func<IEnumerable<T>, Task<K>> func);
}