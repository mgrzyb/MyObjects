using Microsoft.AspNetCore.Identity;

namespace MyObjects.Identity;

public class NormalizedUserIdentifier : OpaqueStringBase<NormalizedUserIdentifier>, IOpaqueString<NormalizedUserIdentifier>
{
    public static int MaxLength => 256;

    private static readonly ILookupNormalizer Normalizer = new UpperInvariantLookupNormalizer();

    public static NormalizedUserIdentifier CreateOrThrow(string rawValue)
    {
        if (!TryCreateFromRawValue(rawValue, out var username))
        {
            throw new ArgumentException("Invalid username", nameof(rawValue));
        }

        return username;
    }
        
    public static bool TryCreateFromRawValue(string? rawValue, out NormalizedUserIdentifier username)
    {
        if (string.IsNullOrWhiteSpace(rawValue))
        {
            username = null!;
            return false;
        }

        username = new NormalizedUserIdentifier(Normalizer.NormalizeName(rawValue.Trim()));
        return true;
    }
        
    private NormalizedUserIdentifier(string value) : base(value)
    {
    }
}