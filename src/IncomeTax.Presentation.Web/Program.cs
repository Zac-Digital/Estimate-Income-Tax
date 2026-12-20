using System.Diagnostics.CodeAnalysis;
using IncomeTax.Application.Journey;
using IncomeTax.Application.Session;
using IncomeTax.Presentation.Web.Filters;
using Microsoft.AspNetCore.HttpOverrides;

namespace IncomeTax.Presentation.Web;

[ExcludeFromCodeCoverage(Justification = "Application startup and middleware registration.")]
public static class Program
{
    public static void Main(string[] args)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

        builder.Services.AddRazorPages()
            .AddMvcOptions(options => options.Filters.Add<JourneyFilter>());

        CookieSecurePolicy cookieSecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;

        builder.Services.AddAntiforgery(options =>
        {
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.SecurePolicy = cookieSecurePolicy;
        });

        builder.Services.AddHttpContextAccessor();
        builder.Services.AddDataProtection();
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.Configure<JourneySessionOptions>(options =>
        {
            options.IdleTimeout = TimeSpan.FromMinutes(10);
            options.SecurePolicy = cookieSecurePolicy;
        });

        builder.Services.AddScoped<SessionService>();
        builder.Services.AddScoped<OnGetJourneyValidator>();
        builder.Services.AddScoped<OnPostJourneyValidator>();

        WebApplication app = builder.Build();

        ForwardedHeadersOptions forwardedHeadersOptions = new()
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
            ForwardLimit = app.Configuration.GetValue<int?>("ForwardedHeaders:ForwardLimit") ?? 1
        };

        string[] knownProxies = app.Configuration.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>() ?? [];
        foreach (string proxy in knownProxies)
        {
            forwardedHeadersOptions.KnownProxies.Add(System.Net.IPAddress.Parse(proxy));
        }

        string[] knownNetworks = app.Configuration.GetSection("ForwardedHeaders:KnownNetworks").Get<string[]>() ?? [];
        foreach (string network in knownNetworks)
        {
            forwardedHeadersOptions.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
        }

        app.UseForwardedHeaders(forwardedHeadersOptions);

        if (!app.Environment.IsDevelopment())
        {
            app.UseHsts();
        }

        RequestLocalizationOptions localisationOptions = new RequestLocalizationOptions()
            .SetDefaultCulture("en-GB")
            .AddSupportedCultures("en-GB")
            .AddSupportedUICultures("en-GB");

        app.UseRequestLocalization(localisationOptions);
        app.UseRouting();
        app.MapStaticAssets();
        app.MapRazorPages().WithStaticAssets();

        app.Run();
    }
}
