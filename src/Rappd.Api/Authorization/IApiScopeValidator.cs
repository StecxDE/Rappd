using Rappd.Api.Manifest;

namespace Rappd.Api.Authorization;

public interface IApiScopeValidator
{
    public Task<ApiScope?> GetStatisfyingScopeAsync(ApiScope scope, ApiScope[] heldScopes);
}

internal class DefaultApiScopeValidator : IApiScopeValidator
{
    public Task<ApiScope?> GetStatisfyingScopeAsync(ApiScope scope, ApiScope[] heldScopes)
        => Task.FromResult(heldScopes.FirstOrDefault(s => s == scope));
}