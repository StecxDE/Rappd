using Rappd.Api.Manifest;
using System.Security.Claims;

namespace Rappd.Api.Authorization;

public interface IApiScopesProvider
{
    public Task<ApiScope[]> GetHeldScopesAsnyc(IServiceProvider serviceProvider, ClaimsPrincipal user);
}
