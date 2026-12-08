using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using MyObjects.Infrastructure;
using NUnit.Framework;

namespace MyObjects.Tests;

[TestFixture]
public class OptionalJsonConverterTests
{
    private class Patch
    {
        public Optional<string> Name { get; set; }
        public Optional<int> Count { get; set; }
        public Optional<List<int>> Items { get; set; }
    }

    private readonly JsonSerializerOptions options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new OptionalJsonConverter() },
        TypeInfoResolver = new DefaultJsonTypeInfoResolver
        {
            Modifiers = { OptionalJsonConverter.SkipUnsetProperties }
        }
    };

    [Test]
    public void TestThatMissingPropertiesAreNotSet()
    {
        var patch = JsonSerializer.Deserialize<Patch>("{}", this.options)!;

        Assert.That(patch.Name.IsSet, Is.False);
        Assert.That(patch.Count.IsSet, Is.False);
        Assert.That(patch.Items.IsSet, Is.False);
    }

    [Test]
    public void TestThatPresentPropertiesAreSet()
    {
        var patch = JsonSerializer.Deserialize<Patch>("""{"name":"foo","count":3,"items":[1,2]}""", this.options)!;

        Assert.That(patch.Name.IsSet, Is.True);
        Assert.That(patch.Name.Value, Is.EqualTo("foo"));
        Assert.That(patch.Count.IsSet, Is.True);
        Assert.That(patch.Count.Value, Is.EqualTo(3));
        Assert.That(patch.Items.IsSet, Is.True);
        Assert.That(patch.Items.Value, Is.EqualTo(new[] { 1, 2 }));
    }

    [Test]
    public void TestThatExplicitNullIsSetToNull()
    {
        var patch = JsonSerializer.Deserialize<Patch>("""{"name":null}""", this.options)!;

        Assert.That(patch.Name.IsSet, Is.True);
        Assert.That(patch.Name.Value, Is.Null);
    }

    [Test]
    public void TestThatUnsetPropertiesAreOmittedWhenSerializing()
    {
        var json = JsonSerializer.Serialize(new Patch { Name = new Optional<string>(null), Count = new Optional<int>(3) }, this.options);

        Assert.That(json, Is.EqualTo("""{"name":null,"count":3}"""));
    }
}
