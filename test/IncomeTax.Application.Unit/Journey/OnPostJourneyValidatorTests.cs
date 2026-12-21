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

        CookieServiceOptions options = new() { IdleTimeout = TimeSpan.FromMinutes(10) };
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

    public static TheoryData<JourneyState> IncompleteSalaryStates => new()
    {
        JourneyState.Empty,
        new JourneyState(SalaryAmount: 32768m, SalaryPeriod: SalaryPeriod.Year),
        new JourneyState(SalaryAmount: 100.10m, SalaryPeriod: SalaryPeriod.Day, DaysWorked: 5m),
        new JourneyState(SalaryAmount: 100.10m, SalaryPeriod: SalaryPeriod.Day, OverStatePensionAge: false),
        new JourneyState(SalaryAmount: 100.10m, SalaryPeriod: SalaryPeriod.Day, HoursWorked: 40m, OverStatePensionAge: false),
        new JourneyState(SalaryAmount: 20.20m, SalaryPeriod: SalaryPeriod.Hour, HoursWorked: 40m),
        new JourneyState(SalaryAmount: 20.20m, SalaryPeriod: SalaryPeriod.Hour, OverStatePensionAge: false),
        new JourneyState(SalaryAmount: 20.20m, SalaryPeriod: SalaryPeriod.Hour, DaysWorked: 5m, OverStatePensionAge: false),
        new JourneyState(OverStatePensionAge: false)
    };

    [Theory]
    [MemberData(nameof(IncompleteSalaryStates))]
    public void ShouldNavigateToCheckAnswers_When_Stage_Salary_And_Journey_Incomplete_Returns_False(JourneyState state)
    {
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

    public static TheoryData<JourneyStage, JourneyState> IncompleteOptionalCases => new()
    {
        { JourneyStage.HowManyDaysWorked, new JourneyState(SalaryAmount: 100.10m, SalaryPeriod: SalaryPeriod.Day, DaysWorked: 5m) },
        { JourneyStage.HowManyDaysWorked, new JourneyState(SalaryAmount: 100.10m, SalaryPeriod: SalaryPeriod.Day, OverStatePensionAge: false) },
        { JourneyStage.HowManyDaysWorked, new JourneyState(SalaryAmount: 20.20m, SalaryPeriod: SalaryPeriod.Hour, HoursWorked: 40m, OverStatePensionAge: false) },
        { JourneyStage.HowManyHoursWorked, new JourneyState(SalaryAmount: 20.20m, SalaryPeriod: SalaryPeriod.Hour, HoursWorked: 40m) },
        { JourneyStage.HowManyHoursWorked, new JourneyState(SalaryAmount: 20.20m, SalaryPeriod: SalaryPeriod.Hour, OverStatePensionAge: false) },
        { JourneyStage.HowManyHoursWorked, new JourneyState(SalaryAmount: 100.10m, SalaryPeriod: SalaryPeriod.Day, DaysWorked: 5m, OverStatePensionAge: false) }
    };

    [Theory]
    [MemberData(nameof(IncompleteOptionalCases))]
    public void ShouldNavigateToCheckAnswers_When_Stage_Optional_And_Journey_Incomplete_Or_Mismatched_Returns_False(
        JourneyStage stage, JourneyState state)
    {
        _cookieService.SaveState(state);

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
