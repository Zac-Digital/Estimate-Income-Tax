using IncomeTax.Application.Cookies;
using IncomeTax.Domain.Journey;
using IncomeTax.Presentation.Web.Pages;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IncomeTax.Presentation.Web.Unit.Pages;

public sealed class CheckAnswersTests
{
    [Fact]
    public void OnGet_Populates_Summary_Properties_From_Cookie_And_Returns_Page()
    {
        CookieService cookieService = TestCookieServiceFactory.Create();
        cookieService.Update(JourneyStage.Salary, "£450 a day");
        cookieService.Update(JourneyStage.HowManyDaysWorked, "3.5");
        cookieService.Update(JourneyStage.HowManyHoursWorked, "37.5");
        cookieService.Update(JourneyStage.StatePension, "Yes");

        CheckAnswers page = new(cookieService);

        IActionResult result = page.OnGet();

        Assert.IsType<PageResult>(result);
        Assert.Equal("£450 a day", page.GrossIncome);
        Assert.Equal("3.5", page.DaysWorkedPerWeek);
        Assert.Equal("37.5", page.HoursWorkedPerWeek);
        Assert.Equal("Yes", page.OverStatePensionAge);
    }
}
