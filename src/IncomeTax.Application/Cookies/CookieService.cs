using System.Security.Cryptography;
using System.Text.Json;
using IncomeTax.Domain.Cookies;
using IncomeTax.Domain.Journey;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;

namespace IncomeTax.Application.Cookies;

public sealed class CookieService
{
    // Isolates journey cookie encryption from other Data Protection consumers (e.g. antiforgery)
    // and automatically invalidates cookies created by earlier builds.
    private static readonly string ProtectorPurpose =
        $"IncomeTax.Journey.Cookie.{typeof(CookieService).Assembly.ManifestModule.ModuleVersionId:N}";

    private readonly IHttpContextAccessor _accessor;
    private readonly IDataProtector _protector;
    private readonly TimeProvider _timeProvider;
    private readonly TimeSpan _idleTimeout;
    private readonly string _cookieName;
    private readonly CookieBuilder _cookieBuilder;

    private Dictionary<string, string>? _state;
    private bool _cookieWritten;

    public CookieService(
        IHttpContextAccessor accessor,
        IDataProtectionProvider dataProtectionProvider,
        TimeProvider timeProvider,
        IOptions<CookieServiceOptions> options)
    {
        CookieServiceOptions resolvedOptions = options.Value;
        ArgumentException.ThrowIfNullOrWhiteSpace(resolvedOptions.Name);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(resolvedOptions.IdleTimeout, TimeSpan.Zero);

        _accessor = accessor;
        _protector = dataProtectionProvider.CreateProtector(ProtectorPurpose);
        _timeProvider = timeProvider;
        _idleTimeout = resolvedOptions.IdleTimeout;
        _cookieName = resolvedOptions.Name;
        _cookieBuilder = new CookieBuilder
        {
            Name = resolvedOptions.Name,
            HttpOnly = resolvedOptions.HttpOnly,
            IsEssential = resolvedOptions.IsEssential,
            Path = resolvedOptions.Path,
            SameSite = SameSiteMode.Lax,
            SecurePolicy = resolvedOptions.AlwaysSecure
                ? CookieSecurePolicy.Always
                : CookieSecurePolicy.SameAsRequest
        };
    }

    public void Update(JourneyStage stage, string value)
    {
        HttpContext context = GetHttpContext();
        Dictionary<string, string> state = LoadState(context);
        state[stage.ToString()] = value;
        WriteCookie(context, state);
    }

    public string? Get(JourneyStage stage)
    {
        HttpContext context = GetHttpContext();
        Dictionary<string, string> state = LoadState(context);

        // Slide the idle timeout once per request when active journey state is read.
        if (!_cookieWritten && state.Count > 0)
        {
            WriteCookie(context, state);
        }

        return state.GetValueOrDefault(stage.ToString());
    }

    public void Remove(JourneyStage stage)
    {
        HttpContext context = GetHttpContext();
        Dictionary<string, string> state = LoadState(context);
        if (!state.Remove(stage.ToString()))
        {
            return;
        }

        if (state.Count == 0)
        {
            DeleteCookie(context);
            return;
        }

        WriteCookie(context, state);
    }

    private HttpContext GetHttpContext() =>
        _accessor.HttpContext ?? throw new InvalidOperationException("No active HTTP context is available.");

    private Dictionary<string, string> LoadState(HttpContext context)
    {
        // Cache decrypted state for this scoped request so repeated reads/writes share one copy.
        if (_state is not null)
        {
            return _state;
        }

        string? rawCookie = context.Request.Cookies[_cookieName];
        if (string.IsNullOrEmpty(rawCookie))
        {
            _state = new Dictionary<string, string>(StringComparer.Ordinal);
            return _state;
        }

        JourneyCookiePayload? payload = TryReadPayload(rawCookie);
        if (payload is null || payload.ExpiresAtUtc <= _timeProvider.GetUtcNow())
        {
            // Clear tampered, malformed, or idle-expired cookies from the browser immediately.
            DeleteCookie(context);
            _state = new Dictionary<string, string>(StringComparer.Ordinal);
            return _state;
        }

        _state = payload.Values;
        return _state;
    }

    private JourneyCookiePayload? TryReadPayload(string rawCookie)
    {
        try
        {
            string json = _protector.Unprotect(rawCookie);
            JourneyCookiePayload? payload = JsonSerializer.Deserialize<JourneyCookiePayload>(json);
            return payload?.Values is null ? null : payload;
        }
        catch (Exception ex) when (ex is CryptographicException or JsonException)
        {
            return null;
        }
    }

    private void WriteCookie(HttpContext context, Dictionary<string, string> state)
    {
        DateTimeOffset expiresAtUtc = _timeProvider.GetUtcNow().Add(_idleTimeout);
        string protectedValue = _protector.Protect(JsonSerializer.Serialize(new JourneyCookiePayload(expiresAtUtc, state)));

        // Response.Cookies.Append does not deduplicate, so strip any earlier header for this cookie from the same request.
        string prefix = $"{_cookieName}=";
        string?[] otherCookies = context.Response.Headers.SetCookie
            .Where(header => header is not null && !header.StartsWith(prefix, StringComparison.Ordinal))
            .ToArray();
        context.Response.Headers.SetCookie = new StringValues(otherCookies);

        context.Response.Cookies.Append(_cookieName, protectedValue, _cookieBuilder.Build(context));
        _cookieWritten = true;
    }

    private void DeleteCookie(HttpContext context) =>
        context.Response.Cookies.Delete(_cookieName, _cookieBuilder.Build(context));

    private sealed record JourneyCookiePayload(DateTimeOffset ExpiresAtUtc, Dictionary<string, string> Values);
}
