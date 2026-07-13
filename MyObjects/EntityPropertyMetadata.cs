using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Reflection;

namespace MyObjects;

public static class EntityPropertyMetadata
{
    public static EntityPropertyMetadata<T> FromPublicProperty<T>(Type type, string propertyName, Func<T, bool> customValidator = null)
    {
        return new EntityPropertyMetadata<T>(
            propertyName, 
            type.GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance) ?? throw new ArgumentException($"Property '{propertyName}' not found on type '{type.FullName}'"),
            customValidator);
    }
    
    public static EntityPropertyMetadata<T> FromPrivateField<T>(Type type, string fieldName, Func<T, bool> customValidator = null)
    {
        return new EntityPropertyMetadata<T>(
            fieldName, 
            type.GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance) ?? throw new ArgumentException($"Field '{fieldName}' not found on type '{type.FullName}'"),
            customValidator);
    }
}

public class EntityPropertyMetadata<T>
{
    private static IEnumerable<IEntityPropertyValidator<T>> ExtractDeclaredValidators(object[] attributes)
    {
        return attributes
            .Select(a =>
                a as IEntityPropertyValidator<T> ??
                (a is ValidationAttribute va ? new ValidationAttributeAdapter<T>(va) : null))
            .Where(a => a != null)!;
    }

    public string Name { get; }
    public readonly IEnumerable<IEntityPropertyValidator<T>> DeclaredValidators;
    private readonly Func<T, bool>? customValidator;

    public EntityPropertyMetadata(string name, PropertyInfo propertyInfo, Func<T, bool> customValidator = null) 
        : this(name, ExtractDeclaredValidators(propertyInfo.GetCustomAttributes(true)), customValidator)
    {
    }

    public EntityPropertyMetadata(string name, FieldInfo propertyInfo, Func<T, bool> customValidator = null) 
        : this(name, ExtractDeclaredValidators(propertyInfo.GetCustomAttributes(true)), customValidator)
    {
    }

    private EntityPropertyMetadata(string name, IEnumerable<IEntityPropertyValidator<T>> declaredValidators, Func<T, bool> customValidator = null)
    {
        this.customValidator = customValidator;
        this.Name = name;
        this.DeclaredValidators = declaredValidators;
    }

    public void ValidateAndThrow(T value)
    {
        if (!this.TryValidate(value))
            throw new ArgumentException($"Validation failed for {this.Name}", this.Name);
    }

    public bool TryValidate(T value)
    {
        if (!this.DeclaredValidators.TryValidate(value))
            return false;
        if (this.customValidator != null && !this.customValidator.Invoke(value))
            return false;
        return true;
    }
}