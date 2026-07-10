using NUnit.Framework;

namespace MyObjects.Tests;

class Foo : Entity
{
}

[TestFixture]
public class ReferenceTests
{
    [Test]
    public void TestThatReferenceToStringCanBeParsedBack()
    {
        var r = new Reference<Foo>(1234);
        var s = r.ToString();
        var r2 = Reference<Foo>.Parse(s);
        Assert.That(r.Id, Is.EqualTo(r2.Id));
    }
}