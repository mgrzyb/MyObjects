using System.Linq;
using MyObjects.Identity;
using NHibernate.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace MyObjects.Demo.Model.Identity.Commands;

public class AuthenticateUser : Command<Reference<User>?>
{
    public UsernameAndPasswordCredentials Credentials { get; }

    public AuthenticateUser(UsernameAndPasswordCredentials credentials)
    {
        this.Credentials = credentials;
    }

    public class Handler : CommandHandler<AuthenticateUser, Reference<User>?>
    {

        public Handler(IDependencies dependencies) : base(dependencies) { }

        public override async Task<Reference<User>?> Handle(AuthenticateUser command, CancellationToken cancellationToken)
        {
            var user = await this.Session.Query<User>().SingleOrDefaultAsync(
                UserIdentity.MatchPrincipalByUsername<User>(command.Credentials.Username), 
                cancellationToken: cancellationToken);
            
            if (user == null)
                return null;

            var result = await user.Identity.VerifyCredentials(command.Credentials, this.TimeProvider);
            if (result != AuthenticationResult.Succeeded)
                return null;
            
            return user.GetReference();
        }
    }
}
