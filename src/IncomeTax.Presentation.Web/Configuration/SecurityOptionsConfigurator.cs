using System.Net;
using IncomeTax.Domain.Cookies;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.HttpsPolicy;

namespace IncomeTax.Presentation.Web.Configuration;

internal static class SecurityOptionsConfigurator
{
    public const int MaxRequestBodyBytes = 16_384;
    public const int FormValueCountLimit = 16;
    public const int FormKeyLengthLimit = 64;
    public const int FormValueLengthLimit = 256;

    public static ForwardedHeadersOptions CreateForwardedHeadersOptions(IConfiguration configuration)
    {
        ForwardedHeadersOptions options = new()
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
            ForwardLimit = configuration.GetValue<int?>("ForwardedHeaders:ForwardLimit") ?? 1
        };

        options.KnownProxies.Clear();
        options.KnownIPNetworks.Clear();

        string[] knownProxies = configuration.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>() ?? [];
        foreach (string proxy in knownProxies)
        {
            options.KnownProxies.Add(IPAddress.Parse(proxy));
        }

        string[] knownNetworks = configuration.GetSection("ForwardedHeaders:KnownNetworks").Get<string[]>() ?? [];
        foreach (string network in knownNetworks)
        {
            options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
        }

        return options;
    }

    public static void ConfigureHsts(HstsOptions options, IConfiguration configuration)
    {
        options.MaxAge = TimeSpan.FromDays(365);
        options.IncludeSubDomains = true;
        options.Preload = false;

        if (configuration.GetValue<bool>("Hsts:IncludeLoopback"))
        {
            options.ExcludedHosts.Clear();
        }
    }

    public static void ConfigureHttpsRedirection(HttpsRedirectionOptions options)
    {
        options.RedirectStatusCode = StatusCodes.Status308PermanentRedirect;
        options.HttpsPort = 443;
    }

    public static void ConfigureFormOptions(FormOptions options)
    {
        options.ValueCountLimit = FormValueCountLimit;
        options.KeyLengthLimit = FormKeyLengthLimit;
        options.ValueLengthLimit = FormValueLengthLimit;
        options.MultipartBodyLengthLimit = MaxRequestBodyBytes;
    }

    public static void ConfigureAntiforgery(AntiforgeryOptions options, bool isDevelopment)
    {
        options.SuppressXFrameOptionsHeader = true;
        options.Cookie.Name = isDevelopment ? ".IncomeTax.Antiforgery" : "__Host-IncomeTax.Antiforgery";
        options.Cookie.HttpOnly = true;
        options.Cookie.IsEssential = true;
        options.Cookie.Path = "/";
        options.Cookie.Domain = null;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = isDevelopment
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
    }

    public static void ConfigureCookieService(CookieServiceOptions options, bool isDevelopment)
    {
        options.IdleTimeout = TimeSpan.FromMinutes(10);
        options.AbsoluteTimeout = TimeSpan.FromMinutes(60);
        options.Cookie.Name = isDevelopment ? ".IncomeTax.Journey" : "__Host-IncomeTax.Journey";
        options.Cookie.HttpOnly = true;
        options.Cookie.IsEssential = true;
        options.Cookie.Path = "/";
        options.Cookie.Domain = null;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = isDevelopment
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
    }
}
