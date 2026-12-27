using Microsoft.AspNetCore.Http;
using System.Reflection;

namespace Rappd.Api.Authorization;

public sealed record AuthorizedResource<TResource>(TResource Value)
{
    internal static object ItemKey { get; } = new object();

    public static ValueTask<AuthorizedResource<TResource>> BindAsync(HttpContext context, ParameterInfo parameter)
    {
        if (context.Items.TryGetValue(ItemKey, out var value) && value is AuthorizedResource<TResource> resource)
            return ValueTask.FromResult(resource);
        throw new InvalidOperationException( $"Authorized resource {typeof(TResource).Name} was not available.");
    }
}
