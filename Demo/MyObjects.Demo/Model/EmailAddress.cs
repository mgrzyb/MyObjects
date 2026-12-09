using System;
using MyObjects.Identity;

namespace MyObjects.Demo.Model;

public class EmailAddress : OpaqueStringBase<EmailAddress>, IOpaqueString<EmailAddress>
{
    public static int MaxLength => 255;

    private static readonly EmailAddress Invalid = new EmailAddress("invalid");

    public static EmailAddress ParseOrThrow(string s)
    {
        return TryCreateFromRawValue(s, out var emailAddress)
            ? emailAddress
            : throw new FormatException($"Invalid email address: {s}");
    }

    public static bool TryCreateFromRawValue(string? s, out EmailAddress emailAddress)
    {
        if (string.IsNullOrWhiteSpace(s))
        {
            emailAddress = Invalid;
            return false;
        }

        s = s.Trim();

        if (s.Length > MaxLength || !s.Contains('@'))
        {
            emailAddress = Invalid;
            return false;
        }

        emailAddress = new EmailAddress(s);
        return true;
    }

    private EmailAddress(string s) : base(s)
    {
    }

    public NormalizedUserIdentifier Normalize()
    {
        return NormalizedUserIdentifier.CreateOrThrow(this.ToString());
    }
}