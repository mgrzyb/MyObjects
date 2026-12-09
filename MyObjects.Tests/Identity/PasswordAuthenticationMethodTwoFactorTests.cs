using System;
using System.Threading.Tasks;
using System.Web;
using Microsoft.Extensions.Time.Testing;
using MyObjects.Identity;
using NUnit.Framework;

namespace MyObjects.Tests.Identity;

public class PasswordAuthenticationMethodTwoFactorTests
{
    private const string Password = "password";
    private static readonly Username User = Username.CreateOrThrow("user");

    private static UsernameAndPasswordCredentials Creds(string password = Password, string? code = null)
        => new(User, password, code);

    internal static byte[] SecretFromUri(string otpAuthUri)
    {
        var query = HttpUtility.ParseQueryString(new Uri(otpAuthUri).Query);
        return Base32.Decode(query["secret"]!);
    }

    private FakeTimeProvider time = null!;

    [SetUp]
    public void SetUp() => this.time = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));

    private long CurrentStep => Totp.GetTimeStep(this.time.GetUtcNow());

    private (PasswordAuthenticationMethod method, byte[] secret) MethodWithTwoFactor()
    {
        var method = new PasswordAuthenticationMethod(Password);
        var secret = SecretFromUri(method.BeginTwoFactorSetup("Issuer", "user"));
        Assert.That(method.ConfirmTwoFactorSetup(Totp.ComputeCode(secret, CurrentStep), this.time), Is.True);
        return (method, secret);
    }

    [Test]
    public async Task Without_2FA_correct_password_succeeds()
    {
        var method = new PasswordAuthenticationMethod(Password);

        Assert.That(await method.VerifyCredentials(Creds(), this.time), Is.EqualTo(AuthenticationResult.Succeeded));
        Assert.That(method.IsTwoFactorEnabled(), Is.False);
    }

    [Test]
    public async Task Wrong_password_fails_even_with_valid_code()
    {
        var (method, secret) = MethodWithTwoFactor();

        var result = await method.VerifyCredentials(Creds("wrong", Totp.ComputeCode(secret, CurrentStep + 1)), this.time);

        Assert.That(result, Is.EqualTo(AuthenticationResult.Failed));
    }

    [Test]
    public async Task Pending_setup_does_not_enable_2FA()
    {
        var method = new PasswordAuthenticationMethod(Password);
        method.BeginTwoFactorSetup("Issuer", "user");

        Assert.That(method.IsTwoFactorEnabled(), Is.False);
        Assert.That(await method.VerifyCredentials(Creds(), this.time), Is.EqualTo(AuthenticationResult.Succeeded));
    }

    [Test]
    public void Confirm_with_wrong_code_does_not_enable_2FA()
    {
        var method = new PasswordAuthenticationMethod(Password);
        var secret = SecretFromUri(method.BeginTwoFactorSetup("Issuer", "user"));
        var wrongCode = Totp.ComputeCode(secret, CurrentStep + 5);

        Assert.That(method.ConfirmTwoFactorSetup(wrongCode, this.time), Is.False);
        Assert.That(method.IsTwoFactorEnabled(), Is.False);
    }

    [Test]
    public void Confirm_without_pending_setup_fails()
    {
        var method = new PasswordAuthenticationMethod(Password);
        Assert.That(method.ConfirmTwoFactorSetup("123456", this.time), Is.False);
    }

    [Test]
    public async Task With_2FA_missing_code_requires_two_factor()
    {
        var (method, _) = MethodWithTwoFactor();

        Assert.That(method.IsTwoFactorEnabled(), Is.True);
        Assert.That(await method.VerifyCredentials(Creds(), this.time), Is.EqualTo(AuthenticationResult.TwoFactorRequired));
    }

    [Test]
    public async Task With_2FA_wrong_code_fails()
    {
        var (method, secret) = MethodWithTwoFactor();

        var result = await method.VerifyCredentials(Creds(code: Totp.ComputeCode(secret, CurrentStep + 5)), this.time);

        Assert.That(result, Is.EqualTo(AuthenticationResult.Failed));
    }

    [Test]
    public async Task With_2FA_valid_code_succeeds_once()
    {
        var (method, secret) = MethodWithTwoFactor();
        // The confirmation consumed the current step, so use the next one (still inside the drift window).
        var code = Totp.ComputeCode(secret, CurrentStep + 1);

        Assert.That(await method.VerifyCredentials(Creds(code: code), this.time), Is.EqualTo(AuthenticationResult.Succeeded));
        Assert.That(await method.VerifyCredentials(Creds(code: code), this.time), Is.EqualTo(AuthenticationResult.Failed), "replay");
    }

    [Test]
    public async Task Code_used_for_confirmation_cannot_be_replayed_for_login()
    {
        var method = new PasswordAuthenticationMethod(Password);
        var secret = SecretFromUri(method.BeginTwoFactorSetup("Issuer", "user"));
        var code = Totp.ComputeCode(secret, CurrentStep);
        Assert.That(method.ConfirmTwoFactorSetup(code, this.time), Is.True);

        Assert.That(await method.VerifyCredentials(Creds(code: code), this.time), Is.EqualTo(AuthenticationResult.Failed));
    }

    [Test]
    public async Task Disable_2FA_returns_to_password_only()
    {
        var (method, _) = MethodWithTwoFactor();

        method.DisableTwoFactor();

        Assert.That(method.IsTwoFactorEnabled(), Is.False);
        Assert.That(await method.VerifyCredentials(Creds(), this.time), Is.EqualTo(AuthenticationResult.Succeeded));
    }
}
