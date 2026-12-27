using Rappd.Api.Authorization;
using Rappd.Api.Manifest;
using Rappd.Api.Sample.Abstractions;
using System.Security.Claims;

namespace Rappd.Api.Sample.Setup;

public class SubjectProvider : IAuthorizationSubjectProvider<(string auth, string[] allowedTypes)>
{
    public async Task<(string auth, string[] allowedTypes)> GetSubjectAsync(IServiceProvider serviceProvider, ClaimsPrincipal user)
    {
        var authClaim = user.FindFirstValue("Auth");
        if (authClaim is null) throw new InvalidOperationException("Authentication claim is missing");
        var response = await Requests.GetAllowedTypesQuery.SendAsync(authClaim);
        if (!response.IsSuccess) throw new InvalidOperationException("Failed to retrieve allowed types");
        return (authClaim, response.Result);
    }
}
