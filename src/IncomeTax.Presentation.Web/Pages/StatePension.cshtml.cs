using IncomeTax.Application.Cookies;
using IncomeTax.Application.Journey;
using IncomeTax.Domain.Journey;
using IncomeTax.Presentation.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IncomeTax.Presentation.Web.Pages;

public sealed class StatePension(CookieService cookieService) : PageModel
{
    [BindProperty]
    public string? Pensioner { get; set; }

    public string? PensionerError { get; private set; }

    public IReadOnlyList<ErrorSummaryItem> Errors { get; private set; } = [];

    public void OnGet()
    {
        Pensioner = cookieService.Get(JourneyStage.StatePension) switch
        {
            "Yes" => "true",
            "No" => "false",
            _ => null
        };
    }

    public IActionResult OnPost()
    {
        if (!JourneyInputParser.TryParseStatePension(Pensioner, out bool overStatePensionAge, out string? errorMessage))
        {
            PensionerError = errorMessage;
            ModelState.AddModelError(nameof(Pensioner), errorMessage);
            Errors = [new ErrorSummaryItem("pensioner", errorMessage)];
            return Page();
        }

        cookieService.Update(JourneyStage.StatePension, JourneyDisplayFormatter.FormatStatePension(overStatePensionAge));

        return RedirectToPage(nameof(JourneyStage.CheckAnswers));
    }
}
