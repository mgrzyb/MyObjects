using System;

namespace MyObjects;

public interface IOpaqueString<T> : IOpaqueValue<T, string>
{
    static abstract int MaxLength { get; }
}

public abstract class OpaqueStringBase<T>(string value)
{
    private readonly string value = value;

    public override string ToString()
    {
        return this.value;
    }

    public string AsRawValue()
    {
        return this.value;
    }

    protected bool Equals(OpaqueStringBase<T> other)
    {
        return this.value == other.value;
    }

    public override bool Equals(object? obj)
    {
        if (obj is null) return false;
        if (ReferenceEquals(this, obj)) return true;
        if (obj.GetType() != this.GetType()) return false;
        return this.Equals((OpaqueStringBase<T>)obj);
    }

    public override int GetHashCode()
    {
        return this.value.GetHashCode();
    }
    
    public static implicit operator string(OpaqueStringBase<T> opaqueString)
    {
        return opaqueString.AsRawValue();
    }
    
}
