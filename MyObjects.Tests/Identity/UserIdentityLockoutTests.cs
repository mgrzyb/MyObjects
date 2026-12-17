using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Time.Testing;
using MyObjects.Identity;
using NUnit.Framework;

namespace MyObjects.Tests.Identity;

public class UserIdentityLockoutTests
{
    private const string Password = "password";
    private static readonly string Username = "user";
    private static readonly LockoutPolicy Policy = LockoutPolicy.Default;

    private FakeTimeProvider time = null!;

    [SetUp]
    public void SetUp() => this.time = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));

    private static UsernameAndPasswordCredentials Creds(string password = Password, string? code = null)
        => new(Username, password, code);

    private static UserIdentity NewIdentity() => new(Creds());

    private Task<(AuthenticationResult, AuthenticationMethod)> Verify(UserIdentity identity, string password = Password, string? code = null, LockoutPolicy? policy = null)
        => identity.VerifyCredentials(Creds(password, code), this.time, policy);

    private async Task FailTimes(UserIdentity identity, int count)
    {
        for (var i = 0; i < count; i++)
            await Verify(identity, "wrong");
    }

    [Test]
    public async Task Failed_attempts_are_counted()
    {
        var identity = NewIdentity();

        for (var i = 1; i < Policy.MaxFailedAttempts; i++)
        {
            Assert.That(await Verify(identity, "wrong"), Is.EqualTo(AuthenticationResult.Failed));
            Assert.That(identity.FailedVerificationAttempts, Is.EqualTo(i));
        }

        Assert.That(identity.IsLockedOut(this.time), Is.False);
    }

    [Test]
    public async Task Reaching_max_failed_attempts_locks_the_identity()
    {
        var identity = NewIdentity();
        await FailTimes(identity, Policy.MaxFailedAttempts - 1);

        Assert.That(await Verify(identity, "wrong"), Is.EqualTo(AuthenticationResult.LockedOut));
        Assert.That(identity.IsLockedOut(this.time), Is.True);
        Assert.That(identity.LockoutEnd, Is.EqualTo(this.time.GetUtcNow() + Policy.LockoutDuration));
        Assert.That(identity.FailedVerificationAttempts, Is.Zero);
    }

    [Test]
    public async Task Correct_password_is_rejected_while_locked_out()
    {
        var identity = NewIdentity();
        await FailTimes(identity, Policy.MaxFailedAttempts);

        this.time.Advance(Policy.LockoutDuration - TimeSpan.FromSeconds(1));

        Assert.That(await Verify(identity), Is.EqualTo(AuthenticationResult.LockedOut));
        Assert.That(identity.LockoutEnd, Is.EqualTo(this.time.GetUtcNow() + TimeSpan.FromSeconds(1)), "lockout is not extended");
    }

    [Test]
    public async Task Lockout_expires_after_lockout_duration()
    {
        var identity = NewIdentity();
        await FailTimes(identity, Policy.MaxFailedAttempts);

        this.time.Advance(Policy.LockoutDuration);

        Assert.That(identity.IsLockedOut(this.time), Is.False);
        Assert.That(await Verify(identity), Is.EqualTo(AuthenticationResult.Succeeded));
        Assert.That(identity.LockoutEnd, Is.Null);
        Assert.That(identity.FailedVerificationAttempts, Is.Zero);
    }

    [Test]
    public async Task After_lockout_expires_counting_starts_from_zero()
    {
        var identity = NewIdentity();
        await FailTimes(identity, Policy.MaxFailedAttempts);
        this.time.Advance(Policy.LockoutDuration);

        Assert.That(await Verify(identity, "wrong"), Is.EqualTo(AuthenticationResult.Failed));
        Assert.That(identity.FailedVerificationAttempts, Is.EqualTo(1));
        Assert.That(identity.LockoutEnd, Is.Null);
    }

    [Test]
    public async Task Successful_attempt_resets_the_counter()
    {
        var identity = NewIdentity();
        await FailTimes(identity, Policy.MaxFailedAttempts - 1);

        Assert.That(await Verify(identity), Is.EqualTo(AuthenticationResult.Succeeded));
        Assert.That(identity.FailedVerificationAttempts, Is.Zero);

        Assert.That(await Verify(identity, "wrong"), Is.EqualTo(AuthenticationResult.Failed), "counter starts over");
    }

    [Test]
    public async Task Two_factor_required_does_not_reset_the_counter()
    {
        var identity = NewIdentity();
        var method = await identity.GetPasswordAuthenticationMethod();
        var secret = PasswordAuthenticationMethodTwoFactorTests.SecretFromUri(method.BeginTwoFactorSetup("Issuer", "user"));
        var step = Totp.GetTimeStep(this.time.GetUtcNow());
        Assert.That(method.ConfirmTwoFactorSetup(Totp.ComputeCode(secret, step), this.time), Is.True);
        var wrongCode = Totp.ComputeCode(secret, step + 5);

        (AuthenticationResult, AuthenticationMethod) result = default;
        for (var i = 0; i < Policy.MaxFailedAttempts; i++)
        {
            Assert.That(await Verify(identity), Is.EqualTo(AuthenticationResult.TwoFactorRequired));
            result = await Verify(identity, code: wrongCode);
        }

        Assert.That(result.Item1, Is.EqualTo(AuthenticationResult.LockedOut));
        
        result = await this.Verify(identity, code: Totp.ComputeCode(secret, step + 1));
        Assert.That(result.Item1, Is.EqualTo(AuthenticationResult.LockedOut),"valid code is rejected while locked out");
    }

    [Test]
    public async Task Unlock_clears_lockout()
    {
        var identity = NewIdentity();
        await FailTimes(identity, Policy.MaxFailedAttempts);

        identity.Unlock();

        Assert.That(identity.IsLockedOut(this.time), Is.False);
        Assert.That(await Verify(identity), Is.EqualTo(AuthenticationResult.Succeeded));
    }

    [Test]
    public async Task Custom_policy_is_applied()
    {
        var identity = NewIdentity();
        var policy = new LockoutPolicy(2, TimeSpan.FromHours(1));

        Assert.That(await Verify(identity, "wrong", policy: policy), Is.EqualTo(AuthenticationResult.Failed));
        Assert.That(await Verify(identity, "wrong", policy: policy), Is.EqualTo(AuthenticationResult.LockedOut));
        Assert.That(identity.LockoutEnd, Is.EqualTo(this.time.GetUtcNow() + TimeSpan.FromHours(1)));
    }

    [Test]
    public void Invalid_policy_is_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new LockoutPolicy(0, TimeSpan.FromMinutes(1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => new LockoutPolicy(1, TimeSpan.FromMinutes(-1)));
    }
}
