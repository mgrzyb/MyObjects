using Autofac;
using NUnit.Framework;
using System;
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
            var result = await When(new CreateUser(new UsernameAndPasswordCredentials(Username.CreateOrThrow("user"), "password"), EmailAddress.ParseOrThrow("elo@melo.com")));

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
                var identity = new UserIdentity(new UsernameAndPasswordCredentials(Username.CreateOrThrow("user"), "password"));
                return await s.Save(new User(identity, email));
            });

            var authenticatedUserRef = await When(new AuthenticateUser(new UsernameAndPasswordCredentials(Username.CreateOrThrow("user"), "password")));

            Assert.That(authenticatedUserRef, Is.EqualTo(userRef));
            // Assert.That(this.DomainEvents, Has.One.Event<UserIdentityVerified>());
        }

        [Test]
        public async Task Given_UserIdentity_AuthenticateUser_with_incorrect_username_returns_null()
        {
            var userRef = await Given(async s =>
            {
                var email = EmailAddress.ParseOrThrow("elo@melo.com");
                var identity = new UserIdentity(new UsernameAndPasswordCredentials(Username.CreateOrThrow(email), "password"));
                return await s.Save(new User(identity, email));
            });

            var authenticatedUserRef = await When(new AuthenticateUser(new UsernameAndPasswordCredentials(Username.CreateOrThrow("WrongUser"), "password")));

            Assert.That(authenticatedUserRef, Is.Null);
        }

        [Test]
        public async Task Given_UserIdentity_AuthenticateUser_with_incorrect_password_returns_null()
        {
            var email = EmailAddress.ParseOrThrow("elo@melo.com");

            var userRef = await Given(async s =>
            {
                var identity = new UserIdentity(new UsernameAndPasswordCredentials(Username.CreateOrThrow(email), "password"));
                return await s.Save(new User(identity, email));
            });

            var authenticatedUserRef = await When(new AuthenticateUser(new UsernameAndPasswordCredentials(Username.CreateOrThrow(email), "wrong password")));

            Assert.That(authenticatedUserRef, Is.Null);
//            Assert.That(this.DomainEvents, Has.One.Event<UserIdentityVerificationFailed>());
        }

        [Test]
        public async Task Lockout_state_is_persisted()
        {
            var email = EmailAddress.ParseOrThrow("elo@melo.com");
            var username = Username.CreateOrThrow(email);

            var userRef = await Given(async s =>
            {
                var identity = new UserIdentity(new UsernameAndPasswordCredentials(username, "password"));
                return await s.Save(new User(identity, email));
            });

            for (var i = 0; i < LockoutPolicy.Default.MaxFailedAttempts; i++)
            {
                await When(async s =>
                {
                    var user = await s.Resolve(userRef);
                    return await user.Identity.VerifyCredentials(new UsernameAndPasswordCredentials(username, "wrong password"), this.Time);
                });
            }

            await Then(async session =>
            {
                var user = await session.Resolve(userRef);
                Assert.That(user.Identity.IsLockedOut(this.Time), Is.True);
                Assert.That(user.Identity.LockoutEnd, Is.EqualTo(this.Time.GetUtcNow() + LockoutPolicy.Default.LockoutDuration).Within(TimeSpan.FromSeconds(1)), "stored with second precision");
            });

            this.Time.Advance(LockoutPolicy.Default.LockoutDuration);

            var result = await When(async s =>
            {
                var user = await s.Resolve(userRef);
                return await user.Identity.VerifyCredentials(new UsernameAndPasswordCredentials(username, "password"), this.Time);
            });
            Assert.That(result, Is.EqualTo(AuthenticationResult.Succeeded));

            await Then(async session =>
            {
                var user = await session.Resolve(userRef);
                Assert.That(user.Identity.AccessFailedCount, Is.Zero);
                Assert.That(user.Identity.LockoutEnd, Is.Null);
            });
        }

        [Test]
        public async Task Command_handlers_receive_the_fixture_clock()
        {
            var timeProvider = await When((scope, _) =>
                Task.FromResult(scope.Resolve<CommandHandlerBase.IDependencies>().TimeProvider));

            Assert.That(timeProvider, Is.SameAs(this.Time));
        }

        [Test]
        public async Task Repeated_failed_AuthenticateUser_locks_the_account_until_lockout_expires()
        {
            var email = EmailAddress.ParseOrThrow("elo@melo.com");
            var username = Username.CreateOrThrow(email);

            var userRef = await Given(async s =>
            {
                var identity = new UserIdentity(new UsernameAndPasswordCredentials(username, "password"));
                return await s.Save(new User(identity, email));
            });

            for (var i = 0; i < LockoutPolicy.Default.MaxFailedAttempts; i++)
            {
                Assert.That(await When(new AuthenticateUser(new UsernameAndPasswordCredentials(username, "wrong password"))), Is.Null);
            }

            await Then(async session =>
            {
                var user = await session.Resolve(userRef);
                Assert.That(user.Identity.IsLockedOut(this.Time), Is.True);
                Assert.That(user.Identity.LockoutEnd, Is.EqualTo(this.Time.GetUtcNow() + LockoutPolicy.Default.LockoutDuration).Within(TimeSpan.FromSeconds(1)), "stored with second precision");
            });

            Assert.That(await When(new AuthenticateUser(new UsernameAndPasswordCredentials(username, "password"))), Is.Null,
                "correct password is rejected while locked out");

            this.Time.Advance(LockoutPolicy.Default.LockoutDuration);

            Assert.That(await When(new AuthenticateUser(new UsernameAndPasswordCredentials(username, "password"))), Is.EqualTo(userRef));

            await Then(async session =>
            {
                var user = await session.Resolve(userRef);
                Assert.That(user.Identity.AccessFailedCount, Is.Zero);
                Assert.That(user.Identity.LockoutEnd, Is.Null);
            });
        }

    }
}
