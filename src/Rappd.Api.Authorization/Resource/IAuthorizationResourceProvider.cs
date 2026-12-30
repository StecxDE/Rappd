using Microsoft.AspNetCore.Http;

namespace Rappd.Api.Authorization;

public interface IAuthorizationResourceProvider<TResource>
{
    public Task<TResource?> GetResourceAsync(HttpContext context);
}

public interface IAuthorizationResourceProvider<TResource, TOptions> : IAuthorizationResourceProvider<TResource>
    where TOptions: new()
{
    Task<TResource?> IAuthorizationResourceProvider<TResource>.GetResourceAsync(HttpContext context)
        => GetResourceAsync(context, new TOptions());
    public Task<TResource?> GetResourceAsync(HttpContext context, TOptions options);
}
