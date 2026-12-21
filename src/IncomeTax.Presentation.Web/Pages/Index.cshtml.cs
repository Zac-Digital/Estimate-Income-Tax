using IncomeTax.Application.Cookies;
using IncomeTax.Domain.Journey;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IncomeTax.Presentation.Web.Pages;

public sealed class IndexModel(CookieService cookieService) : PageModel
{
    public void OnGet()
    {
        cookieService.ClearReturnToCheckAnswersStage();
    }

    public IActionResult OnPost()
    {
        return RedirectToPage(nameof(JourneyStage.Salary));
    }
}
