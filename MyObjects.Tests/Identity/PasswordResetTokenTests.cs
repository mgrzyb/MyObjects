using System;
using Microsoft.Extensions.Time.Testing;
using MyObjects.Identity;
using NUnit.Framework;

namespace MyObjects.Tests.Identity;

public class PasswordResetTokenTests
{
    private FakeTimeProvider time = null!;

    [SetUp]
    public void SetUp() => this.time = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));

    [Test]
    public void Token_expires_after_10_minutes()
    {
        var method = new PasswordAuthenticationMethod("password");
        var token = method.CreatePasswordResetToken(this.time);

        this.time.Advance(TimeSpan.FromMinutes(10) + TimeSpan.FromTicks(1));

        Assert.That(method.ConsumePasswordResetToken(token, this.time), Is.False);
    }

    [Test]
    public void Created_token_can_be_consumed_once()
    {
        var method = new PasswordAuthenticationMethod("password");
        var token = method.CreatePasswordResetToken(this.time);

        Assert.That(method.ConsumePasswordResetToken(token, this.time), Is.True);
        Assert.That(method.ConsumePasswordResetToken(token, this.time), Is.False, "single use");
        Assert.That(method.PasswordResetTokenHash, Is.Null);
        Assert.That(method.PasswordResetTokenExpiration, Is.Null);
    }

    [Test]
    public void Only_the_hash_of_the_token_is_stored()
    {
        var method = new PasswordAuthenticationMethod("password");
        var token = method.CreatePasswordResetToken(this.time);

        Assert.That(method.PasswordResetTokenHash, Is.Not.EqualTo(token));
        Assert.That(method.PasswordResetTokenHash, Is.EqualTo(PasswordAuthenticationMethod.HashPasswordResetToken(token)));
    }

    [Test]
    public void Token_is_url_safe()
    {
        var token = new PasswordAuthenticationMethod("password").CreatePasswordResetToken(this.time);

        Assert.That(token, Does.Match("^[A-Za-z0-9_-]{43}$"));
    }

    [Test]
    public void Wrong_token_is_rejected_and_does_not_consume_the_real_one()
    {
        var method = new PasswordAuthenticationMethod("password");
        var token = method.CreatePasswordResetToken(this.time);

        Assert.That(method.ConsumePasswordResetToken("wrong", this.time), Is.False);
        Assert.That(method.ConsumePasswordResetToken(method.PasswordResetTokenHash!, this.time), Is.False, "the stored hash is not a valid token");
        Assert.That(method.ConsumePasswordResetToken(token, this.time), Is.True);
    }

    [Test]
    public void New_token_invalidates_the_previous_one()
    {
        var method = new PasswordAuthenticationMethod("password");
        var first = method.CreatePasswordResetToken(this.time);
        var second = method.CreatePasswordResetToken(this.time);

        Assert.That(method.ConsumePasswordResetToken(first, this.time), Is.False);
        Assert.That(method.ConsumePasswordResetToken(second, this.time), Is.True);
    }

    [Test]
    public void Consume_without_token_fails()
    {
        Assert.That(new PasswordAuthenticationMethod("password").ConsumePasswordResetToken("anything", this.time), Is.False);
    }
}
