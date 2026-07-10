using NHibernate;
using NHibernate.SqlCommand;

namespace MyObjects.NHibernate;

public class SqlStatementLoggingInterceptor(Action<string> logStatement) : EmptyInterceptor
{
    public override SqlString OnPrepareStatement(SqlString sql)
    {
        logStatement(sql.ToString());
        return base.OnPrepareStatement(sql);
    }
}