using System.Buffers.Text;
using System.Security.Cryptography;

namespace IncomeTax.Presentation.Web.Middleware;

public sealed class SecurityHeadersMiddleware(RequestDelegate next, IHostEnvironment environment)
{
    private const int NonceByteLength = 16;

    private const string PermissionsPolicyValue =
        "accelerometer=(), autoplay=(), camera=(), display-capture=(), encrypted-media=(), " +
        "fullscreen=(), geolocation=(), gyroscope=(), magnetometer=(), microphone=(), midi=(), " +
        "payment=(), picture-in-picture=(), publickey-credentials-get=(), screen-wake-lock=(), " +
        "usb=(), web-share=()";

    private static readonly object NonceItemKey = new();

    public static string GetCspNonce(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return context.Items.TryGetValue(NonceItemKey, out object? value) && value is string nonce
            ? nonce
            : string.Empty;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        string nonce = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(NonceByteLength));
        context.Items[NonceItemKey] = nonce;

        string contentSecurityPolicy = BuildContentSecurityPolicy(nonce, environment.IsDevelopment());

        context.Response.OnStarting(static state =>
        {
            (HttpResponse response, string csp) = ((HttpResponse, string))state;
            ApplySecurityHeaders(response, csp);
            return Task.CompletedTask;
        }, (context.Response, contentSecurityPolicy));

        await next(context);
    }

    private static string BuildContentSecurityPolicy(string nonce, bool isDevelopment)
    {
        string basePolicy =
            $"default-src 'none'; base-uri 'none'; form-action 'self'; frame-ancestors 'none'; object-src 'none'; " +
            $"script-src 'self' 'nonce-{nonce}'; style-src 'self'; img-src 'self'; font-src 'self'; manifest-src 'self'";

        return isDevelopment
            ? basePolicy
            : $"{basePolicy}; upgrade-insecure-requests";
    }

    private static void ApplySecurityHeaders(HttpResponse response, string contentSecurityPolicy)
    {
        IHeaderDictionary headers = response.Headers;
        headers.ContentSecurityPolicy = contentSecurityPolicy;
        headers.XContentTypeOptions = "nosniff";
        headers.XFrameOptions = "DENY";
        headers["Referrer-Policy"] = "no-referrer";
        headers["Permissions-Policy"] = PermissionsPolicyValue;

        if (ShouldPreventCaching(response))
        {
            headers.CacheControl = "no-store";
        }
    }

    private static bool ShouldPreventCaching(HttpResponse response)
    {
        int statusCode = response.StatusCode;
        if (statusCode >= StatusCodes.Status400BadRequest)
        {
            return true;
        }

        if (statusCode is >= StatusCodes.Status300MultipleChoices and < StatusCodes.Status400BadRequest &&
            statusCode != StatusCodes.Status304NotModified)
        {
            return true;
        }

        return response.ContentType is not null &&
               response.ContentType.StartsWith("text/html", StringComparison.OrdinalIgnoreCase);
    }
}
