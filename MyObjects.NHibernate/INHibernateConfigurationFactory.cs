using NHibernate.Tool.hbm2ddl;

namespace MyObjects.NHibernate;

public interface ISchemaToolsFactory
{
    SchemaUpdate CreateSchemaUpdate(string connectionString);
    SchemaValidator createSchemaUpdateValidator(string connectionString);
}