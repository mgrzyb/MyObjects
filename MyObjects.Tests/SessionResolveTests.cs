using System;
using System.Linq;
using System.Threading.Tasks;
using MyObjects.Testing.NHibernate;
using NUnit.Framework;

namespace MyObjects.Tests;

[TestFixture]
public class SessionResolveTests() : NHibernateDomainModelTestFixture(typeof(Bar))
{
    [Test]
    public async Task Test()
    {
        var (aRef, bRef) = await Given(async s => (
            await s.Save(new Bar()),
            await s.Save(new Bar())));

        await Then(async s =>
        {
            var a = await s.Resolve(aRef);
            var b = await s.Resolve(bRef);
            
            Assert.AreEqual(aRef, a.Id);
            Assert.AreEqual(bRef, b.Id);
        });

        await Then(async s =>
        {
            var (a, b) = await s.Resolve(aRef, bRef);
            Assert.AreEqual(aRef, a.Id);
            Assert.AreEqual(bRef, b.Id);
        });

        await Then(async s =>
        {
            var bars = await s.ResolveMany([aRef, bRef]);
            Assert.That(bars.Select(b => b.Id), Is.EquivalentTo([aRef, bRef]));
        });
    }   
}

public class Bar : AggregateRoot
{
}