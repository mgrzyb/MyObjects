using System.Data.Common;
using NHibernate;
using NHibernate.Engine;
using NHibernate.SqlTypes;

namespace MyObjects.NHibernate;

internal class OpaqueIntUserType<T>() : UserType<T>(SqlTypeFactory.Int32) where T : IOpaqueInt<T>
{
    public override object NullSafeGet(DbDataReader rs, string[] names, ISessionImplementor session, object owner)
    {
        var s = NHibernateUtil.Int32.NullSafeGet(rs, names[0], session) as int?;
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