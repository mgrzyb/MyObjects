using System.Collections;
using NHibernate;
using NHibernate.SqlCommand;

namespace MyObjects.NHibernate;

internal class CompositeInterceptor(IEnumerable<IInterceptor> interceptors) : IInterceptor
{
    private readonly IInterceptor[] _interceptors = interceptors.ToArray();

    public bool OnLoad(object entity, object id, object[] state, string[] propertyNames, global::NHibernate.Type.IType[] types)
    {
        var result = false;
        foreach (var interceptor in this._interceptors)
            result |= interceptor.OnLoad(entity, id, state, propertyNames, types);
        return result;
    }

    public bool OnFlushDirty(object entity, object id, object[] currentState, object[] previousState, string[] propertyNames, global::NHibernate.Type.IType[] types)
    {
        var result = false;
        foreach (var interceptor in this._interceptors)
            result |= interceptor.OnFlushDirty(entity, id, currentState, previousState, propertyNames, types);
        return result;
    }

    public bool OnSave(object entity, object id, object[] state, string[] propertyNames, global::NHibernate.Type.IType[] types)
    {
        var result = false;
        foreach (var interceptor in this._interceptors)
            result |= interceptor.OnSave(entity, id, state, propertyNames, types);
        return result;
    }

    public void OnDelete(object entity, object id, object[] state, string[] propertyNames, global::NHibernate.Type.IType[] types)
    {
        foreach (var interceptor in this._interceptors)
            interceptor.OnDelete(entity, id, state, propertyNames, types);
    }

    public void OnCollectionRecreate(object collection, object key)
    {
        foreach (var interceptor in this._interceptors)
            interceptor.OnCollectionRecreate(collection, key);
    }

    public void OnCollectionRemove(object collection, object key)
    {
        foreach (var interceptor in this._interceptors)
            interceptor.OnCollectionRemove(collection, key);
    }

    public void OnCollectionUpdate(object collection, object key)
    {
        foreach (var interceptor in this._interceptors)
            interceptor.OnCollectionUpdate(collection, key);
    }

    public void PreFlush(ICollection entities)
    {
        foreach (var interceptor in this._interceptors)
            interceptor.PreFlush(entities);
    }

    public void PostFlush(ICollection entities)
    {
        foreach (var interceptor in this._interceptors)
            interceptor.PostFlush(entities);
    }

    public bool? IsTransient(object entity)
    {
        foreach (var interceptor in this._interceptors)
        {
            var result = interceptor.IsTransient(entity);
            if (result.HasValue)
                return result;
        }
        return null;
    }

    public int[] FindDirty(object entity, object id, object[] currentState, object[] previousState, string[] propertyNames, global::NHibernate.Type.IType[] types)
    {
        foreach (var interceptor in this._interceptors)
        {
            var result = interceptor.FindDirty(entity, id, currentState, previousState, propertyNames, types);
            if (result != null)
                return result;
        }
        return null;
    }

    public object Instantiate(string entityName, object id)
    {
        foreach (var interceptor in this._interceptors)
        {
            var result = interceptor.Instantiate(entityName, id);
            if (result != null)
                return result;
        }
        return null;
    }

    public string GetEntityName(object entity)
    {
        foreach (var interceptor in this._interceptors)
        {
            var result = interceptor.GetEntityName(entity);
            if (result != null)
                return result;
        }
        return null;
    }

    public object GetEntity(string entityName, object id)
    {
        foreach (var interceptor in this._interceptors)
        {
            var result = interceptor.GetEntity(entityName, id);
            if (result != null)
                return result;
        }
        return null;
    }

    public void AfterTransactionBegin(ITransaction tx)
    {
        foreach (var interceptor in this._interceptors)
            interceptor.AfterTransactionBegin(tx);
    }

    public void BeforeTransactionCompletion(ITransaction tx)
    {
        foreach (var interceptor in this._interceptors)
            interceptor.BeforeTransactionCompletion(tx);
    }

    public void AfterTransactionCompletion(ITransaction tx)
    {
        foreach (var interceptor in this._interceptors)
            interceptor.AfterTransactionCompletion(tx);
    }

    public SqlString OnPrepareStatement(SqlString sql)
    {
        var result = sql;
        foreach (var interceptor in this._interceptors)
            result = interceptor.OnPrepareStatement(result);
        return result;
    }

    public void SetSession(global::NHibernate.ISession session)
    {
        foreach (var interceptor in this._interceptors)
            interceptor.SetSession(session);
    }
    
    
}