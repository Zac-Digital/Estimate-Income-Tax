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
    [Display(Name = "Days worked a week")]
    [Required(ErrorMessage = "Enter how many days a week you usually work")]
    [Range(typeof(decimal), "1", "7", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "Days worked a week must be between 1 and 7")]
    [RegularExpression(@"^-?\d+(\.\d{1,2})?$",
        ErrorMessage = "Days worked a week must have 2 decimal places or fewer, like 3.5")]
    public decimal? DaysWorked { get; set; }

    public void OnGet()
    {
        string? daysWorked = cookieService.Get(JourneyStage.HowManyDaysWorked);
        if (decimal.TryParse(daysWorked, CultureInfo.InvariantCulture, out decimal parsedDaysWorked))
            DaysWorked = parsedDaysWorked;
    }

    public IActionResult OnPost()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        cookieService.Update(JourneyStage.HowManyDaysWorked,
            DaysWorked!.Value.ToString("0.##", CultureInfo.InvariantCulture));

        return RedirectToPage(nameof(StatePension));
    }
}
