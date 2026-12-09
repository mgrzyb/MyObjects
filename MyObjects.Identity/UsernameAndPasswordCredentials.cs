using NHibernate.Linq;
using System.Linq.Expressions;

namespace MyObjects.Identity
{
    public class UsernameAndPasswordCredentials 
    {
        public string Username { get; set; }
        public string Password { get; set; }

        /// <summary>TOTP code; required only when two-factor authentication is enabled.</summary>
        public string? TwoFactorCode { get; set; }

        public UsernameAndPasswordCredentials()
        {
        }

        public UsernameAndPasswordCredentials(string username, string password, string? twoFactorCode = null)
        {
            this.Username = username;
            this.Password = password;
            this.TwoFactorCode = twoFactorCode;
        }
        
        public Expression<Func<T, bool>> GetPrincipalPredicate<T>() where T: IHasIdentity
        {
            if (NormalizedUserIdentifier.TryCreateFromRawValue(this.Username, out var normalized))
            {
                return ui => ui.Identity.NormalizedUsername == normalized && ui.Identity.AuthenticationMethods
                    .OfType<PasswordAuthenticationMethod>().Any();
            }
            
            return ui => false;
        }
    }
}
