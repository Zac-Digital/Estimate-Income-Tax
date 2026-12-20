using Microsoft.AspNetCore.Http;

namespace IncomeTax.Application.Session;

public sealed class JourneySessionOptions
{
    public string CookieName { get; set; } = ".IncomeTax.Journey";

    public TimeSpan IdleTimeout { get; set; } = TimeSpan.FromMinutes(10);

    public CookieSecurePolicy SecurePolicy { get; set; } = CookieSecurePolicy.Always;
}
