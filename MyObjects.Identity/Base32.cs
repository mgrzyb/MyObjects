using System.Text;

namespace MyObjects.Identity;

/// <summary>
/// RFC 4648 Base32 (no padding on output; padding, whitespace and case are ignored on input).
/// </summary>
internal static class Base32
{
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    public static string Encode(ReadOnlySpan<byte> data)
    {
        var sb = new StringBuilder((data.Length * 8 + 4) / 5);
        int buffer = 0, bitsInBuffer = 0;

        foreach (var b in data)
        {
            buffer = (buffer << 8) | b;
            bitsInBuffer += 8;
            while (bitsInBuffer >= 5)
            {
                bitsInBuffer -= 5;
                sb.Append(Alphabet[(buffer >> bitsInBuffer) & 0x1F]);
            }
        }

        if (bitsInBuffer > 0)
            sb.Append(Alphabet[(buffer << (5 - bitsInBuffer)) & 0x1F]);

        return sb.ToString();
    }

    public static bool TryDecode(string? input, out byte[] result)
    {
        result = [];
        if (input == null)
            return false;

        var output = new List<byte>(input.Length * 5 / 8);
        int buffer = 0, bitsInBuffer = 0;

        foreach (var ch in input)
        {
            if (ch == '=' || ch == ' ' || ch == '-')
                continue;

            var value = Alphabet.IndexOf(char.ToUpperInvariant(ch));
            if (value < 0)
                return false;

            buffer = (buffer << 5) | value;
            bitsInBuffer += 5;
            if (bitsInBuffer >= 8)
            {
                bitsInBuffer -= 8;
                output.Add((byte)(buffer >> bitsInBuffer));
            }
        }

        result = output.ToArray();
        return true;
    }

    public static byte[] Decode(string input)
    {
        if (!TryDecode(input, out var result))
            throw new FormatException("Invalid Base32 string.");
        return result;
    }
}
