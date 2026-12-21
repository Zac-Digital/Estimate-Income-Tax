using IncomeTax.Application.Cookies;
using IncomeTax.Application.Journey;
using IncomeTax.Domain.Journey;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IncomeTax.Presentation.Web.Pages;

public sealed class CheckAnswers(
    CookieService cookieService,
    JourneyBackLinkResolver backLinkResolver) : PageModel
{
    public string? GrossIncome { get; set; }
    public string? DaysWorkedPerWeek { get; set; }
    public string? HoursWorkedPerWeek { get; set; }
    public string? OverStatePensionAge { get; set; }
    public JourneyStage? BackLinkStage { get; private set; }

    public const string TaxCode = "1257L";
    public string? ScottishIncomeTax { get; set; }
    public string? PensionContributions { get; set; }
    public string? StudentLoan { get; set; }
    public string? PostgraduateLoan { get; set; }

    public IActionResult OnGet()
    {
        GrossIncome = cookieService.Get(JourneyStage.Salary);
        OverStatePensionAge = cookieService.Get(JourneyStage.StatePension);
        DaysWorkedPerWeek = cookieService.Get(JourneyStage.HowManyDaysWorked);
        HoursWorkedPerWeek = cookieService.Get(JourneyStage.HowManyHoursWorked);
        BackLinkStage = backLinkResolver.ResolveForGet(JourneyStage.CheckAnswers);

        return Page();
    }
}
