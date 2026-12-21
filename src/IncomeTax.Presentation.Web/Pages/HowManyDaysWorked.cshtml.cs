using System.Globalization;
using IncomeTax.Application.Cookies;
using IncomeTax.Application.Journey;
using IncomeTax.Domain.Journey;
using IncomeTax.Presentation.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IncomeTax.Presentation.Web.Pages;

public sealed class HowManyDaysWorked(
    CookieService cookieService,
    JourneyBackLinkResolver backLinkResolver) : PageModel
{
    [BindProperty]
    public string? DaysWorked { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? From { get; set; }

    public JourneyStage? BackLinkStage { get; private set; }

    public string? DaysWorkedError { get; private set; }

    public IReadOnlyList<ErrorSummaryItem> Errors { get; private set; } = [];

    public bool IsReturnToCheckAnswers =>
        string.Equals(From, "check-answers", StringComparison.Ordinal);

    public void OnGet()
    {
        string? daysWorked = cookieService.Get(JourneyStage.HowManyDaysWorked);
        if (decimal.TryParse(daysWorked, CultureInfo.InvariantCulture, out decimal parsedDaysWorked))
        {
            DaysWorked = JourneyDisplayFormatter.FormatDecimalMeasure(parsedDaysWorked);
        }

        BackLinkStage = backLinkResolver.Resolve(JourneyStage.HowManyDaysWorked, IsReturnToCheckAnswers);
    }

    public IActionResult OnPost()
    {
        if (!JourneyInputParser.TryParseDaysWorked(DaysWorked, out decimal parsedDaysWorked, out string? errorMessage))
        {
            DaysWorkedError = errorMessage;
            ModelState.AddModelError(nameof(DaysWorked), errorMessage);
            Errors = [new ErrorSummaryItem("days-worked", errorMessage)];
            BackLinkStage = backLinkResolver.Resolve(JourneyStage.HowManyDaysWorked, IsReturnToCheckAnswers);
            return Page();
        }

        cookieService.Update(JourneyStage.HowManyDaysWorked, JourneyDisplayFormatter.FormatDecimalMeasure(parsedDaysWorked));

        return RedirectToPage(nameof(StatePension));
    }
}
