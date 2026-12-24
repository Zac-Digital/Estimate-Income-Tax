using IncomeTax.Application.Cookies;
using IncomeTax.Domain.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace IncomeTax.Presentation.Web.Unit;

internal static class TestCookieServiceFactory
{
    public static CookieService Create()
    {
        HttpContextAccessor accessor = new()
        {
            HttpContext = new DefaultHttpContext()
        };

        CookieServiceOptions options = new()
        {
            IdleTimeout = TimeSpan.FromMinutes(10),
            AbsoluteTimeout = TimeSpan.FromMinutes(60)
        };
        options.Cookie.Name = ".IncomeTax.Journey";

        return new CookieService(
            accessor,
            new EphemeralDataProtectionProvider(),
            TimeProvider.System,
            Options.Create(options));
    }
}
