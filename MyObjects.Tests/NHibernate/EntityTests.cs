// ReSharper disable ArrangeThisQualifier
using System.Threading.Tasks;
using MyObjects.NHibernate;
using MyObjects.Testing.NHibernate;
using NHibernate.Proxy;
using NUnit.Framework;

namespace MyObjects.Tests
{
    public class EntityTests : NHibernateDomainModelTestFixture
    {
        public EntityTests() : base(typeof(A))
        {
        }

        [Test]
        public async Task Given_proxied_and_unproxied_entities_Equals_should_work_as_expected()
        {
            var aRef = await Given(session => session.Save(new A()));
            
            await Then(async session =>
            {
                var p = session.Advanced.Load<A>(aRef);
                var a = (A) session.Advanced.GetSessionImplementation().PersistenceContext.Unproxy(await session.Resolve(aRef));
                
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(p.IsProxy());
                    Assert.That(!a.IsProxy());

                    Assert.That(a.Equals(p));
                    Assert.That(a, Is.EqualTo(p));
                    Assert.That(p.Equals(a));
                    Assert.That(p, Is.EqualTo(a));
                }

                var b = new A();
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(!a.Equals(b));
                    Assert.That(a, Is.Not.EqualTo(b));
                    Assert.That(!b.Equals(a));
                    Assert.That(b, Is.Not.EqualTo(a));
                }
            });
        }

        [Test]
        public async Task When_entity_update_causes_version_mismatch_ConcurrencyExceptionIsThrown()
        {
            var aRef = await Given(session => session.Save(new A()));

            Assert.ThrowsAsync<ConcurrencyViolationException>(async () => await When(async s =>
            {
                var a = await s.Resolve(aRef);
                await s.Advanced.CreateSQLQuery("UPDATE A SET Version = 10").ExecuteUpdateAsync();
                a.Foo = "Bar";
            }));
        }

        public class A : AggregateRoot, ILazyLoadedEntity
        {
            public virtual string Foo { get; set; }
        }
    }
}