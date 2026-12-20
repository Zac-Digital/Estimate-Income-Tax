using IncomeTax.Application.Journey;
using IncomeTax.Application.Session;
using IncomeTax.Domain.Journey;
using Microsoft.AspNetCore.Http;

namespace IncomeTax.Application.Unit.Journey;

public sealed class OnGetJourneyValidatorTests
{
    private readonly MockSession _session = new();
    private readonly OnGetJourneyValidator _onGetJourneyValidator;

    public OnGetJourneyValidatorTests()
    {
        HttpContextAccessor accessor = new()
        {
            HttpContext = new DefaultHttpContext
            {
                Session = _session
            }
        };

        _onGetJourneyValidator = new OnGetJourneyValidator(new SessionService(accessor));
    }

    [Theory]
    [InlineData(nameof(JourneyStage.Index))]
    [InlineData(nameof(JourneyStage.Salary))]
    public void Validate_When_Stage_Has_No_Prerequisites_Returns_Valid(string stage)
    {
        JourneyValidationResult result = _onGetJourneyValidator.Validate(stage);

        Assert.IsType<JourneyValid>(result.Value);
    }

    [Theory]
    [InlineData("£100.10 a day")]
    [InlineData("£100.10 A DAY")]
    public void Validate_When_Stage_HowManyDaysWorked_IsValid_Returns_Valid(string salary)
    {
        _session.SetString(nameof(JourneyStage.Salary), salary);

        JourneyValidationResult result = _onGetJourneyValidator.Validate(nameof(JourneyStage.HowManyDaysWorked));

        Assert.IsType<JourneyValid>(result.Value);
    }

    [Theory]
    [InlineData("£32,768 a year")]
    [InlineData("£2,048 a month")]
    [InlineData("£2,048 every 4 weeks")]
    [InlineData("£512 a week")]
    [InlineData("£20.20 an hour")]
    [InlineData("£512 invalid")]
    [InlineData(null)]
    public void Validate_When_Stage_HowManyDaysWorked_IsNotValid_Returns_Salary_Redirect(string? salary)
    {
        if (salary is not null)
            _session.SetString(nameof(JourneyStage.Salary), salary);

        JourneyValidationResult result = _onGetJourneyValidator.Validate(nameof(JourneyStage.HowManyDaysWorked));

        JourneyRedirect redirect = Assert.IsType<JourneyRedirect>(result.Value);
        Assert.Equal(nameof(JourneyStage.Salary), redirect.Page);
    }

    [Theory]
    [InlineData("£20.20 an hour")]
    [InlineData("£20.20 AN HOUR")]
    public void Validate_When_Stage_HowManyHoursWorked_IsValid_Returns_Valid(string salary)
    {
        _session.SetString(nameof(JourneyStage.Salary), salary);

        JourneyValidationResult result = _onGetJourneyValidator.Validate(nameof(JourneyStage.HowManyHoursWorked));

        Assert.IsType<JourneyValid>(result.Value);
    }

    [Theory]
    [InlineData("£32,768 a year")]
    [InlineData("£2,048 a month")]
    [InlineData("£2,048 every 4 weeks")]
    [InlineData("£512 a week")]
    [InlineData("£100.10 a day")]
    [InlineData("£512 invalid")]
    [InlineData(null)]
    public void Validate_When_Stage_HowManyHoursWorked_IsNotValid_Returns_Salary_Redirect(string? salary)
    {
        if (salary is not null)
            _session.SetString(nameof(JourneyStage.Salary), salary);

        JourneyValidationResult result = _onGetJourneyValidator.Validate(nameof(JourneyStage.HowManyHoursWorked));

        JourneyRedirect redirect = Assert.IsType<JourneyRedirect>(result.Value);
        Assert.Equal(nameof(JourneyStage.Salary), redirect.Page);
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
    public void Validate_When_Core_Stage_StatePension_IsValid_Returns_Valid(string salary)
    {
        _session.SetString(nameof(JourneyStage.Salary), salary);

        JourneyValidationResult result = _onGetJourneyValidator.Validate(nameof(JourneyStage.StatePension));

        Assert.IsType<JourneyValid>(result.Value);
    }

    [Theory]
    [InlineData("£100.10 a day", nameof(JourneyStage.HowManyDaysWorked), "5")]
    [InlineData("£100.10 A DAY", nameof(JourneyStage.HowManyDaysWorked), "5")]
    [InlineData("£20.20 an hour", nameof(JourneyStage.HowManyHoursWorked), "40")]
    [InlineData("£20.20 AN HOUR", nameof(JourneyStage.HowManyHoursWorked), "40")]
    public void Validate_When_Optional_Stage_StatePension_IsValid_Returns_Valid(
        string salary, string optionalStage, string optionalValue)
    {
        _session.SetString(nameof(JourneyStage.Salary), salary);
        _session.SetString(optionalStage, optionalValue);

        JourneyValidationResult result = _onGetJourneyValidator.Validate(nameof(JourneyStage.StatePension));

        Assert.IsType<JourneyValid>(result.Value);
    }

    [Theory]
    [InlineData("£100.10 a day", null, nameof(JourneyStage.HowManyDaysWorked))]
    [InlineData("£100.10 a day", "   ", nameof(JourneyStage.HowManyDaysWorked))]
    [InlineData("£20.20 an hour", null, nameof(JourneyStage.HowManyHoursWorked))]
    [InlineData("£20.20 an hour", "   ", nameof(JourneyStage.HowManyHoursWorked))]
    [InlineData("£100 invalid", null, nameof(JourneyStage.Salary))]
    [InlineData(null, null, nameof(JourneyStage.Salary))]
    public void Validate_When_Stage_StatePension_IsNotValid_Returns_Redirect(
        string? salary, string? optionalValue, string expectedRedirect)
    {
        if (salary is not null)
            _session.SetString(nameof(JourneyStage.Salary), salary);

        if (optionalValue is not null)
            _session.SetString(expectedRedirect, optionalValue);

        JourneyValidationResult result = _onGetJourneyValidator.Validate(nameof(JourneyStage.StatePension));

        JourneyRedirect redirect = Assert.IsType<JourneyRedirect>(result.Value);
        Assert.Equal(expectedRedirect, redirect.Page);
    }

    [Theory]
    [InlineData("£32,768 a year", nameof(JourneyStage.HowManyDaysWorked), "5")]
    [InlineData("£32,768 a year", nameof(JourneyStage.HowManyHoursWorked), "40")]
    [InlineData("£100.10 a day", nameof(JourneyStage.HowManyHoursWorked), "40")]
    [InlineData("£20.20 an hour", nameof(JourneyStage.HowManyDaysWorked), "5")]
    public void Validate_When_StatePension_Has_Stale_Optional_Stage_Returns_Salary_Redirect(
        string salary, string staleStage, string staleValue)
    {
        _session.SetString(nameof(JourneyStage.Salary), salary);
        _session.SetString(staleStage, staleValue);

        JourneyValidationResult result = _onGetJourneyValidator.Validate(nameof(JourneyStage.StatePension));

        JourneyRedirect redirect = Assert.IsType<JourneyRedirect>(result.Value);
        Assert.Equal(nameof(JourneyStage.Salary), redirect.Page);
    }

    [Theory]
    [InlineData("£32,768 a year")]
    [InlineData("£2,048 a month")]
    [InlineData("£2,048 every 4 weeks")]
    [InlineData("£512 a week")]
    public void Validate_When_Core_Stage_CheckAnswers_IsValid_Returns_Valid(string salary)
    {
        _session.SetString(nameof(JourneyStage.Salary), salary);
        _session.SetString(nameof(JourneyStage.StatePension), "No");

        JourneyValidationResult result = _onGetJourneyValidator.Validate(nameof(JourneyStage.CheckAnswers));

        Assert.IsType<JourneyValid>(result.Value);
    }

    [Theory]
    [InlineData("£100.10 a day", nameof(JourneyStage.HowManyDaysWorked))]
    [InlineData("£20.20 an hour", nameof(JourneyStage.HowManyHoursWorked))]
    public void Validate_When_Optional_Stage_CheckAnswers_IsValid_Returns_Valid(
        string salary, string optionalStage)
    {
        _session.SetString(nameof(JourneyStage.Salary), salary);
        _session.SetString(optionalStage, "4");
        _session.SetString(nameof(JourneyStage.StatePension), "No");

        JourneyValidationResult result = _onGetJourneyValidator.Validate(nameof(JourneyStage.CheckAnswers));

        Assert.IsType<JourneyValid>(result.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void Validate_When_StatePension_Is_Missing_On_CheckAnswers_Returns_StatePension_Redirect(
        string? statePension)
    {
        _session.SetString(nameof(JourneyStage.Salary), "£32,768 a year");
        if (statePension is not null)
            _session.SetString(nameof(JourneyStage.StatePension), statePension);

        JourneyValidationResult result = _onGetJourneyValidator.Validate(nameof(JourneyStage.CheckAnswers));

        JourneyRedirect redirect = Assert.IsType<JourneyRedirect>(result.Value);
        Assert.Equal(nameof(JourneyStage.StatePension), redirect.Page);
    }

    [Theory]
    [InlineData(null, "No", nameof(JourneyStage.Salary))]
    [InlineData(null, null, nameof(JourneyStage.Salary))]
    [InlineData("£100.10 a day", "No", nameof(JourneyStage.HowManyDaysWorked))]
    [InlineData("£100.10 a day", null, nameof(JourneyStage.HowManyDaysWorked))]
    [InlineData("£20.20 an hour", "No", nameof(JourneyStage.HowManyHoursWorked))]
    [InlineData("£20.20 an hour", null, nameof(JourneyStage.HowManyHoursWorked))]
    public void Validate_When_Prerequisites_Are_Missing_On_CheckAnswers_Returns_Earliest_Redirect(
        string? salary, string? statePension, string expectedRedirect)
    {
        if (salary is not null)
            _session.SetString(nameof(JourneyStage.Salary), salary);
        if (statePension is not null)
            _session.SetString(nameof(JourneyStage.StatePension), statePension);

        JourneyValidationResult result = _onGetJourneyValidator.Validate(nameof(JourneyStage.CheckAnswers));

        JourneyRedirect redirect = Assert.IsType<JourneyRedirect>(result.Value);
        Assert.Equal(expectedRedirect, redirect.Page);
    }

    [Theory]
    [InlineData("£32,768 a year", "5", null)]
    [InlineData("£32,768 a year", null, "40")]
    [InlineData("£100.10 a day", "5", "40")]
    [InlineData("£20.20 an hour", "5", "40")]
    public void Validate_When_CheckAnswers_Has_Conflicting_Or_Stale_Optional_Stage_Returns_Salary_Redirect(
        string salary, string? daysWorked, string? hoursWorked)
    {
        _session.SetString(nameof(JourneyStage.Salary), salary);
        if (daysWorked is not null)
            _session.SetString(nameof(JourneyStage.HowManyDaysWorked), daysWorked);
        if (hoursWorked is not null)
            _session.SetString(nameof(JourneyStage.HowManyHoursWorked), hoursWorked);
        _session.SetString(nameof(JourneyStage.StatePension), "No");

        JourneyValidationResult result = _onGetJourneyValidator.Validate(nameof(JourneyStage.CheckAnswers));

        JourneyRedirect redirect = Assert.IsType<JourneyRedirect>(result.Value);
        Assert.Equal(nameof(JourneyStage.Salary), redirect.Page);
    }

    [Fact]
    public void Validate_When_Stage_Invalid_Throws_Exception()
    {
        ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            _onGetJourneyValidator.Validate(Guid.NewGuid().ToString()));

        Assert.Equal("currentPage", exception.ParamName);
    }
}
