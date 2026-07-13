using System;

namespace MyObjects
{
    /// <summary>
    /// Marks a field to have an auto-generated property with get and set accessors.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field, AllowMultiple = false, Inherited = false)]
    public sealed class PropertyAttribute : Attribute
    {
    }

    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = false)]
    public sealed class PropertyValidatorAttribute(string memberName) : Attribute
    {
        public string MemberName { get; } = memberName;
    }
}

