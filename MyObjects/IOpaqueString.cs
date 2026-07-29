namespace MyObjects;

public interface IOpaqueString<T>
{
    static abstract bool TryParseFromString(string? s, out T value);
    string AsString();
}

public abstract class OpaqueString<T>(string value)
{
    private readonly string value = value;

    public override string ToString()
    {
        return this.value;
    }

    public string AsString()
    {
        return this.value;
    }

    protected bool Equals(OpaqueString<T> other)
    {
        return this.value == other.value;
    }

    public override bool Equals(object? obj)
    {
        if (obj is null) return false;
        if (ReferenceEquals(this, obj)) return true;
        if (obj.GetType() != this.GetType()) return false;
        return this.Equals((OpaqueString<T>)obj);
    }

    public override int GetHashCode()
    {
        return this.value.GetHashCode();
    }
    
    public static implicit operator string(OpaqueString<T> opaqueString)
    {
        return opaqueString.AsString();
    }
    
}
