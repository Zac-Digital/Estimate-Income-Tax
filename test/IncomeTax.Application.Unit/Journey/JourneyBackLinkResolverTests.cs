using IncomeTax.Application.Cookies;
using IncomeTax.Application.Journey;
using IncomeTax.Domain.Cookies;
using IncomeTax.Domain.Journey;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace IncomeTax.Application.Unit.Journey;

public sealed class JourneyBackLinkResolverTests
{
    private readonly CookieService _cookieService;
    private readonly JourneyBackLinkResolver _resolver;

    public JourneyBackLinkResolverTests()
    {
        HttpContextAccessor accessor = new()
        {
            HttpContext = new DefaultHttpContext()
        };

        CookieServiceOptions options = new() { IdleTimeout = TimeSpan.FromMinutes(10) };
        options.Cookie.Name = ".IncomeTax.Journey";

        _cookieService = new CookieService(
            accessor,
            new EphemeralDataProtectionProvider(),
            TimeProvider.System,
            Options.Create(options));

        _resolver = new JourneyBackLinkResolver(_cookieService);
    }

    [Fact]
    public void Resolve_When_Stage_Is_Index_Returns_Null()
    {
        SeedCompleteYearlyJourney();

        JourneyStage? target = _resolver.Resolve(JourneyStage.Index);

        Assert.Null(target);
    }

    [Fact]
    public void Resolve_When_Stage_Is_Salary_Returns_Index()
    {
        SeedCompleteYearlyJourney();

        JourneyStage? target = _resolver.Resolve(JourneyStage.Salary);

        Assert.Equal(JourneyStage.Index, target);
    }

    [Fact]
    public void Resolve_When_Stage_Is_HowManyDaysWorked_Returns_Salary()
    {
        _cookieService.Update(JourneyStage.Salary, "£450 a day");

        JourneyStage? target = _resolver.Resolve(JourneyStage.HowManyDaysWorked);

        Assert.Equal(JourneyStage.Salary, target);
    }

    [Fact]
    public void Resolve_When_Stage_Is_HowManyHoursWorked_Returns_Salary()
    {
        _cookieService.Update(JourneyStage.Salary, "£18.50 an hour");

        JourneyStage? target = _resolver.Resolve(JourneyStage.HowManyHoursWorked);

        Assert.Equal(JourneyStage.Salary, target);
    }

    [Theory]
    [InlineData("£450 a day", JourneyStage.HowManyDaysWorked)]
    [InlineData("£18.50 an hour", JourneyStage.HowManyHoursWorked)]
    [InlineData("£50,000 a year", JourneyStage.Salary)]
    [InlineData("£2,048 a month", JourneyStage.Salary)]
    [InlineData("£2,048 every 4 weeks", JourneyStage.Salary)]
    [InlineData("£512 a week", JourneyStage.Salary)]
    [InlineData(null, JourneyStage.Salary)]
    public void Resolve_When_Stage_Is_StatePension_Returns_Prior_Stage(
        string? salary,
        JourneyStage expectedStage)
    {
        if (salary is not null)
        {
            _cookieService.Update(JourneyStage.Salary, salary);
        }

        JourneyStage? target = _resolver.Resolve(JourneyStage.StatePension);

        Assert.Equal(expectedStage, target);
    }

    [Fact]
    public void Resolve_When_Stage_Is_CheckAnswers_Returns_StatePension()
    {
        SeedCompleteYearlyJourney();

        JourneyStage? target = _resolver.Resolve(JourneyStage.CheckAnswers);

        Assert.Equal(JourneyStage.StatePension, target);
    }

    [Fact]
    public void Resolve_When_Stage_Is_Invalid_Throws_ArgumentOutOfRangeException()
    {
        SeedCompleteYearlyJourney();

        ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            _resolver.Resolve((JourneyStage)999));

        Assert.Equal("currentStage", exception.ParamName);
        Assert.Equal((JourneyStage)999, exception.ActualValue);
        Assert.Contains("Unknown journey stage.", exception.Message);
    }

    private void SeedCompleteYearlyJourney()
    {
        _cookieService.Update(JourneyStage.Salary, "£50,000 a year");
        _cookieService.Update(JourneyStage.StatePension, "No");
    }
}
