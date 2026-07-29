using System;

namespace MyObjects.Demo.Model;

public class EmailAddress : OpaqueString<EmailAddress>, IOpaqueString<EmailAddress>
{
    private static readonly EmailAddress Invalid = new EmailAddress("invalid");

    public static EmailAddress ParseOrThrow(string s)
    {
        return TryParseFromString(s, out var emailAddress) ? emailAddress : throw new FormatException($"Invalid email address: {s}");
    }

    public static bool TryParseFromString(string? s, out EmailAddress emailAddress)
    {
        if (string.IsNullOrWhiteSpace(s))
        {
            emailAddress = Invalid;
            return false;
        }

        if (!s.Contains("@"))
        {
            emailAddress = Invalid;
            return false;
        }
        
        emailAddress = new EmailAddress(s.Trim());
        return true;
    }

    private EmailAddress(string s) : base(s)
    {
    }

    public EmailAddress Normalize()
    {
        return new EmailAddress(this.ToString().ToUpperInvariant());
    }
}