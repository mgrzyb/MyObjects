namespace MyObjects;

public class DtoBinder
{
    public bool HasErrors { get; private set; }
    
    public TValue TryBind<TValue>(EntityPropertyMetadata<TValue> metadata, TValue value)
    {
        if (!metadata.TryValidate(value))
        {
            this.HasErrors = true;
            return default;
        }
        
        return value;
    }

    public Optional<TValue> TryBind<TValue>(EntityPropertyMetadata<TValue> metadata, Optional<TValue> value)
    {
        if (value.IsSet == false)
        {
            return new Optional<TValue>();
        }

        if (!metadata.TryValidate(value.Value))
        {
            this.HasErrors = true;
            return new Optional<TValue>();
        }
        
        return value;
    }

    public TValue TryBind<TValue, TRawValue>(EntityPropertyMetadata<TValue> metadata, TRawValue rawValue) where TValue : IOpaqueValue<TValue, TRawValue>
    {
        if (!TValue.TryCreateFromRawValue(rawValue, out var value))
        {
            this.HasErrors = true;
            return default;
        }

        if (!metadata.TryValidate(value))
        {
            this.HasErrors = true;
            return default;
        }
        
        return value;
    }

    public Optional<TValue> TryBind<TValue, TRawValue>(EntityPropertyMetadata<TValue> metadata, Optional<TRawValue> rawValue) where TValue : IOpaqueValue<TValue, TRawValue>
    {
        if (rawValue.IsSet == false)
        {
            return new Optional<TValue>();
        }
        
        if (!TValue.TryCreateFromRawValue(rawValue.Value, out var value))
        {
            this.HasErrors = true;
            return new Optional<TValue>();
        }

        if (!metadata.TryValidate(value))
        {
            this.HasErrors = true;
            return new Optional<TValue>();
        }
        
        return new Optional<TValue>(value);
    }
}