using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace Rappd.Api.Authorization;

public interface IAuthorizationSubjectProvider<TSubject>
{
    public Task<TSubject?> GetSubjectAsync(HttpContext context, ClaimsPrincipal user);
}
