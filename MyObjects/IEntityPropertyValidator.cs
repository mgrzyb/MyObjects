using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace MyObjects;

public interface IEntityPropertyValidator<T>
{
    bool IsValid(T value);
}

public class ValidationAttributeAdapter<T>(ValidationAttribute validationAttribute) : IEntityPropertyValidator<T>
{
    public bool IsValid(T value)
    {
        return validationAttribute.IsValid(value);
    }
}

public static class PropertyValidatorExtensions
{
    public static bool TryValidate<T>(this IEnumerable<IEntityPropertyValidator<T>> validators, T value)
    {
        return validators.All(v => v.IsValid(value));
    }
}