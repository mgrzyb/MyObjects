using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Autofac;
using Moq;
using MyObjects.CRUD;
using MyObjects.Demo.Model;
using MyObjects.Demo.Model.Orders;
using MyObjects.Demo.Model.Orders.Commands;
using MyObjects.Demo.Model.Products;
using MyObjects.Demo.Model.Products.Commands;
using NUnit.Framework;

namespace MyObjects.Demo.UnitTests;

public class IntegrationTests : IntegrationTestFixture
{
    public IntegrationTests()
    {
        With(builder =>
        {
            builder.RegisterInstance(new Mock<INumberSequence>().Object).AsImplementedInterfaces();
            builder.RegisterType<EmailSender>().AsImplementedInterfaces();
            builder.RegisterType<DurableEmailSender>().AsSelf();
        });
    }

    [Test]
    public async Task Test()
    {
        var productRef = await this.When(new Create<Product>(new ProductDraft
        {
            Name = ProductName.ParseOrThrow("Foo"),
        }));
        var orderRef = await this.When(new CreateSalesOrder
        {
            Lines = new[] {(productRef, 10m, 10m)}
        });
        await When(new CancelSalesOrder(orderRef));

        await Then(async s =>
        {
            var order = await s.Resolve(orderRef);
            Assert.That(order.Status, Is.EqualTo(OrderStatus.Canceled));
        });
    }

    [Test]
    public async Task CanCreateProductWithGeneratedDraft()
    {
        var category = await this.When(new CreateProductCategory { Name = "Category 1" });

        var productRef = await this.When(new Create<Product>(new ProductDraft
        {
            Name = ProductName.ParseOrThrow("Foo"),
            ExternalId = 7,
            Categories = new[] { category }
        }));

        await Then(async s =>
        {
            var product = await s.Resolve(productRef);
            Assert.That(product.Name.AsRawValue(), Is.EqualTo("Foo"));
            Assert.That(product.Description, Is.EqualTo(""));
            Assert.That(product.ExternalId, Is.EqualTo(7));
            var categories = await product.Categories.Initialized(c => c.Select(x => x.GetReference()).ToList());
            Assert.That(categories, Is.EqualTo(new[] { category }));
        });
    }

    [Test]
    public async Task CanPatchProductWithGeneratedPatch()
    {
        var category = await this.When(new CreateProductCategory { Name = "Category 1" });
        var productRef = await this.When(new Create<Product>(new ProductDraft
        {
            Name = ProductName.ParseOrThrow("Foo"),
            Description = "Unchanged",
            ExternalId = 7
        }));

        VersionedReference<Product> versionedRef = null!;
        await Then(async s => versionedRef = (await s.Resolve(productRef)).GetVersionedReference());

        var updatedRef = await this.When(new Update<Product>(versionedRef, new ProductPatch
        {
            Name = new Optional<ProductName>(ProductName.ParseOrThrow("Bar")),
            ExternalId = new Optional<int?>(null),
            Categories = new Optional<IEnumerable<Reference<ProductCategory>>>(new[] { category })
        }));

        await Then(async s =>
        {
            var product = await s.Resolve(productRef);
            Assert.That(updatedRef.Version, Is.EqualTo(product.Version));
            Assert.That(updatedRef.Version, Is.GreaterThan(versionedRef.Version));
            Assert.That(product.Name.AsRawValue(), Is.EqualTo("Bar"));
            Assert.That(product.Description, Is.EqualTo("Unchanged"));
            Assert.That(product.ExternalId, Is.Null);
            var categories = await product.Categories.Initialized(c => c.Select(x => x.GetReference()).ToList());
            Assert.That(categories, Is.EqualTo(new[] { category }));
        });
    }
}
