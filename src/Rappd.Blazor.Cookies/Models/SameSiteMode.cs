namespace Rappd.Blazor.Cookies;

public sealed record SameSiteMode(string Value)
{
    public static readonly SameSiteMode None = new("none");
    public static readonly SameSiteMode Lax = new("lax");
    public static readonly SameSiteMode Strict = new("strict");

    public override string ToString()
        => Value;
}