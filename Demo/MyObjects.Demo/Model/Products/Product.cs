using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using MyObjects.Demo.Model.Products.Commands;

namespace MyObjects.Demo.Model.Products
{
    public partial class Product : AggregateRoot
    {
        [MaxLength(50)]
        public virtual partial string Name { get; protected internal set; }

        [Property, MaxLength(500)]
        private string description = "";
        
        public virtual int? ExternalId { get; protected internal set; }

        [Property]
        private string foo = "";

        [PropertyValidator(nameof(foo))]
        private static bool IsValidFoo(string foo)
        {
            return true;
        }

        [PropertyValidator(nameof(Name))]
        public static bool IsValidName(string name)
        {
            return true;
        }

        private readonly ILazyLoadedCollection<ProductCategory> categories = new LazyLoadedCollection<ProductCategory>();
        public virtual ILazyLoadedEnumerable<ProductCategory> Categories => this.categories;
        

        public Product(string name)
        {
            this.Name = name;
        }

        public virtual async Task AddToCategory(ProductCategory c)
        {
            await this.categories.Add(c);
        }

        public virtual async Task RemoveFromCategory(ProductCategory c)
        {
            await this.categories.Remove(c);
        }

        public virtual async Task UpdateCategories(IReadOnlyList<ProductCategory> c)
        {
            (await this.categories.Initialized()).Patch(c);
        }
    }
}
