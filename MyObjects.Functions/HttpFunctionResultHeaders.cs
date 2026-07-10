using System.Collections;

namespace MyObjects.Functions;

public class HttpFunctionResultHeaders: IReadOnlyDictionary<string, string>
{
    private readonly Dictionary<string, string> _headers = new Dictionary<string, string>();

    public string this[string key] => this._headers[key];

    public IEnumerable<string> Keys => this._headers.Keys;

    public IEnumerable<string> Values => this._headers.Values;

    public int Count => this._headers.Count;

    public bool ContainsKey(string key)
    {
        return this._headers.ContainsKey(key);
    }

    public IEnumerator<KeyValuePair<string, string>> GetEnumerator()
    {
        return this._headers.GetEnumerator();
    }

    public bool TryGetValue(string key, out string value)
    {
        return this._headers.TryGetValue(key, out value);
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return this._headers.GetEnumerator();
    }
    
    public string CacheControl 
    {
        set => this._headers["Cache-Control"] = value;
    }

    // Optional: provide a shared empty instance for convenience
    public static readonly IReadOnlyDictionary<string, string> Empty =
        new Dictionary<string, string>();
}