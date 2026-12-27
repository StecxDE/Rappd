using System.Text.Json;

namespace Rappd.Api.Manifest;

public abstract class ApiProperties<TSelf>
        where TSelf : ApiProperties<TSelf>
{
    private static readonly Dictionary<string, object?> _allProperties = [];

    public IReadOnlyDictionary<string, object?> AllProperties => _allProperties;

    public static T Set<T>(string name, T value)
    {
        _allProperties[name] = value;
        return value;
    }

    internal void AppendValues(ManifestHasher hasher)
    {
        foreach (var kvp in _allProperties.OrderBy(kvp => kvp.Key, StringComparer.Ordinal))
            hasher.Append(kvp.Value);
    }
}
