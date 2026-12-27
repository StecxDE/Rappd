<p align="center">
   <img width="450" src="../assets/LogoWithText.svg" alt="Rappd logo">
</p>
<h1 align="center">Rapid Application Development Framework</h1>
<p align="center">Speed up your C# software development.</p>

## Features

-   [Blazor](#blazor)
-   [Cookies](#cookies)

## Blazor

The Blazor packages are intended to provide reusable functionality for Blazor applications. Cookie support is the first implemented feature and is available for browser-side and server-side applications.

## Cookies

### Installation

For JavaScript interop in a Blazor application, install:

```bash
PM> Install-Package Rappd.Blazor.Cookies
```

For cookies written through an ASP.NET Core response, install:

```bash
PM> Install-Package Rappd.Blazor.Cookies.Server
```

Both packages provide `ICookieService` and `AddCookieService`. Register the service in `Program.cs`:

```csharp
builder.Services.AddCookieService();
```

Inject `ICookieService` where it is needed:

```csharp
@inject ICookieService Cookies

@code {
    private async Task SaveAsync()
        => await Cookies.SetAsync("theme", "dark", isHttpOnly: false, sameSite: SameSiteMode.Lax);
}
```

`ICookieService` supports setting, getting and deleting cookies. The browser-side service uses JavaScript interop and cannot create an `HttpOnly` cookie; requesting that option throws. The server package uses the active HTTP response when one is available and falls back to the browser-side service outside a writable request.