using System.Linq.Expressions;
using Microsoft.AspNetCore.Identity;
using MyObjects.NHibernate;

namespace MyObjects.Identity
{
    public interface IHasIdentity
    {
        UserIdentity Identity { get; }
    }

    public class Username : OpaqueStringBase<Username>, IOpaqueString<Username>
    {
        public static int MaxLength => 256;

        private static readonly ILookupNormalizer UsernameNormalizer = new UpperInvariantLookupNormalizer();

        public static Username CreateOrThrow(string rawValue)
        {
            if (!TryCreateFromRawValue(rawValue, out var username))
            {
                throw new ArgumentException("Invalid username", nameof(rawValue));
            }

            return username;
        }
        
        public static bool TryCreateFromRawValue(string? rawValue, out Username username)
        {
            if (string.IsNullOrWhiteSpace(rawValue) || rawValue.Trim().Length > MaxLength)
            {
                username = null!;
                return false;
            }

            username = new Username(rawValue.Trim());
            return true;
        }
        
        private Username(string value) : base(value)
        {
        }
        
        public Username Normalize()
        {
            return new Username(UsernameNormalizer.NormalizeName(this.ToString()));
        }
    }

    public class UserIdentity
    {
        public static Expression<Func<T, bool>> MatchPrincipalByUsername<T>(Username username) where T : IHasIdentity
        {
            var normalized = username.Normalize();
            return u => u.Identity.NormalizedUsername == normalized;
        }

        public static Expression<Func<T, bool>> MatchPrincipalByPasswordResetToken<T>(string token) where T : IHasIdentity
        {
            var tokenHash = PasswordAuthenticationMethod.HashPasswordResetToken(token);
            return u => u.Identity.AuthenticationMethods.OfType<PasswordAuthenticationMethod>().Any(m => m.PasswordResetTokenHash == tokenHash);
        }

        [Unique]
        public virtual Username Username { get; protected set; }

        [Unique]
        public virtual Username NormalizedUsername { get; protected set; }


        /// <summary>Consecutive failed authentication attempts since the last success or lockout.</summary>
        public virtual int AccessFailedCount { get; protected set; }

        /// <summary>End of the current (or most recent) lockout; <c>null</c> when the identity has not been locked out.</summary>
        public virtual DateTimeOffset? LockoutEnd { get; protected set; }

        private readonly ILazyLoadedCollection<AuthenticationMethod> authenticationMethods = new LazyLoadedCollection<AuthenticationMethod>();
        public virtual ILazyLoadedEnumerable<AuthenticationMethod> AuthenticationMethods => this.authenticationMethods;

        protected UserIdentity()
        {
        }

        public UserIdentity(UsernameAndPasswordCredentials credentials) : this(credentials.Username, credentials.Password)
        {
        }

        public UserIdentity(Username username, string passwordHash)
        {
            this.Username = username;
            this.NormalizedUsername = username.Normalize();

            this.AddPasswordAuthenticationMethod(passwordHash);
        }

        public virtual bool IsLockedOut(TimeProvider timeProvider)
        {
            return this.LockoutEnd > timeProvider.GetUtcNow();
        }

        /// <summary>Clears the failed-attempt counter and any active lockout.</summary>
        public virtual void Unlock()
        {
            this.AccessFailedCount = 0;
            this.LockoutEnd = null;
        }

        /// <summary>
        /// Verifies the credentials against the matching authentication methods, counting consecutive failures.
        /// Reaching <see cref="LockoutPolicy.MaxFailedAttempts"/> locks the identity for
        /// <see cref="LockoutPolicy.LockoutDuration"/>; while locked out, credentials are not checked at all and
        /// <see cref="AuthenticationResult.LockedOut"/> is returned.
        /// </summary>
        public async virtual Task<AuthenticationResult> VerifyCredentials<TCredentials>(TCredentials credentials, TimeProvider timeProvider, LockoutPolicy? lockoutPolicy = null)
        {
            lockoutPolicy ??= LockoutPolicy.Default;
            var now = timeProvider.GetUtcNow();

            if (this.LockoutEnd > now)
                return AuthenticationResult.LockedOut;

            if (this.LockoutEnd != null)
                this.Unlock();

            var methods = await this.AuthenticationMethods.Initialized(methods => methods.OfType<IAuthenticationMethod<TCredentials>>());

            var twoFactorRequired = false;
            foreach (var method in methods)
            {
                var result = await method.VerifyCredentials(credentials, timeProvider);
                if (result == AuthenticationResult.Succeeded)
                {
                    // this.Publish(new UserIdentityVerified(this, method.GetType().Name));
                    this.Unlock();
                    return AuthenticationResult.Succeeded;
                }

                if (result == AuthenticationResult.TwoFactorRequired)
                    twoFactorRequired = true;
            }

            // The counter is deliberately not reset here: otherwise alternating "password only" and
            // "password + guessed code" attempts would allow unlimited TOTP guessing.
            if (twoFactorRequired)
                return AuthenticationResult.TwoFactorRequired;

            // this.Publish(new UserIdentityVerificationFailed(this, method.GetType().Name, "Invalid credentials"));
            this.AccessFailedCount++;
            if (this.AccessFailedCount >= lockoutPolicy.MaxFailedAttempts)
            {
                this.AccessFailedCount = 0;
                this.LockoutEnd = now + lockoutPolicy.LockoutDuration;
                return AuthenticationResult.LockedOut;
            }

            return AuthenticationResult.Failed;
        }

        public virtual PasswordAuthenticationMethod AddPasswordAuthenticationMethod(string password)
        {
            var login = new PasswordAuthenticationMethod(password);
            this.authenticationMethods.Add(login);
            return login;
        }

        /// <summary>
        /// Returns the identity's password authentication method, awaiting collection initialization
        /// so a lazy NHibernate collection is never loaded synchronously.
        /// </summary>
        /// <exception cref="InvalidOperationException">The identity has no password authentication method.</exception>
        public async virtual Task<PasswordAuthenticationMethod> GetPasswordAuthenticationMethod()
        {
            var passwordMethod = await this.AuthenticationMethods.Initialized(methods => methods.OfType<PasswordAuthenticationMethod>().FirstOrDefault());
            if (passwordMethod == null)
            {
                throw new InvalidOperationException("No password authentication method found.");
            }

            return passwordMethod;
        }
    }
}