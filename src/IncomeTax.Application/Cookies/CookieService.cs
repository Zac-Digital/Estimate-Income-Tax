using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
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

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };

    private readonly IHttpContextAccessor _accessor;
    private readonly IDataProtector _protector;
    private readonly TimeProvider _timeProvider;
    private readonly CookieServiceOptions _options;
    private readonly string _cookieName;

    private JourneyState? _state;
    private DateTimeOffset? _absoluteExpiresAtUtc;
    private bool _cookieWritten;

    public CookieService(
        IHttpContextAccessor accessor,
        IDataProtectionProvider dataProtectionProvider,
        TimeProvider timeProvider,
        IOptions<CookieServiceOptions> options)
    {
        CookieServiceOptions resolvedOptions = options.Value;
        ArgumentException.ThrowIfNullOrWhiteSpace(resolvedOptions.Cookie.Name);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(resolvedOptions.IdleTimeout, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfLessThan(resolvedOptions.AbsoluteTimeout, resolvedOptions.IdleTimeout);

        _accessor = accessor;
        _protector = dataProtectionProvider.CreateProtector(ProtectorPurpose);
        _timeProvider = timeProvider;
        _options = resolvedOptions;
        _cookieName = resolvedOptions.Cookie.Name;
    }

    public JourneyState GetState()
    {
        HttpContext context = GetHttpContext();
        JourneyState state = LoadState(context);

        // Slide the idle timeout once per request when active journey state is read.
        if (!_cookieWritten && !state.IsEmpty)
        {
            WriteCookie(context, state);
        }

        return state;
    }

    public void SaveState(JourneyState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        if (state.IsEmpty)
        {
            Clear();
            return;
        }

        HttpContext context = GetHttpContext();
        LoadState(context);
        _state = state;
        WriteCookie(context, state);
    }

    public void UpdateState(Func<JourneyState, JourneyState> update)
    {
        ArgumentNullException.ThrowIfNull(update);

        HttpContext context = GetHttpContext();
        JourneyState current = LoadState(context);
        SaveState(update(current));
    }

    public void Clear()
    {
        HttpContext context = GetHttpContext();
        _state = JourneyState.Empty;
        _absoluteExpiresAtUtc = null;
        DeleteCookie(context);
    }

    private HttpContext GetHttpContext() =>
        _accessor.HttpContext ?? throw new InvalidOperationException("No active HTTP context is available.");

    private JourneyState LoadState(HttpContext context)
    {
        // Cache decrypted state for this scoped request so repeated reads/writes share one copy.
        if (_state is not null)
        {
            return _state;
        }

        string? rawCookie = context.Request.Cookies[_cookieName];
        if (string.IsNullOrEmpty(rawCookie))
        {
            _state = JourneyState.Empty;
            return _state;
        }

        DateTimeOffset now = _timeProvider.GetUtcNow();
        if (!TryReadPayload(rawCookie, out JourneyCookiePayload? payload) ||
            payload.IdleExpiresAtUtc <= now ||
            payload.AbsoluteExpiresAtUtc <= now)
        {
            // Clear tampered, malformed, or expired cookies from the browser immediately.
            DeleteCookie(context);
            _state = JourneyState.Empty;
            _absoluteExpiresAtUtc = null;
            return _state;
        }

        _state = payload.State;
        _absoluteExpiresAtUtc = payload.AbsoluteExpiresAtUtc;
        return _state;
    }

    private bool TryReadPayload(string rawCookie, [NotNullWhen(true)] out JourneyCookiePayload? payload)
    {
        try
        {
            string json = _protector.Unprotect(rawCookie);
            payload = JsonSerializer.Deserialize<JourneyCookiePayload>(json, SerializerOptions);
            return payload?.State is not null;
        }
        catch (Exception ex) when (ex is CryptographicException or JsonException)
        {
            payload = null;
            return false;
        }
    }

    private void WriteCookie(HttpContext context, JourneyState state)
    {
        if (context.Response.HasStarted)
        {
            return;
        }

        DateTimeOffset now = _timeProvider.GetUtcNow();
        DateTimeOffset absoluteExpiresAtUtc = _absoluteExpiresAtUtc ?? now.Add(_options.AbsoluteTimeout);
        _absoluteExpiresAtUtc = absoluteExpiresAtUtc;

        DateTimeOffset idleExpiresAtUtc = now.Add(_options.IdleTimeout);
        if (idleExpiresAtUtc > absoluteExpiresAtUtc)
        {
            idleExpiresAtUtc = absoluteExpiresAtUtc;
        }

        string protectedValue = _protector.Protect(
            JsonSerializer.Serialize(new JourneyCookiePayload(idleExpiresAtUtc, absoluteExpiresAtUtc, state), SerializerOptions));

        StripExistingJourneyCookieHeaders(context);
        context.Response.Cookies.Append(_cookieName, protectedValue, _options.Cookie.Build(context));
        _cookieWritten = true;
    }

    private void DeleteCookie(HttpContext context)
    {
        if (context.Response.HasStarted)
        {
            return;
        }

        StripExistingJourneyCookieHeaders(context);
        context.Response.Cookies.Delete(_cookieName, _options.Cookie.Build(context));
    }

    private void StripExistingJourneyCookieHeaders(HttpContext context)
    {
        // Response.Cookies does not deduplicate, so strip any earlier header for this cookie from the same request.
        string prefix = $"{_cookieName}=";
        string?[] otherCookies = context.Response.Headers.SetCookie
            .Where(header => header is not null && !header.StartsWith(prefix, StringComparison.Ordinal))
            .ToArray();
        context.Response.Headers.SetCookie = new StringValues(otherCookies);
    }

    private sealed record JourneyCookiePayload(
        DateTimeOffset IdleExpiresAtUtc,
        DateTimeOffset AbsoluteExpiresAtUtc,
        JourneyState State);
}
