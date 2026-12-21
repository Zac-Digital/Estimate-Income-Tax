using System.ComponentModel.DataAnnotations;
using IncomeTax.Application.Cookies;
using IncomeTax.Domain.Journey;
using IncomeTax.Presentation.Web.Pages;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IncomeTax.Presentation.Web.Unit.Pages;

public sealed class SalaryTests
{
    private static List<ValidationResult> Validate(Salary page)
    {
        List<ValidationResult> results = [];
        Validator.TryValidateObject(page, new ValidationContext(page), results, validateAllProperties: true);
        return results;
    }

    [Theory]
    [InlineData(0.01, SalaryPeriod.Year)]
    [InlineData(18.50, SalaryPeriod.Hour)]
    [InlineData(450, SalaryPeriod.Day)]
    [InlineData(9999999.99, SalaryPeriod.Month)]
    [InlineData(2000, SalaryPeriod.EveryFourWeeks)]
    [InlineData(500, SalaryPeriod.Week)]
    public void Validation_When_Input_Is_Valid_Passes(decimal amount, string period)
    {
        Salary page = new(TestCookieServiceFactory.Create())
        {
            Amount = amount,
            Period = period
        };

        Assert.Empty(Validate(page));
    }

    [Fact]
    public void Validation_When_Fields_Are_Missing_Returns_Required_Errors()
    {
        Salary page = new(TestCookieServiceFactory.Create());

        List<ValidationResult> results = Validate(page);

        Assert.Contains(results, r => r.ErrorMessage == "Enter your gross income");
        Assert.Contains(results, r => r.ErrorMessage == "Select how often you are paid this amount");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(10000000)]
    public void Validation_When_Amount_Is_Out_Of_Range_Returns_Range_Error(decimal amount)
    {
        Salary page = new(TestCookieServiceFactory.Create())
        {
            Amount = amount,
            Period = SalaryPeriod.Year
        };

        List<ValidationResult> results = Validate(page);

        ValidationResult error = Assert.Single(results);
        Assert.Equal("Gross amount must be between £0.01 and £9,999,999.99", error.ErrorMessage);
    }

    [Fact]
    public void Validation_When_Amount_Has_More_Than_Two_Decimal_Places_Returns_Precision_Error()
    {
        Salary page = new(TestCookieServiceFactory.Create())
        {
            Amount = 100.005m,
            Period = SalaryPeriod.Year
        };

        List<ValidationResult> results = Validate(page);

        ValidationResult error = Assert.Single(results);
        Assert.Equal("Gross amount must have 2 decimal places or fewer, like 18.50", error.ErrorMessage);
    }

    [Fact]
    public void Validation_When_Period_Is_Not_Allowed_Returns_Period_Error()
    {
        Salary page = new(TestCookieServiceFactory.Create())
        {
            Amount = 35000m,
            Period = "invalid"
        };

        List<ValidationResult> results = Validate(page);

        ValidationResult error = Assert.Single(results);
        Assert.Equal("Select how often you are paid this amount", error.ErrorMessage);
    }

    [Fact]
    public void OnGet_Populates_Amount_And_Period_From_Cookie()
    {
        CookieService cookieService = TestCookieServiceFactory.Create();
        cookieService.Update(JourneyStage.Salary, "£450.50 a day");
        Salary page = new(cookieService);

        page.OnGet();

        Assert.Equal(450.50m, page.Amount);
        Assert.Equal(SalaryPeriod.Day, page.Period);
    }

    [Fact]
    public void OnPost_When_ModelState_Is_Invalid_Returns_Page_Without_Updating_Cookie()
    {
        CookieService cookieService = TestCookieServiceFactory.Create();
        Salary page = new(cookieService);
        page.ModelState.AddModelError(nameof(Salary.Amount), "Enter your gross income");

        IActionResult result = page.OnPost();

        Assert.IsType<PageResult>(result);
        Assert.Null(cookieService.Get(JourneyStage.Salary));
    }

    [Fact]
    public void OnPost_When_Daily_Saves_Formatted_Salary_Removes_Hours_And_Redirects_To_Days()
    {
        CookieService cookieService = TestCookieServiceFactory.Create();
        cookieService.Update(JourneyStage.HowManyHoursWorked, "40");
        Salary page = new(cookieService)
        {
            Amount = 450.00m,
            Period = SalaryPeriod.Day
        };

        IActionResult result = page.OnPost();

        RedirectToPageResult redirect = Assert.IsType<RedirectToPageResult>(result);
        Assert.Equal(nameof(JourneyStage.HowManyDaysWorked), redirect.PageName);
        Assert.Equal("£450 a day", cookieService.Get(JourneyStage.Salary));
        Assert.Null(cookieService.Get(JourneyStage.HowManyHoursWorked));
    }

    [Fact]
    public void OnPost_When_Hourly_Saves_Formatted_Salary_Removes_Days_And_Redirects_To_Hours()
    {
        CookieService cookieService = TestCookieServiceFactory.Create();
        cookieService.Update(JourneyStage.HowManyDaysWorked, "5");
        Salary page = new(cookieService)
        {
            Amount = 18.50m,
            Period = SalaryPeriod.Hour
        };

        IActionResult result = page.OnPost();

        RedirectToPageResult redirect = Assert.IsType<RedirectToPageResult>(result);
        Assert.Equal(nameof(JourneyStage.HowManyHoursWorked), redirect.PageName);
        Assert.Equal("£18.50 an hour", cookieService.Get(JourneyStage.Salary));
        Assert.Null(cookieService.Get(JourneyStage.HowManyDaysWorked));
    }

    [Fact]
    public void OnPost_When_Core_Period_Saves_Salary_Removes_Optional_Stages_And_Redirects_To_StatePension()
    {
        CookieService cookieService = TestCookieServiceFactory.Create();
        cookieService.Update(JourneyStage.HowManyDaysWorked, "5");
        cookieService.Update(JourneyStage.HowManyHoursWorked, "40");
        Salary page = new(cookieService)
        {
            Amount = 32768.64m,
            Period = SalaryPeriod.Year
        };

        IActionResult result = page.OnPost();

        RedirectToPageResult redirect = Assert.IsType<RedirectToPageResult>(result);
        Assert.Equal(nameof(JourneyStage.StatePension), redirect.PageName);
        Assert.Equal("£32,768.64 a year", cookieService.Get(JourneyStage.Salary));
        Assert.Null(cookieService.Get(JourneyStage.HowManyDaysWorked));
        Assert.Null(cookieService.Get(JourneyStage.HowManyHoursWorked));
    }
}
