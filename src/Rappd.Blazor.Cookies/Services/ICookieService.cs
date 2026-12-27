namespace Rappd.Blazor.Cookies;

public interface ICookieService
{
    public Task SetAsync(string key, string value, DateTimeOffset? expires = null, string path = "/", string? domain = null, bool isSecure = true, bool isHttpOnly = true, SameSiteMode? sameSite = null);
    public Task<string?> GetAsync(string key);
    public Task DeleteAsync(string key, string path = "/", string? domain = null);
}