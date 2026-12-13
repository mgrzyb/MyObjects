using System.Linq.Expressions;
using Microsoft.AspNetCore.Identity;
using MyObjects.NHibernate;

namespace MyObjects.Identity
{
    public interface IHasIdentity
    {
        UserIdentity Identity { get; }
    }

    public class UserIdentity
    {
        private static readonly ILookupNormalizer usernameNormalizer = new UpperInvariantLookupNormalizer();
        public static string NormalizeUsername(string username)
        {
            return usernameNormalizer.NormalizeName(username.Trim());
        }

        public static Expression<Func<T, bool>> MatchPrincipalByUsername<T>(string username) where T : IHasIdentity
        {
            var normalized = NormalizeUsername(username);
            return u => u.Identity.NormalizedUsername == normalized;
        }

        public static Expression<Func<T, bool>> MatchPrincipalByPasswordResetToken<T>(string token) where T : IHasIdentity
        {
            return u => u.Identity.AuthenticationMethods.OfType<PasswordAuthenticationMethod>().Any(m => m.PasswordResetToken == token);
        }

        [Unique]
        public virtual string Username { get; protected set; }

        [Unique]
        public virtual string NormalizedUsername { get; protected set; }


        private readonly ICollection<AuthenticationMethod> authenticationMethods = new List<AuthenticationMethod>();
        public virtual IEnumerable<AuthenticationMethod> AuthenticationMethods => this.authenticationMethods;

        protected UserIdentity()
        {
        }

        public UserIdentity(UsernameAndPasswordCredentials credentials) : this(credentials.Username, credentials.Password)
        {
        }

        public UserIdentity(string username, string passwordHash)
        {
            this.Username = username;
            this.NormalizedUsername = NormalizeUsername(username);

            this.AddPasswordAuthenticationMethod(passwordHash);
        }

        public virtual async Task<bool> VerifyCredentials<TCreds>(TCreds creds)
        {
            var method = (await this.AuthenticationMethods.Initialized()).OfType<IAuthenticationMethod<TCreds>>().FirstOrDefault();
            if (method == null)
                return false;

            if (await method.VerifyCredentials(creds))
            {
                // this.Publish(new UserIdentityVerified(this, method.GetType().Name));
                return true;
            }
            else
            {
                // this.Publish(new UserIdentityVerificationFailed(this, method.GetType().Name, "Invalid credentials"));
                return false;
            }
        }

        public virtual PasswordAuthenticationMethod AddPasswordAuthenticationMethod(string password)
        {
            var login = new PasswordAuthenticationMethod(password);
            this.authenticationMethods.Add(login);
            return login;
        }

        public virtual void ChangePassword(string newPassword)
        {
            var passwordMethod = this.authenticationMethods.OfType<PasswordAuthenticationMethod>().FirstOrDefault();
            if (passwordMethod == null)
            {
                throw new InvalidOperationException("No password authentication method found.");
            }

            passwordMethod.ChangePassword(newPassword);
        }

        public virtual string CreatePasswordResetToken()
        {
            var passwordMethod = this.authenticationMethods.OfType<PasswordAuthenticationMethod>().FirstOrDefault();
            if (passwordMethod == null)
            {
                throw new InvalidOperationException("No password authentication method found.");
            }

            return passwordMethod.CreatePasswordResetToken();
        }

        public virtual bool ConsumePasswordResetToken(string token)
        {
            var passwordMethod = this.authenticationMethods.OfType<PasswordAuthenticationMethod>().FirstOrDefault();
            if (passwordMethod == null)
            {
                throw new InvalidOperationException("No password authentication method found.");
            }

            return passwordMethod.ConsumePasswordResetToken(token);
        }

        public virtual void ChangeUsername(string newUsername)
        {
            this.Username = newUsername;
            this.NormalizedUsername = NormalizeUsername(newUsername);
        }
    }

    public interface IAuthenticationMethod<T>
    {
        Task<bool> VerifyCredentials(T credentials);
    }

    public abstract class AuthenticationMethod : Entity
    {
        protected AuthenticationMethod()
        {
        }
    }

}