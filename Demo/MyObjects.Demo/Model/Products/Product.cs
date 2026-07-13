using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace MyObjects.Demo.Model.Products
{
    public partial class Product : AggregateRoot
    {
        [MaxLength(50)]
        public virtual partial string Name { get; protected internal set; }

        [Property, MaxLength(500)]
        private string description;
        
        public virtual int? ExternalId { get; protected internal set; }

        [Property]
        private string foo;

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

        public virtual ICollection<ProductCategory> Categories => this.categories;

        public Product(string name)
        {
            Name = name;
        }
    }
}