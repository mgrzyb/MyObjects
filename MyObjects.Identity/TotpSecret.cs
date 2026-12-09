namespace MyObjects.Identity;

/// <summary>
/// TOTP shared secret. Raw value is the Base32-encoded key; it is encrypted at rest via <see cref="IProtectedOpaqueString{T}"/>.
/// </summary>
public class TotpSecret : OpaqueStringBase<TotpSecret>, IProtectedOpaqueString<TotpSecret>
{
    /// <summary>Length of the stored (protected) column, not of the plaintext.</summary>
    public static int MaxLength => 1024;

    public static bool TryCreateFromRawValue(string? rawValue, out TotpSecret value)
    {
        if (string.IsNullOrWhiteSpace(rawValue)
            || !Base32.TryDecode(rawValue, out var bytes)
            || bytes.Length == 0)
        {
            value = null!;
            return false;
        }

        value = new TotpSecret(rawValue);
        return true;
    }

    public static TotpSecret Generate() => new(Base32.Encode(Totp.GenerateSecret()));

    private TotpSecret(string value) : base(value)
    {
    }

    public byte[] GetBytes() => Base32.Decode(this.AsRawValue());

    public override string ToString() => "TotpSecret(***)";
}
