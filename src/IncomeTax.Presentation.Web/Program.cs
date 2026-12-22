using System.Diagnostics.CodeAnalysis;
using IncomeTax.Application.Cookies;
using IncomeTax.Application.Journey;
using IncomeTax.Domain.Cookies;
using IncomeTax.Presentation.Web.Filters;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.HttpOverrides;

namespace IncomeTax.Presentation.Web;

[ExcludeFromCodeCoverage(Justification = "Application startup and middleware registration.")]
public static class Program
{
    public static void Main(string[] args)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

        builder.Services.AddRazorPages()
            .AddMvcOptions(options =>
            {
                options.Filters.Add<JourneyFilter>();
                options.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor(
                    (_, fieldName) => $"{fieldName} must be a number");
            });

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
        builder.Services.Configure<CookieServiceOptions>(options =>
        {
            options.IdleTimeout = TimeSpan.FromMinutes(10);
            options.Cookie.Name = ".IncomeTax.Journey";
            options.Cookie.HttpOnly = true;
            options.Cookie.IsEssential = true;
            options.Cookie.Path = "/";
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.Cookie.SecurePolicy = cookieSecurePolicy;
        });

        builder.Services.AddScoped<CookieService>();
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
        app.UseExceptionHandler("/error/500");

        if (!app.Environment.IsDevelopment())
        {
            app.UseHsts();
        }

        app.UseStatusCodePagesWithReExecute("/error/{0}");
        // ASP.NET Core keeps the original HTTP verb during error re-execution; switch non-HEAD requests to GET so Error.OnGet renders without disabling antiforgery.
        app.Use(async (context, next) =>
        {
            bool isErrorReExecute =
                context.Features.Get<IStatusCodeReExecuteFeature>() is not null ||
                context.Features.Get<IExceptionHandlerPathFeature>() is not null;

            if (!isErrorReExecute || HttpMethods.IsGet(context.Request.Method) || HttpMethods.IsHead(context.Request.Method))
            {
                await next();
                return;
            }

            string originalMethod = context.Request.Method;
            context.Request.Method = HttpMethods.Get;
            try
            {
                await next();
            }
            finally
            {
                context.Request.Method = originalMethod;
            }
        });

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
