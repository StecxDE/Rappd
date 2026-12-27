using System.Security.Claims;

namespace Rappd.Api.Authorization;

public interface IAuthorizationSubjectProvider<TSubject>
{
    public Task<TSubject?> GetSubjectAsync(IServiceProvider serviceProvider, ClaimsPrincipal user);
}
