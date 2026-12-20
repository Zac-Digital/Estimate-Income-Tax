using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Threading.RateLimiting;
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

        long sessionCacheSizeLimit = builder.Configuration.GetValue<long?>("SessionCache:SizeLimitBytes") ?? 2 * 1024 * 1024;
        double sessionCacheCompaction = builder.Configuration.GetValue<double?>("SessionCache:CompactionPercentage") ?? 0.25;

        builder.Services.AddDistributedMemoryCache(options =>
        {
            options.SizeLimit = sessionCacheSizeLimit;
            options.CompactionPercentage = sessionCacheCompaction;
        });

        int postPermitLimit = builder.Configuration.GetValue<int?>("RateLimiting:PostPermitLimit") ?? 60;
        int postWindowSeconds = builder.Configuration.GetValue<int?>("RateLimiting:PostWindowSeconds") ?? 60;

        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = (context, _) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan retryAfter))
                {
                    context.HttpContext.Response.Headers.RetryAfter =
                        Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
                }

                return ValueTask.CompletedTask;
            };
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
            {
                if (!HttpMethods.IsPost(httpContext.Request.Method))
                {
                    return RateLimitPartition.GetNoLimiter("read");
                }

                string clientIp = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                return RateLimitPartition.GetSlidingWindowLimiter(clientIp, _ => new SlidingWindowRateLimiterOptions
                {
                    PermitLimit = postPermitLimit,
                    Window = TimeSpan.FromSeconds(postWindowSeconds),
                    SegmentsPerWindow = 6,
                    QueueLimit = 0,
                    AutoReplenishment = true
                });
            });
        });

        builder.Services.AddHttpContextAccessor();
        builder.Services.AddSession(options =>
        {
            options.Cookie.HttpOnly = true;
            options.Cookie.IsEssential = true;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.Cookie.SecurePolicy = cookieSecurePolicy;
            options.IdleTimeout = TimeSpan.FromMinutes(10);
        });

        builder.Services.AddTransient<SessionService>();
        builder.Services.AddTransient<OnGetJourneyValidator>();
        builder.Services.AddTransient<OnPostJourneyValidator>();

        WebApplication app = builder.Build();

        ForwardedHeadersOptions forwardedHeadersOptions = new()
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
            ForwardLimit = 1
        };
        forwardedHeadersOptions.KnownIPNetworks.Add(System.Net.IPNetwork.Parse("10.0.0.0/8"));
        forwardedHeadersOptions.KnownIPNetworks.Add(System.Net.IPNetwork.Parse("172.16.0.0/12"));
        forwardedHeadersOptions.KnownIPNetworks.Add(System.Net.IPNetwork.Parse("192.168.0.0/16"));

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
        app.UseRateLimiter();
        app.UseSession();
        app.MapStaticAssets();
        app.MapRazorPages().WithStaticAssets();

        app.Run();
    }
}
