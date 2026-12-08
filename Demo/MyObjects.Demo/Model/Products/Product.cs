using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

namespace MyObjects.Demo.Model.Products;

public partial class Product : AggregateRoot
{
    [Editable] public partial ProductName Name { get; internal set; }

    [Editable, MaxLength(500)] public partial string Description { get; internal set; } = "";

    [PropertyValidator(nameof(Description))]
    private static bool IsValidDescription(string description)
    {
        return true;
    }

    [Editable] public partial int? ExternalId { get; internal set; }

    private readonly ILazyLoadedCollection<ProductCategory> categories = new LazyLoadedCollection<ProductCategory>();
    [Editable(Via = nameof(UpdateCategories))]
    public ILazyLoadedEnumerable<ProductCategory> Categories => this.categories;

    public Product(ProductName name)
    {
        this.Name = name;
    }

    public async Task AddToCategory(ProductCategory c)
    {
        await this.categories.Add(c);
    }

    public async Task RemoveFromCategory(ProductCategory c)
    {
        await this.categories.Remove(c);
    }

    public async Task UpdateCategories(IReadOnlyList<ProductCategory> c)
    {
        (await this.categories.Initialized()).Update(c);
    }
}

public partial class ProductDraft
{
    private partial Product Construct() => new Product(this.Name);
}

public static class CollectionExtensions
{
    public static void Update<T>(this ICollection<T> collection, IEnumerable<T> patch)
    {
        foreach (var item in collection.ToList())
        {
            if (patch.Contains(item) == false)
                collection.Remove(item);
        }

        foreach (var item in patch)
        {
            if (collection.Contains(item) == false)
                collection.Add(item);
        }
    }
}