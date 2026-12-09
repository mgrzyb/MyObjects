using System.Reflection;
using MyObjects.Infrastructure;
using MyObjects.Infrastructure.Setup;
using MyObjects.NHibernate;
using MyObjects.NHibernate.Setup;

namespace MyObjects.Testing.NHibernate;

public class NHibernateIntegrationTestFixture : IntegrationTestFixtureBase<global::NHibernate.ISession>
{
    private readonly Action<NHibernateConfigurationBuilder> config = builder => { };
    
    protected NHibernateIntegrationTestFixture(params Assembly[] assemblies) : base(new NHibernateTestCodeRunner(), assemblies)
    {
    }

    protected NHibernateIntegrationTestFixture(Action<NHibernateConfigurationBuilder> config, params Assembly[] assemblies) : base(new NHibernateTestCodeRunner(), assemblies)
    {
        this.config = config;
    }
    
    protected override void ConfigureMyObjects(MyObjectsRegistration config)
    {
        config.UseNHibernate(new TestPersistenceStrategy(), builder =>
        {
            builder.UseValueProtector(new TestValueProtector());
            this.config(builder);
        });
    }
}