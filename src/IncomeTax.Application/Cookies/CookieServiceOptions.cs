using Microsoft.AspNetCore.Http;

namespace IncomeTax.Application.Cookies;

public sealed class CookieServiceOptions
{
    public TimeSpan IdleTimeout { get; set; }

    public CookieBuilder Cookie { get; } = new();
}
