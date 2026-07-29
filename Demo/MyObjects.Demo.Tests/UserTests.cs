using NUnit.Framework;
using System.Threading.Tasks;
using MyObjects.Demo.Model;
using MyObjects.Identity;
using MyObjects.Demo.Model.Identity;
using MyObjects.Demo.Model.Identity.Commands;

namespace MyObjects.Demo.UnitTests
{
    public class UserTests : DomainModelTestFixture
    {
        [Test]
        public async Task CreateUser()
        {
            var result = await When(new CreateUser(new UsernameAndPasswordCredentials("user", "password")));

            await Then(async session =>
            {
                Assert.That(result.Value is Reference<User>);
                var user = await session.Resolve((Reference<User>)result.Value);
                Assert.That(user.Identity.Username, Is.EqualTo("user"));
            });
        }

        [Test]
        public async Task Given_UserIdentity_AuthenticateUser_with_correct_credentials_returns_User_ref()
        {
            var email = EmailAddress.ParseOrThrow("elo@melo.com");

            var userRef = await Given(async s =>
            {
                var identity = new UserIdentity(new UsernameAndPasswordCredentials(email, "password"));
                return await s.Save(new User(identity, email));
            });

            var authenticatedUserRef = await When(new AuthenticateUser(new UsernameAndPasswordCredentials(email, "password")));

            Assert.That(authenticatedUserRef, Is.EqualTo(userRef));
            // Assert.That(this.DomainEvents, Has.One.Event<UserIdentityVerified>());
        }

        [Test]
        public async Task Given_UserIdentity_AuthenticateUser_with_incorrect_username_returns_null()
        {
            var userRef = await Given(async s =>
            {
                var email = EmailAddress.ParseOrThrow("elo@melo.com");
                var identity = new UserIdentity(new UsernameAndPasswordCredentials(email, "password"));
                return await s.Save(new User(identity, email));
            });

            var authenticatedUserRef = await When(new AuthenticateUser(new UsernameAndPasswordCredentials("wrong user", "password")));

            Assert.That(authenticatedUserRef, Is.Null);
        }

        [Test]
        public async Task Given_UserIdentity_AuthenticateUser_with_incorrect_password_returns_null()
        {
            var email = EmailAddress.ParseOrThrow("elo@melo.com");

            var userRef = await Given(async s =>
            {
                var identity = new UserIdentity(new UsernameAndPasswordCredentials(email, "password"));
                return await s.Save(new User(identity, email));
            });

            var authenticatedUserRef = await When(new AuthenticateUser(new UsernameAndPasswordCredentials(email, "wrong password")));

            Assert.That(authenticatedUserRef, Is.Null);
//            Assert.That(this.DomainEvents, Has.One.Event<UserIdentityVerificationFailed>());
        }

    }
}
