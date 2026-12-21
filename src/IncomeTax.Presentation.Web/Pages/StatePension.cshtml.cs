using IncomeTax.Application.Cookies;
using IncomeTax.Application.Journey;
using IncomeTax.Domain.Journey;
using IncomeTax.Presentation.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IncomeTax.Presentation.Web.Pages;

public sealed class StatePension(
    CookieService cookieService,
    JourneyBackLinkResolver backLinkResolver) : PageModel
{
    [BindProperty]
    public string? Pensioner { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? From { get; set; }

    public JourneyStage? BackLinkStage { get; private set; }

    public string? PensionerError { get; private set; }

    public IReadOnlyList<ErrorSummaryItem> Errors { get; private set; } = [];

    public bool IsReturnToCheckAnswers =>
        string.Equals(From, "check-answers", StringComparison.Ordinal);

    public void OnGet()
    {
        Pensioner = cookieService.Get(JourneyStage.StatePension) switch
        {
            "Yes" => "true",
            "No" => "false",
            _ => null
        };

        BackLinkStage = backLinkResolver.Resolve(JourneyStage.StatePension, IsReturnToCheckAnswers);
    }

    public IActionResult OnPost()
    {
        if (!JourneyInputParser.TryParseStatePension(Pensioner, out bool overStatePensionAge, out string? errorMessage))
        {
            PensionerError = errorMessage;
            ModelState.AddModelError(nameof(Pensioner), errorMessage);
            Errors = [new ErrorSummaryItem("pensioner", errorMessage)];
            BackLinkStage = backLinkResolver.Resolve(JourneyStage.StatePension, IsReturnToCheckAnswers);
            return Page();
        }

        cookieService.Update(JourneyStage.StatePension, JourneyDisplayFormatter.FormatStatePension(overStatePensionAge));

        return RedirectToPage(nameof(JourneyStage.CheckAnswers));
    }
}
