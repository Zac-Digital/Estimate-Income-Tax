using System.ComponentModel.DataAnnotations;
using IncomeTax.Application.Cookies;
using IncomeTax.Domain.Journey;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IncomeTax.Presentation.Web.Pages;

public sealed class Salary(CookieService cookieService) : PageModel
{
    [BindProperty]
    [Display(Name = "Gross amount")]
    [Required(ErrorMessage = "Enter your gross income")]
    [Range(typeof(decimal), "0.01", "9999999.99", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "Gross amount must be between £0.01 and £9,999,999.99")]
    [RegularExpression(@"^-?\d+(\.\d{1,2})?$",
        ErrorMessage = "Gross amount must have 2 decimal places or fewer, like 18.50")]
    public decimal? Amount { get; set; }

    [BindProperty]
    [Required(ErrorMessage = "Select how often you are paid this amount")]
    [EnumDataType(typeof(SalaryPeriod), ErrorMessage = "Select how often you are paid this amount")]
    public SalaryPeriod? Period { get; set; }

    public void OnGet()
    {
        JourneyState state = cookieService.GetState();
        Amount = state.SalaryAmount;
        Period = state.SalaryPeriod;
    }

    public IActionResult OnPost()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        decimal normalisedAmount = Amount!.Value % 1 == 0 ? decimal.Truncate(Amount.Value) : Amount.Value;
        SalaryPeriod period = Period!.Value;
        cookieService.UpdateState(state => state.WithSalary(normalisedAmount, period));

        return period switch
        {
            SalaryPeriod.Day => RedirectToPage(nameof(JourneyStage.HowManyDaysWorked)),
            SalaryPeriod.Hour => RedirectToPage(nameof(JourneyStage.HowManyHoursWorked)),
            _ => RedirectToPage(nameof(JourneyStage.StatePension))
        };
    }
}
