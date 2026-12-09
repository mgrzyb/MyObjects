using System.Text;
using MyObjects.NHibernate;

namespace MyObjects.Testing.NHibernate;

/// <summary>
/// Reversible, NOT secure <see cref="IValueProtector"/> for tests: stored values are visibly different from plaintext.
/// </summary>
public class TestValueProtector : IValueProtector
{
    public const string Prefix = "test-protected:";

    public string Protect(string plaintext) => Prefix + Convert.ToBase64String(Encoding.UTF8.GetBytes(plaintext));

    public string Unprotect(string protectedValue)
    {
        if (!protectedValue.StartsWith(Prefix, StringComparison.Ordinal))
            throw new FormatException("Value was not protected by " + nameof(TestValueProtector) + ".");

        return Encoding.UTF8.GetString(Convert.FromBase64String(protectedValue[Prefix.Length..]));
    }
}
