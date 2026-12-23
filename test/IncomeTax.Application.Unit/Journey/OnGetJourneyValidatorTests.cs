using IncomeTax.Application.Cookies;
using IncomeTax.Application.Journey;
using IncomeTax.Domain.Cookies;
using IncomeTax.Domain.Journey;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace IncomeTax.Application.Unit.Journey;

public sealed class OnGetJourneyValidatorTests
{
    private readonly CookieService _cookieService;
    private readonly OnGetJourneyValidator _onGetJourneyValidator;

    public OnGetJourneyValidatorTests()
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

        _onGetJourneyValidator = new OnGetJourneyValidator(_cookieService);
    }

    [Theory]
    [InlineData(JourneyStage.Index)]
    [InlineData(JourneyStage.Salary)]
    public void IsValid_When_Stage_Has_No_Prerequisites_Returns_True_With_NoRedirect(JourneyStage stage)
    {
        bool isValid = _onGetJourneyValidator.IsValid(stage, out JourneyStage? redirectStage);

        Assert.True(isValid);
        Assert.Null(redirectStage);
    }

    [Fact]
    public void IsValid_When_Stage_HowManyDaysWorked_IsValid_Returns_True_With_NoRedirect()
    {
        _cookieService.SaveState(new JourneyState(SalaryAmount: 100.10m, SalaryPeriod: SalaryPeriod.Day));

        bool isValid = _onGetJourneyValidator.IsValid(JourneyStage.HowManyDaysWorked, out JourneyStage? redirectStage);

        Assert.True(isValid);
        Assert.Null(redirectStage);
    }

    [Theory]
    [InlineData(32768, SalaryPeriod.Year)]
    [InlineData(2048, SalaryPeriod.Month)]
    [InlineData(2048, SalaryPeriod.EveryFourWeeks)]
    [InlineData(512, SalaryPeriod.Week)]
    [InlineData(20.20, SalaryPeriod.Hour)]
    [InlineData(0, SalaryPeriod.Day)]
    [InlineData(-1, SalaryPeriod.Day)]
    public void IsValid_When_Stage_HowManyDaysWorked_IsNotValid_Returns_False_With_Redirect(decimal amount, SalaryPeriod period)
    {
        _cookieService.SaveState(new JourneyState(SalaryAmount: amount, SalaryPeriod: period));

        bool isValid = _onGetJourneyValidator.IsValid(JourneyStage.HowManyDaysWorked, out JourneyStage? redirectStage);

        Assert.False(isValid);
        Assert.Equal(JourneyStage.Salary, redirectStage);
    }

    [Fact]
    public void IsValid_When_Stage_HowManyDaysWorked_Has_Empty_State_Returns_False_With_Salary_Redirect()
    {
        bool isValid = _onGetJourneyValidator.IsValid(JourneyStage.HowManyDaysWorked, out JourneyStage? redirectStage);

        Assert.False(isValid);
        Assert.Equal(JourneyStage.Salary, redirectStage);
    }

    [Fact]
    public void IsValid_When_Stage_HowManyHoursWorked_IsValid_Returns_True_With_NoRedirect()
    {
        _cookieService.SaveState(new JourneyState(SalaryAmount: 20.20m, SalaryPeriod: SalaryPeriod.Hour));

        bool isValid = _onGetJourneyValidator.IsValid(JourneyStage.HowManyHoursWorked, out JourneyStage? redirectStage);

        Assert.True(isValid);
        Assert.Null(redirectStage);
    }

    [Theory]
    [InlineData(32768, SalaryPeriod.Year)]
    [InlineData(2048, SalaryPeriod.Month)]
    [InlineData(2048, SalaryPeriod.EveryFourWeeks)]
    [InlineData(512, SalaryPeriod.Week)]
    [InlineData(100.10, SalaryPeriod.Day)]
    [InlineData(0, SalaryPeriod.Hour)]
    [InlineData(-1, SalaryPeriod.Hour)]
    public void IsValid_When_Stage_HowManyHoursWorked_IsNotValid_Returns_False_With_Redirect(decimal amount, SalaryPeriod period)
    {
        _cookieService.SaveState(new JourneyState(SalaryAmount: amount, SalaryPeriod: period));

        bool isValid = _onGetJourneyValidator.IsValid(JourneyStage.HowManyHoursWorked, out JourneyStage? redirectStage);

        Assert.False(isValid);
        Assert.Equal(JourneyStage.Salary, redirectStage);
    }

    [Theory]
    [InlineData(SalaryPeriod.Year)]
    [InlineData(SalaryPeriod.Month)]
    [InlineData(SalaryPeriod.EveryFourWeeks)]
    [InlineData(SalaryPeriod.Week)]
    public void IsValid_When_Core_Stage_StatePension_IsValid_Returns_True_With_NoRedirect(SalaryPeriod period)
    {
        _cookieService.SaveState(new JourneyState(SalaryAmount: 32768m, SalaryPeriod: period));

        bool isValid = _onGetJourneyValidator.IsValid(JourneyStage.StatePension, out JourneyStage? redirectStage);

        Assert.True(isValid);
        Assert.Null(redirectStage);
    }

    [Fact]
    public void IsValid_When_Daily_Optional_Stage_StatePension_IsValid_Returns_True_With_NoRedirect()
    {
        _cookieService.SaveState(new JourneyState(SalaryAmount: 100.10m, SalaryPeriod: SalaryPeriod.Day, DaysWorked: 3.5m));

        bool isValid = _onGetJourneyValidator.IsValid(JourneyStage.StatePension, out JourneyStage? redirectStage);

        Assert.True(isValid);
        Assert.Null(redirectStage);
    }

    [Fact]
    public void IsValid_When_Hourly_Optional_Stage_StatePension_IsValid_Returns_True_With_NoRedirect()
    {
        _cookieService.SaveState(new JourneyState(SalaryAmount: 20.20m, SalaryPeriod: SalaryPeriod.Hour, HoursWorked: 37.5m));

        bool isValid = _onGetJourneyValidator.IsValid(JourneyStage.StatePension, out JourneyStage? redirectStage);

        Assert.True(isValid);
        Assert.Null(redirectStage);
    }

    public static TheoryData<decimal?, SalaryPeriod?, decimal?, decimal?, JourneyStage> InvalidStatePensionCases => new()
    {
        { null, null, null, null, JourneyStage.Salary },
        { 0m, SalaryPeriod.Year, null, null, JourneyStage.Salary },
        { 100m, null, null, null, JourneyStage.Salary },
        { 100.10m, SalaryPeriod.Day, null, null, JourneyStage.HowManyDaysWorked },
        { 100.10m, SalaryPeriod.Day, 0m, null, JourneyStage.HowManyDaysWorked },
        { 20.20m, SalaryPeriod.Hour, null, null, JourneyStage.HowManyHoursWorked },
        { 20.20m, SalaryPeriod.Hour, null, 0m, JourneyStage.HowManyHoursWorked },
        { 32768m, SalaryPeriod.Year, 5m, null, JourneyStage.Salary },
        { 32768m, SalaryPeriod.Year, null, 40m, JourneyStage.Salary },
        { 100.10m, SalaryPeriod.Day, 5m, 40m, JourneyStage.Salary },
        { 20.20m, SalaryPeriod.Hour, 5m, 40m, JourneyStage.Salary }
    };

    [Theory]
    [MemberData(nameof(InvalidStatePensionCases))]
    public void IsValid_When_Stage_StatePension_IsNotValid_Returns_False_With_Redirect(
        decimal? salaryAmount,
        SalaryPeriod? salaryPeriod,
        decimal? daysWorked,
        decimal? hoursWorked,
        JourneyStage expectedRedirect)
    {
        JourneyState state = new(salaryAmount, salaryPeriod, daysWorked, hoursWorked);
        if (!state.IsEmpty)
        {
            _cookieService.SaveState(state);
        }

        bool isValid = _onGetJourneyValidator.IsValid(JourneyStage.StatePension, out JourneyStage? redirectStage);

        Assert.False(isValid);
        Assert.Equal(expectedRedirect, redirectStage);
    }

    [Theory]
    [InlineData(SalaryPeriod.Year)]
    [InlineData(SalaryPeriod.Month)]
    [InlineData(SalaryPeriod.EveryFourWeeks)]
    [InlineData(SalaryPeriod.Week)]
    public void IsValid_When_Core_Stage_CheckAnswers_IsValid_Returns_True_With_NoRedirect(SalaryPeriod period)
    {
        _cookieService.SaveState(new JourneyState(SalaryAmount: 32768m, SalaryPeriod: period, OverStatePensionAge: false));

        bool isValid = _onGetJourneyValidator.IsValid(JourneyStage.CheckAnswers, out JourneyStage? redirectStage);

        Assert.True(isValid);
        Assert.Null(redirectStage);
    }

    [Fact]
    public void IsValid_When_Daily_CheckAnswers_IsValid_Returns_True_With_NoRedirect()
    {
        _cookieService.SaveState(new JourneyState(SalaryAmount: 100.10m, SalaryPeriod: SalaryPeriod.Day, DaysWorked: 4m, OverStatePensionAge: false));

        bool isValid = _onGetJourneyValidator.IsValid(JourneyStage.CheckAnswers, out JourneyStage? redirectStage);

        Assert.True(isValid);
        Assert.Null(redirectStage);
    }

    [Fact]
    public void IsValid_When_Hourly_CheckAnswers_IsValid_Returns_True_With_NoRedirect()
    {
        _cookieService.SaveState(new JourneyState(SalaryAmount: 20.20m, SalaryPeriod: SalaryPeriod.Hour, HoursWorked: 37.5m, OverStatePensionAge: true));

        bool isValid = _onGetJourneyValidator.IsValid(JourneyStage.CheckAnswers, out JourneyStage? redirectStage);

        Assert.True(isValid);
        Assert.Null(redirectStage);
    }

    public static TheoryData<decimal?, SalaryPeriod?, decimal?, decimal?, bool?, JourneyStage> InvalidCheckAnswersCases => new()
    {
        { null, null, null, null, null, JourneyStage.Salary },
        { null, null, null, null, false, JourneyStage.Salary },
        { 32768m, SalaryPeriod.Year, null, null, null, JourneyStage.StatePension },
        { 100.10m, SalaryPeriod.Day, null, null, false, JourneyStage.HowManyDaysWorked },
        { 20.20m, SalaryPeriod.Hour, null, null, false, JourneyStage.HowManyHoursWorked },
        { 32768m, SalaryPeriod.Year, 5m, null, false, JourneyStage.Salary },
        { 32768m, SalaryPeriod.Year, null, 40m, false, JourneyStage.Salary },
        { 100.10m, SalaryPeriod.Day, 5m, 40m, false, JourneyStage.Salary },
        { 20.20m, SalaryPeriod.Hour, 5m, 40m, false, JourneyStage.Salary }
    };

    [Theory]
    [MemberData(nameof(InvalidCheckAnswersCases))]
    public void IsValid_When_CheckAnswers_IsNotValid_Returns_False_With_Earliest_Redirect(
        decimal? salaryAmount,
        SalaryPeriod? salaryPeriod,
        decimal? daysWorked,
        decimal? hoursWorked,
        bool? overStatePensionAge,
        JourneyStage expectedRedirect)
    {
        JourneyState state = new(salaryAmount, salaryPeriod, daysWorked, hoursWorked, overStatePensionAge);
        if (!state.IsEmpty)
        {
            _cookieService.SaveState(state);
        }

        bool isValid = _onGetJourneyValidator.IsValid(JourneyStage.CheckAnswers, out JourneyStage? redirectStage);

        Assert.False(isValid);
        Assert.Equal(expectedRedirect, redirectStage);
    }

    [Fact]
    public void IsValid_When_Stage_Invalid_Throws_Exception()
    {
        ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            _onGetJourneyValidator.IsValid((JourneyStage)999, out JourneyStage? _));

        Assert.Equal("currentStage", exception.ParamName);
        Assert.Equal((JourneyStage)999, exception.ActualValue);
        Assert.Contains("Unknown journey stage.", exception.Message);
    }
}
