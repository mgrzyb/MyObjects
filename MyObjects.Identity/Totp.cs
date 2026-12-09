using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace MyObjects.Identity;

/// <summary>
/// Hand-rolled TOTP (RFC 6238) on top of HOTP (RFC 4226), HMAC-SHA1, 30 second period.
/// </summary>
public static class Totp
{
    public const int DefaultDigits = 6;
    public const int PeriodSeconds = 30;
    public const int SecretLengthBytes = 20;

    /// <summary>Number of time steps accepted before and after the current one, to tolerate clock drift.</summary>
    public const int AllowedDriftSteps = 1;

    public static byte[] GenerateSecret() => RandomNumberGenerator.GetBytes(SecretLengthBytes);

    public static long GetTimeStep(DateTimeOffset time) => time.ToUnixTimeSeconds() / PeriodSeconds;

    /// <summary>HOTP value for the given counter (RFC 4226 section 5.3).</summary>
    public static string ComputeCode(byte[] secret, long counter, int digits = DefaultDigits)
    {
        if (digits is < 6 or > 9)
            throw new ArgumentOutOfRangeException(nameof(digits));

        Span<byte> counterBytes = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(counterBytes, counter);

        Span<byte> hash = stackalloc byte[HMACSHA1.HashSizeInBytes];
        HMACSHA1.HashData(secret, counterBytes, hash);

        var offset = hash[^1] & 0x0F;
        var binary = ((hash[offset] & 0x7F) << 24)
                     | (hash[offset + 1] << 16)
                     | (hash[offset + 2] << 8)
                     | hash[offset + 3];

        var otp = binary % Pow10(digits);
        return otp.ToString().PadLeft(digits, '0');
    }

    public static string ComputeCode(byte[] secret, DateTimeOffset time, int digits = DefaultDigits)
        => ComputeCode(secret, GetTimeStep(time), digits);

    /// <summary>
    /// Verifies <paramref name="code"/> against the current time step ± <see cref="AllowedDriftSteps"/>.
    /// Steps at or before <paramref name="lastUsedStep"/> are rejected to prevent replay.
    /// </summary>
    public static bool TryVerify(byte[] secret, string? code, DateTimeOffset now, long? lastUsedStep, out long matchedStep)
    {
        matchedStep = 0;
        if (string.IsNullOrWhiteSpace(code))
            return false;

        code = code.Replace(" ", "").Trim();
        if (code.Length != DefaultDigits || !code.All(char.IsAsciiDigit))
            return false;

        var codeBytes = Encoding.ASCII.GetBytes(code);
        var currentStep = GetTimeStep(now);
        var matched = false;

        // Check every candidate step (no early exit) to keep timing independent of which step matched.
        for (var step = currentStep - AllowedDriftSteps; step <= currentStep + AllowedDriftSteps; step++)
        {
            if (lastUsedStep.HasValue && step <= lastUsedStep.Value)
                continue;

            var expected = Encoding.ASCII.GetBytes(ComputeCode(secret, step));
            if (CryptographicOperations.FixedTimeEquals(expected, codeBytes) && !matched)
            {
                matched = true;
                matchedStep = step;
            }
        }

        return matched;
    }

    /// <summary>Key URI for authenticator apps (https://github.com/google/google-authenticator/wiki/Key-Uri-Format).</summary>
    public static string BuildOtpAuthUri(string issuer, string accountName, byte[] secret)
    {
        var label = Uri.EscapeDataString(issuer) + ":" + Uri.EscapeDataString(accountName);
        return $"otpauth://totp/{label}" +
               $"?secret={Base32.Encode(secret)}" +
               $"&issuer={Uri.EscapeDataString(issuer)}" +
               $"&algorithm=SHA1&digits={DefaultDigits}&period={PeriodSeconds}";
    }

    private static int Pow10(int n)
    {
        var result = 1;
        for (var i = 0; i < n; i++) result *= 10;
        return result;
    }
}
