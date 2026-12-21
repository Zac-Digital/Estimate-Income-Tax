using System.Diagnostics.CodeAnalysis;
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
    private readonly CookieServiceOptions _options;
    private readonly string _cookieName;

    private Dictionary<string, string>? _state;
    private JourneyStage? _returnToCheckAnswersStage;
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

        _accessor = accessor;
        _protector = dataProtectionProvider.CreateProtector(ProtectorPurpose);
        _timeProvider = timeProvider;
        _options = resolvedOptions;
        _cookieName = resolvedOptions.Cookie.Name;
    }

    public void Update(JourneyStage stage, string value)
    {
        HttpContext context = GetHttpContext();
        Dictionary<string, string> state = LoadState(context);
        state[stage.ToString()] = value;
        _returnToCheckAnswersStage = null;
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

    public JourneyStage? GetReturnToCheckAnswersStage()
    {
        HttpContext context = GetHttpContext();
        Dictionary<string, string> state = LoadState(context);

        if (!_cookieWritten && state.Count > 0)
        {
            WriteCookie(context, state);
        }

        return _returnToCheckAnswersStage;
    }

    public void SetReturnToCheckAnswersStage(JourneyStage stage)
    {
        HttpContext context = GetHttpContext();
        Dictionary<string, string> state = LoadState(context);
        if (state.Count == 0)
        {
            return;
        }

        _returnToCheckAnswersStage = stage;
        WriteCookie(context, state);
    }

    public void ClearReturnToCheckAnswersStage()
    {
        HttpContext context = GetHttpContext();
        Dictionary<string, string> state = LoadState(context);
        if (_returnToCheckAnswersStage is null)
        {
            return;
        }

        _returnToCheckAnswersStage = null;
        WriteCookie(context, state);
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
            _returnToCheckAnswersStage = null;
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
            _returnToCheckAnswersStage = null;
            return _state;
        }

        if (!TryReadPayload(rawCookie, out JourneyCookiePayload? payload) || payload.ExpiresAtUtc <= _timeProvider.GetUtcNow())
        {
            // Clear tampered, malformed, or idle-expired cookies from the browser immediately.
            DeleteCookie(context);
            _state = new Dictionary<string, string>(StringComparer.Ordinal);
            _returnToCheckAnswersStage = null;
            return _state;
        }

        _state = payload.Values;
        _returnToCheckAnswersStage = _state.Count > 0 ? payload.ReturnToCheckAnswersStage : null;
        return _state;
    }

    private bool TryReadPayload(string rawCookie, [NotNullWhen(true)] out JourneyCookiePayload? payload)
    {
        try
        {
            string json = _protector.Unprotect(rawCookie);
            payload = JsonSerializer.Deserialize<JourneyCookiePayload>(json);
            return payload?.Values is not null;
        }
        catch (Exception ex) when (ex is CryptographicException or JsonException)
        {
            payload = null;
            return false;
        }
    }

    private void WriteCookie(HttpContext context, Dictionary<string, string> state)
    {
        DateTimeOffset expiresAtUtc = _timeProvider.GetUtcNow().Add(_options.IdleTimeout);
        string protectedValue = _protector.Protect(JsonSerializer.Serialize(
            new JourneyCookiePayload(expiresAtUtc, state, _returnToCheckAnswersStage)));

        // Response.Cookies.Append does not deduplicate, so strip any earlier header for this cookie from the same request.
        string prefix = $"{_cookieName}=";
        string?[] otherCookies = context.Response.Headers.SetCookie
            .Where(header => header is not null && !header.StartsWith(prefix, StringComparison.Ordinal))
            .ToArray();
        context.Response.Headers.SetCookie = new StringValues(otherCookies);

        context.Response.Cookies.Append(_cookieName, protectedValue, _options.Cookie.Build(context));
        _cookieWritten = true;
    }

    private void DeleteCookie(HttpContext context) =>
        context.Response.Cookies.Delete(_cookieName, _options.Cookie.Build(context));

    private sealed record JourneyCookiePayload(
        DateTimeOffset ExpiresAtUtc,
        Dictionary<string, string> Values,
        JourneyStage? ReturnToCheckAnswersStage = null);
}
