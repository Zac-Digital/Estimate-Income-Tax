using System.ComponentModel.DataAnnotations;
using System.Globalization;
using IncomeTax.Application.Cookies;
using IncomeTax.Domain.Journey;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IncomeTax.Presentation.Web.Pages;

public sealed class HowManyDaysWorked(CookieService cookieService) : PageModel
{
    [BindProperty]
    [Required]
    [Range(1, 7)]
    public int? DaysWorked { get; set; }

    public void OnGet()
    {
        string? daysWorked = cookieService.Get(JourneyStage.HowManyDaysWorked);
        if (int.TryParse(daysWorked, CultureInfo.InvariantCulture, out int parsedDaysWorked))
            DaysWorked = parsedDaysWorked;
    }

    public IActionResult OnPost()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }
        
        cookieService.Update(JourneyStage.HowManyDaysWorked, $"{DaysWorked}");

        return RedirectToPage(nameof(StatePension));
    }
}