using System.Linq.Expressions;
using Microsoft.AspNetCore.Identity;
using MyObjects.NHibernate;

namespace MyObjects.Identity
{
    public interface IHasIdentity
    {
        UserIdentity Identity { get; }
    }

    public class Username : OpaqueStringBase<Username>
    {
        private static readonly ILookupNormalizer UsernameNormalizer = new UpperInvariantLookupNormalizer();

        public static Username CreateOrThrow(string rawValue)
        {
            if (!TryCreateFromRawValue(rawValue, out var username))
            {
                throw new ArgumentException("Invalid username", nameof(rawValue));
            }

            return username;
        }
        
        public static bool TryCreateFromRawValue(string? rawValue, out Username? username)
        {
            if (string.IsNullOrWhiteSpace(rawValue))
            {
                username = null;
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

        public async virtual Task<AuthenticationResult> VerifyCredentials<TCredentials>(TCredentials credentials)
        {
            var methods = await this.AuthenticationMethods.Initialized(methods => methods.OfType<IAuthenticationMethod<TCredentials>>());

            var twoFactorRequired = false;
            foreach (var method in methods)
            {
                var result = await method.VerifyCredentials(credentials);
                if (result == AuthenticationResult.Succeeded)
                {
                    // this.Publish(new UserIdentityVerified(this, method.GetType().Name));
                    return AuthenticationResult.Succeeded;
                }

                if (result == AuthenticationResult.TwoFactorRequired)
                    twoFactorRequired = true;
            }

            // this.Publish(new UserIdentityVerificationFailed(this, method.GetType().Name, "Invalid credentials"));
            return twoFactorRequired ? AuthenticationResult.TwoFactorRequired : AuthenticationResult.Failed;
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