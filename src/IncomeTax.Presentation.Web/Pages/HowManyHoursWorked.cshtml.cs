using System.Globalization;
using IncomeTax.Application.Cookies;
using IncomeTax.Application.Journey;
using IncomeTax.Domain.Journey;
using IncomeTax.Presentation.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IncomeTax.Presentation.Web.Pages;

public sealed class HowManyHoursWorked(
    CookieService cookieService,
    JourneyBackLinkResolver backLinkResolver) : PageModel
{
    [BindProperty]
    public string? HoursWorked { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? From { get; set; }

    public JourneyStage? BackLinkStage { get; private set; }

    public string? HoursWorkedError { get; private set; }

    public IReadOnlyList<ErrorSummaryItem> Errors { get; private set; } = [];

    public bool IsReturnToCheckAnswers =>
        string.Equals(From, "check-answers", StringComparison.Ordinal);

    public void OnGet()
    {
        string? hoursWorked = cookieService.Get(JourneyStage.HowManyHoursWorked);
        if (decimal.TryParse(hoursWorked, CultureInfo.InvariantCulture, out decimal parsedHoursWorked))
        {
            HoursWorked = JourneyDisplayFormatter.FormatDecimalMeasure(parsedHoursWorked);
        }

        BackLinkStage = backLinkResolver.Resolve(JourneyStage.HowManyHoursWorked, IsReturnToCheckAnswers);
    }

    public IActionResult OnPost()
    {
        if (!JourneyInputParser.TryParseHoursWorked(HoursWorked, out decimal parsedHoursWorked, out string? errorMessage))
        {
            HoursWorkedError = errorMessage;
            ModelState.AddModelError(nameof(HoursWorked), errorMessage);
            Errors = [new ErrorSummaryItem("hours-worked", errorMessage)];
            BackLinkStage = backLinkResolver.Resolve(JourneyStage.HowManyHoursWorked, IsReturnToCheckAnswers);
            return Page();
        }

        cookieService.Update(JourneyStage.HowManyHoursWorked, JourneyDisplayFormatter.FormatDecimalMeasure(parsedHoursWorked));

        return RedirectToPage(nameof(StatePension));
    }
}
