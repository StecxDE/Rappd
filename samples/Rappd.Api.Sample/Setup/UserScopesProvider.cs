using Rappd.Api.Authorization;
using Rappd.Api.Manifest;
using System.Security.Claims;

namespace Rappd.Api.Sample.Setup;

public class UserScopesProvider : IApiScopesProvider
{
    public Task<ApiScope[]> GetHeldScopesAsnyc(IServiceProvider serviceProvider, ClaimsPrincipal user)
    {
        var scopes = new List<ApiScope>();
        foreach (var claim in user.FindAll("Scope"))
        {
            var scope = Manifest.Scopes.AllScopes.FirstOrDefault(s => s.Value == claim.Value);
            if (scope != null)
                scopes.Add(scope);
        }
        return Task.FromResult(scopes.ToArray());
    }
}
