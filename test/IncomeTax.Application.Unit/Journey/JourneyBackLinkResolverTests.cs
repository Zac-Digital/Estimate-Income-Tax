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

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Resolve_When_Stage_Is_Index_Returns_Null_Even_When_Complete_And_Returning(bool returnToCheckAnswers)
    {
        SeedCompleteYearlyJourney();

        JourneyStage? target = _resolver.Resolve(JourneyStage.Index, returnToCheckAnswers);

        Assert.Null(target);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Resolve_When_Stage_Is_CheckAnswers_Returns_StatePension_And_Never_SelfLoops(bool returnToCheckAnswers)
    {
        SeedCompleteYearlyJourney();

        JourneyStage? target = _resolver.Resolve(JourneyStage.CheckAnswers, returnToCheckAnswers);

        Assert.Equal(JourneyStage.StatePension, target);
    }

    [Fact]
    public void Resolve_When_Stage_Is_Salary_Linear_Returns_Index()
    {
        JourneyStage? target = _resolver.Resolve(JourneyStage.Salary);

        Assert.Equal(JourneyStage.Index, target);
    }

    [Fact]
    public void Resolve_When_Stage_Is_HowManyDaysWorked_Linear_Returns_Salary()
    {
        _cookieService.Update(JourneyStage.Salary, "£450 a day");

        JourneyStage? target = _resolver.Resolve(JourneyStage.HowManyDaysWorked);

        Assert.Equal(JourneyStage.Salary, target);
    }

    [Fact]
    public void Resolve_When_Stage_Is_HowManyHoursWorked_Linear_Returns_Salary()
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
    public void Resolve_When_Stage_Is_StatePension_Linear_Returns_Prior_Stage(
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

    [Theory]
    [InlineData(JourneyStage.Salary, JourneyStage.Index)]
    [InlineData(JourneyStage.StatePension, JourneyStage.Salary)]
    public void Resolve_When_Not_Returning_From_CheckAnswers_And_Yearly_Journey_Complete_Returns_Linear_Target(
        JourneyStage currentStage,
        JourneyStage expectedStage)
    {
        SeedCompleteYearlyJourney();

        JourneyStage? target = _resolver.Resolve(currentStage, returnToCheckAnswers: false);

        Assert.Equal(expectedStage, target);
    }

    [Theory]
    [InlineData(JourneyStage.Salary, JourneyStage.Index)]
    [InlineData(JourneyStage.HowManyDaysWorked, JourneyStage.Salary)]
    [InlineData(JourneyStage.StatePension, JourneyStage.HowManyDaysWorked)]
    public void Resolve_When_Not_Returning_From_CheckAnswers_And_Daily_Journey_Complete_Returns_Linear_Target(
        JourneyStage currentStage,
        JourneyStage expectedStage)
    {
        _cookieService.Update(JourneyStage.Salary, "£450 a day");
        _cookieService.Update(JourneyStage.HowManyDaysWorked, "3.5");
        _cookieService.Update(JourneyStage.StatePension, "No");

        JourneyStage? target = _resolver.Resolve(currentStage, returnToCheckAnswers: false);

        Assert.Equal(expectedStage, target);
    }

    [Theory]
    [InlineData(JourneyStage.Salary, JourneyStage.Index)]
    [InlineData(JourneyStage.HowManyHoursWorked, JourneyStage.Salary)]
    [InlineData(JourneyStage.StatePension, JourneyStage.HowManyHoursWorked)]
    public void Resolve_When_Not_Returning_From_CheckAnswers_And_Hourly_Journey_Complete_Returns_Linear_Target(
        JourneyStage currentStage,
        JourneyStage expectedStage)
    {
        _cookieService.Update(JourneyStage.Salary, "£18.50 an hour");
        _cookieService.Update(JourneyStage.HowManyHoursWorked, "37.5");
        _cookieService.Update(JourneyStage.StatePension, "No");

        JourneyStage? target = _resolver.Resolve(currentStage, returnToCheckAnswers: false);

        Assert.Equal(expectedStage, target);
    }

    [Theory]
    [InlineData(JourneyStage.Salary)]
    [InlineData(JourneyStage.StatePension)]
    public void Resolve_When_Returning_From_CheckAnswers_And_Yearly_Journey_Complete_Returns_CheckAnswers(
        JourneyStage currentStage)
    {
        SeedCompleteYearlyJourney();

        JourneyStage? target = _resolver.Resolve(currentStage, returnToCheckAnswers: true);

        Assert.Equal(JourneyStage.CheckAnswers, target);
    }

    [Theory]
    [InlineData(JourneyStage.Salary)]
    [InlineData(JourneyStage.HowManyDaysWorked)]
    [InlineData(JourneyStage.StatePension)]
    public void Resolve_When_Returning_From_CheckAnswers_And_Daily_Journey_Complete_Returns_CheckAnswers(
        JourneyStage currentStage)
    {
        _cookieService.Update(JourneyStage.Salary, "£450 a day");
        _cookieService.Update(JourneyStage.HowManyDaysWorked, "3.5");
        _cookieService.Update(JourneyStage.StatePension, "No");

        JourneyStage? target = _resolver.Resolve(currentStage, returnToCheckAnswers: true);

        Assert.Equal(JourneyStage.CheckAnswers, target);
    }

    [Theory]
    [InlineData(JourneyStage.Salary)]
    [InlineData(JourneyStage.HowManyHoursWorked)]
    [InlineData(JourneyStage.StatePension)]
    public void Resolve_When_Returning_From_CheckAnswers_And_Hourly_Journey_Complete_Returns_CheckAnswers(
        JourneyStage currentStage)
    {
        _cookieService.Update(JourneyStage.Salary, "£18.50 an hour");
        _cookieService.Update(JourneyStage.HowManyHoursWorked, "37.5");
        _cookieService.Update(JourneyStage.StatePension, "No");

        JourneyStage? target = _resolver.Resolve(currentStage, returnToCheckAnswers: true);

        Assert.Equal(JourneyStage.CheckAnswers, target);
    }

    [Theory]
    [InlineData(JourneyStage.Salary, "£50,000 a year", null, JourneyStage.Index)]
    [InlineData(JourneyStage.HowManyDaysWorked, "£450 a day", "3.5", JourneyStage.Salary)]
    [InlineData(JourneyStage.HowManyHoursWorked, "£18.50 an hour", "37.5", JourneyStage.Salary)]
    [InlineData(JourneyStage.StatePension, "£50,000 a year", null, JourneyStage.Salary)]
    [InlineData(JourneyStage.StatePension, "£450 a day", "3.5", JourneyStage.HowManyDaysWorked)]
    [InlineData(JourneyStage.StatePension, "£18.50 an hour", "37.5", JourneyStage.HowManyHoursWorked)]
    public void Resolve_When_Returning_From_CheckAnswers_And_Journey_Incomplete_Falls_Back_To_Linear_Target(
        JourneyStage currentStage,
        string salary,
        string? optionalValue,
        JourneyStage expectedStage)
    {
        _cookieService.Update(JourneyStage.Salary, salary);
        if (optionalValue is not null)
        {
            JourneyStage optionalStage = salary.EndsWith(SalaryPeriod.Day, StringComparison.Ordinal)
                ? JourneyStage.HowManyDaysWorked
                : JourneyStage.HowManyHoursWorked;
            _cookieService.Update(optionalStage, optionalValue);
        }

        JourneyStage? target = _resolver.Resolve(currentStage, returnToCheckAnswers: true);

        Assert.Equal(expectedStage, target);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Resolve_When_Stage_Is_Invalid_Throws_ArgumentOutOfRangeException(bool returnToCheckAnswers)
    {
        SeedCompleteYearlyJourney();

        ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            _resolver.Resolve((JourneyStage)999, returnToCheckAnswers));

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
