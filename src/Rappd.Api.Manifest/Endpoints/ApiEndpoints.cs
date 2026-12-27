namespace Rappd.Api.Manifest;

public abstract class ApiEndpoints<TSelf>
    where TSelf : ApiEndpoints<TSelf>
{
    private static readonly Dictionary<string, ApiEndpoint> _allEndpoints = [];

    public IReadOnlyList<ApiEndpoint> AllEndpoints => [.. _allEndpoints.Values];

    protected static ApiEndpoint Register(ApiEndpoint endpoint)
    {
        _allEndpoints[endpoint.ToString()] = endpoint;
        return endpoint;
    }

    protected static ApiEndpoint Get(string path)
        => Register(new(HttpMethod.Get, path));
    protected static ApiEndpoint Post(string path)
        => Register(new(HttpMethod.Post, path));
    protected static ApiEndpoint Put(string path)
        => Register(new(HttpMethod.Put, path));
    protected static ApiEndpoint Patch(string path)
        => Register(new(HttpMethod.Patch, path));
    protected static ApiEndpoint Delete(string path)
        => Register(new(HttpMethod.Delete, path));
    protected static ApiEndpoint Head(string path)
        => Register(new(HttpMethod.Head, path));
    protected static ApiEndpoint Query(string path)
        => Register(new(HttpMethod.Query, path));
    protected static ApiEndpoint Options(string path)
        => Register(new(HttpMethod.Options, path));
    protected static ApiEndpoint Connect(string path)
        => Register(new(HttpMethod.Connect, path));
    protected static ApiEndpoint Trace(string path)
        => Register(new(HttpMethod.Trace, path));

    internal void AppendValues(ManifestHasher hasher)
    {
        foreach (var endpoint in _allEndpoints.OrderBy(e => e.Key, StringComparer.Ordinal))
            hasher.Append(endpoint.Value.Method.Method)
                .Append(endpoint.Value.Path)
                .Append(endpoint.Value.QueryParameters.OrderBy(name => name, StringComparer.Ordinal).ToArray())
                .Append(endpoint.Value.Metadata.OrderBy(metadata => metadata.DisplayValue, StringComparer.Ordinal).Select(metadata => metadata.DisplayValue).ToArray());
    }
}