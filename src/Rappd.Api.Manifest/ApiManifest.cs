using System.Runtime.CompilerServices;

namespace Rappd.Api.Manifest;

public abstract class ApiManifest(IReadOnlyDictionary<string, object?> allProperties, IReadOnlyList<ApiScope> allScopes, IReadOnlyList<ApiEndpoint> allEndpoints)
{
    public IReadOnlyDictionary<string, object?> AllProperties { get; } = allProperties;
    public IReadOnlyList<ApiScope> AllScopes { get; } = allScopes;
    public IReadOnlyList<ApiEndpoint> AllEndpoints { get; } = allEndpoints;
}

public abstract class ApiManifest<TProperties, TScopes, TEndpoints>() : ApiManifest(Properties.AllProperties, Scopes.AllScopes, Endpoints.AllEndpoints)
    where TProperties : ApiProperties<TProperties>, new()
    where TScopes : ApiScopes<TScopes>, new()
    where TEndpoints : ApiEndpoints<TEndpoints>, new()
{
    public static TProperties Properties { get; } = new();
    public static TScopes Scopes { get; } = new();
    public static TEndpoints Endpoints { get; } = new();

    public static string Hash => _hash.Value;
    private static readonly Lazy<string> _hash = new(() =>
    {
        var hasher = new ManifestHasher();
        Properties.AppendValues(hasher);
        Scopes.AppendValues(hasher);
        Endpoints.AppendValues(hasher);
        return Convert.ToHexString(hasher.Finish());
    });
}