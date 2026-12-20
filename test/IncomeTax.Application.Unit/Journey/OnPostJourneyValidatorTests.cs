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

        CookieBuilder cookieBuilder = new() { Name = ".IncomeTax.Journey" };
        CookieServiceOptions options = new() { IdleTimeout = TimeSpan.FromMinutes(10) };

        _cookieService = new CookieService(
            accessor,
            new EphemeralDataProtectionProvider(),
            TimeProvider.System,
            cookieBuilder,
            Options.Create(options));

        _onPostJourneyValidator = new OnPostJourneyValidator(_cookieService);
    }

    [Theory]
    [InlineData(nameof(JourneyStage.Index))]
    [InlineData(nameof(JourneyStage.StatePension))]
    [InlineData(nameof(JourneyStage.CheckAnswers))]
    public void ShouldNavigateToCheckAnswers_When_Stage_HasNoFollowUp_Returns_False(string stage)
    {
        _cookieService.Update(JourneyStage.Salary, "£32,768 a year");
        _cookieService.Update(JourneyStage.StatePension, "No");

        bool shouldNavigate = _onPostJourneyValidator.ShouldNavigateToCheckAnswers(stage);

        Assert.False(shouldNavigate);
    }

    [Theory]
    [InlineData("£32,768 a year")]
    [InlineData("£2,048 a month")]
    [InlineData("£2,048 every 4 weeks")]
    [InlineData("£512 a week")]
    public void ShouldNavigateToCheckAnswers_When_Stage_Salary_Core_Period_And_Journey_Complete_Returns_True(
        string salary)
    {
        _cookieService.Update(JourneyStage.Salary, salary);
        _cookieService.Update(JourneyStage.StatePension, "No");

        bool shouldNavigate = _onPostJourneyValidator.ShouldNavigateToCheckAnswers(nameof(JourneyStage.Salary));

        Assert.True(shouldNavigate);
    }

    [Theory]
    [InlineData("£100.10 a day", JourneyStage.HowManyDaysWorked, "5")]
    [InlineData("£20.20 an hour", JourneyStage.HowManyHoursWorked, "40")]
    public void ShouldNavigateToCheckAnswers_When_Stage_Salary_Optional_Period_And_Journey_Complete_Returns_True(
        string salary, JourneyStage optionalStage, string optionalValue)
    {
        _cookieService.Update(JourneyStage.Salary, salary);
        _cookieService.Update(optionalStage, optionalValue);
        _cookieService.Update(JourneyStage.StatePension, "No");

        bool shouldNavigate = _onPostJourneyValidator.ShouldNavigateToCheckAnswers(nameof(JourneyStage.Salary));

        Assert.True(shouldNavigate);
    }

    [Theory]
    [InlineData("£32,768 a year", null, null, null)]
    [InlineData("£100.10 a day", "5", null, null)]
    [InlineData("£100.10 a day", null, null, "No")]
    [InlineData("£100.10 a day", null, "40", "No")]
    [InlineData("£20.20 an hour", null, "40", null)]
    [InlineData("£20.20 an hour", null, null, "No")]
    [InlineData("£20.20 an hour", "5", null, "No")]
    [InlineData("£100 invalid", null, null, "No")]
    [InlineData(null, null, null, "No")]
    public void ShouldNavigateToCheckAnswers_When_Stage_Salary_And_Journey_Incomplete_Returns_False(
        string? salary, string? daysWorked, string? hoursWorked, string? statePension)
    {
        if (salary is not null)
            _cookieService.Update(JourneyStage.Salary, salary);
        if (daysWorked is not null)
            _cookieService.Update(JourneyStage.HowManyDaysWorked, daysWorked);
        if (hoursWorked is not null)
            _cookieService.Update(JourneyStage.HowManyHoursWorked, hoursWorked);
        if (statePension is not null)
            _cookieService.Update(JourneyStage.StatePension, statePension);

        bool shouldNavigate = _onPostJourneyValidator.ShouldNavigateToCheckAnswers(nameof(JourneyStage.Salary));

        Assert.False(shouldNavigate);
    }

    [Theory]
    [InlineData(JourneyStage.HowManyDaysWorked, "£100.10 a day", "5")]
    [InlineData(JourneyStage.HowManyHoursWorked, "£20.20 an hour", "40")]
    public void ShouldNavigateToCheckAnswers_When_Stage_Optional_And_Journey_Complete_Returns_True(
        JourneyStage stage, string salary, string optionalValue)
    {
        _cookieService.Update(JourneyStage.Salary, salary);
        _cookieService.Update(stage, optionalValue);
        _cookieService.Update(JourneyStage.StatePension, "No");

        bool shouldNavigate = _onPostJourneyValidator.ShouldNavigateToCheckAnswers(stage.ToString());

        Assert.True(shouldNavigate);
    }

    [Theory]
    [InlineData(JourneyStage.HowManyDaysWorked, "£100.10 a day", "5", null, null)]
    [InlineData(JourneyStage.HowManyDaysWorked, "£100.10 a day", null, null, "No")]
    [InlineData(JourneyStage.HowManyDaysWorked, "£20.20 an hour", null, "40", "No")]
    [InlineData(JourneyStage.HowManyHoursWorked, "£20.20 an hour", null, "40", null)]
    [InlineData(JourneyStage.HowManyHoursWorked, "£20.20 an hour", null, null, "No")]
    [InlineData(JourneyStage.HowManyHoursWorked, "£100.10 a day", "5", null, "No")]
    public void ShouldNavigateToCheckAnswers_When_Stage_Optional_And_Journey_Incomplete_Or_Mismatched_Returns_False(
        JourneyStage stage, string salary, string? daysWorked, string? hoursWorked, string? statePension)
    {
        _cookieService.Update(JourneyStage.Salary, salary);
        if (daysWorked is not null)
            _cookieService.Update(JourneyStage.HowManyDaysWorked, daysWorked);
        if (hoursWorked is not null)
            _cookieService.Update(JourneyStage.HowManyHoursWorked, hoursWorked);
        if (statePension is not null)
            _cookieService.Update(JourneyStage.StatePension, statePension);

        bool shouldNavigate = _onPostJourneyValidator.ShouldNavigateToCheckAnswers(stage.ToString());

        Assert.False(shouldNavigate);
    }

    [Fact]
    public void ShouldNavigateToCheckAnswers_When_Stage_Invalid_Throws_Exception()
    {
        ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            _onPostJourneyValidator.ShouldNavigateToCheckAnswers(Guid.NewGuid().ToString()));

        Assert.Equal("currentPage", exception.ParamName);
    }
}
