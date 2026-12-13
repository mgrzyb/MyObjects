using System.Diagnostics;
using System.Reflection;
using Microsoft.Azure.Functions.Worker.Http;

namespace MyObjects.Functions;

public class ArrayOfReferenceArgumentResolver : IFunctionArgumentResolver<HttpRequestData>
{
    public Task<TValue?> TryResolve<TValue>(string name, HttpRequestData req)
    {
        if (!typeof(TValue).IsEnumerable(out var elementType))
        {
            return Task.FromResult(default(TValue));
        }

        if (!elementType.IsGenericType || !(elementType.GetGenericTypeDefinition() == typeof(Reference<>)))
        {
            return Task.FromResult(default(TValue));
        }

        var entityType = elementType.GetGenericArguments()[0];
        
        if (!typeof(TValue).IsAssignableFrom(typeof(List<>).MakeGenericType(typeof(Reference<>).MakeGenericType(entityType))))
        {
            return Task.FromResult(default(TValue));
        }
        
        var convertMethod = typeof(ArrayOfReferenceArgumentResolver).GetMethod(nameof(ConvertToListOfReferences), BindingFlags.NonPublic | BindingFlags.Static)?.MakeGenericMethod(entityType);
        Debug.Assert(convertMethod != null, nameof(convertMethod) + " != null");
        var listOfReferences = convertMethod.Invoke(null, [req.Query.GetValues(name)]);
        
        return Task.FromResult(listOfReferences is TValue value ? value : default(TValue?));
    }
    
    private static List<Reference<TEntity>> ConvertToListOfReferences<TEntity>(string[]? values) where TEntity : IEntity
    {
        return values?.SelectMany(v => v.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)).Select(Reference<TEntity>.Parse).ToList() ?? [];
    }
}