using System.Net;
using IncomeTax.Domain.Cookies;
using IncomeTax.Presentation.Web.Configuration;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.HttpsPolicy;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace IncomeTax.Presentation.Web.Unit.Configuration;

public sealed class SecurityOptionsConfiguratorTests
{
    private static IConfiguration BuildConfiguration(Dictionary<string, string?>? values = null) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(values ?? [])
            .Build();

    [Fact]
    public void CreateForwardedHeadersOptions_Clears_Default_Loopback_Trust_When_Unconfigured()
    {
        ForwardedHeadersOptions options = SecurityOptionsConfigurator.CreateForwardedHeadersOptions(BuildConfiguration());

        Assert.Equal(ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto, options.ForwardedHeaders);
        Assert.Equal(1, options.ForwardLimit);
        Assert.Empty(options.KnownProxies);
        Assert.Empty(options.KnownIPNetworks);
    }

    [Fact]
    public void CreateForwardedHeadersOptions_Parses_Configured_Limit_Proxies_And_Networks()
    {
        IConfiguration configuration = BuildConfiguration(new Dictionary<string, string?>
        {
            ["ForwardedHeaders:ForwardLimit"] = "2",
            ["ForwardedHeaders:KnownProxies:0"] = "172.30.100.2",
            ["ForwardedHeaders:KnownNetworks:0"] = "172.30.100.0/28"
        });

        ForwardedHeadersOptions options = SecurityOptionsConfigurator.CreateForwardedHeadersOptions(configuration);

        Assert.Equal(2, options.ForwardLimit);
        Assert.Equal([IPAddress.Parse("172.30.100.2")], options.KnownProxies);
        Assert.Equal([System.Net.IPNetwork.Parse("172.30.100.0/28")], options.KnownIPNetworks);
    }

    [Fact]
    public async Task ForwardedHeaders_And_HttpsRedirection_Trust_Only_Configured_Ingress_Subnet()
    {
        IConfiguration configuration = BuildConfiguration(new Dictionary<string, string?>
        {
            ["ForwardedHeaders:ForwardLimit"] = "1",
            ["ForwardedHeaders:KnownNetworks:0"] = "172.30.100.0/28"
        });

        ForwardedHeadersOptions forwardedOptions = SecurityOptionsConfigurator.CreateForwardedHeadersOptions(configuration);
        HttpsRedirectionOptions httpsOptions = new();
        SecurityOptionsConfigurator.ConfigureHttpsRedirection(httpsOptions);

        bool nextCalled = false;
        HttpsRedirectionMiddleware httpsMiddleware = new(
            context =>
            {
                nextCalled = true;
                context.Response.StatusCode = StatusCodes.Status200OK;
                return Task.CompletedTask;
            },
            Options.Create(httpsOptions),
            BuildConfiguration(),
            NullLoggerFactory.Instance);

        ForwardedHeadersMiddleware forwardedMiddleware = new(
            httpsMiddleware.Invoke,
            NullLoggerFactory.Instance,
            Options.Create(forwardedOptions));

        // Request from trusted /28 ingress IP with X-Forwarded-Proto: https passes through as HTTPS.
        DefaultHttpContext trustedContext = new();
        trustedContext.Connection.RemoteIpAddress = IPAddress.Parse("172.30.100.3");
        trustedContext.Request.Scheme = "http";
        trustedContext.Request.Host = new HostString("localhost");
        trustedContext.Request.Path = "/salary";
        trustedContext.Request.Headers["X-Forwarded-Proto"] = "https";
        trustedContext.Request.Headers["X-Forwarded-For"] = "203.0.113.10";

        await forwardedMiddleware.Invoke(trustedContext);

        Assert.True(nextCalled);
        Assert.Equal("https", trustedContext.Request.Scheme);
        Assert.Equal(IPAddress.Parse("203.0.113.10"), trustedContext.Connection.RemoteIpAddress);
        Assert.Equal(StatusCodes.Status200OK, trustedContext.Response.StatusCode);

        // Requests from outside the /28 subnet (including loopback) ignore spoofed X-Forwarded-Proto and get 308 redirected.
        foreach (string untrustedIp in new[] { "172.30.100.20", "127.0.0.1" })
        {
            nextCalled = false;
            DefaultHttpContext untrustedContext = new();
            untrustedContext.Connection.RemoteIpAddress = IPAddress.Parse(untrustedIp);
            untrustedContext.Request.Scheme = "http";
            untrustedContext.Request.Host = new HostString("localhost");
            untrustedContext.Request.Path = "/salary";
            untrustedContext.Request.Headers["X-Forwarded-Proto"] = "https";

            await forwardedMiddleware.Invoke(untrustedContext);

            Assert.False(nextCalled);
            Assert.Equal("http", untrustedContext.Request.Scheme);
            Assert.Equal(StatusCodes.Status308PermanentRedirect, untrustedContext.Response.StatusCode);
            Assert.Equal("https://localhost/salary", untrustedContext.Response.Headers.Location.ToString());
        }
    }

    [Fact]
    public async Task ConfigureHsts_Excludes_Loopback_By_Default_And_Sends_365Day_Header_On_Https()
    {
        HstsOptions options = new();
        SecurityOptionsConfigurator.ConfigureHsts(options, BuildConfiguration());

        Assert.Equal(TimeSpan.FromDays(365), options.MaxAge);
        Assert.True(options.IncludeSubDomains);
        Assert.False(options.Preload);
        Assert.Contains("localhost", options.ExcludedHosts, StringComparer.OrdinalIgnoreCase);

        HstsMiddleware middleware = new(_ => Task.CompletedTask, Options.Create(options));

        DefaultHttpContext loopbackHttps = new();
        loopbackHttps.Request.Scheme = "https";
        loopbackHttps.Request.Host = new HostString("localhost");
        await middleware.Invoke(loopbackHttps);
        Assert.False(loopbackHttps.Response.Headers.ContainsKey("Strict-Transport-Security"));

        DefaultHttpContext nonLoopbackHttps = new();
        nonLoopbackHttps.Request.Scheme = "https";
        nonLoopbackHttps.Request.Host = new HostString("estimate.service.gov.uk");
        await middleware.Invoke(nonLoopbackHttps);
        Assert.Equal(
            "max-age=31536000; includeSubDomains",
            nonLoopbackHttps.Response.Headers.StrictTransportSecurity.ToString());

        DefaultHttpContext nonLoopbackHttp = new();
        nonLoopbackHttp.Request.Scheme = "http";
        nonLoopbackHttp.Request.Host = new HostString("estimate.service.gov.uk");
        await middleware.Invoke(nonLoopbackHttp);
        Assert.False(nonLoopbackHttp.Response.Headers.ContainsKey("Strict-Transport-Security"));
    }

    [Fact]
    public async Task ConfigureHsts_When_IncludeLoopback_Is_True_Clears_ExcludedHosts_And_Emits_Header_On_Localhost()
    {
        IConfiguration configuration = BuildConfiguration(new Dictionary<string, string?>
        {
            ["Hsts:IncludeLoopback"] = "true"
        });

        HstsOptions options = new();
        SecurityOptionsConfigurator.ConfigureHsts(options, configuration);

        Assert.Empty(options.ExcludedHosts);

        HstsMiddleware middleware = new(_ => Task.CompletedTask, Options.Create(options));
        DefaultHttpContext localhostHttps = new();
        localhostHttps.Request.Scheme = "https";
        localhostHttps.Request.Host = new HostString("localhost", 8443);

        await middleware.Invoke(localhostHttps);

        Assert.Equal(
            "max-age=31536000; includeSubDomains",
            localhostHttps.Response.Headers.StrictTransportSecurity.ToString());
    }

    [Fact]
    public void ConfigureHttpsRedirection_Sets_308_And_Port_443()
    {
        HttpsRedirectionOptions options = new();

        SecurityOptionsConfigurator.ConfigureHttpsRedirection(options);

        Assert.Equal(StatusCodes.Status308PermanentRedirect, options.RedirectStatusCode);
        Assert.Equal(443, options.HttpsPort);
    }

    [Fact]
    public void ConfigureFormOptions_Applies_16KB_And_256Byte_Limits()
    {
        FormOptions options = new();

        SecurityOptionsConfigurator.ConfigureFormOptions(options);

        Assert.Equal(16, options.ValueCountLimit);
        Assert.Equal(64, options.KeyLengthLimit);
        Assert.Equal(256, options.ValueLengthLimit);
        Assert.Equal(16_384, options.MultipartBodyLengthLimit);
    }

    [Theory]
    [InlineData(false, "__Host-IncomeTax.Antiforgery", CookieSecurePolicy.Always)]
    [InlineData(true, ".IncomeTax.Antiforgery", CookieSecurePolicy.SameAsRequest)]
    public void ConfigureAntiforgery_Applies_Environment_Cookie_Hardening_And_Suppresses_XFrameOptions(
        bool isDevelopment,
        string expectedCookieName,
        CookieSecurePolicy expectedSecurePolicy)
    {
        AntiforgeryOptions options = new();

        SecurityOptionsConfigurator.ConfigureAntiforgery(options, isDevelopment);

        Assert.True(options.SuppressXFrameOptionsHeader);
        Assert.Equal(expectedCookieName, options.Cookie.Name);
        Assert.True(options.Cookie.HttpOnly);
        Assert.True(options.Cookie.IsEssential);
        Assert.Equal("/", options.Cookie.Path);
        Assert.Null(options.Cookie.Domain);
        Assert.Equal(SameSiteMode.Strict, options.Cookie.SameSite);
        Assert.Equal(expectedSecurePolicy, options.Cookie.SecurePolicy);
    }

    [Theory]
    [InlineData(false, "__Host-IncomeTax.Journey", CookieSecurePolicy.Always)]
    [InlineData(true, ".IncomeTax.Journey", CookieSecurePolicy.SameAsRequest)]
    public void ConfigureCookieService_Applies_Environment_Cookie_Hardening_And_Timeouts(
        bool isDevelopment,
        string expectedCookieName,
        CookieSecurePolicy expectedSecurePolicy)
    {
        CookieServiceOptions options = new();

        SecurityOptionsConfigurator.ConfigureCookieService(options, isDevelopment);

        Assert.Equal(TimeSpan.FromMinutes(10), options.IdleTimeout);
        Assert.Equal(TimeSpan.FromMinutes(60), options.AbsoluteTimeout);
        Assert.Equal(expectedCookieName, options.Cookie.Name);
        Assert.True(options.Cookie.HttpOnly);
        Assert.True(options.Cookie.IsEssential);
        Assert.Equal("/", options.Cookie.Path);
        Assert.Null(options.Cookie.Domain);
        Assert.Equal(SameSiteMode.Lax, options.Cookie.SameSite);
        Assert.Equal(expectedSecurePolicy, options.Cookie.SecurePolicy);
    }
}
