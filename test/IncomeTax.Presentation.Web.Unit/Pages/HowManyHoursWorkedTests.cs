using System.ComponentModel.DataAnnotations;
using IncomeTax.Application.Cookies;
using IncomeTax.Domain.Journey;
using IncomeTax.Presentation.Web.Pages;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IncomeTax.Presentation.Web.Unit.Pages;

public sealed class HowManyHoursWorkedTests
{
    private static List<ValidationResult> Validate(HowManyHoursWorked page)
    {
        List<ValidationResult> results = [];
        Validator.TryValidateObject(page, new ValidationContext(page), results, validateAllProperties: true);
        return results;
    }

    [Theory]
    [InlineData(1)]
    [InlineData(37.5)]
    [InlineData(37.25)]
    [InlineData(168)]
    public void Validation_When_Hours_Is_Valid_Passes(decimal hours)
    {
        HowManyHoursWorked page = new(TestCookieServiceFactory.Create()) { HoursWorked = hours };

        Assert.Empty(Validate(page));
    }

    [Fact]
    public void Validation_When_Hours_Is_Missing_Returns_Required_Error()
    {
        HowManyHoursWorked page = new(TestCookieServiceFactory.Create());

        ValidationResult error = Assert.Single(Validate(page));
        Assert.Equal("Enter how many hours a week you usually work", error.ErrorMessage);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(0.99)]
    [InlineData(168.01)]
    public void Validation_When_Hours_Is_Out_Of_Range_Returns_Range_Error(decimal hours)
    {
        HowManyHoursWorked page = new(TestCookieServiceFactory.Create()) { HoursWorked = hours };

        ValidationResult error = Assert.Single(Validate(page));
        Assert.Equal("Hours worked a week must be between 1 and 168", error.ErrorMessage);
    }

    [Fact]
    public void Validation_When_Hours_Has_More_Than_Two_Decimal_Places_Returns_Precision_Error()
    {
        HowManyHoursWorked page = new(TestCookieServiceFactory.Create()) { HoursWorked = 37.555m };

        ValidationResult error = Assert.Single(Validate(page));
        Assert.Equal("Hours worked a week must have 2 decimal places or fewer, like 37.5", error.ErrorMessage);
    }

    [Fact]
    public void OnGet_Populates_HoursWorked_When_Cookie_Has_Valid_Decimal()
    {
        CookieService cookieService = TestCookieServiceFactory.Create();
        cookieService.Update(JourneyStage.HowManyHoursWorked, "37.5");
        HowManyHoursWorked page = new(cookieService);

        page.OnGet();

        Assert.Equal(37.5m, page.HoursWorked);
    }

    [Fact]
    public void OnGet_Leaves_HoursWorked_Null_When_Cookie_Is_Empty()
    {
        HowManyHoursWorked page = new(TestCookieServiceFactory.Create());

        page.OnGet();

        Assert.Null(page.HoursWorked);
    }

    [Fact]
    public void OnPost_When_ModelState_Is_Invalid_Returns_Page()
    {
        CookieService cookieService = TestCookieServiceFactory.Create();
        HowManyHoursWorked page = new(cookieService);
        page.ModelState.AddModelError(nameof(HowManyHoursWorked.HoursWorked), "Error");

        IActionResult result = page.OnPost();

        Assert.IsType<PageResult>(result);
        Assert.Null(cookieService.Get(JourneyStage.HowManyHoursWorked));
    }

    [Theory]
    [InlineData("37.50", "37.5")]
    [InlineData("40.00", "40")]
    [InlineData("37.25", "37.25")]
    public void OnPost_When_Valid_Stores_Trimmed_Decimal_And_Redirects_To_StatePension(string rawHours, string expectedStored)
    {
        CookieService cookieService = TestCookieServiceFactory.Create();
        HowManyHoursWorked page = new(cookieService) { HoursWorked = decimal.Parse(rawHours, System.Globalization.CultureInfo.InvariantCulture) };

        IActionResult result = page.OnPost();

        RedirectToPageResult redirect = Assert.IsType<RedirectToPageResult>(result);
        Assert.Equal(nameof(StatePension), redirect.PageName);
        Assert.Equal(expectedStored, cookieService.Get(JourneyStage.HowManyHoursWorked));
    }
}
