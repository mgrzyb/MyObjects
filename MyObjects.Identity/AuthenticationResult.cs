namespace MyObjects.Identity;

public enum AuthenticationResult
{
    Failed,
    Succeeded,
    TwoFactorRequired,
    LockedOut
}
