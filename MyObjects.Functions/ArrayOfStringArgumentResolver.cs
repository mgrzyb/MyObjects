using Microsoft.Azure.Functions.Worker.Http;

namespace MyObjects.Functions;

/// <summary>
/// Binds an <c>IEnumerable&lt;string&gt;</c> parameter from the query string: repeated keys, comma-separated values, or
/// both (the generated SDK sends an array as one comma-separated value). Empty when absent.
/// </summary>
public class ArrayOfStringArgumentResolver : IFunctionArgumentResolver<HttpRequestData>
{
    public Task<TValue?> TryResolve<TValue>(string name, HttpRequestData req)
    {
        if (!typeof(TValue).IsAssignableFrom(typeof(List<string>)) || typeof(TValue) == typeof(object))
            return Task.FromResult(default(TValue));

        var values = req.Query.GetValues(name)?
            .SelectMany(v => v.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .ToList() ?? [];
        return Task.FromResult((TValue?)(object)values);
    }
}
