using MyObjects.Identity;

namespace MyObjects.Demo.Model.Identity;

public partial class User : AggregateRoot, IHasIdentity
{
    public virtual UserIdentity Identity { get; protected set; }
    public virtual EmailAddress Email { get; protected set; }

    public User(UserIdentity identity, EmailAddress email)
    {
        this.Identity = identity;
        this.Email = email;
    }
    
}