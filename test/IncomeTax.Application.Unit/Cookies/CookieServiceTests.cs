using System.Text.Json;
using IncomeTax.Application.Cookies;
using IncomeTax.Domain.Cookies;
using IncomeTax.Domain.Journey;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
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

    private static CookieServiceOptions CreateOptions(CookieSecurePolicy securePolicy = CookieSecurePolicy.Always)
    {
        CookieServiceOptions options = new() { IdleTimeout = TimeSpan.FromMinutes(10) };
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
        bool isHttps = true)
    {
        DefaultHttpContext context = new();
        context.Request.Scheme = isHttps ? "https" : "http";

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
        string deleteHeader = Assert.Single(response.Headers.SetCookie)!;
        Assert.StartsWith($"{CookieName}=;", deleteHeader, StringComparison.Ordinal);
        Assert.Contains("expires=Thu, 01 Jan 1970 00:00:00 GMT", deleteHeader, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void Constructor_When_CookieName_Is_Missing_Or_Whitespace_Throws(string? cookieName)
    {
        CookieServiceOptions options = new() { IdleTimeout = TimeSpan.FromMinutes(10) };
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

    [Fact]
    public void Operations_When_No_Active_HttpContext_Throw_InvalidOperationException()
    {
        CookieService service = new(new HttpContextAccessor(), _provider, _time, Options.Create(CreateOptions()));

        InvalidOperationException getException = Assert.Throws<InvalidOperationException>(() => service.Get(JourneyStage.Salary));
        InvalidOperationException updateException = Assert.Throws<InvalidOperationException>(() => service.Update(JourneyStage.Salary, "£32,768 a year"));
        InvalidOperationException removeException = Assert.Throws<InvalidOperationException>(() => service.Remove(JourneyStage.Salary));
        InvalidOperationException getReturnException = Assert.Throws<InvalidOperationException>(() => service.GetReturnToCheckAnswersStage());
        InvalidOperationException setReturnException = Assert.Throws<InvalidOperationException>(() => service.SetReturnToCheckAnswersStage(JourneyStage.Salary));
        InvalidOperationException clearReturnException = Assert.Throws<InvalidOperationException>(service.ClearReturnToCheckAnswersStage);

        Assert.Equal("No active HTTP context is available.", getException.Message);
        Assert.Equal("No active HTTP context is available.", updateException.Message);
        Assert.Equal("No active HTTP context is available.", removeException.Message);
        Assert.Equal("No active HTTP context is available.", getReturnException.Message);
        Assert.Equal("No active HTTP context is available.", setReturnException.Message);
        Assert.Equal("No active HTTP context is available.", clearReturnException.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Get_When_Cookie_Is_Missing_Or_Empty_Returns_Null_Without_Setting_Cookie(string? requestCookieValue)
    {
        (CookieService service, DefaultHttpContext context) = CreateService(requestCookieValue: requestCookieValue);

        Assert.Null(service.Get(JourneyStage.Salary));
        Assert.Empty(context.Response.Headers.SetCookie.ToArray());
    }

    [Fact]
    public void Update_Persists_Encrypted_Cookie_With_Configured_Attributes_Across_Requests()
    {
        (CookieService firstRequest, DefaultHttpContext firstContext) = CreateService();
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

        (CookieService secondRequest, _) = CreateService(requestCookieValue: cookieValue);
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
        (CookieService service, DefaultHttpContext context) = CreateService(CreateOptions(policy), isHttps: isHttps);
        service.Update(JourneyStage.Salary, "£32,768 a year");

        string setCookie = Assert.Single(context.Response.Headers.SetCookie)!;
        Assert.Equal(expectedSecure, setCookie.Contains("; secure", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Multiple_Mutations_In_One_Request_Emit_Single_Journey_Cookie_And_Preserve_Other_Cookies()
    {
        (CookieService firstRequest, DefaultHttpContext firstContext) = CreateService();
        firstContext.Response.Headers.SetCookie = new StringValues(".AspNetCore.Antiforgery=token; path=/; httponly");

        firstRequest.Update(JourneyStage.Salary, "£100 a day");
        firstRequest.Update(JourneyStage.HowManyDaysWorked, "5");
        firstRequest.Update(JourneyStage.Salary, "£32,768 a year");
        firstRequest.Remove(JourneyStage.HowManyDaysWorked);

        Assert.Equal(2, firstContext.Response.Headers.SetCookie.Count);
        Assert.Contains(firstContext.Response.Headers.SetCookie, header => header == ".AspNetCore.Antiforgery=token; path=/; httponly");

        (CookieService secondRequest, _) = CreateService(requestCookieValue: ExtractCookieValue(firstContext.Response));
        Assert.Equal("£32,768 a year", secondRequest.Get(JourneyStage.Salary));
        Assert.Null(secondRequest.Get(JourneyStage.HowManyDaysWorked));
    }

    [Fact]
    public void Remove_When_Key_Is_Missing_Does_Not_Set_Cookie()
    {
        (CookieService emptyRequest, DefaultHttpContext emptyContext) = CreateService();
        emptyRequest.Remove(JourneyStage.Salary);
        Assert.Empty(emptyContext.Response.Headers.SetCookie.ToArray());

        (CookieService writeRequest, DefaultHttpContext writeContext) = CreateService();
        writeRequest.Update(JourneyStage.Salary, "£32,768 a year");

        (CookieService missingKeyRequest, DefaultHttpContext missingKeyContext) = CreateService(
            requestCookieValue: ExtractCookieValue(writeContext.Response));
        missingKeyRequest.Remove(JourneyStage.HowManyDaysWorked);

        Assert.Empty(missingKeyContext.Response.Headers.SetCookie.ToArray());
    }

    [Fact]
    public void Remove_When_Last_Key_Removed_Deletes_Cookie()
    {
        (CookieService writeRequest, DefaultHttpContext writeContext) = CreateService();
        writeRequest.Update(JourneyStage.Salary, "£32,768 a year");

        (CookieService removeRequest, DefaultHttpContext removeContext) = CreateService(
            requestCookieValue: ExtractCookieValue(writeContext.Response));
        removeRequest.Remove(JourneyStage.Salary);

        AssertCookieDeleted(removeContext.Response);
        Assert.Null(removeRequest.Get(JourneyStage.Salary));
    }

    [Fact]
    public void Update_Followed_By_Remove_Of_Last_Key_In_Same_Request_Emits_Single_Deletion_Cookie()
    {
        (CookieService request, DefaultHttpContext context) = CreateService();
        request.Update(JourneyStage.Salary, "£32,768 a year");
        request.Remove(JourneyStage.Salary);

        AssertCookieDeleted(context.Response);
    }

    [Fact]
    public void Get_Before_IdleTimeout_Slides_Expiration_Window_Once_Per_Request()
    {
        (CookieService writeRequest, DefaultHttpContext writeContext) = CreateService();
        writeRequest.Update(JourneyStage.Salary, "£32,768 a year");
        string initialCookie = ExtractCookieValue(writeContext.Response);

        _time.Advance(TimeSpan.FromMinutes(9) + TimeSpan.FromSeconds(59));
        (CookieService readRequest, DefaultHttpContext readContext) = CreateService(requestCookieValue: initialCookie);
        Assert.Equal("£32,768 a year", readRequest.Get(JourneyStage.Salary));
        string refreshedCookie = ExtractCookieValue(readContext.Response);

        Assert.Equal("£32,768 a year", readRequest.Get(JourneyStage.Salary));
        Assert.Single(readContext.Response.Headers.SetCookie);
        Assert.Equal(refreshedCookie, ExtractCookieValue(readContext.Response));

        _time.Advance(TimeSpan.FromMinutes(9) + TimeSpan.FromSeconds(59));
        (CookieService thirdRequest, _) = CreateService(requestCookieValue: refreshedCookie);
        Assert.Equal("£32,768 a year", thirdRequest.Get(JourneyStage.Salary));

        (CookieService replayRequest, DefaultHttpContext replayContext) = CreateService(requestCookieValue: initialCookie);
        Assert.Null(replayRequest.Get(JourneyStage.Salary));
        AssertCookieDeleted(replayContext.Response);
    }

    [Fact]
    public void Get_After_NoOp_Remove_In_Same_Request_Still_Slides_Expiration_Window()
    {
        (CookieService writeRequest, DefaultHttpContext writeContext) = CreateService();
        writeRequest.Update(JourneyStage.Salary, "£32,768 a year");
        string initialCookie = ExtractCookieValue(writeContext.Response);

        _time.Advance(TimeSpan.FromMinutes(9));
        (CookieService secondRequest, DefaultHttpContext secondContext) = CreateService(requestCookieValue: initialCookie);
        secondRequest.Remove(JourneyStage.HowManyDaysWorked);
        Assert.Empty(secondContext.Response.Headers.SetCookie.ToArray());

        Assert.Equal("£32,768 a year", secondRequest.Get(JourneyStage.Salary));
        string refreshedCookie = ExtractCookieValue(secondContext.Response);

        _time.Advance(TimeSpan.FromMinutes(9));
        (CookieService thirdRequest, _) = CreateService(requestCookieValue: refreshedCookie);
        Assert.Equal("£32,768 a year", thirdRequest.Get(JourneyStage.Salary));
    }

    [Theory]
    [InlineData(600)]
    [InlineData(601)]
    public void Get_At_Or_After_IdleTimeout_Returns_Null_And_Deletes_Cookie(int elapsedSeconds)
    {
        (CookieService writeRequest, DefaultHttpContext writeContext) = CreateService();
        writeRequest.Update(JourneyStage.Salary, "£32,768 a year");
        string cookieValue = ExtractCookieValue(writeContext.Response);

        _time.Advance(TimeSpan.FromSeconds(elapsedSeconds));
        (CookieService expiredRequest, DefaultHttpContext expiredContext) = CreateService(requestCookieValue: cookieValue);

        Assert.Null(expiredRequest.Get(JourneyStage.Salary));
        AssertCookieDeleted(expiredContext.Response);
    }

    [Fact]
    public void Update_When_Incoming_Cookie_Is_Expired_Discards_Stale_Values_And_Writes_Fresh_Cookie()
    {
        (CookieService writeRequest, DefaultHttpContext writeContext) = CreateService();
        writeRequest.Update(JourneyStage.Salary, "£32,768 a year");
        writeRequest.Update(JourneyStage.StatePension, "No");
        string expiredCookie = ExtractCookieValue(writeContext.Response);

        _time.Advance(TimeSpan.FromMinutes(11));
        (CookieService freshRequest, DefaultHttpContext freshContext) = CreateService(requestCookieValue: expiredCookie);
        freshRequest.Update(JourneyStage.Salary, "£45,000 a year");

        Assert.Single(freshContext.Response.Headers.SetCookie);
        (CookieService verifyRequest, _) = CreateService(requestCookieValue: ExtractCookieValue(freshContext.Response));
        Assert.Equal("£45,000 a year", verifyRequest.Get(JourneyStage.Salary));
        Assert.Null(verifyRequest.Get(JourneyStage.StatePension));
    }

    [Fact]
    public void Get_When_Cookie_Is_Tampered_Returns_Null_And_Deletes_Cookie()
    {
        (CookieService writeRequest, DefaultHttpContext writeContext) = CreateService();
        writeRequest.Update(JourneyStage.Salary, "£32,768 a year");
        string validCookie = ExtractCookieValue(writeContext.Response);
        string tamperedCookie = validCookie[..^1] + (validCookie[^1] == 'A' ? 'B' : 'A');

        (CookieService tamperedRequest, DefaultHttpContext tamperedContext) = CreateService(requestCookieValue: tamperedCookie);

        Assert.Null(tamperedRequest.Get(JourneyStage.Salary));
        AssertCookieDeleted(tamperedContext.Response);
    }

    [Theory]
    [InlineData("IncomeTax.Journey.Cookie")]
    [InlineData("")]
    public void Get_When_Cookie_Protected_With_Different_Purpose_Returns_Null_And_Deletes_Cookie(string purpose)
    {
        string wrongPurposeCookie = _provider
            .CreateProtector(purpose)
            .Protect(JsonSerializer.Serialize(new
            {
                ExpiresAtUtc = _time.GetUtcNow().AddMinutes(10),
                Values = new Dictionary<string, string> { ["Salary"] = "£32,768 a year" }
            }));

        (CookieService service, DefaultHttpContext context) = CreateService(requestCookieValue: wrongPurposeCookie);

        Assert.Null(service.Get(JourneyStage.Salary));
        AssertCookieDeleted(context.Response);
    }

    [Theory]
    [InlineData("not-json")]
    [InlineData("null")]
    [InlineData("{\"ExpiresAtUtc\":\"2099-01-01T00:00:00Z\",\"Values\":null}")]
    public void Get_When_Decrypted_Payload_Is_Malformed_Returns_Null_And_Deletes_Cookie(string rawJson)
    {
        string protectedMalformed = _provider.CreateProtector(ProtectorPurpose).Protect(rawJson);
        (CookieService service, DefaultHttpContext context) = CreateService(requestCookieValue: protectedMalformed);

        Assert.Null(service.Get(JourneyStage.Salary));
        AssertCookieDeleted(context.Response);
    }

    [Fact]
    public void SetReturnToCheckAnswersStage_When_No_Journey_Values_Exist_Is_NoOp()
    {
        (CookieService service, DefaultHttpContext context) = CreateService();

        service.SetReturnToCheckAnswersStage(JourneyStage.Salary);

        Assert.Null(service.GetReturnToCheckAnswersStage());
        Assert.Empty(context.Response.Headers.SetCookie.ToArray());
    }

    [Fact]
    public void ReturnToCheckAnswersStage_Persists_Slides_Expiration_And_Clears_Correctly()
    {
        (CookieService writeRequest, DefaultHttpContext writeContext) = CreateService();
        writeRequest.Update(JourneyStage.Salary, "£32,768 a year");
        writeRequest.SetReturnToCheckAnswersStage(JourneyStage.Salary);
        string initialCookie = ExtractCookieValue(writeContext.Response);

        _time.Advance(TimeSpan.FromMinutes(9));
        (CookieService readRequest, DefaultHttpContext readContext) = CreateService(requestCookieValue: initialCookie);
        Assert.Equal(JourneyStage.Salary, readRequest.GetReturnToCheckAnswersStage());
        string refreshedCookie = ExtractCookieValue(readContext.Response);

        Assert.Equal(JourneyStage.Salary, readRequest.GetReturnToCheckAnswersStage());
        Assert.Single(readContext.Response.Headers.SetCookie);
        Assert.Equal(refreshedCookie, ExtractCookieValue(readContext.Response));

        _time.Advance(TimeSpan.FromMinutes(9));
        (CookieService clearRequest, DefaultHttpContext clearContext) = CreateService(requestCookieValue: refreshedCookie);
        clearRequest.ClearReturnToCheckAnswersStage();
        string clearedCookie = ExtractCookieValue(clearContext.Response);
        Assert.Null(clearRequest.GetReturnToCheckAnswersStage());

        (CookieService verifyRequest, DefaultHttpContext verifyContext) = CreateService(requestCookieValue: clearedCookie);
        verifyRequest.ClearReturnToCheckAnswersStage();
        Assert.Empty(verifyContext.Response.Headers.SetCookie.ToArray());
        Assert.Null(verifyRequest.GetReturnToCheckAnswersStage());
        Assert.Equal("£32,768 a year", verifyRequest.Get(JourneyStage.Salary));
    }

    [Fact]
    public void Update_Clears_ReturnToCheckAnswersStage_Across_Requests()
    {
        (CookieService writeRequest, DefaultHttpContext writeContext) = CreateService();
        writeRequest.Update(JourneyStage.Salary, "£32,768 a year");
        writeRequest.SetReturnToCheckAnswersStage(JourneyStage.Salary);

        (CookieService updateRequest, DefaultHttpContext updateContext) = CreateService(
            requestCookieValue: ExtractCookieValue(writeContext.Response));
        updateRequest.Update(JourneyStage.Salary, "£40,000 a year");

        Assert.Null(updateRequest.GetReturnToCheckAnswersStage());
        (CookieService verifyRequest, _) = CreateService(
            requestCookieValue: ExtractCookieValue(updateContext.Response));
        Assert.Null(verifyRequest.GetReturnToCheckAnswersStage());
        Assert.Equal("£40,000 a year", verifyRequest.Get(JourneyStage.Salary));
    }

    [Fact]
    public void Remove_Of_Last_Key_Clears_ReturnToCheckAnswersStage_In_Same_Request()
    {
        (CookieService request, DefaultHttpContext context) = CreateService();
        request.Update(JourneyStage.Salary, "£32,768 a year");
        request.SetReturnToCheckAnswersStage(JourneyStage.Salary);
        request.Remove(JourneyStage.Salary);

        Assert.Null(request.GetReturnToCheckAnswersStage());
        AssertCookieDeleted(context.Response);
    }

    [Fact]
    public void GetReturnToCheckAnswersStage_When_Payload_Has_Empty_Values_Returns_Null()
    {
        string emptyValuesCookie = _provider
            .CreateProtector(ProtectorPurpose)
            .Protect(JsonSerializer.Serialize(new
            {
                ExpiresAtUtc = _time.GetUtcNow().AddMinutes(10),
                Values = new Dictionary<string, string>(),
                ReturnToCheckAnswersStage = JourneyStage.Salary
            }));

        (CookieService service, DefaultHttpContext context) = CreateService(requestCookieValue: emptyValuesCookie);

        Assert.Null(service.GetReturnToCheckAnswersStage());
        Assert.Empty(context.Response.Headers.SetCookie.ToArray());
    }
}
