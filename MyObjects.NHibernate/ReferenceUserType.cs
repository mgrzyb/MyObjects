using System.Data;
using System.Data.Common;
using NHibernate;
using NHibernate.Engine;
using NHibernate.SqlTypes;

namespace MyObjects.NHibernate;

public interface IReferenceUserType
{
    Type ReferencedEntityType { get; }
}

public class ReferenceUserType<T>() : UserType<Reference<T>>(SqlTypeFactory.GetSqlType(DbType.Int32, 0, 0)), IReferenceUserType where T : Entity
{
    public override bool IsMutable => false;
    public Type ReferencedEntityType => typeof(T);
    
    public override object NullSafeGet(DbDataReader rs, string[] names, ISessionImplementor session, object owner)
    {
        var s = NHibernateUtil.Int32.NullSafeGet(rs, names[0], session);
        if (s == null)
            return null;
        return new Reference<T>((int)s);
    }

    public override void NullSafeSet(DbCommand cmd, object value, int index, ISessionImplementor session)
    {
        if(value == null)
        {
            cmd.Parameters[index].Value = DBNull.Value;
        }
        else
        {
            var t = (IReference) value;
            cmd.Parameters[index].Value = t.Id;
        }        
    }

    public override object DeepCopy(object? value)
    {
        if (value == null)
            return null;
        var r = ((IReference)value);
        return new Reference<T>(r.Id);
    }
}