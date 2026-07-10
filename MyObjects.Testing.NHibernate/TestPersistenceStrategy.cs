using System.Data.Common;
using Microsoft.Data.Sqlite;
using MyObjects.NHibernate;
using NHibernate.Cfg;
using NHibernate.Dialect;
using NHibernate.Dialect.Schema;
using NHibernate.Driver;
using NHibernate.Engine;
using NHibernate.Mapping.ByCode;

namespace MyObjects.Testing.NHibernate
{
    public class SQLitePersistenceStrategy
    {
        private readonly SchemaAutoAction schemaAction;
        private readonly string dataSource;

        public SQLitePersistenceStrategy(string dataSource, SchemaAutoAction schemaAction)
        {
            this.dataSource = dataSource;
            this.schemaAction = schemaAction;
        }
        
        public void ApplyTo(ConventionModelMapper modelMapper)
        {
            modelMapper.BeforeMapClass += (inspector, type, customizer) =>
            {
                customizer.DynamicUpdate(true);
            };
            
            modelMapper.BeforeMapProperty += (inspector, member, customizer) =>
            {
                var memberType = member.LocalMember.GetPropertyOrFieldType();

                if (memberType == typeof(DateTimeOffset) || memberType == typeof(DateTimeOffset?))
                {
                    customizer.Type<SqliteDateTimeOffsetType>();
                }
            };
        }
        
        public void ApplyTo(Configuration cfg)
        {
            global::NHibernate.Cfg.Environment.UseReflectionOptimizer = false;

            var sqliteConnectionString = new SqliteConnectionStringBuilder()
            {
                DataSource = this.dataSource,
                Mode = SqliteOpenMode.ReadWriteCreate,
                Cache = SqliteCacheMode.Shared,
            };

            cfg.DataBaseIntegration(properties =>
            {
                properties.LogFormattedSql = true;
                properties.LogSqlInConsole = true;
                properties.Driver<MicrosoftSQLiteDriver>();
                properties.Dialect<BetterSQLiteDialect>();
                properties.SchemaAction = this.schemaAction;
                properties.ConnectionString = sqliteConnectionString.ToString();
            });
        }
    }

    public class TestPersistenceStrategy : SQLitePersistenceStrategy, IPersistenceStrategy
    {
        public TestPersistenceStrategy()
            : base($"UT_{Guid.NewGuid():N}.sqlite", SchemaAutoAction.Recreate)
        {
        }   
    }
    
    public class DevPersistenceStrategy : SQLitePersistenceStrategy, IPersistenceStrategy
    {
        public DevPersistenceStrategy(string dataSource)
            : base(dataSource, File.Exists(dataSource) ? SchemaAutoAction.Update : SchemaAutoAction.Create)
        {
        }   
    }

}

public class MicrosoftSQLiteDriver : ReflectionBasedDriver
{
    public MicrosoftSQLiteDriver() : base(
        "Microsoft.Data.Sqlite",
        "Microsoft.Data.Sqlite",
        "Microsoft.Data.Sqlite.SqliteConnection",
        "Microsoft.Data.Sqlite.SqliteCommand")
    {
    }
    
    public override IResultSetsCommand GetResultSetsCommand(ISessionImplementor session) {
        return new BasicResultSetsCommand(session);
    }

    public override bool UseNamedPrefixInSql => true;

    public override bool UseNamedPrefixInParameter => true;

    public override string NamedPrefix => "@";

    public override bool SupportsMultipleOpenReaders => false;

    public override bool SupportsMultipleQueries => true;

    public override bool SupportsNullEnlistment => false;

    public override bool HasDelayedDistributedTransactionCompletion => true;
}

public class BetterSQLiteDialect : SQLiteDialect {

    public override IDataBaseSchema GetDataBaseSchema(DbConnection connection) {
        var schema = new SqliteDataBaseMetaData(connection, this);
        return schema;
    }
}

public class SqliteDataBaseMetaData(
    DbConnection connection,
    Dialect dialect
) : SQLiteDataBaseMetaData(connection, dialect) {

    public SqliteDataBaseMetaData(
        DbConnection connection
    ) : this(connection, new BetterSQLiteDialect()) { }

    public override bool IncludeDataTypesInReservedWords => false;

}