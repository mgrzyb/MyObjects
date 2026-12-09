using System.Data;
using System.Data.Common;
using NHibernate;
using NHibernate.Engine;
using NHibernate.SqlTypes;

namespace MyObjects.NHibernate;

internal interface IProtectedValueUserType
{
    IValueProtector Protector { set; }
}

internal class ProtectedOpaqueStringUserType<T>() : UserType<T>(GetSqlType()), IProtectedValueUserType
    where T : IProtectedOpaqueString<T>
{
    private IValueProtector? protector;

    public IValueProtector Protector
    {
        set => this.protector = value;
    }

    private IValueProtector RequiredProtector => this.protector ?? throw new InvalidOperationException(
        $"No {nameof(IValueProtector)} configured for protected type {typeof(T).FullName}. " +
        $"Register an {nameof(IValueProtector)} or call {nameof(NHibernateConfigurationBuilder)}.{nameof(NHibernateConfigurationBuilder.UseValueProtector)}.");

    static SqlType GetSqlType()
    {
        if (T.MaxLength < int.MaxValue)
            return SqlTypeFactory.GetString(T.MaxLength);
        return new StringClobSqlType();
    }

    public override object NullSafeGet(DbDataReader rs, string[] names, ISessionImplementor session, object owner)
    {
        var s = NHibernateUtil.String.NullSafeGet(rs, names[0], session) as string;
        if (s == null)
            return null;

        var plaintext = this.RequiredProtector.Unprotect(s);
        return T.TryCreateFromRawValue(plaintext, out var result) ? result : null;
    }

    public override void NullSafeSet(DbCommand cmd, object value, int index, ISessionImplementor session)
    {
        if (value == null)
        {
            cmd.Parameters[index].Value = DBNull.Value;
        }
        else
        {
            var t = (T)value;
            cmd.Parameters[index].Value = this.RequiredProtector.Protect(t.AsRawValue());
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
