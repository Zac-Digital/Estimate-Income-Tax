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

        CookieBuilder cookieBuilder = new() { Name = ".IncomeTax.Journey" };
        CookieServiceOptions options = new() { IdleTimeout = TimeSpan.FromMinutes(10) };

        _cookieService = new CookieService(
            accessor,
            new EphemeralDataProtectionProvider(),
            TimeProvider.System,
            cookieBuilder,
            Options.Create(options));

        _onGetJourneyValidator = new OnGetJourneyValidator(_cookieService);
    }

    [Theory]
    [InlineData(nameof(JourneyStage.Index))]
    [InlineData(nameof(JourneyStage.Salary))]
    public void IsValid_When_Stage_Has_No_Prerequisites_Returns_True_With_NoRedirect(string stage)
    {
        bool isValid = _onGetJourneyValidator.IsValid(stage, out string? redirectPage);

        Assert.True(isValid);
        Assert.Null(redirectPage);
    }

    [Theory]
    [InlineData("£100.10 a day")]
    [InlineData("£100.10 A DAY")]
    public void IsValid_When_Stage_HowManyDaysWorked_IsValid_Returns_True_With_NoRedirect(string salary)
    {
        _cookieService.Update(JourneyStage.Salary, salary);

        bool isValid = _onGetJourneyValidator.IsValid(nameof(JourneyStage.HowManyDaysWorked), out string? redirectPage);

        Assert.True(isValid);
        Assert.Null(redirectPage);
    }

    [Theory]
    [InlineData("£32,768 a year")]
    [InlineData("£2,048 a month")]
    [InlineData("£2,048 every 4 weeks")]
    [InlineData("£512 a week")]
    [InlineData("£20.20 an hour")]
    [InlineData("£512 invalid")]
    [InlineData(null)]
    public void IsValid_When_Stage_HowManyDaysWorked_IsNotValid_Returns_False_With_Redirect(string? salary)
    {
        if (salary is not null)
            _cookieService.Update(JourneyStage.Salary, salary);

        bool isValid = _onGetJourneyValidator.IsValid(nameof(JourneyStage.HowManyDaysWorked), out string? redirectPage);

        Assert.False(isValid);
        Assert.Equal(nameof(JourneyStage.Salary), redirectPage);
    }

    [Theory]
    [InlineData("£20.20 an hour")]
    [InlineData("£20.20 AN HOUR")]
    public void IsValid_When_Stage_HowManyHoursWorked_IsValid_Returns_True_With_NoRedirect(string salary)
    {
        _cookieService.Update(JourneyStage.Salary, salary);

        bool isValid =
            _onGetJourneyValidator.IsValid(nameof(JourneyStage.HowManyHoursWorked), out string? redirectPage);

        Assert.True(isValid);
        Assert.Null(redirectPage);
    }

    [Theory]
    [InlineData("£32,768 a year")]
    [InlineData("£2,048 a month")]
    [InlineData("£2,048 every 4 weeks")]
    [InlineData("£512 a week")]
    [InlineData("£100.10 a day")]
    [InlineData("£512 invalid")]
    [InlineData(null)]
    public void IsValid_When_Stage_HowManyHoursWorked_IsNotValid_Returns_False_With_Redirect(string? salary)
    {
        if (salary is not null)
            _cookieService.Update(JourneyStage.Salary, salary);

        bool isValid =
            _onGetJourneyValidator.IsValid(nameof(JourneyStage.HowManyHoursWorked), out string? redirectPage);

        Assert.False(isValid);
        Assert.Equal(nameof(JourneyStage.Salary), redirectPage);
    }

    [Theory]
    [InlineData("£32,768 a year")]
    [InlineData("£32,768 A YEAR")]
    [InlineData("£2,048 a month")]
    [InlineData("£2,048 A MONTH")]
    [InlineData("£2,048 every 4 weeks")]
    [InlineData("£2,048 EVERY 4 WEEKS")]
    [InlineData("£512 a week")]
    [InlineData("£512 A WEEK")]
    public void IsValid_When_Core_Stage_StatePension_IsValid_Returns_True_With_NoRedirect(string salary)
    {
        _cookieService.Update(JourneyStage.Salary, salary);

        bool isValid = _onGetJourneyValidator.IsValid(nameof(JourneyStage.StatePension), out string? redirectPage);

        Assert.True(isValid);
        Assert.Null(redirectPage);
    }

    [Theory]
    [InlineData("£100.10 a day", JourneyStage.HowManyDaysWorked, "5")]
    [InlineData("£100.10 A DAY", JourneyStage.HowManyDaysWorked, "5")]
    [InlineData("£20.20 an hour", JourneyStage.HowManyHoursWorked, "40")]
    [InlineData("£20.20 AN HOUR", JourneyStage.HowManyHoursWorked, "40")]
    public void IsValid_When_Optional_Stage_StatePension_IsValid_Returns_True_With_NoRedirect(
        string salary, JourneyStage optionalStage, string optionalValue)
    {
        _cookieService.Update(JourneyStage.Salary, salary);
        _cookieService.Update(optionalStage, optionalValue);

        bool isValid = _onGetJourneyValidator.IsValid(nameof(JourneyStage.StatePension), out string? redirectPage);

        Assert.True(isValid);
        Assert.Null(redirectPage);
    }

    [Theory]
    [InlineData("£100.10 a day", null, JourneyStage.HowManyDaysWorked)]
    [InlineData("£100.10 a day", "   ", JourneyStage.HowManyDaysWorked)]
    [InlineData("£20.20 an hour", null, JourneyStage.HowManyHoursWorked)]
    [InlineData("£20.20 an hour", "   ", JourneyStage.HowManyHoursWorked)]
    [InlineData("£100 invalid", null, JourneyStage.Salary)]
    [InlineData(null, null, JourneyStage.Salary)]
    public void IsValid_When_Stage_StatePension_IsNotValid_Returns_False_With_Redirect(
        string? salary, string? optionalValue, JourneyStage expectedRedirect)
    {
        if (salary is not null)
            _cookieService.Update(JourneyStage.Salary, salary);

        if (optionalValue is not null)
            _cookieService.Update(expectedRedirect, optionalValue);

        bool isValid = _onGetJourneyValidator.IsValid(nameof(JourneyStage.StatePension), out string? redirectPage);

        Assert.False(isValid);
        Assert.Equal(expectedRedirect.ToString(), redirectPage);
    }

    [Theory]
    [InlineData("£32,768 a year", JourneyStage.HowManyDaysWorked, "5")]
    [InlineData("£32,768 a year", JourneyStage.HowManyHoursWorked, "40")]
    [InlineData("£100.10 a day", JourneyStage.HowManyHoursWorked, "40")]
    [InlineData("£20.20 an hour", JourneyStage.HowManyDaysWorked, "5")]
    public void IsValid_When_StatePension_Has_Stale_Optional_Stage_Returns_False_With_Salary_Redirect(
        string salary, JourneyStage staleStage, string staleValue)
    {
        _cookieService.Update(JourneyStage.Salary, salary);
        _cookieService.Update(staleStage, staleValue);

        bool isValid = _onGetJourneyValidator.IsValid(nameof(JourneyStage.StatePension), out string? redirectPage);

        Assert.False(isValid);
        Assert.Equal(nameof(JourneyStage.Salary), redirectPage);
    }

    [Theory]
    [InlineData("£32,768 a year")]
    [InlineData("£2,048 a month")]
    [InlineData("£2,048 every 4 weeks")]
    [InlineData("£512 a week")]
    public void IsValid_When_Core_Stage_CheckAnswers_IsValid_Returns_True_With_NoRedirect(string salary)
    {
        _cookieService.Update(JourneyStage.Salary, salary);
        _cookieService.Update(JourneyStage.StatePension, "No");

        bool isValid = _onGetJourneyValidator.IsValid(nameof(JourneyStage.CheckAnswers), out string? redirectPage);

        Assert.True(isValid);
        Assert.Null(redirectPage);
    }

    [Theory]
    [InlineData("£100.10 a day", JourneyStage.HowManyDaysWorked)]
    [InlineData("£20.20 an hour", JourneyStage.HowManyHoursWorked)]
    public void IsValid_When_Optional_Stage_CheckAnswers_IsValid_Returns_True_With_NoRedirect(
        string salary, JourneyStage optionalStage)
    {
        _cookieService.Update(JourneyStage.Salary, salary);
        _cookieService.Update(optionalStage, "4");
        _cookieService.Update(JourneyStage.StatePension, "No");

        bool isValid = _onGetJourneyValidator.IsValid(nameof(JourneyStage.CheckAnswers), out string? redirectPage);

        Assert.True(isValid);
        Assert.Null(redirectPage);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void IsValid_When_StatePension_Is_Missing_On_CheckAnswers_Returns_False_With_StatePension_Redirect(
        string? statePension)
    {
        _cookieService.Update(JourneyStage.Salary, "£32,768 a year");
        if (statePension is not null)
            _cookieService.Update(JourneyStage.StatePension, statePension);

        bool isValid = _onGetJourneyValidator.IsValid(nameof(JourneyStage.CheckAnswers), out string? redirectPage);

        Assert.False(isValid);
        Assert.Equal(nameof(JourneyStage.StatePension), redirectPage);
    }

    [Theory]
    [InlineData(null, "No", nameof(JourneyStage.Salary))]
    [InlineData(null, null, nameof(JourneyStage.Salary))]
    [InlineData("£100.10 a day", "No", nameof(JourneyStage.HowManyDaysWorked))]
    [InlineData("£100.10 a day", null, nameof(JourneyStage.HowManyDaysWorked))]
    [InlineData("£20.20 an hour", "No", nameof(JourneyStage.HowManyHoursWorked))]
    [InlineData("£20.20 an hour", null, nameof(JourneyStage.HowManyHoursWorked))]
    public void IsValid_When_Prerequisites_Are_Missing_On_CheckAnswers_Returns_False_With_Earliest_Redirect(
        string? salary, string? statePension, string expectedRedirect)
    {
        if (salary is not null)
            _cookieService.Update(JourneyStage.Salary, salary);
        if (statePension is not null)
            _cookieService.Update(JourneyStage.StatePension, statePension);

        bool isValid = _onGetJourneyValidator.IsValid(nameof(JourneyStage.CheckAnswers), out string? redirectPage);

        Assert.False(isValid);
        Assert.Equal(expectedRedirect, redirectPage);
    }

    [Theory]
    [InlineData("£32,768 a year", "5", null)]
    [InlineData("£32,768 a year", null, "40")]
    [InlineData("£100.10 a day", "5", "40")]
    [InlineData("£20.20 an hour", "5", "40")]
    public void IsValid_When_CheckAnswers_Has_Conflicting_Or_Stale_Optional_Stage_Returns_False_With_Salary_Redirect(
        string salary, string? daysWorked, string? hoursWorked)
    {
        _cookieService.Update(JourneyStage.Salary, salary);
        if (daysWorked is not null)
            _cookieService.Update(JourneyStage.HowManyDaysWorked, daysWorked);
        if (hoursWorked is not null)
            _cookieService.Update(JourneyStage.HowManyHoursWorked, hoursWorked);
        _cookieService.Update(JourneyStage.StatePension, "No");

        bool isValid = _onGetJourneyValidator.IsValid(nameof(JourneyStage.CheckAnswers), out string? redirectPage);

        Assert.False(isValid);
        Assert.Equal(nameof(JourneyStage.Salary), redirectPage);
    }

    [Fact]
    public void IsValid_When_Stage_Invalid_Throws_Exception()
    {
        ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            _onGetJourneyValidator.IsValid(Guid.NewGuid().ToString(), out string? _));

        Assert.Equal("currentPage", exception.ParamName);
    }
}
