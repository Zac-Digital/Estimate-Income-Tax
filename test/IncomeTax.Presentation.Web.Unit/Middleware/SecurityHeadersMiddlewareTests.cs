using System.Buffers.Text;
using IncomeTax.Presentation.Web.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace IncomeTax.Presentation.Web.Unit.Middleware;

public sealed class SecurityHeadersMiddlewareTests
{
    private const string ExpectedPermissionsPolicy =
        "accelerometer=(), autoplay=(), camera=(), display-capture=(), encrypted-media=(), " +
        "fullscreen=(), geolocation=(), gyroscope=(), magnetometer=(), microphone=(), midi=(), " +
        "payment=(), picture-in-picture=(), publickey-credentials-get=(), screen-wake-lock=(), " +
        "usb=(), web-share=()";

    private sealed class FakeHostEnvironment(string environmentName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "IncomeTax.Presentation.Web";
        public string ContentRootPath { get; set; } = string.Empty;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class CapturingResponseFeature : IHttpResponseFeature
    {
        private readonly List<(Func<object, Task> Callback, object State)> _onStarting = [];

        public int StatusCode { get; set; } = StatusCodes.Status200OK;
        public string? ReasonPhrase { get; set; }
        public IHeaderDictionary Headers { get; set; } = new HeaderDictionary();
        public Stream Body { get; set; } = new MemoryStream();
        public bool HasStarted { get; private set; }

        public void OnStarting(Func<object, Task> callback, object state) =>
            _onStarting.Add((callback, state));

        public void OnCompleted(Func<object, Task> callback, object state) { }

        public async Task FireOnStartingAsync()
        {
            HasStarted = true;
            for (int index = _onStarting.Count - 1; index >= 0; index--)
            {
                (Func<object, Task> callback, object state) = _onStarting[index];
                await callback(state);
            }
        }
    }

    private static (DefaultHttpContext Context, CapturingResponseFeature Feature) CreateHttpContext()
    {
        DefaultHttpContext context = new();
        CapturingResponseFeature feature = new();
        context.Features.Set<IHttpResponseFeature>(feature);
        return (context, feature);
    }

    [Fact]
    public void GetCspNonce_When_Context_Is_Null_Throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => SecurityHeadersMiddleware.GetCspNonce(null!));
    }

    [Fact]
    public void GetCspNonce_When_Middleware_Has_Not_Run_Returns_Empty_String()
    {
        DefaultHttpContext context = new();

        Assert.Equal(string.Empty, SecurityHeadersMiddleware.GetCspNonce(context));
    }

    [Fact]
    public async Task InvokeAsync_Generates_Distinct_128Bit_Nonces_Per_Request()
    {
        SecurityHeadersMiddleware middleware = new(
            _ => Task.CompletedTask,
            new FakeHostEnvironment(Environments.Production));

        (DefaultHttpContext firstContext, CapturingResponseFeature firstFeature) = CreateHttpContext();
        (DefaultHttpContext secondContext, CapturingResponseFeature secondFeature) = CreateHttpContext();

        await middleware.InvokeAsync(firstContext);
        await firstFeature.FireOnStartingAsync();
        await middleware.InvokeAsync(secondContext);
        await secondFeature.FireOnStartingAsync();

        string firstNonce = SecurityHeadersMiddleware.GetCspNonce(firstContext);
        string secondNonce = SecurityHeadersMiddleware.GetCspNonce(secondContext);

        Assert.Equal(16, Base64Url.DecodeFromChars(firstNonce).Length);
        Assert.Equal(16, Base64Url.DecodeFromChars(secondNonce).Length);
        Assert.NotEqual(firstNonce, secondNonce);
    }

    [Fact]
    public async Task InvokeAsync_In_Production_Sets_All_Security_Headers_With_UpgradeInsecureRequests()
    {
        string capturedNonce = string.Empty;
        SecurityHeadersMiddleware middleware = new(
            context =>
            {
                capturedNonce = SecurityHeadersMiddleware.GetCspNonce(context);
                context.Response.StatusCode = StatusCodes.Status200OK;
                context.Response.ContentType = "text/html; charset=utf-8";
                return Task.CompletedTask;
            },
            new FakeHostEnvironment(Environments.Production));

        (DefaultHttpContext context, CapturingResponseFeature feature) = CreateHttpContext();

        await middleware.InvokeAsync(context);
        await feature.FireOnStartingAsync();

        string expectedCsp =
            "default-src 'none'; base-uri 'none'; form-action 'self'; frame-ancestors 'none'; object-src 'none'; " +
            $"script-src 'self' 'nonce-{capturedNonce}'; style-src 'self'; img-src 'self'; font-src 'self'; " +
            "manifest-src 'self'; upgrade-insecure-requests";

        Assert.Equal(expectedCsp, context.Response.Headers.ContentSecurityPolicy.ToString());
        Assert.Equal("nosniff", context.Response.Headers.XContentTypeOptions.ToString());
        Assert.Equal("DENY", context.Response.Headers.XFrameOptions.ToString());
        Assert.Equal("no-referrer", context.Response.Headers["Referrer-Policy"].ToString());
        Assert.Equal(ExpectedPermissionsPolicy, context.Response.Headers["Permissions-Policy"].ToString());
        Assert.Equal("no-store", context.Response.Headers.CacheControl.ToString());
    }

    [Fact]
    public async Task InvokeAsync_In_Development_Omits_UpgradeInsecureRequests()
    {
        SecurityHeadersMiddleware middleware = new(
            context =>
            {
                context.Response.ContentType = "text/html; charset=utf-8";
                return Task.CompletedTask;
            },
            new FakeHostEnvironment(Environments.Development));

        (DefaultHttpContext context, CapturingResponseFeature feature) = CreateHttpContext();

        await middleware.InvokeAsync(context);
        await feature.FireOnStartingAsync();

        string nonce = SecurityHeadersMiddleware.GetCspNonce(context);
        string expectedCsp =
            "default-src 'none'; base-uri 'none'; form-action 'self'; frame-ancestors 'none'; object-src 'none'; " +
            $"script-src 'self' 'nonce-{nonce}'; style-src 'self'; img-src 'self'; font-src 'self'; manifest-src 'self'";

        Assert.Equal(expectedCsp, context.Response.Headers.ContentSecurityPolicy.ToString());
    }

    [Fact]
    public async Task InvokeAsync_Survives_Response_Clear_During_Error_ReExecution()
    {
        SecurityHeadersMiddleware middleware = new(
            context =>
            {
                context.Response.Headers.CacheControl = "public, max-age=600";
                context.Response.Clear();
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                context.Response.ContentType = "text/html; charset=utf-8";
                return Task.CompletedTask;
            },
            new FakeHostEnvironment(Environments.Production));

        (DefaultHttpContext context, CapturingResponseFeature feature) = CreateHttpContext();

        await middleware.InvokeAsync(context);
        await feature.FireOnStartingAsync();

        string nonce = SecurityHeadersMiddleware.GetCspNonce(context);
        Assert.Contains($"'nonce-{nonce}'", context.Response.Headers.ContentSecurityPolicy.ToString(), StringComparison.Ordinal);
        Assert.Equal("nosniff", context.Response.Headers.XContentTypeOptions.ToString());
        Assert.Equal("DENY", context.Response.Headers.XFrameOptions.ToString());
        Assert.Equal("no-referrer", context.Response.Headers["Referrer-Policy"].ToString());
        Assert.Equal(ExpectedPermissionsPolicy, context.Response.Headers["Permissions-Policy"].ToString());
        Assert.Equal("no-store", context.Response.Headers.CacheControl.ToString());
    }

    [Theory]
    [InlineData(StatusCodes.Status301MovedPermanently)]
    [InlineData(StatusCodes.Status302Found)]
    [InlineData(StatusCodes.Status307TemporaryRedirect)]
    [InlineData(StatusCodes.Status308PermanentRedirect)]
    [InlineData(StatusCodes.Status400BadRequest)]
    [InlineData(StatusCodes.Status404NotFound)]
    [InlineData(StatusCodes.Status413PayloadTooLarge)]
    [InlineData(StatusCodes.Status500InternalServerError)]
    public async Task InvokeAsync_Applies_NoStore_To_Redirects_And_Error_Statuses(int statusCode)
    {
        SecurityHeadersMiddleware middleware = new(
            context =>
            {
                context.Response.StatusCode = statusCode;
                return Task.CompletedTask;
            },
            new FakeHostEnvironment(Environments.Production));

        (DefaultHttpContext context, CapturingResponseFeature feature) = CreateHttpContext();

        await middleware.InvokeAsync(context);
        await feature.FireOnStartingAsync();

        Assert.Equal("no-store", context.Response.Headers.CacheControl.ToString());
    }

    [Theory]
    [InlineData("text/html")]
    [InlineData("text/html; charset=utf-8")]
    [InlineData("TEXT/HTML; charset=utf-8")]
    public async Task InvokeAsync_Applies_NoStore_To_Html_Responses_CaseInsensitively(string contentType)
    {
        SecurityHeadersMiddleware middleware = new(
            context =>
            {
                context.Response.StatusCode = StatusCodes.Status200OK;
                context.Response.ContentType = contentType;
                return Task.CompletedTask;
            },
            new FakeHostEnvironment(Environments.Production));

        (DefaultHttpContext context, CapturingResponseFeature feature) = CreateHttpContext();

        await middleware.InvokeAsync(context);
        await feature.FireOnStartingAsync();

        Assert.Equal("no-store", context.Response.Headers.CacheControl.ToString());
    }

    [Theory]
    [InlineData(StatusCodes.Status200OK, "text/css")]
    [InlineData(StatusCodes.Status200OK, "text/javascript; charset=utf-8")]
    [InlineData(StatusCodes.Status200OK, "font/woff2")]
    [InlineData(StatusCodes.Status200OK, "image/png")]
    [InlineData(StatusCodes.Status200OK, "application/manifest+json")]
    [InlineData(StatusCodes.Status200OK, null)]
    [InlineData(StatusCodes.Status304NotModified, null)]
    [InlineData(StatusCodes.Status304NotModified, "text/css")]
    public async Task InvokeAsync_Preserves_Static_Asset_Caching_For_200_And_304_Without_NoStore(
        int statusCode,
        string? contentType)
    {
        const string staticCacheControl = "public, max-age=31536000, immutable";
        SecurityHeadersMiddleware middleware = new(
            context =>
            {
                context.Response.StatusCode = statusCode;
                context.Response.ContentType = contentType;
                context.Response.Headers.CacheControl = staticCacheControl;
                return Task.CompletedTask;
            },
            new FakeHostEnvironment(Environments.Production));

        (DefaultHttpContext context, CapturingResponseFeature feature) = CreateHttpContext();

        await middleware.InvokeAsync(context);
        await feature.FireOnStartingAsync();

        Assert.Equal(staticCacheControl, context.Response.Headers.CacheControl.ToString());
        Assert.Equal("nosniff", context.Response.Headers.XContentTypeOptions.ToString());
        Assert.Equal("DENY", context.Response.Headers.XFrameOptions.ToString());
        Assert.Equal("no-referrer", context.Response.Headers["Referrer-Policy"].ToString());
        Assert.Equal(ExpectedPermissionsPolicy, context.Response.Headers["Permissions-Policy"].ToString());
        Assert.False(string.IsNullOrEmpty(context.Response.Headers.ContentSecurityPolicy));
    }
}
