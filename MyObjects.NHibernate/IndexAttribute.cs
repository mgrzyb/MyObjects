using System;

namespace MyObjects
{
    /// <summary>
    /// Indexes the property's column. Properties (and many-to-one references) of one entity that share a
    /// <see cref="Key"/> make one composite index, its columns in the order the properties are declared.
    /// Without a key the column gets its own index; a many-to-one reference is indexed by default.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property)]
    public class IndexAttribute : Attribute
    {
        public IndexAttribute()
        {
        }

        public IndexAttribute(string key)
        {
            this.Key = key;
        }

        public string? Key { get; }
    }
}
