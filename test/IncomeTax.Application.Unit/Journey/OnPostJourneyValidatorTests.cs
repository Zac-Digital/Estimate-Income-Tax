using IncomeTax.Application.Cookies;
using IncomeTax.Application.Journey;
using IncomeTax.Domain.Cookies;
using IncomeTax.Domain.Journey;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace IncomeTax.Application.Unit.Journey;

public sealed class OnPostJourneyValidatorTests
{
    private readonly CookieService _cookieService;
    private readonly OnPostJourneyValidator _onPostJourneyValidator;

    public OnPostJourneyValidatorTests()
    {
        HttpContextAccessor accessor = new()
        {
            HttpContext = new DefaultHttpContext()
        };

        CookieServiceOptions options = new()
        {
            IdleTimeout = TimeSpan.FromMinutes(10),
            AbsoluteTimeout = TimeSpan.FromMinutes(60)
        };
        options.Cookie.Name = ".IncomeTax.Journey";

        _cookieService = new CookieService(
            accessor,
            new EphemeralDataProtectionProvider(),
            TimeProvider.System,
            Options.Create(options));

        _onPostJourneyValidator = new OnPostJourneyValidator(_cookieService);
    }

    [Theory]
    [InlineData(JourneyStage.Index)]
    [InlineData(JourneyStage.StatePension)]
    [InlineData(JourneyStage.CheckAnswers)]
    public void ShouldNavigateToCheckAnswers_When_Stage_HasNoFollowUp_Returns_False(JourneyStage stage)
    {
        _cookieService.SaveState(new JourneyState(SalaryAmount: 32768m, SalaryPeriod: SalaryPeriod.Year, OverStatePensionAge: false));

        bool shouldNavigate = _onPostJourneyValidator.ShouldNavigateToCheckAnswers(stage);

        Assert.False(shouldNavigate);
    }

    [Theory]
    [InlineData(SalaryPeriod.Year)]
    [InlineData(SalaryPeriod.Month)]
    [InlineData(SalaryPeriod.EveryFourWeeks)]
    [InlineData(SalaryPeriod.Week)]
    public void ShouldNavigateToCheckAnswers_When_Stage_Salary_Core_Period_And_Journey_Complete_Returns_True(
        SalaryPeriod period)
    {
        _cookieService.SaveState(new JourneyState(SalaryAmount: 32768m, SalaryPeriod: period, OverStatePensionAge: false));

        bool shouldNavigate = _onPostJourneyValidator.ShouldNavigateToCheckAnswers(JourneyStage.Salary);

        Assert.True(shouldNavigate);
    }

    [Fact]
    public void ShouldNavigateToCheckAnswers_When_Stage_Salary_Optional_Periods_And_Journey_Complete_Returns_True()
    {
        _cookieService.SaveState(new JourneyState(SalaryAmount: 100.10m, SalaryPeriod: SalaryPeriod.Day, DaysWorked: 5m, OverStatePensionAge: false));
        Assert.True(_onPostJourneyValidator.ShouldNavigateToCheckAnswers(JourneyStage.Salary));

        _cookieService.SaveState(new JourneyState(SalaryAmount: 20.20m, SalaryPeriod: SalaryPeriod.Hour, HoursWorked: 40m, OverStatePensionAge: false));
        Assert.True(_onPostJourneyValidator.ShouldNavigateToCheckAnswers(JourneyStage.Salary));
    }

    public static TheoryData<decimal?, SalaryPeriod?, decimal?, decimal?, bool?> IncompleteSalaryStates => new()
    {
        { null, null, null, null, null },
        { 32768m, SalaryPeriod.Year, null, null, null },
        { 100.10m, SalaryPeriod.Day, 5m, null, null },
        { 100.10m, SalaryPeriod.Day, null, null, false },
        { 100.10m, SalaryPeriod.Day, null, 40m, false },
        { 20.20m, SalaryPeriod.Hour, null, 40m, null },
        { 20.20m, SalaryPeriod.Hour, null, null, false },
        { 20.20m, SalaryPeriod.Hour, 5m, null, false },
        { null, null, null, null, false }
    };

    [Theory]
    [MemberData(nameof(IncompleteSalaryStates))]
    public void ShouldNavigateToCheckAnswers_When_Stage_Salary_And_Journey_Incomplete_Returns_False(
        decimal? salaryAmount,
        SalaryPeriod? salaryPeriod,
        decimal? daysWorked,
        decimal? hoursWorked,
        bool? overStatePensionAge)
    {
        JourneyState state = new(salaryAmount, salaryPeriod, daysWorked, hoursWorked, overStatePensionAge);
        if (!state.IsEmpty)
        {
            _cookieService.SaveState(state);
        }

        bool shouldNavigate = _onPostJourneyValidator.ShouldNavigateToCheckAnswers(JourneyStage.Salary);

        Assert.False(shouldNavigate);
    }

    [Fact]
    public void ShouldNavigateToCheckAnswers_When_Stage_Optional_And_Journey_Complete_Returns_True()
    {
        _cookieService.SaveState(new JourneyState(SalaryAmount: 100.10m, SalaryPeriod: SalaryPeriod.Day, DaysWorked: 5m, OverStatePensionAge: false));
        Assert.True(_onPostJourneyValidator.ShouldNavigateToCheckAnswers(JourneyStage.HowManyDaysWorked));

        _cookieService.SaveState(new JourneyState(SalaryAmount: 20.20m, SalaryPeriod: SalaryPeriod.Hour, HoursWorked: 40m, OverStatePensionAge: false));
        Assert.True(_onPostJourneyValidator.ShouldNavigateToCheckAnswers(JourneyStage.HowManyHoursWorked));
    }

    public static TheoryData<JourneyStage, decimal?, SalaryPeriod?, decimal?, decimal?, bool?> IncompleteOptionalCases => new()
    {
        { JourneyStage.HowManyDaysWorked, 100.10m, SalaryPeriod.Day, 5m, null, null },
        { JourneyStage.HowManyDaysWorked, 100.10m, SalaryPeriod.Day, null, null, false },
        { JourneyStage.HowManyDaysWorked, 20.20m, SalaryPeriod.Hour, null, 40m, false },
        { JourneyStage.HowManyHoursWorked, 20.20m, SalaryPeriod.Hour, null, 40m, null },
        { JourneyStage.HowManyHoursWorked, 20.20m, SalaryPeriod.Hour, null, null, false },
        { JourneyStage.HowManyHoursWorked, 100.10m, SalaryPeriod.Day, 5m, null, false }
    };

    [Theory]
    [MemberData(nameof(IncompleteOptionalCases))]
    public void ShouldNavigateToCheckAnswers_When_Stage_Optional_And_Journey_Incomplete_Or_Mismatched_Returns_False(
        JourneyStage stage,
        decimal? salaryAmount,
        SalaryPeriod? salaryPeriod,
        decimal? daysWorked,
        decimal? hoursWorked,
        bool? overStatePensionAge)
    {
        _cookieService.SaveState(new JourneyState(salaryAmount, salaryPeriod, daysWorked, hoursWorked, overStatePensionAge));

        bool shouldNavigate = _onPostJourneyValidator.ShouldNavigateToCheckAnswers(stage);

        Assert.False(shouldNavigate);
    }

    [Fact]
    public void ShouldNavigateToCheckAnswers_When_Stage_Invalid_Throws_Exception()
    {
        ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            _onPostJourneyValidator.ShouldNavigateToCheckAnswers((JourneyStage)999));

        Assert.Equal("currentStage", exception.ParamName);
        Assert.Equal((JourneyStage)999, exception.ActualValue);
        Assert.Contains("Unknown journey stage.", exception.Message);
    }
}
