namespace MyObjects;

public interface IOpaqueValue<TValue, TRawValue>
{
    static abstract bool TryCreateFromRawValue(TRawValue? s, out TValue value);
    TRawValue AsRawValue();
}