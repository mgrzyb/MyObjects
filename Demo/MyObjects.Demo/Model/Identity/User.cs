using MyObjects.Identity;

namespace MyObjects.Demo.Model.Identity;

public class User : AggregateRoot, IHasIdentity
{
    public virtual UserIdentity Identity { get; protected set; }

    protected User()
    {
    }

    public User(UserIdentity identity)
    {
        this.Identity = identity;
    }
    
}