using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using MyObjects.NHibernate;
using MyObjects.Testing.NHibernate;
using NHibernate.Exceptions;
using NHibernate.Linq;
using NUnit.Framework;

namespace MyObjects.Tests;

[TestFixture]
public class AggregateRootTests : NHibernateDomainModelTestFixture
{
    public AggregateRootTests() : base(typeof(RootA), typeof(RootB))
    {
    }

    [Test]
    public async Task Test()
    {
        var refA = await When(async s =>
        {
            var b1 = new RootB { Bar = "Bar1" };
            var b2 = new RootB { Bar = "Bar2" };

            var a1 = new RootA { Foo = "Foo1" };
            a1.RootBRef = await s.Save(b1);
            var a2 = a1.AddChild();
            var a1Ref = await s.Save(a1);

            a2.Foo = "Foo2";
            a2.RootBRef = await s.Save(b2);
            await s.Save(a2);
            
            return a1Ref;
        });

        /*
        await Then(async s =>
        {
            var a1 = await s.Resolve(refA);
            Assert.That(a1.Foo, Is.EqualTo("Foo1"));
            Assert.That(a1.RootBRef.Id, Is.Not.EqualTo(0));

            var b1 = await s.Resolve(a1.RootBRef);
            Assert.That(b1.Bar, Is.EqualTo("Bar1"));

            var children = await a1.Children.Initialized();
            Assert.That(children, Has.Count.EqualTo(1));

            var a2 = children.First();
            Assert.That(a2.Foo, Is.EqualTo("Foo2"));
            Assert.That(a2.Parent, Is.EqualTo(a1));
            Assert.That(a2.RootBRef.Id, Is.Not.EqualTo(0));

            var b2 = await s.Resolve(a2.RootBRef);
            Assert.That(b2.Bar, Is.EqualTo("Bar2"));
        });
        
        await Then(async s =>
        {
            var foo = await s.Query<RootA>().Join(s.Query<RootB>(), a => a.RootBRef, b => b.Ref, (a, b) => new { a, b }).ToListAsync();
            Assert.That(foo, Has.Count.EqualTo(2));
        });
        */

        await Then(async s =>
        {
            var foos = await s.Query<RootA>().ToListAsync();
            var dtos = await foos.SelectAsync(RootADto.Create);
        });
        
        Assert.ThrowsAsync<GenericADOException>(() => When(async s =>
        {
            var a = await s.Resolve(refA);
            var b = await s.Resolve(a.RootBRef);
            
            await s.Delete(b);
        }));
    }
}

public class RootA : AggregateRoot
{
    public string Foo { get; set; }
    public Reference<RootB> RootBRef { get; set; }
    
    public RootA Parent { get; init; }
    
    private readonly ILazyLoadedCollection<RootA> children = new LazyLoadedCollection<RootA>();
    [Batch(10)]
    public ILazyLoadedEnumerable<RootA> Children => this.children;

    public RootA AddChild()
    {
        var child = new RootA { Parent = this };
        this.children.Add(child);
        return child;
    }
}

public class RootB : AggregateRoot
{
    public string Bar { get; set; }
}

public class RootADto
{
    public static async Task<RootADto> Create(RootA r)
    {
        return new RootADto
        {
            Children = await r.Children.Initialized(children => children.SelectAsync(Create))
        };
    }

    public IEnumerable<RootADto> Children { get; set; }
}

public static class EnumerableExtensions
{
    public static async Task<IEnumerable<K>> SelectAsync<T, K>(this IEnumerable<T> source, Func<T, Task<K>> selector)
    {
        var result = new List<K>();
        foreach (var item in source)
        {
            result.Add(await selector(item));
        }
        return result;
    }
}