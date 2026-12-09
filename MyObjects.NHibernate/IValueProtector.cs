namespace MyObjects.NHibernate;

/// <summary>
/// Reversibly protects (encrypts) values persisted through <see cref="IProtectedOpaqueString{T}"/> columns.
/// </summary>
public interface IValueProtector
{
    string Protect(string plaintext);
    string Unprotect(string protectedValue);
}
