using Microsoft.AspNetCore.DataProtection;
using MyObjects.NHibernate;

namespace MyObjects.Identity;

/// <summary>
/// <see cref="IValueProtector"/> backed by ASP.NET Core Data Protection.
/// </summary>
public class DataProtectionValueProtector(IDataProtectionProvider provider, string purpose = DataProtectionValueProtector.DefaultPurpose)
    : IValueProtector
{
    public const string DefaultPurpose = "MyObjects.ProtectedValues";

    private readonly IDataProtector protector = provider.CreateProtector(purpose);

    public string Protect(string plaintext) => this.protector.Protect(plaintext);

    public string Unprotect(string protectedValue) => this.protector.Unprotect(protectedValue);
}
