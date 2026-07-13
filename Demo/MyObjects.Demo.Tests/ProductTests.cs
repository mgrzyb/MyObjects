using System;
using System.Threading.Tasks;
using MyObjects.Demo.Model.Products;
using NUnit.Framework;

namespace MyObjects.Demo.UnitTests
{
    public class ProductTests : DomainModelTestFixture
    {
        [Test]
        public async Task CanCreateProduct()
        {
            var productRef = await When(session => session.Save(new Product("My first product")));

            await Then(async session =>
            {
                var product = await session.Resolve(productRef);

                Assert.That(product.Name, Is.EqualTo("My first product"));
            });

            await When(async s =>
            {
                var product = await s.Resolve(productRef);
                Assert.Throws<ArgumentException>(() => product.Name = "Very long name aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa");
            });
        }
    }
}