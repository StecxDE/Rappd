using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace Rappd.Api.Manifest;

public interface IApiEndpointMetadata
{
    public string DisplayValue { get; }
}
public sealed class ApiEndpointMetadata<T>(T value) : IApiEndpointMetadata
{
    public string DisplayValue { get; } = $"{typeof(ApiEndpointMetadata<T>).Name}[{typeof(T).Name}]({value})";
    public T Value { get; } = value;

    public override int GetHashCode()
        => Value?.GetHashCode() ?? 0;
    public override bool Equals(object? obj)
    {
        if (obj is not ApiEndpointMetadata<T> metadata)
            return false;
        if (Value is null && metadata.Value is null)
            return true;
        return Value?.Equals(metadata.Value) ?? false;
    }
    public override string ToString()
        => DisplayValue;
}

public partial class ApiEndpoint(HttpMethod method, string path)
{
    public HttpMethod Method { get; } = method;
    public string Path { get; } = path;

    public HashSet<string> QueryParameters { get; } = [];
    public List<IApiEndpointMetadata> Metadata { get; } = [];

    [GeneratedRegex(@"\{[^{}]+\}")]
    private static partial Regex RouteParameterRegex();

    public ApiEndpoint WithQueryParameters(params string[] names)
    {
        foreach (var name in names)
            QueryParameters.Add(name);
        return this;
    }
    public ApiEndpoint WithRequiredScope(ApiScope scope)
    {
        Metadata.Add(new ApiEndpointMetadata<ApiScope>(scope));
        return this;
    }
    public ApiEndpoint WithMetadata(IApiEndpointMetadata metadata)
    {
        Metadata.Add(metadata);
        return this;
    }

    public string Construct(IDictionary<string, string?> queryParameters, params object[] parameters)
    {
        var uri = Construct(parameters);
        var values = new List<string>();
        foreach (var name in QueryParameters)
            if (queryParameters.TryGetValue(name, out var value))
                values.Add($"{name}={value}");
        return $"{uri}?{string.Join("&", values)}";
    }
    public string Construct(params object[] parameters)
    {
        var index = 0;
        return RouteParameterRegex().Replace(Path, _ =>
        {
            if (index >= parameters.Length)
                throw new ArgumentException($"Not enough parameters for route '{Path}'");
            return Uri.EscapeDataString(parameters[index++]?.ToString() ?? string.Empty);
        });
    }

    public override string ToString()
        => $"{Method.Method} {Path}";
}