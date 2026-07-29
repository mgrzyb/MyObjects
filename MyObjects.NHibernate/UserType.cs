using System;
using System.Data.Common;
using NHibernate.Engine;
using NHibernate.SqlTypes;
using NHibernate.UserTypes;

namespace MyObjects.NHibernate
{
    public abstract class UserType<T>(SqlType sqlType) : IUserType
    {
        public Type ReturnedType => typeof(T);

        public SqlType[] SqlTypes { get; } = [sqlType];

        public new bool Equals(object? x, object? y)
        {
            return object.Equals(x, y);
        }

        public int GetHashCode(object x)
        {
            return  x?.GetHashCode() ?? 0;
        }

        public abstract object NullSafeGet(DbDataReader rs, string[] names, ISessionImplementor session, object owner);
        public abstract void NullSafeSet(DbCommand cmd, object value, int index, ISessionImplementor session);
        public abstract object DeepCopy(object value);
        public abstract bool IsMutable { get; }
        
        public object Replace(object original, object target, object owner)
        {
            throw new NotImplementedException();
        }

        public object Assemble(object cached, object owner)
        {
            throw new NotImplementedException();
        }

        public object Disassemble(object value)
        {
            throw new NotImplementedException();
        }
    }
}