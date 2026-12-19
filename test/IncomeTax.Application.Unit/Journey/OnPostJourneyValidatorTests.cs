using IncomeTax.Application.Journey;
using IncomeTax.Application.Session;
using IncomeTax.Domain.Journey;
using Microsoft.AspNetCore.Http;

namespace IncomeTax.Application.Unit.Journey;

public sealed class OnPostJourneyValidatorTests
{
    private readonly MockSession _session = new();
    private readonly OnPostJourneyValidator _onPostJourneyValidator;

    public OnPostJourneyValidatorTests()
    {
        HttpContextAccessor accessor = new()
        {
            HttpContext = new DefaultHttpContext
            {
                Session = _session
            }
        };

        OnGetJourneyValidator onGetJourneyValidator = new(new SessionService(accessor));
        _onPostJourneyValidator = new OnPostJourneyValidator(onGetJourneyValidator);
    }

    [Theory]
    [InlineData(nameof(JourneyStage.Index))]
    [InlineData(nameof(JourneyStage.StatePension))]
    [InlineData(nameof(JourneyStage.CheckAnswers))]
    public void ShouldNavigateToCheckAnswers_When_Stage_HasNoFollowUp_Returns_False(string stage)
    {
        _session.SetString(nameof(JourneyStage.Salary), "£32,768 a year");
        _session.SetString(nameof(JourneyStage.StatePension), "No");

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
        _session.SetString(nameof(JourneyStage.Salary), salary);
        _session.SetString(nameof(JourneyStage.StatePension), "No");

        bool shouldNavigate = _onPostJourneyValidator.ShouldNavigateToCheckAnswers(nameof(JourneyStage.Salary));

        Assert.True(shouldNavigate);
    }

    [Theory]
    [InlineData("£100.10 a day", nameof(JourneyStage.HowManyDaysWorked), "5")]
    [InlineData("£20.20 an hour", nameof(JourneyStage.HowManyHoursWorked), "40")]
    public void ShouldNavigateToCheckAnswers_When_Stage_Salary_Optional_Period_And_Journey_Complete_Returns_True(
        string salary, string optionalStage, string optionalValue)
    {
        _session.SetString(nameof(JourneyStage.Salary), salary);
        _session.SetString(optionalStage, optionalValue);
        _session.SetString(nameof(JourneyStage.StatePension), "No");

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
            _session.SetString(nameof(JourneyStage.Salary), salary);
        if (daysWorked is not null)
            _session.SetString(nameof(JourneyStage.HowManyDaysWorked), daysWorked);
        if (hoursWorked is not null)
            _session.SetString(nameof(JourneyStage.HowManyHoursWorked), hoursWorked);
        if (statePension is not null)
            _session.SetString(nameof(JourneyStage.StatePension), statePension);

        bool shouldNavigate = _onPostJourneyValidator.ShouldNavigateToCheckAnswers(nameof(JourneyStage.Salary));

        Assert.False(shouldNavigate);
    }

    [Theory]
    [InlineData(nameof(JourneyStage.HowManyDaysWorked), "£100.10 a day", "5")]
    [InlineData(nameof(JourneyStage.HowManyHoursWorked), "£20.20 an hour", "40")]
    public void ShouldNavigateToCheckAnswers_When_Stage_Optional_And_Journey_Complete_Returns_True(
        string stage, string salary, string optionalValue)
    {
        _session.SetString(nameof(JourneyStage.Salary), salary);
        _session.SetString(stage, optionalValue);
        _session.SetString(nameof(JourneyStage.StatePension), "No");

        bool shouldNavigate = _onPostJourneyValidator.ShouldNavigateToCheckAnswers(stage);

        Assert.True(shouldNavigate);
    }

    [Theory]
    [InlineData(nameof(JourneyStage.HowManyDaysWorked), "£100.10 a day", "5", null, null)]
    [InlineData(nameof(JourneyStage.HowManyDaysWorked), "£100.10 a day", null, null, "No")]
    [InlineData(nameof(JourneyStage.HowManyDaysWorked), "£20.20 an hour", null, "40", "No")]
    [InlineData(nameof(JourneyStage.HowManyHoursWorked), "£20.20 an hour", null, "40", null)]
    [InlineData(nameof(JourneyStage.HowManyHoursWorked), "£20.20 an hour", null, null, "No")]
    [InlineData(nameof(JourneyStage.HowManyHoursWorked), "£100.10 a day", "5", null, "No")]
    public void ShouldNavigateToCheckAnswers_When_Stage_Optional_And_Journey_Incomplete_Or_Mismatched_Returns_False(
        string stage, string salary, string? daysWorked, string? hoursWorked, string? statePension)
    {
        _session.SetString(nameof(JourneyStage.Salary), salary);
        if (daysWorked is not null)
            _session.SetString(nameof(JourneyStage.HowManyDaysWorked), daysWorked);
        if (hoursWorked is not null)
            _session.SetString(nameof(JourneyStage.HowManyHoursWorked), hoursWorked);
        if (statePension is not null)
            _session.SetString(nameof(JourneyStage.StatePension), statePension);

        bool shouldNavigate = _onPostJourneyValidator.ShouldNavigateToCheckAnswers(stage);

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
