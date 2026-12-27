using Microsoft.JSInterop;

namespace Rappd.Blazor.Cookies;

public sealed class JSCookieService(IJSRuntime jSRuntime) : ICookieService
{
    public const string ModulePath = $"./_content/Rappd.Blazor.Cookies/js/cookies.js";

    private readonly Lazy<Task<IJSObjectReference>> _module = new(
        () => jSRuntime.InvokeAsync<IJSObjectReference>("import", ModulePath).AsTask()
    );

    public async Task SetAsync(string key, string value, DateTimeOffset? expires = null, string path = "/", string? domain = null, bool isSecure = true, bool isHttpOnly = true, SameSiteMode? sameSite = null)
    {
        var attributes = $"Path={path}";

        if (domain is not null) attributes += $"; Domain={domain}";
        if (expires is not null) attributes += $"; Expires={expires:R}";
        if (isSecure) attributes += $"; Secure";
        if (isHttpOnly) throw new ArgumentOutOfRangeException(nameof(isHttpOnly), "HttpOnly cookies can't be set using JavaScript");
        if (sameSite is not null) attributes += $"; SameSite={sameSite}";

        var module = await _module.Value;
        await module.InvokeVoidAsync("setCookie", key, value, attributes);
    }

    public async Task<string?> GetAsync(string key)
    {
        var module = await _module.Value;
        return await module.InvokeAsync<string?>("getCookie", key);
    }

    public async Task DeleteAsync(string key, string path = "/", string? domain = null)
    {
        var module = await _module.Value;
        await module.InvokeVoidAsync("deleteCookie", key, path, domain);
    }
}