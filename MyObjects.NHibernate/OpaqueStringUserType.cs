using System.Data;
using System.Data.Common;
using System.Reflection;
using NHibernate;
using NHibernate.Engine;
using NHibernate.SqlTypes;

namespace MyObjects.NHibernate;

internal class OpaqueStringUserType<T>() : UserType<T>(GetSqlType()) where T : IOpaqueString<T>
{
    static SqlType GetSqlType()
    {
        if (T.MaxLength < int.MaxValue)
            return SqlTypeFactory.GetString(T.MaxLength);
        return new StringClobSqlType();
    }
    
    public override object NullSafeGet(DbDataReader rs, string[] names, ISessionImplementor session, object owner)
    {
        var s = NHibernateUtil.String.NullSafeGet(rs, names[0], session) as string;
        return T.TryCreateFromRawValue(s, out var result) ? result : null;
    }

    public override void NullSafeSet(DbCommand cmd, object value, int index, ISessionImplementor session)
    {
        if(value == null)
        {
            cmd.Parameters[index].Value = DBNull.Value;
        }
        else
        {
            var t = (T) value;
            cmd.Parameters[index].Value = t.AsRawValue();
        }        
    }

    public override object DeepCopy(object value)
    {
        if (value == null)
            return null;
        return T.TryCreateFromRawValue(((T)value).AsRawValue(), out var result) ? result : null;
    }

    public override bool IsMutable => false;
}
