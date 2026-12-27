using Microsoft.AspNetCore.Http;
using Rappd.Api.Manifest;
using System.Reflection;

namespace Rappd.Api.Authorization;

public sealed record ResourceAuthorizer<TResource>(Authorize<TResource> Authorize, object? Subject)
{
    internal static object ItemKey { get; } = new object();

    public bool IsAllowed(TResource resource)
        => Authorize.Invoke(resource, Subject);

    public static ValueTask<ResourceAuthorizer<TResource>> BindAsync(HttpContext context, ParameterInfo parameter)
    {
        if (context.Items.TryGetValue(ItemKey, out var value) && value is ResourceAuthorizer<TResource> resource)
            return ValueTask.FromResult(resource);
        throw new InvalidOperationException($"Resource authorizer {typeof(TResource).Name} was not available.");
    }
}
