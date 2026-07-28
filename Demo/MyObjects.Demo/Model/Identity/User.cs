using MyObjects.Identity;

namespace MyObjects.Demo.Model.Identity;

public partial class User : AggregateRoot, IHasIdentity
{
    public virtual UserIdentity Identity { get; protected set; }

    public User(UserIdentity identity)
    {
        this.Identity = identity;
    }
    
}