using System.ComponentModel.DataAnnotations;
using IncomeTax.Application.Cookies;
using IncomeTax.Domain.Journey;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IncomeTax.Presentation.Web.Pages;

public sealed class StatePension(CookieService cookieService) : PageModel
{
    [BindProperty]
    [Required]
    public bool? Pensioner { get; set; }

    public void OnGet()
    {
        Pensioner = cookieService.Get(JourneyStage.StatePension) switch
        {
            "Yes" => true,
            "No" => false,
            _ => null
        };
    }

    public IActionResult OnPost()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        cookieService.Update(JourneyStage.StatePension, Pensioner is true ? "Yes" : "No");

        return RedirectToPage(nameof(JourneyStage.CheckAnswers));
    }
}