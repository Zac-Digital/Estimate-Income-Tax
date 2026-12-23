using System.Text.Json;
using IncomeTax.Application.Cookies;
using IncomeTax.Domain.Cookies;
using IncomeTax.Domain.Journey;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;

namespace IncomeTax.Application.Unit.Cookies;

public sealed class CookieServiceTests
{
    private const string CookieName = ".IncomeTax.Journey";
    private static readonly string ProtectorPurpose =
        $"IncomeTax.Journey.Cookie.{typeof(CookieService).Assembly.ManifestModule.ModuleVersionId:N}";

    private readonly EphemeralDataProtectionProvider _provider = new();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero));

    private sealed class FakeTimeProvider(DateTimeOffset startTime) : TimeProvider
    {
        private DateTimeOffset _utcNow = startTime;

        public override DateTimeOffset GetUtcNow() => _utcNow;

        public void Advance(TimeSpan delta) => _utcNow = _utcNow.Add(delta);
    }

    private sealed class StartedResponseFeature : IHttpResponseFeature
    {
        public int StatusCode { get; set; } = StatusCodes.Status200OK;
        public string? ReasonPhrase { get; set; }
        public IHeaderDictionary Headers { get; set; } = new HeaderDictionary();
        public Stream Body { get; set; } = Stream.Null;
        public bool HasStarted => true;
        public void OnStarting(Func<object, Task> callback, object state) { }
        public void OnCompleted(Func<object, Task> callback, object state) { }
    }

    private static CookieServiceOptions CreateOptions(CookieSecurePolicy securePolicy = CookieSecurePolicy.Always)
    {
        CookieServiceOptions options = new()
        {
            IdleTimeout = TimeSpan.FromMinutes(10),
            AbsoluteTimeout = TimeSpan.FromMinutes(60)
        };
        options.Cookie.Name = CookieName;
        options.Cookie.HttpOnly = true;
        options.Cookie.IsEssential = true;
        options.Cookie.Path = "/";
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = securePolicy;
        return options;
    }

    private (CookieService Service, DefaultHttpContext Context) CreateService(
        CookieServiceOptions? options = null,
        string? requestCookieValue = null,
        bool isHttps = true,
        bool responseStarted = false)
    {
        DefaultHttpContext context = new();
        context.Request.Scheme = isHttps ? "https" : "http";

        if (responseStarted)
        {
            context.Features.Set<IHttpResponseFeature>(new StartedResponseFeature());
        }

        CookieServiceOptions resolvedOptions = options ?? CreateOptions();
        if (requestCookieValue is not null)
        {
            context.Request.Headers.Cookie = $"{resolvedOptions.Cookie.Name}={requestCookieValue}";
        }

        HttpContextAccessor accessor = new() { HttpContext = context };
        CookieService service = new(accessor, _provider, _time, Options.Create(resolvedOptions));
        return (service, context);
    }

    private static string ExtractCookieValue(HttpResponse response)
    {
        string prefix = $"{CookieName}=";
        string header = Assert.Single(
            response.Headers.SetCookie,
            value => value is not null && value.StartsWith(prefix, StringComparison.Ordinal))!;

        int endIndex = header.IndexOf(';', prefix.Length);
        return endIndex < 0 ? header[prefix.Length..] : header[prefix.Length..endIndex];
    }

    private static void AssertCookieDeleted(HttpResponse response)
    {
        string prefix = $"{CookieName}=";
        string deleteHeader = Assert.Single(
            response.Headers.SetCookie,
            value => value is not null && value.StartsWith(prefix, StringComparison.Ordinal))!;
        Assert.StartsWith($"{CookieName}=;", deleteHeader, StringComparison.Ordinal);
        Assert.Contains("expires=Thu, 01 Jan 1970 00:00:00 GMT", deleteHeader, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void Constructor_When_CookieName_Is_Missing_Or_Whitespace_Throws(string? cookieName)
    {
        CookieServiceOptions options = new()
        {
            IdleTimeout = TimeSpan.FromMinutes(10),
            AbsoluteTimeout = TimeSpan.FromMinutes(60)
        };
        if (cookieName is not null)
        {
            options.Cookie.Name = cookieName;
        }

        Assert.ThrowsAny<ArgumentException>(() => CreateService(options));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_When_IdleTimeout_Is_Not_Positive_Throws(int seconds)
    {
        CookieServiceOptions options = CreateOptions();
        options.IdleTimeout = TimeSpan.FromSeconds(seconds);

        Assert.Throws<ArgumentOutOfRangeException>(() => CreateService(options));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(599)]
    public void Constructor_When_AbsoluteTimeout_Is_Not_Positive_Or_Less_Than_IdleTimeout_Throws(int seconds)
    {
        CookieServiceOptions options = CreateOptions();
        options.AbsoluteTimeout = TimeSpan.FromSeconds(seconds);

        Assert.Throws<ArgumentOutOfRangeException>(() => CreateService(options));
    }

    [Fact]
    public void Constructor_When_AbsoluteTimeout_Equals_IdleTimeout_Succeeds()
    {
        CookieServiceOptions options = CreateOptions();
        options.AbsoluteTimeout = options.IdleTimeout;

        (CookieService service, _) = CreateService(options);

        Assert.Equal(JourneyState.Empty, service.GetState());
    }

    [Fact]
    public void Operations_When_No_Active_HttpContext_Throw_InvalidOperationException()
    {
        CookieService service = new(new HttpContextAccessor(), _provider, _time, Options.Create(CreateOptions()));

        InvalidOperationException getException = Assert.Throws<InvalidOperationException>(() => service.GetState());
        InvalidOperationException saveException = Assert.Throws<InvalidOperationException>(() =>
            service.SaveState(new JourneyState(SalaryAmount: 32768m, SalaryPeriod: SalaryPeriod.Year)));
        InvalidOperationException clearException = Assert.Throws<InvalidOperationException>(service.Clear);

        Assert.Equal("No active HTTP context is available.", getException.Message);
        Assert.Equal("No active HTTP context is available.", saveException.Message);
        Assert.Equal("No active HTTP context is available.", clearException.Message);
    }

    [Fact]
    public void SaveState_When_State_Is_Null_Throws_ArgumentNullException()
    {
        (CookieService service, _) = CreateService();

        ArgumentNullException exception = Assert.Throws<ArgumentNullException>(() => service.SaveState(null!));

        Assert.Equal("state", exception.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void GetState_When_Cookie_Is_Missing_Or_Empty_Returns_Empty_Without_Setting_Cookie(string? requestCookieValue)
    {
        (CookieService service, DefaultHttpContext context) = CreateService(requestCookieValue: requestCookieValue);

        Assert.Equal(JourneyState.Empty, service.GetState());
        Assert.Empty(context.Response.Headers.SetCookie.ToArray());
    }

    [Fact]
    public void SaveState_Persists_Encrypted_Typed_State_With_Configured_Attributes_Across_Requests()
    {
        JourneyState expected = new(
            SalaryAmount: 32768.64m,
            SalaryPeriod: SalaryPeriod.Year,
            OverStatePensionAge: false);

        (CookieService firstRequest, DefaultHttpContext firstContext) = CreateService();
        firstRequest.SaveState(expected);

        string setCookie = Assert.Single(firstContext.Response.Headers.SetCookie)!;
        string cookieValue = ExtractCookieValue(firstContext.Response);
        Assert.DoesNotContain("32768", cookieValue, StringComparison.Ordinal);
        Assert.Contains("httponly", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("path=/", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("max-age=", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("expires=", setCookie, StringComparison.OrdinalIgnoreCase);

        (CookieService secondRequest, _) = CreateService(requestCookieValue: cookieValue);
        Assert.Equal(expected, secondRequest.GetState());
    }

    [Theory]
    [InlineData(CookieSecurePolicy.Always, false, true)]
    [InlineData(CookieSecurePolicy.Always, true, true)]
    [InlineData(CookieSecurePolicy.None, true, false)]
    [InlineData(CookieSecurePolicy.SameAsRequest, true, true)]
    [InlineData(CookieSecurePolicy.SameAsRequest, false, false)]
    public void SaveState_Applies_Configured_CookieSecurePolicy(
        CookieSecurePolicy policy, bool isHttps, bool expectedSecure)
    {
        (CookieService service, DefaultHttpContext context) = CreateService(CreateOptions(policy), isHttps: isHttps);
        service.SaveState(new JourneyState(SalaryAmount: 32768m, SalaryPeriod: SalaryPeriod.Year));

        string setCookie = Assert.Single(context.Response.Headers.SetCookie)!;
        Assert.Equal(expectedSecure, setCookie.Contains("; secure", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Multiple_Mutations_In_One_Request_Emit_Single_Journey_Cookie_And_Preserve_Other_Cookies()
    {
        (CookieService firstRequest, DefaultHttpContext firstContext) = CreateService();
        firstContext.Response.Headers.SetCookie = new StringValues(".AspNetCore.Antiforgery=token; path=/; httponly");

        firstRequest.SaveState(new JourneyState(SalaryAmount: 100m, SalaryPeriod: SalaryPeriod.Day, DaysWorked: 5m));
        firstRequest.SaveState(new JourneyState(SalaryAmount: 32768m, SalaryPeriod: SalaryPeriod.Year));

        Assert.Equal(2, firstContext.Response.Headers.SetCookie.Count);
        Assert.Contains(".AspNetCore.Antiforgery=token; path=/; httponly", firstContext.Response.Headers.SetCookie.ToArray());

        (CookieService secondRequest, _) = CreateService(requestCookieValue: ExtractCookieValue(firstContext.Response));
        JourneyState actual = secondRequest.GetState();
        Assert.Equal(32768m, actual.SalaryAmount);
        Assert.Equal(SalaryPeriod.Year, actual.SalaryPeriod);
        Assert.Null(actual.DaysWorked);
    }

    [Fact]
    public void SaveState_With_Empty_State_Strips_Earlier_Journey_Cookie_And_Preserves_Sibling_Cookies()
    {
        (CookieService request, DefaultHttpContext context) = CreateService();
        context.Response.Headers.SetCookie = new StringValues(".AspNetCore.Antiforgery=token; path=/; httponly");

        request.SaveState(new JourneyState(SalaryAmount: 32768m, SalaryPeriod: SalaryPeriod.Year));
        request.SaveState(JourneyState.Empty);

        Assert.Equal(2, context.Response.Headers.SetCookie.Count);
        Assert.Contains(".AspNetCore.Antiforgery=token; path=/; httponly", context.Response.Headers.SetCookie.ToArray());
        AssertCookieDeleted(context.Response);
        Assert.Equal(JourneyState.Empty, request.GetState());
    }

    [Fact]
    public void Clear_Strips_Earlier_Journey_Cookie_And_Preserves_Sibling_Cookies()
    {
        (CookieService request, DefaultHttpContext context) = CreateService();
        context.Response.Headers.SetCookie = new StringValues(".AspNetCore.Antiforgery=token; path=/; httponly");

        request.SaveState(new JourneyState(SalaryAmount: 32768m, SalaryPeriod: SalaryPeriod.Year));
        request.Clear();

        Assert.Equal(2, context.Response.Headers.SetCookie.Count);
        Assert.Contains(".AspNetCore.Antiforgery=token; path=/; httponly", context.Response.Headers.SetCookie.ToArray());
        AssertCookieDeleted(context.Response);
        Assert.Equal(JourneyState.Empty, request.GetState());
    }

    [Fact]
    public void Write_And_Delete_When_Response_Has_Started_Skip_Header_Mutation()
    {
        (CookieService writeRequest, DefaultHttpContext writeContext) = CreateService(responseStarted: true);
        writeRequest.SaveState(new JourneyState(SalaryAmount: 32768m, SalaryPeriod: SalaryPeriod.Year));
        Assert.Empty(writeContext.Response.Headers.SetCookie.ToArray());

        writeRequest.Clear();
        Assert.Empty(writeContext.Response.Headers.SetCookie.ToArray());
    }

    [Fact]
    public void GetState_Before_IdleTimeout_Slides_Expiration_Window_Once_Per_Request()
    {
        JourneyState expected = new(SalaryAmount: 32768m, SalaryPeriod: SalaryPeriod.Year);
        (CookieService writeRequest, DefaultHttpContext writeContext) = CreateService();
        writeRequest.SaveState(expected);
        string initialCookie = ExtractCookieValue(writeContext.Response);

        _time.Advance(TimeSpan.FromMinutes(9) + TimeSpan.FromSeconds(59));
        (CookieService readRequest, DefaultHttpContext readContext) = CreateService(requestCookieValue: initialCookie);
        Assert.Equal(expected, readRequest.GetState());
        string refreshedCookie = ExtractCookieValue(readContext.Response);

        Assert.Equal(expected, readRequest.GetState());
        Assert.Single(readContext.Response.Headers.SetCookie);
        Assert.Equal(refreshedCookie, ExtractCookieValue(readContext.Response));

        _time.Advance(TimeSpan.FromMinutes(9) + TimeSpan.FromSeconds(59));
        (CookieService thirdRequest, _) = CreateService(requestCookieValue: refreshedCookie);
        Assert.Equal(expected, thirdRequest.GetState());

        (CookieService replayRequest, DefaultHttpContext replayContext) = CreateService(requestCookieValue: initialCookie);
        Assert.Equal(JourneyState.Empty, replayRequest.GetState());
        AssertCookieDeleted(replayContext.Response);
    }

    [Theory]
    [InlineData(600)]
    [InlineData(601)]
    public void GetState_At_Or_After_IdleTimeout_Returns_Empty_And_Deletes_Cookie(int elapsedSeconds)
    {
        (CookieService writeRequest, DefaultHttpContext writeContext) = CreateService();
        writeRequest.SaveState(new JourneyState(SalaryAmount: 32768m, SalaryPeriod: SalaryPeriod.Year));
        string cookieValue = ExtractCookieValue(writeContext.Response);

        _time.Advance(TimeSpan.FromSeconds(elapsedSeconds));
        (CookieService expiredRequest, DefaultHttpContext expiredContext) = CreateService(requestCookieValue: cookieValue);

        Assert.Equal(JourneyState.Empty, expiredRequest.GetState());
        AssertCookieDeleted(expiredContext.Response);
    }

    [Fact]
    public void SaveState_When_Incoming_Cookie_Is_Expired_Replaces_With_Fresh_State()
    {
        (CookieService writeRequest, DefaultHttpContext writeContext) = CreateService();
        writeRequest.SaveState(new JourneyState(SalaryAmount: 32768m, SalaryPeriod: SalaryPeriod.Year, OverStatePensionAge: false));
        string expiredCookie = ExtractCookieValue(writeContext.Response);

        _time.Advance(TimeSpan.FromMinutes(11));
        (CookieService freshRequest, DefaultHttpContext freshContext) = CreateService(requestCookieValue: expiredCookie);
        JourneyState freshState = new(SalaryAmount: 45000m, SalaryPeriod: SalaryPeriod.Year);
        freshRequest.SaveState(freshState);

        Assert.Single(freshContext.Response.Headers.SetCookie);
        (CookieService verifyRequest, _) = CreateService(requestCookieValue: ExtractCookieValue(freshContext.Response));
        Assert.Equal(freshState, verifyRequest.GetState());
    }

    [Fact]
    public void GetState_When_Cookie_Is_Tampered_Returns_Empty_And_Deletes_Cookie()
    {
        (CookieService writeRequest, DefaultHttpContext writeContext) = CreateService();
        writeRequest.SaveState(new JourneyState(SalaryAmount: 32768m, SalaryPeriod: SalaryPeriod.Year));
        string validCookie = ExtractCookieValue(writeContext.Response);
        string tamperedCookie = validCookie[..^1] + (validCookie[^1] == 'A' ? 'B' : 'A');

        (CookieService tamperedRequest, DefaultHttpContext tamperedContext) = CreateService(requestCookieValue: tamperedCookie);

        Assert.Equal(JourneyState.Empty, tamperedRequest.GetState());
        AssertCookieDeleted(tamperedContext.Response);
    }

    [Fact]
    public void Clear_Strips_Earlier_Journey_Cookie_With_Different_Path_And_Preserves_Sibling_Cookies()
    {
        (CookieService request, DefaultHttpContext context) = CreateService();
        context.Response.Headers.SetCookie = new StringValues([
            $"{CookieName}=stale; path=/other",
            $"{CookieName}.Other=keep; path=/"
        ]);

        request.Clear();

        Assert.Equal(2, context.Response.Headers.SetCookie.Count);
        Assert.Contains($"{CookieName}.Other=keep; path=/", context.Response.Headers.SetCookie.ToArray());
        AssertCookieDeleted(context.Response);
    }

    [Fact]
    public void GetState_When_Slid_Repeatedly_Clamps_IdleExpiry_And_Expires_At_AbsoluteTimeout()
    {
        DateTimeOffset start = _time.GetUtcNow();
        DateTimeOffset expectedAbsoluteExpiry = start.AddMinutes(60);
        JourneyState expected = new(SalaryAmount: 32768m, SalaryPeriod: SalaryPeriod.Year);

        (CookieService initialRequest, DefaultHttpContext initialContext) = CreateService();
        initialRequest.SaveState(expected);
        string currentCookie = ExtractCookieValue(initialContext.Response);

        for (int step = 0; step < 6; step++)
        {
            _time.Advance(TimeSpan.FromMinutes(9));
            (CookieService slideRequest, DefaultHttpContext slideContext) = CreateService(requestCookieValue: currentCookie);
            Assert.Equal(expected, slideRequest.GetState());
            currentCookie = ExtractCookieValue(slideContext.Response);
        }

        // At T+54m, sliding +10m would exceed T+60m, so IdleExpiresAtUtc must be clamped to AbsoluteExpiresAtUtc.
        using JsonDocument clampedPayload = JsonDocument.Parse(
            _provider.CreateProtector(ProtectorPurpose).Unprotect(currentCookie));
        Assert.Equal(expectedAbsoluteExpiry, clampedPayload.RootElement.GetProperty("IdleExpiresAtUtc").GetDateTimeOffset());
        Assert.Equal(expectedAbsoluteExpiry, clampedPayload.RootElement.GetProperty("AbsoluteExpiresAtUtc").GetDateTimeOffset());

        _time.Advance(TimeSpan.FromMinutes(5) + TimeSpan.FromSeconds(59));
        (CookieService justBeforeCap, DefaultHttpContext justBeforeContext) = CreateService(requestCookieValue: currentCookie);
        Assert.Equal(expected, justBeforeCap.GetState());
        currentCookie = ExtractCookieValue(justBeforeContext.Response);

        _time.Advance(TimeSpan.FromSeconds(1));
        (CookieService atCap, DefaultHttpContext atCapContext) = CreateService(requestCookieValue: currentCookie);
        Assert.Equal(JourneyState.Empty, atCap.GetState());
        AssertCookieDeleted(atCapContext.Response);
    }

    [Fact]
    public void SaveState_And_UpdateState_Preserve_AbsoluteTimeout_From_Incoming_Cookie()
    {
        DateTimeOffset start = _time.GetUtcNow();
        DateTimeOffset expectedAbsoluteExpiry = start.AddMinutes(60);

        (CookieService seedRequest, DefaultHttpContext seedContext) = CreateService();
        seedRequest.SaveState(new JourneyState(SalaryAmount: 450m, SalaryPeriod: SalaryPeriod.Day));
        string cookieAfterSeed = ExtractCookieValue(seedContext.Response);

        _time.Advance(TimeSpan.FromMinutes(8));
        (CookieService saveRequest, DefaultHttpContext saveContext) = CreateService(requestCookieValue: cookieAfterSeed);
        saveRequest.SaveState(new JourneyState(SalaryAmount: 500m, SalaryPeriod: SalaryPeriod.Day));
        string cookieAfterSave = ExtractCookieValue(saveContext.Response);

        using (JsonDocument payloadAfterSave = JsonDocument.Parse(
            _provider.CreateProtector(ProtectorPurpose).Unprotect(cookieAfterSave)))
        {
            Assert.Equal(expectedAbsoluteExpiry, payloadAfterSave.RootElement.GetProperty("AbsoluteExpiresAtUtc").GetDateTimeOffset());
        }

        _time.Advance(TimeSpan.FromMinutes(8));
        (CookieService updateRequest, DefaultHttpContext updateContext) = CreateService(requestCookieValue: cookieAfterSave);
        updateRequest.UpdateState(state => state with { DaysWorked = 4m });
        string currentCookie = ExtractCookieValue(updateContext.Response);

        using (JsonDocument payloadAfterUpdate = JsonDocument.Parse(
            _provider.CreateProtector(ProtectorPurpose).Unprotect(currentCookie)))
        {
            Assert.Equal(expectedAbsoluteExpiry, payloadAfterUpdate.RootElement.GetProperty("AbsoluteExpiresAtUtc").GetDateTimeOffset());
        }

        // Slide via SaveState until T+56m (4 minutes left on absolute cap), then verify expiry at T+60m.
        for (int step = 0; step < 5; step++)
        {
            _time.Advance(TimeSpan.FromMinutes(8));
            (CookieService slideSave, DefaultHttpContext slideContext) = CreateService(requestCookieValue: currentCookie);
            slideSave.SaveState(new JourneyState(SalaryAmount: 500m + step, SalaryPeriod: SalaryPeriod.Day, DaysWorked: 4m));
            currentCookie = ExtractCookieValue(slideContext.Response);
        }

        _time.Advance(TimeSpan.FromMinutes(4));
        (CookieService expiredRequest, DefaultHttpContext expiredContext) = CreateService(requestCookieValue: currentCookie);
        Assert.Equal(JourneyState.Empty, expiredRequest.GetState());
        AssertCookieDeleted(expiredContext.Response);
    }

    [Fact]
    public void SaveState_After_AbsoluteExpiry_Or_Clear_Starts_Fresh_AbsoluteTimeout()
    {
        (CookieService seedRequest, DefaultHttpContext seedContext) = CreateService();
        seedRequest.SaveState(new JourneyState(SalaryAmount: 32768m, SalaryPeriod: SalaryPeriod.Year));
        string initialCookie = ExtractCookieValue(seedContext.Response);

        _time.Advance(TimeSpan.FromMinutes(60));
        DateTimeOffset freshStart = _time.GetUtcNow();
        (CookieService afterExpiryRequest, DefaultHttpContext afterExpiryContext) = CreateService(requestCookieValue: initialCookie);
        afterExpiryRequest.SaveState(new JourneyState(SalaryAmount: 45000m, SalaryPeriod: SalaryPeriod.Year));

        Assert.Single(afterExpiryContext.Response.Headers.SetCookie);
        string cookieAfterExpiry = ExtractCookieValue(afterExpiryContext.Response);
        using (JsonDocument payload = JsonDocument.Parse(
            _provider.CreateProtector(ProtectorPurpose).Unprotect(cookieAfterExpiry)))
        {
            Assert.Equal(freshStart.AddMinutes(60), payload.RootElement.GetProperty("AbsoluteExpiresAtUtc").GetDateTimeOffset());
        }

        _time.Advance(TimeSpan.FromMinutes(20));
        DateTimeOffset clearedStart = _time.GetUtcNow();
        (CookieService clearAndSaveRequest, DefaultHttpContext clearAndSaveContext) = CreateService(requestCookieValue: cookieAfterExpiry);
        clearAndSaveRequest.Clear();
        clearAndSaveRequest.SaveState(new JourneyState(SalaryAmount: 55000m, SalaryPeriod: SalaryPeriod.Year));

        Assert.Single(clearAndSaveContext.Response.Headers.SetCookie);
        using JsonDocument payloadAfterClear = JsonDocument.Parse(
            _provider.CreateProtector(ProtectorPurpose).Unprotect(ExtractCookieValue(clearAndSaveContext.Response)));
        Assert.Equal(clearedStart.AddMinutes(60), payloadAfterClear.RootElement.GetProperty("AbsoluteExpiresAtUtc").GetDateTimeOffset());
    }

    [Fact]
    public void GetState_When_AbsoluteExpiry_Passed_Despite_Future_IdleExpiry_Returns_Empty_And_Deletes_Cookie()
    {
        DateTimeOffset now = _time.GetUtcNow();
        string forgedPayload = _provider.CreateProtector(ProtectorPurpose).Protect(JsonSerializer.Serialize(new
        {
            IdleExpiresAtUtc = now.AddMinutes(5),
            AbsoluteExpiresAtUtc = now,
            State = new { SalaryAmount = 32768m, SalaryPeriod = "Year" }
        }));

        (CookieService service, DefaultHttpContext context) = CreateService(requestCookieValue: forgedPayload);

        Assert.Equal(JourneyState.Empty, service.GetState());
        AssertCookieDeleted(context.Response);
    }

    [Theory]
    [InlineData("IncomeTax.Journey.Cookie")]
    [InlineData("")]
    public void GetState_When_Cookie_Protected_With_Different_Purpose_Returns_Empty_And_Deletes_Cookie(string purpose)
    {
        string wrongPurposeCookie = _provider
            .CreateProtector(purpose)
            .Protect(JsonSerializer.Serialize(new
            {
                IdleExpiresAtUtc = _time.GetUtcNow().AddMinutes(10),
                AbsoluteExpiresAtUtc = _time.GetUtcNow().AddMinutes(60),
                State = new { SalaryAmount = 32768m, SalaryPeriod = "Year" }
            }));

        (CookieService service, DefaultHttpContext context) = CreateService(requestCookieValue: wrongPurposeCookie);

        Assert.Equal(JourneyState.Empty, service.GetState());
        AssertCookieDeleted(context.Response);
    }

    [Theory]
    [InlineData("not-json")]
    [InlineData("null")]
    [InlineData("{\"IdleExpiresAtUtc\":\"2099-01-01T00:00:00Z\",\"AbsoluteExpiresAtUtc\":\"2099-01-01T00:00:00Z\",\"State\":null}")]
    [InlineData("{\"IdleExpiresAtUtc\":\"2099-01-01T00:00:00Z\",\"AbsoluteExpiresAtUtc\":\"2099-01-01T00:00:00Z\",\"State\":{\"SalaryPeriod\":\"Unknown\"}}")]
    [InlineData("{\"IdleExpiresAtUtc\":\"2099-01-01T00:00:00Z\",\"AbsoluteExpiresAtUtc\":\"2099-01-01T00:00:00Z\",\"State\":{\"SalaryPeriod\":999}}")]
    public void GetState_When_Decrypted_Payload_Is_Malformed_Returns_Empty_And_Deletes_Cookie(string rawJson)
    {
        string protectedMalformed = _provider.CreateProtector(ProtectorPurpose).Protect(rawJson);
        (CookieService service, DefaultHttpContext context) = CreateService(requestCookieValue: protectedMalformed);

        Assert.Equal(JourneyState.Empty, service.GetState());
        AssertCookieDeleted(context.Response);
    }

    [Fact]
    public void UpdateState_When_Update_Is_Null_Throws_ArgumentNullException()
    {
        (CookieService service, _) = CreateService();

        Assert.Throws<ArgumentNullException>(() => service.UpdateState(null!));
    }

    [Fact]
    public void UpdateState_Loads_Existing_State_And_Writes_Cookie_Once()
    {
        (CookieService seedRequest, DefaultHttpContext seedContext) = CreateService();
        seedRequest.SaveState(new JourneyState(SalaryAmount: 450m, SalaryPeriod: SalaryPeriod.Day));
        string initialCookie = ExtractCookieValue(seedContext.Response);

        (CookieService updateRequest, DefaultHttpContext updateContext) = CreateService(requestCookieValue: initialCookie);
        updateRequest.UpdateState(state => state with { DaysWorked = 3.5m });

        Assert.Single(updateContext.Response.Headers.SetCookie);
        (CookieService verifyRequest, _) = CreateService(requestCookieValue: ExtractCookieValue(updateContext.Response));
        Assert.Equal(
            new JourneyState(SalaryAmount: 450m, SalaryPeriod: SalaryPeriod.Day, DaysWorked: 3.5m),
            verifyRequest.GetState());
    }

    [Fact]
    public void SaveState_Omits_Null_Properties_And_IsEmpty_From_Serialised_Json()
    {
        (CookieService service, DefaultHttpContext context) = CreateService();
        service.SaveState(new JourneyState(SalaryAmount: 32768.64m, SalaryPeriod: SalaryPeriod.Year));

        string decryptedJson = _provider.CreateProtector(ProtectorPurpose).Unprotect(ExtractCookieValue(context.Response));

        Assert.DoesNotContain("IsEmpty", decryptedJson, StringComparison.Ordinal);
        Assert.DoesNotContain("DaysWorked", decryptedJson, StringComparison.Ordinal);
        Assert.DoesNotContain("HoursWorked", decryptedJson, StringComparison.Ordinal);
        Assert.DoesNotContain("OverStatePensionAge", decryptedJson, StringComparison.Ordinal);
    }
}
