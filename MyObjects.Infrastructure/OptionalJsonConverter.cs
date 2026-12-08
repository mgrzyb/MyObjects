using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace MyObjects.Infrastructure;

/// <summary>
/// Reads a present JSON property (including an explicit null) as a set Optional&lt;T&gt;.
/// A missing property is never passed to the converter, so it stays default (not set).
/// </summary>
public class OptionalJsonConverter : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert)
    {
        return typeToConvert.IsGenericType && typeToConvert.GetGenericTypeDefinition() == typeof(Optional<>);
    }

    public override JsonConverter? CreateConverter(Type typeToConvert, JsonSerializerOptions options)
    {
        var valueType = typeToConvert.GetGenericArguments()[0];
        return (JsonConverter) Activator.CreateInstance(typeof(OptionalJsonConverterImpl<>).MakeGenericType(valueType))!;
    }

    /// <summary>
    /// Type info modifier which omits Optional&lt;T&gt; properties that are not set when serializing.
    /// Without it an unset Optional&lt;T&gt; is written as null.
    /// </summary>
    public static void SkipUnsetProperties(JsonTypeInfo typeInfo)
    {
        if (typeInfo.Kind != JsonTypeInfoKind.Object)
            return;

        foreach (var property in typeInfo.Properties)
        {
            if (!property.PropertyType.IsGenericType ||
                property.PropertyType.GetGenericTypeDefinition() != typeof(Optional<>))
                continue;

            var isSet = typeof(OptionalJsonConverter)
                .GetMethod(nameof(IsSet), BindingFlags.NonPublic | BindingFlags.Static)!
                .MakeGenericMethod(property.PropertyType.GetGenericArguments()[0])
                .CreateDelegate<Func<object?, bool>>();
            var shouldSerialize = property.ShouldSerialize;
            property.ShouldSerialize = (obj, value) => isSet(value) && (shouldSerialize?.Invoke(obj, value) ?? true);
        }
    }

    private static bool IsSet<T>(object? value) => value is Optional<T> { IsSet: true };
}

internal class OptionalJsonConverterImpl<T> : JsonConverter<Optional<T>>
{
    public override Optional<T> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return new Optional<T>(JsonSerializer.Deserialize<T>(ref reader, options)!);
    }

    public override void Write(Utf8JsonWriter writer, Optional<T> value, JsonSerializerOptions options)
    {
        if (value.IsSet)
            JsonSerializer.Serialize(writer, value.Value, options);
        else
            writer.WriteNullValue();
    }
}
