using System.Text.Json;
using IncomeTax.Application.Session;
using IncomeTax.Domain.Journey;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;

namespace IncomeTax.Application.Unit.Session;

public sealed class SessionServiceTests
{
    private const string DefaultCookieName = ".IncomeTax.Journey";
    private const string ProtectorPurpose = "IncomeTax.Journey.Session.v1";

    private sealed class FakeTimeProvider(DateTimeOffset startTime) : TimeProvider
    {
        private DateTimeOffset _utcNow = startTime;

        public override DateTimeOffset GetUtcNow() => _utcNow;

        public void Advance(TimeSpan delta) => _utcNow = _utcNow.Add(delta);
    }

    private static (SessionService Service, DefaultHttpContext Context) CreateService(
        IDataProtectionProvider provider,
        TimeProvider timeProvider,
        JourneySessionOptions? options = null,
        string? requestCookieValue = null,
        bool isHttps = true)
    {
        DefaultHttpContext context = new();
        context.Request.Scheme = isHttps ? "https" : "http";

        JourneySessionOptions resolvedOptions = options ?? new JourneySessionOptions();
        if (requestCookieValue is not null)
        {
            context.Request.Headers.Cookie = $"{resolvedOptions.CookieName}={requestCookieValue}";
        }

        HttpContextAccessor accessor = new() { HttpContext = context };
        SessionService service = new(accessor, provider, timeProvider, Options.Create(resolvedOptions));
        return (service, context);
    }

    private static string ExtractCookieValue(HttpResponse response, string cookieName = DefaultCookieName)
    {
        string prefix = $"{cookieName}=";
        string header = Assert.Single(
            response.Headers.SetCookie,
            value => value is not null && value.StartsWith(prefix, StringComparison.Ordinal))!;

        int endIndex = header.IndexOf(';', prefix.Length);
        return endIndex < 0 ? header[prefix.Length..] : header[prefix.Length..endIndex];
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_When_CookieName_Is_Empty_Or_Whitespace_Throws(string cookieName)
    {
        HttpContextAccessor accessor = new() { HttpContext = new DefaultHttpContext() };
        JourneySessionOptions options = new() { CookieName = cookieName };

        Assert.Throws<ArgumentException>(() =>
            new SessionService(accessor, new EphemeralDataProtectionProvider(), TimeProvider.System, Options.Create(options)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_When_IdleTimeout_Is_Not_Positive_Throws(int seconds)
    {
        HttpContextAccessor accessor = new() { HttpContext = new DefaultHttpContext() };
        JourneySessionOptions options = new() { IdleTimeout = TimeSpan.FromSeconds(seconds) };

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new SessionService(accessor, new EphemeralDataProtectionProvider(), TimeProvider.System, Options.Create(options)));
    }

    [Fact]
    public void Operations_When_No_Active_HttpContext_Throw_InvalidOperationException()
    {
        SessionService service = new(
            new HttpContextAccessor(),
            new EphemeralDataProtectionProvider(),
            TimeProvider.System,
            Options.Create(new JourneySessionOptions()));

        InvalidOperationException getException = Assert.Throws<InvalidOperationException>(() => service.Get(JourneyStage.Salary));
        InvalidOperationException updateException = Assert.Throws<InvalidOperationException>(() => service.Update(JourneyStage.Salary, "£32,768 a year"));
        InvalidOperationException removeException = Assert.Throws<InvalidOperationException>(() => service.Remove(JourneyStage.Salary));

        Assert.Equal("No active HTTP context is available.", getException.Message);
        Assert.Equal("No active HTTP context is available.", updateException.Message);
        Assert.Equal("No active HTTP context is available.", removeException.Message);
    }

    [Fact]
    public void Get_When_No_Cookie_Present_Returns_Null_And_Does_Not_Set_Cookie()
    {
        EphemeralDataProtectionProvider provider = new();
        FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero));
        (SessionService service, DefaultHttpContext context) = CreateService(provider, time);

        string? result = service.Get(JourneyStage.Salary);

        Assert.Null(result);
        Assert.Empty(context.Response.Headers.SetCookie.ToArray());
    }

    [Fact]
    public void Get_When_Cookie_Value_Is_Empty_Returns_Null_And_Does_Not_Set_Cookie()
    {
        EphemeralDataProtectionProvider provider = new();
        FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero));
        (SessionService service, DefaultHttpContext context) = CreateService(provider, time, requestCookieValue: string.Empty);

        string? result = service.Get(JourneyStage.Salary);

        Assert.Null(result);
        Assert.Empty(context.Response.Headers.SetCookie.ToArray());
    }

    [Fact]
    public void Update_Persists_Encrypted_Cookie_With_Hardened_Session_Attributes_Across_Requests()
    {
        EphemeralDataProtectionProvider provider = new();
        FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero));
        (SessionService firstRequest, DefaultHttpContext firstContext) = CreateService(provider, time);

        firstRequest.Update(JourneyStage.Salary, "£32,768 a year");

        string setCookie = Assert.Single(firstContext.Response.Headers.SetCookie)!;
        string cookieValue = ExtractCookieValue(firstContext.Response);
        Assert.DoesNotContain("32,768", cookieValue, StringComparison.Ordinal);
        Assert.Contains("httponly", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("path=/", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("max-age=", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("expires=", setCookie, StringComparison.OrdinalIgnoreCase);

        (SessionService secondRequest, _) = CreateService(provider, time, requestCookieValue: cookieValue);
        Assert.Equal("£32,768 a year", secondRequest.Get(JourneyStage.Salary));
    }

    [Theory]
    [InlineData(CookieSecurePolicy.Always, false, true)]
    [InlineData(CookieSecurePolicy.Always, true, true)]
    [InlineData(CookieSecurePolicy.None, true, false)]
    [InlineData(CookieSecurePolicy.SameAsRequest, true, true)]
    [InlineData(CookieSecurePolicy.SameAsRequest, false, false)]
    public void Update_Applies_Configured_CookieSecurePolicy(
        CookieSecurePolicy policy, bool isHttps, bool expectedSecure)
    {
        EphemeralDataProtectionProvider provider = new();
        FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero));
        JourneySessionOptions options = new() { SecurePolicy = policy };
        (SessionService service, DefaultHttpContext context) = CreateService(provider, time, options, isHttps: isHttps);

        service.Update(JourneyStage.Salary, "£32,768 a year");

        string setCookie = Assert.Single(context.Response.Headers.SetCookie)!;
        if (expectedSecure)
        {
            Assert.Contains("; secure", setCookie, StringComparison.OrdinalIgnoreCase);
        }
        else
        {
            Assert.DoesNotContain("; secure", setCookie, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void Multiple_Mutations_In_One_Request_Emit_Single_Journey_Cookie_And_Preserve_Other_Cookies()
    {
        EphemeralDataProtectionProvider provider = new();
        FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero));
        (SessionService firstRequest, DefaultHttpContext firstContext) = CreateService(provider, time);
        firstContext.Response.Headers.SetCookie = new StringValues(".AspNetCore.Antiforgery=token; path=/; httponly");

        firstRequest.Update(JourneyStage.Salary, "£100 a day");
        firstRequest.Update(JourneyStage.HowManyDaysWorked, "5");
        firstRequest.Update(JourneyStage.Salary, "£32,768 a year");
        firstRequest.Remove(JourneyStage.HowManyDaysWorked);

        Assert.Equal(2, firstContext.Response.Headers.SetCookie.Count);
        Assert.Contains(firstContext.Response.Headers.SetCookie, header => header == ".AspNetCore.Antiforgery=token; path=/; httponly");
        string cookieValue = ExtractCookieValue(firstContext.Response);

        (SessionService secondRequest, _) = CreateService(provider, time, requestCookieValue: cookieValue);
        Assert.Equal("£32,768 a year", secondRequest.Get(JourneyStage.Salary));
        Assert.Null(secondRequest.Get(JourneyStage.HowManyDaysWorked));
    }

    [Fact]
    public void Remove_When_Last_Key_Removed_Deletes_Cookie_And_When_Key_Missing_Is_NoOp()
    {
        EphemeralDataProtectionProvider provider = new();
        FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero));

        (SessionService emptyRequest, DefaultHttpContext emptyContext) = CreateService(provider, time);
        emptyRequest.Remove(JourneyStage.Salary);
        Assert.Empty(emptyContext.Response.Headers.SetCookie.ToArray());

        (SessionService writeRequest, DefaultHttpContext writeContext) = CreateService(provider, time);
        writeRequest.Update(JourneyStage.Salary, "£32,768 a year");
        string cookieValue = ExtractCookieValue(writeContext.Response);

        (SessionService missingKeyRequest, DefaultHttpContext missingKeyContext) = CreateService(provider, time, requestCookieValue: cookieValue);
        missingKeyRequest.Remove(JourneyStage.HowManyDaysWorked);
        Assert.Empty(missingKeyContext.Response.Headers.SetCookie.ToArray());

        (SessionService removeRequest, DefaultHttpContext removeContext) = CreateService(provider, time, requestCookieValue: cookieValue);
        removeRequest.Remove(JourneyStage.Salary);

        string deleteHeader = Assert.Single(removeContext.Response.Headers.SetCookie)!;
        Assert.StartsWith($"{DefaultCookieName}=;", deleteHeader, StringComparison.Ordinal);
        Assert.Contains("expires=Thu, 01 Jan 1970 00:00:00 GMT", deleteHeader, StringComparison.OrdinalIgnoreCase);
        Assert.Null(removeRequest.Get(JourneyStage.Salary));
    }

    [Fact]
    public void Get_Before_IdleTimeout_Slides_Expiration_Window()
    {
        EphemeralDataProtectionProvider provider = new();
        FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero));

        (SessionService writeRequest, DefaultHttpContext writeContext) = CreateService(provider, time);
        writeRequest.Update(JourneyStage.Salary, "£32,768 a year");
        string initialCookie = ExtractCookieValue(writeContext.Response);

        time.Advance(TimeSpan.FromMinutes(9) + TimeSpan.FromSeconds(59));
        (SessionService readRequest, DefaultHttpContext readContext) = CreateService(provider, time, requestCookieValue: initialCookie);
        Assert.Equal("£32,768 a year", readRequest.Get(JourneyStage.Salary));
        string refreshedCookie = ExtractCookieValue(readContext.Response);

        Assert.Equal("£32,768 a year", readRequest.Get(JourneyStage.Salary));
        Assert.Single(readContext.Response.Headers.SetCookie);
        Assert.Equal(refreshedCookie, ExtractCookieValue(readContext.Response));

        time.Advance(TimeSpan.FromMinutes(9) + TimeSpan.FromSeconds(59));
        (SessionService thirdRequest, _) = CreateService(provider, time, requestCookieValue: refreshedCookie);
        Assert.Equal("£32,768 a year", thirdRequest.Get(JourneyStage.Salary));

        (SessionService replayRequest, DefaultHttpContext replayContext) = CreateService(provider, time, requestCookieValue: initialCookie);
        Assert.Null(replayRequest.Get(JourneyStage.Salary));
        string deleteHeader = Assert.Single(replayContext.Response.Headers.SetCookie)!;
        Assert.Contains("expires=Thu, 01 Jan 1970 00:00:00 GMT", deleteHeader, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(600)]
    [InlineData(601)]
    public void Get_At_Or_After_IdleTimeout_Returns_Null_And_Deletes_Cookie(int elapsedSeconds)
    {
        EphemeralDataProtectionProvider provider = new();
        FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero));

        (SessionService writeRequest, DefaultHttpContext writeContext) = CreateService(provider, time);
        writeRequest.Update(JourneyStage.Salary, "£32,768 a year");
        string cookieValue = ExtractCookieValue(writeContext.Response);

        time.Advance(TimeSpan.FromSeconds(elapsedSeconds));
        (SessionService expiredRequest, DefaultHttpContext expiredContext) = CreateService(provider, time, requestCookieValue: cookieValue);

        Assert.Null(expiredRequest.Get(JourneyStage.Salary));
        string deleteHeader = Assert.Single(expiredContext.Response.Headers.SetCookie)!;
        Assert.StartsWith($"{DefaultCookieName}=;", deleteHeader, StringComparison.Ordinal);
        Assert.Contains("expires=Thu, 01 Jan 1970 00:00:00 GMT", deleteHeader, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Update_When_Incoming_Cookie_Is_Expired_Discards_Stale_Values_And_Writes_Fresh_Cookie()
    {
        EphemeralDataProtectionProvider provider = new();
        FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero));

        (SessionService writeRequest, DefaultHttpContext writeContext) = CreateService(provider, time);
        writeRequest.Update(JourneyStage.Salary, "£32,768 a year");
        writeRequest.Update(JourneyStage.StatePension, "No");
        string expiredCookie = ExtractCookieValue(writeContext.Response);

        time.Advance(TimeSpan.FromMinutes(11));
        (SessionService freshRequest, DefaultHttpContext freshContext) = CreateService(provider, time, requestCookieValue: expiredCookie);
        freshRequest.Update(JourneyStage.Salary, "£45,000 a year");

        string freshCookie = ExtractCookieValue(freshContext.Response);
        Assert.Single(freshContext.Response.Headers.SetCookie);

        (SessionService verifyRequest, _) = CreateService(provider, time, requestCookieValue: freshCookie);
        Assert.Equal("£45,000 a year", verifyRequest.Get(JourneyStage.Salary));
        Assert.Null(verifyRequest.Get(JourneyStage.StatePension));
    }

    [Fact]
    public void Get_When_Cookie_Is_Tampered_Returns_Null_And_Deletes_Cookie()
    {
        EphemeralDataProtectionProvider provider = new();
        FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero));

        (SessionService writeRequest, DefaultHttpContext writeContext) = CreateService(provider, time);
        writeRequest.Update(JourneyStage.Salary, "£32,768 a year");
        string validCookie = ExtractCookieValue(writeContext.Response);
        string tamperedCookie = validCookie[..^1] + (validCookie[^1] == 'A' ? 'B' : 'A');

        (SessionService tamperedRequest, DefaultHttpContext tamperedContext) = CreateService(provider, time, requestCookieValue: tamperedCookie);

        Assert.Null(tamperedRequest.Get(JourneyStage.Salary));
        string deleteHeader = Assert.Single(tamperedContext.Response.Headers.SetCookie)!;
        Assert.Contains("expires=Thu, 01 Jan 1970 00:00:00 GMT", deleteHeader, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Get_When_Cookie_Protected_With_Different_Purpose_Returns_Null_And_Deletes_Cookie()
    {
        EphemeralDataProtectionProvider provider = new();
        FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero));
        string wrongPurposeCookie = provider
            .CreateProtector("Different.Purpose.v1")
            .Protect(JsonSerializer.Serialize(new
            {
                ExpiresAtUtc = time.GetUtcNow().AddMinutes(10),
                Values = new Dictionary<string, string> { ["Salary"] = "£32,768 a year" }
            }));

        (SessionService service, DefaultHttpContext context) = CreateService(provider, time, requestCookieValue: wrongPurposeCookie);

        Assert.Null(service.Get(JourneyStage.Salary));
        string deleteHeader = Assert.Single(context.Response.Headers.SetCookie)!;
        Assert.Contains("expires=Thu, 01 Jan 1970 00:00:00 GMT", deleteHeader, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("not-json")]
    [InlineData("null")]
    [InlineData("{\"ExpiresAtUtc\":\"2099-01-01T00:00:00Z\",\"Values\":null}")]
    public void Get_When_Decrypted_Payload_Is_Malformed_Returns_Null_And_Deletes_Cookie(string rawJson)
    {
        EphemeralDataProtectionProvider provider = new();
        FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero));
        string protectedMalformed = provider.CreateProtector(ProtectorPurpose).Protect(rawJson);

        (SessionService service, DefaultHttpContext context) = CreateService(provider, time, requestCookieValue: protectedMalformed);

        Assert.Null(service.Get(JourneyStage.Salary));
        string deleteHeader = Assert.Single(context.Response.Headers.SetCookie)!;
        Assert.Contains("expires=Thu, 01 Jan 1970 00:00:00 GMT", deleteHeader, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Get_When_Decrypted_Payload_Has_Empty_Values_Returns_Null_Without_Refreshing_Cookie()
    {
        EphemeralDataProtectionProvider provider = new();
        FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero));
        string protectedEmpty = provider.CreateProtector(ProtectorPurpose).Protect(
            JsonSerializer.Serialize(new
            {
                ExpiresAtUtc = time.GetUtcNow().AddMinutes(10),
                Values = new Dictionary<string, string>()
            }));

        (SessionService service, DefaultHttpContext context) = CreateService(provider, time, requestCookieValue: protectedEmpty);

        Assert.Null(service.Get(JourneyStage.Salary));
        Assert.Empty(context.Response.Headers.SetCookie.ToArray());
    }

    [Fact]
    public void Get_After_NoOp_Remove_In_Same_Request_Still_Slides_Expiration_Window()
    {
        EphemeralDataProtectionProvider provider = new();
        FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero));

        (SessionService writeRequest, DefaultHttpContext writeContext) = CreateService(provider, time);
        writeRequest.Update(JourneyStage.Salary, "£32,768 a year");
        string initialCookie = ExtractCookieValue(writeContext.Response);

        time.Advance(TimeSpan.FromMinutes(9));
        (SessionService secondRequest, DefaultHttpContext secondContext) = CreateService(provider, time, requestCookieValue: initialCookie);
        secondRequest.Remove(JourneyStage.HowManyDaysWorked);
        Assert.Empty(secondContext.Response.Headers.SetCookie.ToArray());

        Assert.Equal("£32,768 a year", secondRequest.Get(JourneyStage.Salary));
        string refreshedCookie = ExtractCookieValue(secondContext.Response);

        time.Advance(TimeSpan.FromMinutes(9));
        (SessionService thirdRequest, _) = CreateService(provider, time, requestCookieValue: refreshedCookie);
        Assert.Equal("£32,768 a year", thirdRequest.Get(JourneyStage.Salary));
    }

    [Fact]
    public void Update_Followed_By_Remove_Of_Last_Key_In_Same_Request_Emits_Single_Deletion_Cookie()
    {
        EphemeralDataProtectionProvider provider = new();
        FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero));

        (SessionService request, DefaultHttpContext context) = CreateService(provider, time);
        request.Update(JourneyStage.Salary, "£32,768 a year");
        request.Remove(JourneyStage.Salary);

        string deleteHeader = Assert.Single(context.Response.Headers.SetCookie)!;
        Assert.StartsWith($"{DefaultCookieName}=;", deleteHeader, StringComparison.Ordinal);
        Assert.Contains("expires=Thu, 01 Jan 1970 00:00:00 GMT", deleteHeader, StringComparison.OrdinalIgnoreCase);
    }
}
