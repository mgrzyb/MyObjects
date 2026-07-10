using NHibernate.Linq;
using System.Linq.Expressions;

namespace MyObjects.Identity
{
    public class UsernameAndPasswordCredentials 
    {
        public string Username { get; set; }
        public string Password { get; set; }

        public UsernameAndPasswordCredentials()
        {
        }

        public UsernameAndPasswordCredentials(string username, string password)
        {
            this.Username = username;
            this.Password = password;
        }
        
        public Expression<Func<T, bool>> GetPredicate<T>() where T: IHasIdentity
        {
            return ui => ui.Identity.NormalizedUsername == UserIdentity.NormalizeUsername(this.Username) && ui.Identity.AuthenticationMethods
                .OfType<PasswordAuthenticationMethod>().Any();
        }
    }
}
