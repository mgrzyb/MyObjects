using System;

namespace MyObjects.CRUD;

/// <summary>
/// Marks an entity property as editable through CRUD. A Draft and a Patch class are generated for the entity.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class EditableAttribute : Attribute
{
    /// <summary>
    /// Name of the entity method used to change the value instead of the property setter.
    /// </summary>
    public string? Via { get; init; }
}
