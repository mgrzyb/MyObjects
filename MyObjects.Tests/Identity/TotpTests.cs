using System;
using System.Text;
using MyObjects.Identity;
using NUnit.Framework;

namespace MyObjects.Tests.Identity;

public class TotpTests
{
    // RFC 4226 Appendix D / RFC 6238 Appendix B SHA1 seed.
    private static readonly byte[] RfcSecret = Encoding.ASCII.GetBytes("12345678901234567890");

    [TestCase(0, "755224")]
    [TestCase(1, "287082")]
    [TestCase(2, "359152")]
    [TestCase(3, "969429")]
    [TestCase(4, "338314")]
    [TestCase(5, "254676")]
    [TestCase(6, "287922")]
    [TestCase(7, "162583")]
    [TestCase(8, "399871")]
    [TestCase(9, "520489")]
    public void Hotp_matches_RFC4226_test_vectors(long counter, string expected)
    {
        Assert.That(Totp.ComputeCode(RfcSecret, counter), Is.EqualTo(expected));
    }

    [TestCase(59L, "94287082")]
    [TestCase(1111111109L, "07081804")]
    [TestCase(1111111111L, "14050471")]
    [TestCase(1234567890L, "89005924")]
    [TestCase(2000000000L, "69279037")]
    [TestCase(20000000000L, "65353130")]
    public void Totp_matches_RFC6238_SHA1_test_vectors(long unixTime, string expected)
    {
        var time = DateTimeOffset.FromUnixTimeSeconds(unixTime);
        Assert.That(Totp.ComputeCode(RfcSecret, time, digits: 8), Is.EqualTo(expected));
    }

    [TestCase("", "")]
    [TestCase("f", "MY")]
    [TestCase("fo", "MZXQ")]
    [TestCase("foo", "MZXW6")]
    [TestCase("foob", "MZXW6YQ")]
    [TestCase("fooba", "MZXW6YTB")]
    [TestCase("foobar", "MZXW6YTBOI")]
    public void Base32_matches_RFC4648_test_vectors(string plain, string encoded)
    {
        Assert.That(Base32.Encode(Encoding.ASCII.GetBytes(plain)), Is.EqualTo(encoded));
        Assert.That(Base32.Decode(encoded), Is.EqualTo(Encoding.ASCII.GetBytes(plain)));
    }

    [Test]
    public void Base32_decode_ignores_case_padding_and_spaces()
    {
        Assert.That(Base32.Decode("mzxw 6ytb oi======"), Is.EqualTo(Encoding.ASCII.GetBytes("foobar")));
    }

    [Test]
    public void Base32_decode_rejects_invalid_characters()
    {
        Assert.That(Base32.TryDecode("MZXW1", out _), Is.False);
    }

    [Test]
    public void Base32_round_trips_random_secret()
    {
        var secret = Totp.GenerateSecret();
        Assert.That(Base32.Decode(Base32.Encode(secret)), Is.EqualTo(secret));
    }

    [TestCase(-1)]
    [TestCase(0)]
    [TestCase(1)]
    public void TryVerify_accepts_codes_within_drift_window(int stepOffset)
    {
        var now = DateTimeOffset.FromUnixTimeSeconds(1_700_000_000);
        var step = Totp.GetTimeStep(now) + stepOffset;

        var ok = Totp.TryVerify(RfcSecret, Totp.ComputeCode(RfcSecret, step), now, null, out var matched);

        Assert.That(ok, Is.True);
        Assert.That(matched, Is.EqualTo(step));
    }

    [TestCase(-2)]
    [TestCase(2)]
    public void TryVerify_rejects_codes_outside_drift_window(int stepOffset)
    {
        var now = DateTimeOffset.FromUnixTimeSeconds(1_700_000_000);
        var code = Totp.ComputeCode(RfcSecret, Totp.GetTimeStep(now) + stepOffset);

        Assert.That(Totp.TryVerify(RfcSecret, code, now, null, out _), Is.False);
    }

    [Test]
    public void TryVerify_rejects_replayed_step()
    {
        var now = DateTimeOffset.FromUnixTimeSeconds(1_700_000_000);
        var step = Totp.GetTimeStep(now);
        var code = Totp.ComputeCode(RfcSecret, step);

        Assert.That(Totp.TryVerify(RfcSecret, code, now, lastUsedStep: step, out _), Is.False);
        Assert.That(Totp.TryVerify(RfcSecret, code, now, lastUsedStep: step - 1, out _), Is.True);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("12345")]
    [TestCase("1234567")]
    [TestCase("abcdef")]
    public void TryVerify_rejects_malformed_codes(string? code)
    {
        Assert.That(Totp.TryVerify(RfcSecret, code, DateTimeOffset.UtcNow, null, out _), Is.False);
    }

    [Test]
    public void OtpAuthUri_contains_secret_and_issuer()
    {
        var uri = Totp.BuildOtpAuthUri("My App", "user@example.com", Encoding.ASCII.GetBytes("foobar"));

        Assert.That(uri, Is.EqualTo(
            "otpauth://totp/My%20App:user%40example.com?secret=MZXW6YTBOI&issuer=My%20App&algorithm=SHA1&digits=6&period=30"));
    }
}
