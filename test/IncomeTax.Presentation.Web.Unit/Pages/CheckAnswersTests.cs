using System.Globalization;
using IncomeTax.Application.Cookies;
using IncomeTax.Domain.Journey;
using IncomeTax.Presentation.Web.Pages;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IncomeTax.Presentation.Web.Unit.Pages;

public sealed class CheckAnswersTests
{
    [Theory]
    [InlineData("50000.00", SalaryPeriod.Year, "£50,000 a year")]
    [InlineData("2048.50", SalaryPeriod.Month, "£2,048.50 a month")]
    [InlineData("2048", SalaryPeriod.EveryFourWeeks, "£2,048 every 4 weeks")]
    [InlineData("512", SalaryPeriod.Week, "£512 a week")]
    [InlineData("450.00", SalaryPeriod.Day, "£450 a day")]
    [InlineData("18.50", SalaryPeriod.Hour, "£18.50 an hour")]
    public void OnGet_Formats_GrossIncome_And_Summary_Properties_From_Typed_State(
        string rawAmount,
        SalaryPeriod period,
        string expectedGrossIncome)
    {
        CookieService cookieService = TestCookieServiceFactory.Create();
        cookieService.SaveState(new JourneyState(
            SalaryAmount: decimal.Parse(rawAmount, CultureInfo.InvariantCulture),
            SalaryPeriod: period,
            DaysWorked: decimal.Parse("3.50", CultureInfo.InvariantCulture),
            HoursWorked: decimal.Parse("37.50", CultureInfo.InvariantCulture),
            OverStatePensionAge: true));

        CheckAnswers page = new(cookieService);

        IActionResult result = page.OnGet();

        Assert.IsType<PageResult>(result);
        Assert.Equal(expectedGrossIncome, page.GrossIncome);
        Assert.Equal("3.5", page.DaysWorkedPerWeek);
        Assert.Equal("37.5", page.HoursWorkedPerWeek);
        Assert.Equal("Yes", page.OverStatePensionAge);
        Assert.Equal(TaxDefaults.DefaultTaxCode, CheckAnswers.TaxCode);
    }

    [Fact]
    public void OnGet_Formats_False_StatePension_As_No_And_Handles_Empty_State()
    {
        CookieService cookieService = TestCookieServiceFactory.Create();
        CheckAnswers emptyPage = new(cookieService);

        Assert.IsType<PageResult>(emptyPage.OnGet());
        Assert.Null(emptyPage.GrossIncome);
        Assert.Null(emptyPage.DaysWorkedPerWeek);
        Assert.Null(emptyPage.HoursWorkedPerWeek);
        Assert.Null(emptyPage.OverStatePensionAge);

        cookieService.SaveState(new JourneyState(SalaryAmount: 100m, SalaryPeriod: null, OverStatePensionAge: false));
        CheckAnswers partialPage = new(cookieService);

        Assert.IsType<PageResult>(partialPage.OnGet());
        Assert.Null(partialPage.GrossIncome);
        Assert.Equal("No", partialPage.OverStatePensionAge);
    }
}
