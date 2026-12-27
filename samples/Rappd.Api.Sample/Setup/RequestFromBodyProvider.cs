using Rappd.Api.Authorization;
using Rappd.Api.Sample.Abstractions;

namespace Rappd.Api.Sample.Setup;

public class RequestFromBodyProvider() : IAuthorizationResourceProvider<IRequest>
{
    public async Task<IRequest?> GetResourceAsync(HttpContext context)
        => await context.Request.ReadFromJsonAsync<IRequest>();
}
