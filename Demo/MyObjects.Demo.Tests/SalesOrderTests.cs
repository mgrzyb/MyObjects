using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using MyObjects.Demo.Model;
using MyObjects.Demo.Model.Orders;
using MyObjects.Demo.Model.Orders.Commands;
using MyObjects.Demo.Model.Products;
using MyObjects.Testing;
using MyObjects.Testing.NHibernate;
using MyObjects.Tests;
using NHibernate.Collection.Generic;
using NHibernate.Linq;
using NUnit.Framework;

namespace MyObjects.Demo.UnitTests
{
    public class SalesOrderTests : DomainModelTestFixture
    {
        [Test]
        public async Task Given_Products_WhenOrderWithLinesIsCreated_Total_MakesSense()
        {
            var (aRef, bRef) = await Given(async s =>
            {
                var productA = new Product(ProductName.ParseOrThrow("Foo1"));
                var productB = new Product(ProductName.ParseOrThrow("Foo2"));
                return (await s.Save(productB), await s.Save(productA));
            });

            var (orderRef, lineARef) = await When(async session =>
            {
                var (productA, productB) = await session.Resolve(aRef, bRef);
                
                var salesOrder = new SalesOrder("123");
                var firstLine = await salesOrder.AddLine(productA, 5);
                await salesOrder.AddLine(productB, 3, 3);
                
                return (await session.Save(salesOrder), firstLine.GetReference());
            });

            await Then(async session =>
            {
                var order = await session.Resolve(orderRef);
                Assert.That(((PersistentGenericBag<SalesOrderLine>)order.Lines).WasInitialized, Is.Not.True);
                Assert.That(await order.GetTotal(), Is.EqualTo(14));

                var orders = await session
                    .Query<SalesOrder>()
                    .Where(o => o.Lines.Sum(l => l.Value) > 10)
                    .ToListAsync();
                
                Assert.That(orders.Count, Is.EqualTo(1));
            });

            await When(async session =>
            {
                var productA = await session.Resolve(aRef);
                var order = await session.Resolve(orderRef);
                var lineA = await session.Resolve(lineARef);
                await order.RemoveLine(lineA);
                await order.AddLine(productA, 2);
                Assert.That(((PersistentGenericBag<SalesOrderLine>)order.Lines).WasInitialized, Is.Not.True);
            });
            
            await Then(async session =>
            {
                var order = await session.Resolve(orderRef);
                Assert.That(((PersistentGenericBag<SalesOrderLine>)order.Lines).WasInitialized, Is.Not.True);
                
                var foo = await order.Lines.Where(l => l.Quantity == 1).ToListAsync();
                Assert.That(((PersistentGenericBag<SalesOrderLine>)order.Lines).WasInitialized, Is.Not.True);
                Assert.That(foo.Count, Is.EqualTo(1));
                
                var bar = order.Lines.Where(l => l.Quantity == 1);
                Assert.That(bar.Count(), Is.EqualTo(1));
                
                Assert.That(await order.GetTotal(), Is.EqualTo(11));

                var lines = await order.Lines.Initialized();
                Assert.That(lines.Count, Is.EqualTo(2));
            });
        }

        [Test]
        public async Task ClearCollectionTest()
        {
            var orderRef = await Given(async s =>
            {
                var productA = new Product(ProductName.ParseOrThrow("Foo1"));
                await s.Save(productA);
                var productB = new Product(ProductName.ParseOrThrow("Foo2"));
                await s.Save(productB);
                var order = new SalesOrder("123");
                await order.AddLine(productA, 100);
                await order.AddLine(productB, 100);
                return await s.Save(order);
            });

            await When(async s =>
            {
                var order = await s.Resolve(orderRef);
                await order.ClearLines();
            });
            
            await Then(async s =>
            {
                var order = await s.Resolve(orderRef);
                Assert.That(await order.Lines.Initialized(l => l.Any()), Is.False);
            });
            
        }

        [Test]
        public async Task Given_SalesOrder_Cancel_Emits_DomainEvent()
        {
            var orderRef = await Given(s => s.Save(new SalesOrder("123")));

            await When(new CancelSalesOrder(orderRef));
            
            Assert.That(this.DomainEvents, Has.One.Event<SalesOrderCanceled>(e => e.SalesOrder.GetReference() == orderRef));
        }
    }

    [TestFixture]
    public class FooTests : NHibernateDomainModelTestFixture
    {
        public FooTests() : base(typeof(FooTests).Assembly)
        {
        }

        [Test]
        public async Task Bar()
        {
            var fooRef = await Given(async s =>
            {
                var foo = new Foo();
                var bars = await foo.Bars.Initialized();
                bars.Add(new Bar(foo));
                bars.Add(new Bar(foo));
                return await s.Save(foo);
            });

            await When(async s =>
            {
                var foo = await s.Resolve(fooRef);
                await foo.Bars.Clear();
            });

            await Then(async s =>
            {
                var foo = await s.Resolve(fooRef);

                Assert.That(await foo.Bars.Initialized(b => b.Count()), Is.EqualTo(0));
            });
        }
    }

    public class Foo : AggregateRoot
    {
        public virtual ILazyLoadedCollection<Bar> Bars { get; } = new LazyLoadedCollection<Bar>();
    }

    public class Bar : Entity
    {
        protected Bar()
        {
        }

        public Bar(Foo foo)
        {
            this.Foo = foo;
        }

        public virtual Foo Foo { get; }
    }
}