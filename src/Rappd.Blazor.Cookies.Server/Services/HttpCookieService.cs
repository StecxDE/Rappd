namespace Rappd.Blazor.Cookies.Server;

public sealed class HttpCookieService(Microsoft.AspNetCore.Http.IHttpContextAccessor contextAccessor) : ICookieService
{
    public Task SetAsync(string key, string value, DateTimeOffset? expires = null, string path = "/", string? domain = null, bool isSecure = true, bool isHttpOnly = true, SameSiteMode? sameSite = null)
    {
        contextAccessor.HttpContext?.Response.Cookies.Append(key, value, new Microsoft.AspNetCore.Http.CookieOptions
        {
            Expires = expires,
            Path = path,
            Domain = domain,
            Secure = isSecure,
            HttpOnly = isHttpOnly,
            SameSite =
                sameSite == SameSiteMode.None ? Microsoft.AspNetCore.Http.SameSiteMode.None :
                sameSite == SameSiteMode.Lax ? Microsoft.AspNetCore.Http.SameSiteMode.Lax :
                sameSite == SameSiteMode.Strict ? Microsoft.AspNetCore.Http.SameSiteMode.Strict :
                Microsoft.AspNetCore.Http.SameSiteMode.Unspecified
        });
        return Task.CompletedTask;
    }

    public Task<string?> GetAsync(string key)
        => Task.FromResult(contextAccessor.HttpContext?.Request.Cookies.TryGetValue(key, out var value) == true ? value : null);

    public Task DeleteAsync(string key, string path = "/", string? domain = null)
    {
        contextAccessor.HttpContext?.Response.Cookies.Delete(key, new Microsoft.AspNetCore.Http.CookieOptions { Path = path, Domain = domain });
        return Task.CompletedTask;
    }
}