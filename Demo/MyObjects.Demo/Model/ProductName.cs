using System;

namespace MyObjects.Demo.Model;

public class ProductName : OpaqueStringBase<ProductName>, IOpaqueString<ProductName>
{
    public static int MaxLength => 100;

    public static ProductName ParseOrThrow(string s)
    {
        return TryCreateFromRawValue(s, out var value)
            ? value
            : throw new FormatException($"Invalid product name: {s}");
    }

    public static bool TryCreateFromRawValue(string? s, out ProductName value)
    {
        if (string.IsNullOrWhiteSpace(s))
        {
            value = null!;
            return false;
        }

        s = s.Trim();
        
        if (s.Length > MaxLength)
        {
            value = null!;
            return false;
        }
        
        value = new ProductName(s);
        return true;
    }

    private ProductName(string value) : base(value)
    {
    }
}