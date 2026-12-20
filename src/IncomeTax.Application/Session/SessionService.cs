using System.Security.Cryptography;
using System.Text.Json;
using IncomeTax.Domain.Journey;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;

namespace IncomeTax.Application.Session;

public sealed class SessionService
{
    private const string ProtectorPurpose = "IncomeTax.Journey.Session.v1";

    private readonly IHttpContextAccessor _accessor;
    private readonly IDataProtector _protector;
    private readonly TimeProvider _timeProvider;
    private readonly JourneySessionOptions _options;

    private Dictionary<string, string>? _state;
    private bool _cookieWritten;

    public SessionService(
        IHttpContextAccessor accessor,
        IDataProtectionProvider dataProtectionProvider,
        TimeProvider timeProvider,
        IOptions<JourneySessionOptions> options)
    {
        JourneySessionOptions resolvedOptions = options.Value;
        ArgumentException.ThrowIfNullOrWhiteSpace(resolvedOptions.CookieName);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(resolvedOptions.IdleTimeout, TimeSpan.Zero);

        _accessor = accessor;
        _protector = dataProtectionProvider.CreateProtector(ProtectorPurpose);
        _timeProvider = timeProvider;
        _options = resolvedOptions;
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
        if (_state is not null)
        {
            return _state;
        }

        string? rawCookie = context.Request.Cookies[_options.CookieName];
        if (string.IsNullOrEmpty(rawCookie))
        {
            _state = new Dictionary<string, string>(StringComparer.Ordinal);
            return _state;
        }

        JourneyCookiePayload? payload = TryUnprotectPayload(rawCookie);
        if (payload is null || payload.ExpiresAtUtc <= _timeProvider.GetUtcNow())
        {
            _state = new Dictionary<string, string>(StringComparer.Ordinal);
            DeleteCookie(context);
            return _state;
        }

        _state = new Dictionary<string, string>(payload.Values, StringComparer.Ordinal);
        return _state;
    }

    private JourneyCookiePayload? TryUnprotectPayload(string rawCookie)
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
        DateTimeOffset expiresAtUtc = _timeProvider.GetUtcNow().Add(_options.IdleTimeout);
        string json = JsonSerializer.Serialize(new JourneyCookiePayload(expiresAtUtc, state));
        string protectedValue = _protector.Protect(json);

        RemovePendingCookieHeader(context.Response);
        context.Response.Cookies.Append(_options.CookieName, protectedValue, BuildCookieOptions(context));
        _cookieWritten = true;
    }

    private void DeleteCookie(HttpContext context)
    {
        context.Response.Cookies.Delete(_options.CookieName, BuildCookieOptions(context));
        _cookieWritten = false;
    }

    private void RemovePendingCookieHeader(HttpResponse response)
    {
        StringValues existingHeaders = response.Headers.SetCookie;
        if (existingHeaders.Count == 0)
        {
            return;
        }

        string prefix = $"{_options.CookieName}=";
        string?[] preserved = existingHeaders
            .Where(header => header is not null && !header.StartsWith(prefix, StringComparison.Ordinal))
            .ToArray();

        response.Headers.SetCookie = new StringValues(preserved);
    }

    private CookieOptions BuildCookieOptions(HttpContext context)
    {
        bool isSecure = _options.SecurePolicy switch
        {
            CookieSecurePolicy.Always => true,
            CookieSecurePolicy.None => false,
            _ => context.Request.IsHttps
        };

        return new CookieOptions
        {
            HttpOnly = true,
            IsEssential = true,
            Path = "/",
            SameSite = SameSiteMode.Lax,
            Secure = isSecure
        };
    }

    private sealed record JourneyCookiePayload(DateTimeOffset ExpiresAtUtc, Dictionary<string, string> Values);
}
