using System;
using System.Threading.Tasks;
using System.Web;
using MyObjects.Demo.Model;
using MyObjects.Demo.Model.Identity;
using MyObjects.Identity;
using MyObjects.Testing.NHibernate;
using NHibernate.Persister.Entity;
using NUnit.Framework;

namespace MyObjects.Demo.UnitTests;

public class UserTwoFactorTests : DomainModelTestFixture
{
    private static readonly Username UserName = Username.CreateOrThrow("user");

    private string CodeFor(string secretBase32, long stepOffset)
    {
        var secret = TotpSecret.TryCreateFromRawValue(secretBase32, out var s) ? s.GetBytes() : throw new InvalidOperationException();
        return Totp.ComputeCode(secret, Totp.GetTimeStep(this.Time.GetUtcNow()) + stepOffset);
    }

    private Task<(Reference<User> userRef, string secret)> GivenUserWithTwoFactor()
    {
        return Given(async s =>
        {
            var identity = new UserIdentity(new UsernameAndPasswordCredentials(UserName, "password"));
            var passwordMethod = await identity.GetPasswordAuthenticationMethod();
            var uri = passwordMethod.BeginTwoFactorSetup("MyObjects.Demo", identity.Username.AsRawValue());
            var secret = HttpUtility.ParseQueryString(new Uri(uri).Query)["secret"]!;
            Assert.That(passwordMethod.ConfirmTwoFactorSetup(CodeFor(secret, 0), this.Time), Is.True);

            var userRef = await s.Save(new User(identity, EmailAddress.ParseOrThrow("elo@melo.com")));
            return (userRef, secret);
        });
    }

    [Test]
    public async Task TotpSecret_is_stored_protected()
    {
        var (_, secret) = await GivenUserWithTwoFactor();

        await Then(async session =>
        {
            var persister = (AbstractEntityPersister)session.Advanced.SessionFactory.GetClassMetadata(typeof(PasswordAuthenticationMethod));
            var table = persister.GetPropertyTableName("TwoFactorSecret");
            var column = persister.GetPropertyColumnNames("TwoFactorSecret")[0];

            var stored = await session.Advanced
                .CreateSQLQuery($"SELECT {column} FROM {table} WHERE {column} IS NOT NULL")
                .UniqueResultAsync<string>();

            Assert.That(stored, Does.StartWith(TestValueProtector.Prefix));
            Assert.That(stored, Does.Not.Contain(secret));
            Assert.That(new TestValueProtector().Unprotect(stored), Is.EqualTo(secret));
        });
    }

    [Test]
    public async Task Loaded_user_with_2FA_requires_and_accepts_TOTP_code()
    {
        var (userRef, secret) = await GivenUserWithTwoFactor();

        await Then(async session =>
        {
            var user = await session.Resolve(userRef);

            Assert.That(await user.Identity.VerifyCredentials(new UsernameAndPasswordCredentials(UserName, "password"), this.Time),
                Is.EqualTo(AuthenticationResult.TwoFactorRequired));
            Assert.That(await user.Identity.VerifyCredentials(new UsernameAndPasswordCredentials(UserName, "password", CodeFor(secret, 1)), this.Time),
                Is.EqualTo(AuthenticationResult.Succeeded));
        });
    }
}
