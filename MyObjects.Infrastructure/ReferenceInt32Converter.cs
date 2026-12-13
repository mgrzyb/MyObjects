using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MyObjects.Infrastructure;

public class ReferenceInt32Converter : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert)
    {
        return typeToConvert.IsGenericType && typeToConvert.GetGenericTypeDefinition() == typeof(Reference<>);
    }

    public override JsonConverter? CreateConverter(Type typeToConvert, JsonSerializerOptions options)
    {
        var entityType = typeToConvert.GetGenericArguments()[0];
        return (JsonConverter) Activator.CreateInstance(typeof(ReferenceInt32ConverterImpl<>).MakeGenericType(entityType));
    }
}

internal class ReferenceInt32ConverterImpl<T> : JsonConverter<Reference<T>> where T : Entity
{
    public override Reference<T> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TryGetInt32(out var id))
            return new Reference<T>(id);
        throw new InvalidOperationException("Failed to read reference from json reader");
    }

    public override void Write(Utf8JsonWriter writer, Reference<T> value, JsonSerializerOptions options)
    {
        writer.WriteNumberValue(value.Id);
    }
}

public class ReferenceStringConverter : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert)
    {
        return typeToConvert.IsGenericType && typeToConvert.GetGenericTypeDefinition() == typeof(Reference<>);
    }

    public override JsonConverter? CreateConverter(Type typeToConvert, JsonSerializerOptions options)
    {
        var entityType = typeToConvert.GetGenericArguments()[0];
        return (JsonConverter) Activator.CreateInstance(typeof(ReferenceStringConverterImpl<>).MakeGenericType(entityType));
    }
}

internal class ReferenceStringConverterImpl<T> : JsonConverter<Reference<T>> where T : Entity
{
    public override Reference<T> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return Reference<T>.Parse(reader.GetString());
    }
    
    public override void Write(Utf8JsonWriter writer, Reference<T> value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }

    public override Reference<T> ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return Reference<T>.Parse(reader.GetString());
    }

    public override void WriteAsPropertyName(Utf8JsonWriter writer, Reference<T> value, JsonSerializerOptions options)
    {
        writer.WritePropertyName(value.ToString());
    }
}