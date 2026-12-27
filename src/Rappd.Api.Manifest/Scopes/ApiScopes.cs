namespace Rappd.Api.Manifest;

public abstract class ApiScopes<TSelf>
    where TSelf : ApiScopes<TSelf>
{
    private static readonly Dictionary<string, ApiScope> _allScopes = [];

    public IReadOnlyList<ApiScope> AllScopes => [.. _allScopes.Values];

    protected static TScope Register<TScope>(TScope scope)
        where TScope : ApiScope
    {
        _allScopes[scope.ToString()] = scope;
        return scope;
    }

    protected static ApiScope Create(string name, string value)
        => Register(new ApiScope(name, value));
    protected static ApiScope<TResource> Create<TResource>(string name, string value)
        => Register(new ApiScope<TResource>(name, value, null));
    protected static ApiScope<TResource> Create<TResource, TSubject>(string name, string value, Authorize<TResource, TSubject> isAllowed)
        => Register(new ApiScope<TResource>(name, value, (r, s) => s is TSubject t && isAllowed(r, t)));

    internal void AppendValues(ManifestHasher hasher)
    {
        foreach (var scope in _allScopes.OrderBy(s => s.Key, StringComparer.Ordinal))
            hasher.Append(scope.Value);
    }
}

public abstract class ApiScopes<TSelf, TSubject>() : ApiScopes<TSelf>
    where TSelf : ApiScopes<TSelf, TSubject>
{
    protected static ApiScope<TResource> Create<TResource>(string name, string value, Authorize<TResource, TSubject> isAllowed)
        => Register(new ApiScope<TResource>(name, value, (r, s) => s is TSubject t && isAllowed(r, t)));
}