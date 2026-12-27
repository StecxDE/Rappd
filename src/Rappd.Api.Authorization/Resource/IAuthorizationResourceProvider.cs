using Microsoft.AspNetCore.Http;

namespace Rappd.Api.Authorization;

public interface IAuthorizationResourceProvider<TResource>
{
    public Task<TResource?> GetResourceAsync(HttpContext context);
}
