using Microsoft.AspNetCore.Http;

namespace IncomeTax.Domain.Cookies;

public sealed class CookieServiceOptions
{
    public TimeSpan IdleTimeout { get; set; }

    public TimeSpan AbsoluteTimeout { get; set; }

    public CookieBuilder Cookie { get; } = new();
}
