using Microsoft.AspNetCore.Http;

namespace Rappd.Api.Authorization;

public interface IAuthorizationResourceProvider<TResource>
{
    public Task<TResource?> GetResourceAsync(HttpContext context);
}

public interface IAuthorizationResourceProvider<TResource, TOptions>
{
    public Task<TResource?> GetResourceAsync(HttpContext context, TOptions options);
}
