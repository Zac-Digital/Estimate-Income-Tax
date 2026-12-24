using System.Diagnostics.CodeAnalysis;
using IncomeTax.Application.Cookies;
using IncomeTax.Application.Journey;
using IncomeTax.Domain.Cookies;
using IncomeTax.Presentation.Web.Configuration;
using IncomeTax.Presentation.Web.Filters;
using IncomeTax.Presentation.Web.Middleware;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http.Features;

namespace IncomeTax.Presentation.Web;

[ExcludeFromCodeCoverage(Justification = "Application startup and middleware registration.")]
public static class Program
{
    public static void Main(string[] args)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

        builder.WebHost.ConfigureKestrel(options =>
        {
            options.AddServerHeader = false;
            options.Limits.MaxRequestBodySize = SecurityOptionsConfigurator.MaxRequestBodyBytes;
            options.Limits.MaxRequestHeadersTotalSize = SecurityOptionsConfigurator.MaxRequestBodyBytes;
            options.Limits.MaxRequestLineSize = 4_096;
            options.Limits.KeepAliveTimeout = TimeSpan.FromSeconds(60);
            options.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(15);
        });

        builder.Services.Configure<FormOptions>(SecurityOptionsConfigurator.ConfigureFormOptions);

        builder.Services.AddRazorPages()
            .AddMvcOptions(options =>
            {
                options.Filters.Add<JourneyFilter>();
                options.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor(
                    (_, fieldName) => $"{fieldName} must be a number");
            });

        bool isDevelopment = builder.Environment.IsDevelopment();

        builder.Services.AddAntiforgery(options =>
            SecurityOptionsConfigurator.ConfigureAntiforgery(options, isDevelopment));

        builder.Services.AddHsts(options =>
            SecurityOptionsConfigurator.ConfigureHsts(options, builder.Configuration));

        builder.Services.AddHttpsRedirection(SecurityOptionsConfigurator.ConfigureHttpsRedirection);

        builder.Services.AddHttpContextAccessor();

        IDataProtectionBuilder dataProtection = builder.Services
            .AddDataProtection()
            .SetApplicationName("IncomeTax");

        string? dataProtectionKeysPath = builder.Configuration["DataProtection:KeysPath"];
        if (!string.IsNullOrWhiteSpace(dataProtectionKeysPath))
        {
            dataProtection.PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeysPath));
        }

        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.Configure<CookieServiceOptions>(options =>
            SecurityOptionsConfigurator.ConfigureCookieService(options, isDevelopment));

        builder.Services.AddScoped<CookieService>();
        builder.Services.AddScoped<OnGetJourneyValidator>();
        builder.Services.AddScoped<OnPostJourneyValidator>();

        WebApplication app = builder.Build();

        app.UseForwardedHeaders(SecurityOptionsConfigurator.CreateForwardedHeadersOptions(app.Configuration));
        app.UseMiddleware<SecurityHeadersMiddleware>();
        app.UseExceptionHandler("/error/500");

        if (!app.Environment.IsDevelopment())
        {
            app.UseHttpsRedirection();
        }

        app.UseStatusCodePagesWithReExecute("/error/{0}");

        if (!app.Environment.IsDevelopment())
        {
            app.UseHsts();
        }

        app.Use(async (context, next) =>
        {
            // Error re-execution preserves POST and form headers; clear the failed form feature so /error/{0} does not re-parse an oversized body.
            bool isErrorReExecution =
                context.Features.Get<IStatusCodeReExecuteFeature>() is not null ||
                context.Features.Get<IExceptionHandlerFeature>() is not null;

            if (isErrorReExecution)
            {
                context.Features.Set<IFormFeature>(new FormFeature(FormCollection.Empty));
            }

            try
            {
                if (!isErrorReExecution && context.Request.HasFormContentType)
                {
                    // Eagerly enforce FormOptions limits before MVC's FormValueProviderFactory turns InvalidDataException into a 200 ModelState error.
                    await context.Request.ReadFormAsync(context.RequestAborted);
                }

                await next();
            }
            catch (InvalidDataException) when (!context.Response.HasStarted)
            {
                context.Response.Clear();
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
            }
            catch (BadHttpRequestException exception) when (!context.Response.HasStarted)
            {
                context.Response.Clear();
                context.Response.StatusCode = exception.StatusCode;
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
