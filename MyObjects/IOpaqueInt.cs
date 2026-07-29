namespace MyObjects;

public interface IOpaqueInt<T>
{
    static abstract bool TryCreateFromInt(int? s, out T value);
    int AsInt();
}

public abstract class OpaqueInt<T>(int value)
{
    private readonly int value = value;

    public override string ToString()
    {
        return this.value.ToString();
    }

    public int AsInt()
    {
        return this.value;
    }

    protected bool Equals(OpaqueInt<T> other)
    {
        return this.value == other.value;
    }

    public override bool Equals(object? obj)
    {
        if (obj is null) return false;
        if (ReferenceEquals(this, obj)) return true;
        if (obj.GetType() != this.GetType()) return false;
        return this.Equals((OpaqueInt<T>)obj);
    }

    public override int GetHashCode()
    {
        return this.value.GetHashCode();
    }
}
