using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace MyObjects;

public static class Diagnostics
{
    public static IReadOnlyDictionary<string, string> GetFormattedPropertyValues(object obj)
    {
        var props = new Dictionary<string, string>();
        if (obj == null)
            return props;

        var type = obj.GetType();
        foreach (var prop in type.GetProperties())
        {
            props.Add(prop.Name, FormatValue(prop.GetValue(obj)));
        }

        return props;
    }

    private static string FormatValue(object value, bool expandEnumerables = true)
    {
        if (value == null)
            return "[null]";
        if (value is string)
            return (string)value;
        if (value is IEnumerable enumerable && expandEnumerables)
            return string.Join(", ", enumerable.Cast<object>().Select(i => FormatValue(i, false)));
        return value.ToString();
    }

}
