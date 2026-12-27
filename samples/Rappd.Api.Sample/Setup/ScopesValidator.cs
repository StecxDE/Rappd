using Rappd.Api.Authorization;
using Rappd.Api.Manifest;

namespace Rappd.Api.Sample.Setup;

public class ScopesValidator : IApiScopeValidator
{
    public Task<ApiScope?> GetStatisfyingScopeAsync(ApiScope scope, ApiScope[] heldScopes)
    {
        var satisfyingScope = 
            heldScopes.FirstOrDefault(s => string.Equals(s.Value, $"{scope.Value}:all", StringComparison.Ordinal)) ??
            heldScopes.FirstOrDefault(s => string.Equals(s.Value, scope.Value, StringComparison.Ordinal));
        return Task.FromResult(satisfyingScope);
    }
}
