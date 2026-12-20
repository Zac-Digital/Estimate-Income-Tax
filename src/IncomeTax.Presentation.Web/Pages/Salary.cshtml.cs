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
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-GB");

    [BindProperty]
    [Required]
    [Range(typeof(decimal), "0.01", "9999999.99", ParseLimitsInInvariantCulture = true)]
    [RegularExpression(@"^\d+(\.\d{1,2})?$")]
    public decimal? Amount { get; set; }

    [BindProperty]
    [Required]
    [AllowedValues(
        SalaryPeriod.Year,
        SalaryPeriod.Month,
        SalaryPeriod.EveryFourWeeks,
        SalaryPeriod.Week,
        SalaryPeriod.Day,
        SalaryPeriod.Hour)]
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
            $"{Amount?.ToString("C", Culture).Replace(".00", "")} {Period}");

        if (string.Equals(Period, SalaryPeriod.Day, StringComparison.OrdinalIgnoreCase))
        {
            sessionService.Remove(JourneyStage.HowManyHoursWorked);
            return RedirectToPage(nameof(JourneyStage.HowManyDaysWorked));
        }

        if (string.Equals(Period, SalaryPeriod.Hour, StringComparison.OrdinalIgnoreCase))
        {
            sessionService.Remove(JourneyStage.HowManyDaysWorked);
            return RedirectToPage(nameof(JourneyStage.HowManyHoursWorked));
        }

        sessionService.Remove(JourneyStage.HowManyDaysWorked);
        sessionService.Remove(JourneyStage.HowManyHoursWorked);
        return RedirectToPage(nameof(JourneyStage.StatePension));
    }
}