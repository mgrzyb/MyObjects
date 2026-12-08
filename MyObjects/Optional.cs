using System;

namespace MyObjects;

public readonly struct Optional<T>
{
    public bool IsSet { get; }
    public T Value { get; }

    public Optional()
    {
        this.IsSet = false;
        this.Value = default!;
    }

    public Optional(T value)
    {
        this.IsSet = true;
        this.Value = value;
    }
    
    public void IfIsSet(Action<T> action)
    {
        if (this.IsSet)
            action(this.Value);
    }

    public static implicit operator Optional<T>(T value) => new(value);
}