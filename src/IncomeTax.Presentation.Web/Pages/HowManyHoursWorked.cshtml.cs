using System.ComponentModel.DataAnnotations;
using System.Globalization;
using IncomeTax.Application.Cookies;
using IncomeTax.Domain.Journey;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IncomeTax.Presentation.Web.Pages;

public sealed class HowManyHoursWorked(CookieService cookieService) : PageModel
{
    [BindProperty]
    [Required]
    [Range(1, 168)]
    public int? HoursWorked { get; set; }

    public void OnGet()
    {
        string? hoursWorked = cookieService.Get(JourneyStage.HowManyHoursWorked);
        if (int.TryParse(hoursWorked, CultureInfo.InvariantCulture, out int parsedHoursWorked))
            HoursWorked = parsedHoursWorked;
    }
    
    public IActionResult OnPost()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }
        
        cookieService.Update(JourneyStage.HowManyHoursWorked, $"{HoursWorked}");

        return RedirectToPage(nameof(StatePension));
    }
}