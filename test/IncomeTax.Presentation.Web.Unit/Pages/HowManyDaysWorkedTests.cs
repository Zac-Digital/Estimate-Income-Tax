using System.ComponentModel.DataAnnotations;
using IncomeTax.Application.Cookies;
using IncomeTax.Domain.Journey;
using IncomeTax.Presentation.Web.Pages;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IncomeTax.Presentation.Web.Unit.Pages;

public sealed class HowManyDaysWorkedTests
{
    private static List<ValidationResult> Validate(HowManyDaysWorked page)
    {
        List<ValidationResult> results = [];
        Validator.TryValidateObject(page, new ValidationContext(page), results, validateAllProperties: true);
        return results;
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3.5)]
    [InlineData(3.25)]
    [InlineData(7)]
    public void Validation_When_Days_Is_Valid_Passes(decimal days)
    {
        HowManyDaysWorked page = new(TestCookieServiceFactory.Create()) { DaysWorked = days };

        Assert.Empty(Validate(page));
    }

    [Fact]
    public void Validation_When_Days_Is_Missing_Returns_Required_Error()
    {
        HowManyDaysWorked page = new(TestCookieServiceFactory.Create());

        ValidationResult error = Assert.Single(Validate(page));
        Assert.Equal("Enter how many days a week you usually work", error.ErrorMessage);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(0.99)]
    [InlineData(7.01)]
    public void Validation_When_Days_Is_Out_Of_Range_Returns_Range_Error(decimal days)
    {
        HowManyDaysWorked page = new(TestCookieServiceFactory.Create()) { DaysWorked = days };

        ValidationResult error = Assert.Single(Validate(page));
        Assert.Equal("Days worked a week must be between 1 and 7", error.ErrorMessage);
    }

    [Fact]
    public void Validation_When_Days_Has_More_Than_Two_Decimal_Places_Returns_Precision_Error()
    {
        HowManyDaysWorked page = new(TestCookieServiceFactory.Create()) { DaysWorked = 3.555m };

        ValidationResult error = Assert.Single(Validate(page));
        Assert.Equal("Days worked a week must have 2 decimal places or fewer, like 3.5", error.ErrorMessage);
    }

    [Fact]
    public void OnGet_Populates_DaysWorked_When_Cookie_Has_Valid_Decimal()
    {
        CookieService cookieService = TestCookieServiceFactory.Create();
        cookieService.Update(JourneyStage.HowManyDaysWorked, "3.5");
        HowManyDaysWorked page = new(cookieService);

        page.OnGet();

        Assert.Equal(3.5m, page.DaysWorked);
    }

    [Fact]
    public void OnGet_Leaves_DaysWorked_Null_When_Cookie_Is_Empty()
    {
        HowManyDaysWorked page = new(TestCookieServiceFactory.Create());

        page.OnGet();

        Assert.Null(page.DaysWorked);
    }

    [Fact]
    public void OnPost_When_ModelState_Is_Invalid_Returns_Page()
    {
        CookieService cookieService = TestCookieServiceFactory.Create();
        HowManyDaysWorked page = new(cookieService);
        page.ModelState.AddModelError(nameof(HowManyDaysWorked.DaysWorked), "Error");

        IActionResult result = page.OnPost();

        Assert.IsType<PageResult>(result);
        Assert.Null(cookieService.Get(JourneyStage.HowManyDaysWorked));
    }

    [Theory]
    [InlineData("3.50", "3.5")]
    [InlineData("5.00", "5")]
    [InlineData("3.25", "3.25")]
    public void OnPost_When_Valid_Stores_Trimmed_Decimal_And_Redirects_To_StatePension(string rawDays, string expectedStored)
    {
        CookieService cookieService = TestCookieServiceFactory.Create();
        HowManyDaysWorked page = new(cookieService) { DaysWorked = decimal.Parse(rawDays, System.Globalization.CultureInfo.InvariantCulture) };

        IActionResult result = page.OnPost();

        RedirectToPageResult redirect = Assert.IsType<RedirectToPageResult>(result);
        Assert.Equal(nameof(StatePension), redirect.PageName);
        Assert.Equal(expectedStored, cookieService.Get(JourneyStage.HowManyDaysWorked));
    }
}
