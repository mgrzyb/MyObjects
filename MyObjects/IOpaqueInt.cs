using System;

namespace MyObjects;

public interface IOpaqueInt<T> : IOpaqueValue<T, int?>
{
}

public abstract class OpaqueIntBase<T>(int value)
{
    private readonly int value = value;

    public override string ToString()
    {
        return this.value.ToString();
    }

    public int? AsRawValue()
    {
        return this.value;
    }

    protected bool Equals(OpaqueIntBase<T> other)
    {
        return this.value == other.value;
    }

    public override bool Equals(object? obj)
    {
        if (obj is null) return false;
        if (ReferenceEquals(this, obj)) return true;
        if (obj.GetType() != this.GetType()) return false;
        return this.Equals((OpaqueIntBase<T>)obj);
    }

    public override int GetHashCode()
    {
        return this.value.GetHashCode();
    }
}
