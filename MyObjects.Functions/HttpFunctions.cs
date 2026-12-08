using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Azure.Functions.Worker.Http;
using MyObjects.Infrastructure;

namespace MyObjects.Functions;

public class HttpFunctions(HttpFunctions.IDependencies dependencies)
    : FunctionsBase<HttpRequestData, IHttpFunctionResult>(dependencies)
{
    protected readonly IHttpBodySerializer BodySerializer = dependencies.BodySerializer;

    protected Task<IHttpFunctionResult> Run(HttpRequestData req, Func<Task<IHttpFunctionResult>> f)
    {
        return this.Pipeline.Run(req, f);
    }

    protected async Task<T?> DeserializeBody<T>(Stream body)
    {
        try
        {
            return await this.BodySerializer.Deserialize<T?>(body);
        }
        catch (Exception e)
        {
            throw new BodyDeserializationException("Failed to deserialize request body", e);
        }
    }

    protected IHttpFunctionResult GetHttpFunctionResult(HttpResponseData value)
    {
        return new RawResponseDataResult(value);
    }

    protected IHttpFunctionResult GetHttpFunctionResult(IHttpFunctionResult value)
    {
        return value;
    }

    protected IHttpFunctionResult GetHttpFunctionResult(IOneOf value)
    {
        if (value.Value is IOneOf oneOf)
            return this.GetHttpFunctionResult(oneOf);
        return (IHttpFunctionResult)value.Value;
    }

    protected Reference<T> GetReference<T>(string id) where T : Entity
    {
        return Reference<T>.Parse(id);
    }

    public interface IDependencies : FunctionsBase<HttpRequestData, IHttpFunctionResult>.IDependencies
    {
        IHttpBodySerializer BodySerializer { get; }
    }
}

public class RawResponseDataResult(HttpResponseData value) : IHttpFunctionResult
{
    public Task<HttpResponseData> CreateResponse(HttpRequestData req)
    {
        return Task.FromResult(value);
    }
}

public interface IHttpBodySerializer
{
    Task Serialize(object value, Stream stream);
    Task<T> Deserialize<T>(Stream stream);
}

public class HttpBodySerializer : IHttpBodySerializer
{
    private readonly JsonSerializerOptions options = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters =
        {
            new ReferenceStringConverter(),
            new OptionalJsonConverter(),
            new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)
        },
        TypeInfoResolver = new DefaultJsonTypeInfoResolver
        {
            Modifiers = { OptionalJsonConverter.SkipUnsetProperties }
        }
    };

    public async Task Serialize(object value, Stream stream)
    {
        await JsonSerializer.SerializeAsync(stream, value, this.options);
    }

    public async Task<T> Deserialize<T>(Stream stream)
    {
        return await JsonSerializer.DeserializeAsync<T>(stream, this.options);
    }
}

public class BodyDeserializationException : Exception
{
    public BodyDeserializationException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}