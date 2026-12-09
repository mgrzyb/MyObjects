using NHibernate.Linq;
using System.Linq.Expressions;

namespace MyObjects.Identity
{
    public class UsernameAndPasswordCredentials 
    {
        public Username Username { get; set; }
        public string Password { get; set; }

        /// <summary>TOTP code; required only when two-factor authentication is enabled.</summary>
        public string? TwoFactorCode { get; set; }

        public UsernameAndPasswordCredentials()
        {
        }

        public UsernameAndPasswordCredentials(Username username, string password, string? twoFactorCode = null)
        {
            this.Username = username;
            this.Password = password;
            this.TwoFactorCode = twoFactorCode;
        }
        
        public Expression<Func<T, bool>> GetPrincipalPredicate<T>() where T: IHasIdentity
        {
            return ui => ui.Identity.NormalizedUsername == this.Username.Normalize() && ui.Identity.AuthenticationMethods
                .OfType<PasswordAuthenticationMethod>().Any();
        }
    }
}
