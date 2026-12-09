using System;
using System.Threading.Tasks;
using MyObjects.Demo.Model;
using MyObjects.Demo.Model.Products;
using NUnit.Framework;

namespace MyObjects.Demo.UnitTests
{
    public class ProductTests : DomainModelTestFixture
    {
        [Test]
        public async Task CanCreateProduct()
        {
            var productRef = await When(session => session.Save(new Product(ProductName.ParseOrThrow("My first product"))));

            await Then(async session =>
            {
                var product = await session.Resolve(productRef);

                Assert.That(product.Name.ToString(), Is.EqualTo("My first product"));
            });
        }

        [Test]
        public async Task CanManageProductCategories()
        {
            var (productRef, c1Ref, c2Ref) = await Given(async s =>
            {
                var c1 = new ProductCategory("Category 1");
                var c2 = new ProductCategory("Category 2");
                await s.Save(c1);
                await s.Save(c2);
                var product = new Product(ProductName.ParseOrThrow("My first product"));
                return (await s.Save(product), c1.GetReference(), c2.GetReference());
            });
            
            await When(async s =>
            {
                var (product,c1, c2) = await s.Resolve(productRef, c1Ref, c2Ref);

                await product.AddToCategory(c1);
                await product.AddToCategory(c2);
            });

            await Then(async s =>
            {
                var (product,c1, c2) = await s.Resolve(productRef, c1Ref, c2Ref);

                var categories = await product.Categories.Initialized();
                Assert.That(categories, Is.EquivalentTo([c1, c2]));
            });
            
            await When(async s =>
            {
                var (product, c2) = await s.Resolve(productRef, c2Ref);

                await product.RemoveFromCategory(c2);
            });

            await Then(async s =>
            {
                var (product,c1, c2) = await s.Resolve(productRef, c1Ref, c2Ref);

                var categories = await product.Categories.Initialized();
                Assert.That(categories, Is.EquivalentTo([c1]));
            });
        }
    }
}