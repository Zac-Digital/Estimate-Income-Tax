using System.ComponentModel.DataAnnotations;
using System.Globalization;
using IncomeTax.Application.Common;
using IncomeTax.Application.Session;
using IncomeTax.Domain.Journey;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IncomeTax.Presentation.Web.Pages;

public sealed class Salary(SessionService sessionService) : PageModel
{
    private static readonly CultureInfo UkCulture = CultureInfo.GetCultureInfo("en-GB");

    [BindProperty]
    [Required]
    [Range(typeof(decimal), "0.01", "999999999999.99", ParseLimitsInInvariantCulture = true)]
    [RegularExpression(@"^\d+(\.\d{1,2})?$")]
    public decimal? Amount { get; set; }

    [BindProperty]
    [Required]
    [AllowedValues("a year", "a month", "every 4 weeks", "a week", "a day", "an hour")]
    public string? Period { get; set; }

    public void OnGet()
    {
        (Amount, Period) = SalarySplit.Split(sessionService.Get(JourneyStage.Salary));
    }

    public IActionResult OnPost()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        sessionService.Update(JourneyStage.Salary,
            $"{Amount?.ToString("C", UkCulture).Replace(".00", "")} {Period}");

        switch (Period?.ToUpperInvariant())
        {
            case "A DAY":
                sessionService.Remove(JourneyStage.HowManyHoursWorked);
                return RedirectToPage(nameof(JourneyStage.HowManyDaysWorked));
            case "AN HOUR":
                sessionService.Remove(JourneyStage.HowManyDaysWorked);
                return RedirectToPage(nameof(JourneyStage.HowManyHoursWorked));
            default:
                sessionService.Remove(JourneyStage.HowManyDaysWorked);
                sessionService.Remove(JourneyStage.HowManyHoursWorked);
                return RedirectToPage(nameof(JourneyStage.StatePension));
        }
    }
}