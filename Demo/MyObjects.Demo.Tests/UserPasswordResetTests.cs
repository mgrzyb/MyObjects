using System.Linq;
using System.Threading.Tasks;
using MyObjects.Demo.Model;
using MyObjects.Demo.Model.Identity;
using MyObjects.Identity;
using NHibernate.Linq;
using NUnit.Framework;

namespace MyObjects.Demo.UnitTests;

public class UserPasswordResetTests : DomainModelTestFixture
{
    private Task<(Reference<User> userRef, string token)> GivenUserWithResetToken()
    {
        return Given(async s =>
        {
            var identity = new UserIdentity(new UsernameAndPasswordCredentials(Username.CreateOrThrow("user"), "password"));
            var token = (await identity.GetPasswordAuthenticationMethod()).CreatePasswordResetToken(this.Time);
            var userRef = await s.Save(new User(identity, EmailAddress.ParseOrThrow("elo@melo.com")));
            return (userRef, token);
        });
    }

    [Test]
    public async Task User_can_be_found_by_reset_token_and_token_consumed()
    {
        var (userRef, token) = await GivenUserWithResetToken();

        await Then(async session =>
        {
            var user = await session.Query<User>()
                .Where(UserIdentity.MatchPrincipalByPasswordResetToken<User>(token))
                .SingleOrDefaultAsync();

            Assert.That(user, Is.Not.Null);
            Assert.That(user!.GetReference(), Is.EqualTo(userRef));

            var passwordMethod = await user.Identity.GetPasswordAuthenticationMethod();
            Assert.That(passwordMethod.ConsumePasswordResetToken(token, this.Time), Is.True);
        });
    }

    [Test]
    public async Task User_is_not_found_by_wrong_token_or_by_stored_hash()
    {
        var (_, token) = await GivenUserWithResetToken();

        await Then(async session =>
        {
            var byWrongToken = await session.Query<User>()
                .Where(UserIdentity.MatchPrincipalByPasswordResetToken<User>("wrong"))
                .SingleOrDefaultAsync();
            var byHash = await session.Query<User>()
                .Where(UserIdentity.MatchPrincipalByPasswordResetToken<User>(PasswordAuthenticationMethod.HashPasswordResetToken(token)))
                .SingleOrDefaultAsync();

            Assert.That(byWrongToken, Is.Null);
            Assert.That(byHash, Is.Null);
        });
    }
}
