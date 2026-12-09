using System.Reflection;
using MyObjects.Infrastructure.Setup;
using MyObjects.NHibernate.Setup;

namespace MyObjects.Testing.NHibernate;

public class NHibernateDomainModelTestFixture : DomainModelTestFixture<global::NHibernate.ISession>
{
    protected NHibernateDomainModelTestFixture(params Assembly[] assemblies) : base(new NHibernateTestCodeRunner(), assemblies) 
    {
    }

    protected NHibernateDomainModelTestFixture(params Type[] entityTypes) : base(new NHibernateTestCodeRunner(), entityTypes) 
    {
    }

    protected override void ConfigureMyObjects(MyObjectsRegistration registration)
    {
        registration.UseNHibernate(new TestPersistenceStrategy(), builder => builder.UseValueProtector(new TestValueProtector()));
    }
}