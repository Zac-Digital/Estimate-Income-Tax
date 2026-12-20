using System.ComponentModel.DataAnnotations;
using System.Globalization;
using IncomeTax.Application.Common;
using IncomeTax.Application.Cookies;
using IncomeTax.Domain.Journey;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IncomeTax.Presentation.Web.Pages;

public sealed class Salary(CookieService cookieService) : PageModel
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-GB");

    [BindProperty]
    [Required]
    [Range(typeof(decimal), "0.01", "9999999.99", ParseLimitsInInvariantCulture = true)]
    [RegularExpression(@"^\d+(\.\d{1,2})?$")]
    public decimal? Amount { get; set; }

    [BindProperty]
    [Required]
    [AllowedValues(SalaryPeriod.Year, SalaryPeriod.Month, SalaryPeriod.EveryFourWeeks, SalaryPeriod.Week, SalaryPeriod.Day, SalaryPeriod.Hour)]
    public string? Period { get; set; }

    public void OnGet()
    {
        (Amount, Period) = SalarySplit.Split(cookieService.Get(JourneyStage.Salary));
    }

    public IActionResult OnPost()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        cookieService.Update(JourneyStage.Salary,
            $"{Amount?.ToString("C", Culture).Replace(".00", "")} {Period}");

        switch (Period)
        {
            case SalaryPeriod.Day:
                cookieService.Remove(JourneyStage.HowManyHoursWorked);
                return RedirectToPage(nameof(JourneyStage.HowManyDaysWorked));
            case SalaryPeriod.Hour:
                cookieService.Remove(JourneyStage.HowManyDaysWorked);
                return RedirectToPage(nameof(JourneyStage.HowManyHoursWorked));
            default:
                cookieService.Remove(JourneyStage.HowManyDaysWorked);
                cookieService.Remove(JourneyStage.HowManyHoursWorked);
                return RedirectToPage(nameof(JourneyStage.StatePension));
        }
    }
}