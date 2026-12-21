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
    [Display(Name = "Hours worked a week")]
    [Required(ErrorMessage = "Enter how many hours a week you usually work")]
    [Range(typeof(decimal), "1", "168", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "Hours worked a week must be between 1 and 168")]
    [RegularExpression(@"^-?\d+(\.\d{1,2})?$",
        ErrorMessage = "Hours worked a week must have 2 decimal places or fewer, like 37.5")]
    public decimal? HoursWorked { get; set; }

    public void OnGet()
    {
        string? hoursWorked = cookieService.Get(JourneyStage.HowManyHoursWorked);
        if (decimal.TryParse(hoursWorked, CultureInfo.InvariantCulture, out decimal parsedHoursWorked))
            HoursWorked = parsedHoursWorked;
    }

    public IActionResult OnPost()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        cookieService.Update(JourneyStage.HowManyHoursWorked,
            HoursWorked!.Value.ToString("0.##", CultureInfo.InvariantCulture));

        return RedirectToPage(nameof(StatePension));
    }
}
