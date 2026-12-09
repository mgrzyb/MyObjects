namespace MyObjects.Identity;

public interface IAuthenticationMethod<in T>
{
    Task<AuthenticationResult> VerifyCredentials(T credentials, TimeProvider timeProvider);
}

public abstract class AuthenticationMethod : Entity
{
    protected AuthenticationMethod()
    {
    }
}