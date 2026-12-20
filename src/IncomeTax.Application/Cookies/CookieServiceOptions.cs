using Microsoft.AspNetCore.Http;

namespace IncomeTax.Application.Cookies;

public sealed class CookieServiceOptions
{
    public TimeSpan IdleTimeout { get; set; } = TimeSpan.FromMinutes(10);

    public CookieBuilder Cookie { get; } = new()
    {
        Name = ".IncomeTax.Journey",
        HttpOnly = true,
        IsEssential = true,
        Path = "/",
        SameSite = SameSiteMode.Lax,
        SecurePolicy = CookieSecurePolicy.Always
    };
}
