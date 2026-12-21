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
    [InlineData("salary", JourneyStage.Salary)]
    [InlineData("SALARY", JourneyStage.Salary)]
    [InlineData("days", JourneyStage.HowManyDaysWorked)]
    [InlineData("DAYS", JourneyStage.HowManyDaysWorked)]
    [InlineData("hours", JourneyStage.HowManyHoursWorked)]
    [InlineData("HOURS", JourneyStage.HowManyHoursWorked)]
    [InlineData("state-pension", JourneyStage.StatePension)]
    [InlineData("State-Pension", JourneyStage.StatePension)]
    public void TryParseChangeStage_When_Stage_Is_Valid_Returns_True_With_Stage(string raw, JourneyStage expected)
    {
        bool parsed = JourneyBackLinkResolver.TryParseChangeStage(raw, out JourneyStage targetStage);

        Assert.True(parsed);
        Assert.Equal(expected, targetStage);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("index")]
    [InlineData("check-answers")]
    [InlineData("unknown")]
    public void TryParseChangeStage_When_Stage_Is_Invalid_Returns_False(string? raw)
    {
        bool parsed = JourneyBackLinkResolver.TryParseChangeStage(raw, out JourneyStage targetStage);

        Assert.False(parsed);
        Assert.Equal(default, targetStage);
    }

    [Theory]
    [InlineData(JourneyStage.Index)]
    [InlineData(JourneyStage.CheckAnswers)]
    [InlineData((JourneyStage)999)]
    public void BeginChange_When_Stage_Is_Not_Changeable_Throws_ArgumentOutOfRangeException(JourneyStage invalidStage)
    {
        SeedCompleteYearlyJourney();

        ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            _resolver.BeginChange(invalidStage));

        Assert.Equal("targetStage", exception.ParamName);
        Assert.Equal(invalidStage, exception.ActualValue);
        Assert.Contains("Stage cannot be changed from check answers.", exception.Message);
    }

    [Theory]
    [InlineData(JourneyStage.Salary)]
    [InlineData(JourneyStage.StatePension)]
    public void BeginChange_When_Yearly_Journey_Complete_Sets_Return_Stage_And_Returns_Target(JourneyStage targetStage)
    {
        SeedCompleteYearlyJourney();

        JourneyStage redirectStage = _resolver.BeginChange(targetStage);

        Assert.Equal(targetStage, redirectStage);
        Assert.Equal(targetStage, _cookieService.GetReturnToCheckAnswersStage());
    }

    [Fact]
    public void BeginChange_When_Daily_Journey_Complete_Allows_Days_And_Rejects_Hours()
    {
        SeedCompleteDailyJourney();

        JourneyStage daysRedirect = _resolver.BeginChange(JourneyStage.HowManyDaysWorked);
        Assert.Equal(JourneyStage.HowManyDaysWorked, daysRedirect);
        Assert.Equal(JourneyStage.HowManyDaysWorked, _cookieService.GetReturnToCheckAnswersStage());

        JourneyStage hoursRedirect = _resolver.BeginChange(JourneyStage.HowManyHoursWorked);
        Assert.Equal(JourneyStage.CheckAnswers, hoursRedirect);
        Assert.Null(_cookieService.GetReturnToCheckAnswersStage());
    }

    [Fact]
    public void BeginChange_When_Hourly_Journey_Complete_Allows_Hours_And_Rejects_Days()
    {
        SeedCompleteHourlyJourney();

        JourneyStage hoursRedirect = _resolver.BeginChange(JourneyStage.HowManyHoursWorked);
        Assert.Equal(JourneyStage.HowManyHoursWorked, hoursRedirect);
        Assert.Equal(JourneyStage.HowManyHoursWorked, _cookieService.GetReturnToCheckAnswersStage());

        JourneyStage daysRedirect = _resolver.BeginChange(JourneyStage.HowManyDaysWorked);
        Assert.Equal(JourneyStage.CheckAnswers, daysRedirect);
        Assert.Null(_cookieService.GetReturnToCheckAnswersStage());
    }

    [Theory]
    [InlineData(JourneyStage.HowManyDaysWorked)]
    [InlineData(JourneyStage.HowManyHoursWorked)]
    public void BeginChange_When_Yearly_Journey_Complete_Rejects_Optional_Stages_And_Clears_Return_Stage(JourneyStage optionalStage)
    {
        SeedCompleteYearlyJourney();
        _cookieService.SetReturnToCheckAnswersStage(JourneyStage.Salary);

        JourneyStage redirectStage = _resolver.BeginChange(optionalStage);

        Assert.Equal(JourneyStage.CheckAnswers, redirectStage);
        Assert.Null(_cookieService.GetReturnToCheckAnswersStage());
    }

    [Fact]
    public void BeginChange_When_Journey_Is_Incomplete_Redirects_To_Missing_Stage_And_Clears_Return_Stage()
    {
        _cookieService.Update(JourneyStage.Salary, "£50,000 a year");
        _cookieService.SetReturnToCheckAnswersStage(JourneyStage.Salary);

        JourneyStage redirectStage = _resolver.BeginChange(JourneyStage.Salary);

        Assert.Equal(JourneyStage.StatePension, redirectStage);
        Assert.Null(_cookieService.GetReturnToCheckAnswersStage());
    }

    [Fact]
    public void Resolve_When_Stage_Is_Index_Returns_Null_Even_When_Complete()
    {
        SeedCompleteYearlyJourney();
        _cookieService.SetReturnToCheckAnswersStage(JourneyStage.Index);

        JourneyStage? target = _resolver.Resolve(JourneyStage.Index);

        Assert.Null(target);
    }

    [Fact]
    public void Resolve_When_Stage_Is_CheckAnswers_Returns_StatePension_And_Never_SelfLoops()
    {
        SeedCompleteYearlyJourney();
        _cookieService.SetReturnToCheckAnswersStage(JourneyStage.CheckAnswers);

        JourneyStage? target = _resolver.Resolve(JourneyStage.CheckAnswers);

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

        JourneyStage? target = _resolver.Resolve(currentStage);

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
        SeedCompleteDailyJourney();

        JourneyStage? target = _resolver.Resolve(currentStage);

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
        SeedCompleteHourlyJourney();

        JourneyStage? target = _resolver.Resolve(currentStage);

        Assert.Equal(expectedStage, target);
    }

    [Theory]
    [InlineData(JourneyStage.Salary)]
    [InlineData(JourneyStage.StatePension)]
    public void Resolve_When_Returning_From_CheckAnswers_And_Yearly_Journey_Complete_Returns_CheckAnswers(
        JourneyStage currentStage)
    {
        SeedCompleteYearlyJourney();
        _cookieService.SetReturnToCheckAnswersStage(currentStage);

        JourneyStage? target = _resolver.Resolve(currentStage);

        Assert.Equal(JourneyStage.CheckAnswers, target);
    }

    [Theory]
    [InlineData(JourneyStage.Salary)]
    [InlineData(JourneyStage.HowManyDaysWorked)]
    [InlineData(JourneyStage.StatePension)]
    public void Resolve_When_Returning_From_CheckAnswers_And_Daily_Journey_Complete_Returns_CheckAnswers(
        JourneyStage currentStage)
    {
        SeedCompleteDailyJourney();
        _cookieService.SetReturnToCheckAnswersStage(currentStage);

        JourneyStage? target = _resolver.Resolve(currentStage);

        Assert.Equal(JourneyStage.CheckAnswers, target);
    }

    [Theory]
    [InlineData(JourneyStage.Salary)]
    [InlineData(JourneyStage.HowManyHoursWorked)]
    [InlineData(JourneyStage.StatePension)]
    public void Resolve_When_Returning_From_CheckAnswers_And_Hourly_Journey_Complete_Returns_CheckAnswers(
        JourneyStage currentStage)
    {
        SeedCompleteHourlyJourney();
        _cookieService.SetReturnToCheckAnswersStage(currentStage);

        JourneyStage? target = _resolver.Resolve(currentStage);

        Assert.Equal(JourneyStage.CheckAnswers, target);
    }

    [Fact]
    public void Resolve_When_Return_Stage_Does_Not_Match_Current_Stage_Returns_Linear_Target()
    {
        SeedCompleteHourlyJourney();
        _cookieService.SetReturnToCheckAnswersStage(JourneyStage.Salary);

        JourneyStage? target = _resolver.Resolve(JourneyStage.StatePension);

        Assert.Equal(JourneyStage.HowManyHoursWorked, target);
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

        _cookieService.SetReturnToCheckAnswersStage(currentStage);

        JourneyStage? target = _resolver.Resolve(currentStage);

        Assert.Equal(expectedStage, target);
    }

    [Fact]
    public void ResolveForGet_When_Return_Stage_Matches_Preserves_Stage_And_Returns_CheckAnswers()
    {
        SeedCompleteYearlyJourney();
        _cookieService.SetReturnToCheckAnswersStage(JourneyStage.Salary);

        JourneyStage? target = _resolver.ResolveForGet(JourneyStage.Salary);

        Assert.Equal(JourneyStage.CheckAnswers, target);
        Assert.Equal(JourneyStage.Salary, _cookieService.GetReturnToCheckAnswersStage());
    }

    [Fact]
    public void ResolveForGet_When_Return_Stage_Differs_Clears_Return_Stage_And_Returns_Linear_Target()
    {
        SeedCompleteYearlyJourney();
        _cookieService.SetReturnToCheckAnswersStage(JourneyStage.Salary);

        JourneyStage? target = _resolver.ResolveForGet(JourneyStage.CheckAnswers);

        Assert.Equal(JourneyStage.StatePension, target);
        Assert.Null(_cookieService.GetReturnToCheckAnswersStage());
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

    private void SeedCompleteDailyJourney()
    {
        _cookieService.Update(JourneyStage.Salary, "£450 a day");
        _cookieService.Update(JourneyStage.HowManyDaysWorked, "3.5");
        _cookieService.Update(JourneyStage.StatePension, "No");
    }

    private void SeedCompleteHourlyJourney()
    {
        _cookieService.Update(JourneyStage.Salary, "£18.50 an hour");
        _cookieService.Update(JourneyStage.HowManyHoursWorked, "37.5");
        _cookieService.Update(JourneyStage.StatePension, "No");
    }
}
