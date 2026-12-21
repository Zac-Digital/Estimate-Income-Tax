using System.ComponentModel.DataAnnotations;
using IncomeTax.Application.Cookies;
using IncomeTax.Domain.Journey;
using IncomeTax.Presentation.Web.Pages;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IncomeTax.Presentation.Web.Unit.Pages;

public sealed class StatePensionTests
{
    private static List<ValidationResult> Validate(StatePension page)
    {
        List<ValidationResult> results = [];
        Validator.TryValidateObject(page, new ValidationContext(page), results, validateAllProperties: true);
        return results;
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Validation_When_Pensioner_Is_Set_Passes(bool pensioner)
    {
        StatePension page = new(TestCookieServiceFactory.Create()) { Pensioner = pensioner };

        Assert.Empty(Validate(page));
    }

    [Fact]
    public void Validation_When_Pensioner_Is_Missing_Returns_Required_Error()
    {
        StatePension page = new(TestCookieServiceFactory.Create());

        ValidationResult error = Assert.Single(Validate(page));
        Assert.Equal("Select yes if you are over the State Pension age", error.ErrorMessage);
    }

    [Theory]
    [InlineData("Yes", true)]
    [InlineData("No", false)]
    [InlineData(null, null)]
    [InlineData("Unknown", null)]
    public void OnGet_Populates_Pensioner_From_Cookie(string? stored, bool? expected)
    {
        CookieService cookieService = TestCookieServiceFactory.Create();
        if (stored is not null)
        {
            cookieService.Update(JourneyStage.StatePension, stored);
        }

        StatePension page = new(cookieService);

        page.OnGet();

        Assert.Equal(expected, page.Pensioner);
    }

    [Fact]
    public void OnPost_When_ModelState_Is_Invalid_Returns_Page()
    {
        CookieService cookieService = TestCookieServiceFactory.Create();
        StatePension page = new(cookieService);
        page.ModelState.AddModelError(nameof(StatePension.Pensioner), "Error");

        IActionResult result = page.OnPost();

        Assert.IsType<PageResult>(result);
        Assert.Null(cookieService.Get(JourneyStage.StatePension));
    }

    [Theory]
    [InlineData(true, "Yes")]
    [InlineData(false, "No")]
    public void OnPost_When_Valid_Stores_Answer_And_Redirects_To_CheckAnswers(bool pensioner, string expectedStored)
    {
        CookieService cookieService = TestCookieServiceFactory.Create();
        StatePension page = new(cookieService) { Pensioner = pensioner };

        IActionResult result = page.OnPost();

        RedirectToPageResult redirect = Assert.IsType<RedirectToPageResult>(result);
        Assert.Equal(nameof(JourneyStage.CheckAnswers), redirect.PageName);
        Assert.Equal(expectedStored, cookieService.Get(JourneyStage.StatePension));
    }
}
