using System.Data;
using NHibernate.Cfg;
using NHibernate.Dialect;
using NHibernate.Driver;
using NHibernate.Mapping.ByCode;

namespace MyObjects.NHibernate.Postgres;

public class PostgresPersistenceStrategy(string connectionString, SchemaAutoAction schemaAction, bool logToConsole = false) : IPersistenceStrategy
{
    public virtual void ApplyTo(ConventionModelMapper modelMapper)
    {
        modelMapper.BeforeMapProperty += (inspector, member, customizer) =>
        {
            var memberType = member.LocalMember.GetPropertyOrFieldType();

            if (memberType == typeof(DateTimeOffset) || memberType == typeof(DateTimeOffset?))
            {
                customizer.Type<PostgresDateTimeOffsetType>();
            }
        };        
    }

    public virtual void ApplyTo(Configuration cfg)
    {
        cfg.DataBaseIntegration(properties =>
        {
            properties.LogFormattedSql = true;
            properties.LogSqlInConsole = logToConsole;
            properties.Driver<NpgsqlDriver>();
            properties.Dialect<ModernPostgreSQLDialect>();
            properties.SchemaAction = schemaAction;
            properties.ConnectionString = WithUtcSessionTimeZone(connectionString);
        });
    }
    
    private static string WithUtcSessionTimeZone(string connectionString)
    {
        if (connectionString.Contains("Timezone", StringComparison.OrdinalIgnoreCase))
            return connectionString;

        return connectionString.TrimEnd(';') + ";Timezone=UTC";
    }
}

public class ModernPostgreSQLDialect : PostgreSQL83Dialect
{
    public ModernPostgreSQLDialect()
    {
        this.RegisterColumnType(DbType.Decimal, "numeric(19, 5)");
        this.RegisterColumnType(DbType.Decimal, 29, "numeric($p, $s)");
        
    }
}