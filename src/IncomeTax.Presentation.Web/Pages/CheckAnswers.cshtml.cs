using System.Globalization;
using IncomeTax.Application.Cookies;
using IncomeTax.Domain.Journey;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IncomeTax.Presentation.Web.Pages;

public sealed class CheckAnswers(CookieService cookieService) : PageModel
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-GB");
    private static readonly Dictionary<SalaryPeriod, string> PeriodLabels = new()
    {
        [SalaryPeriod.Year] = "a year",
        [SalaryPeriod.Month] = "a month",
        [SalaryPeriod.EveryFourWeeks] = "every 4 weeks",
        [SalaryPeriod.Week] = "a week",
        [SalaryPeriod.Day] = "a day",
        [SalaryPeriod.Hour] = "an hour"
    };

    public string? GrossIncome { get; private set; }
    public string? DaysWorkedPerWeek { get; private set; }
    public string? HoursWorkedPerWeek { get; private set; }
    public string? OverStatePensionAge { get; private set; }

    public const string TaxCode = TaxDefaults.DefaultTaxCode;
    public string? ScottishIncomeTax { get; set; }
    public string? PensionContributions { get; set; }
    public string? StudentLoan { get; set; }
    public string? PostgraduateLoan { get; set; }

    public IActionResult OnGet()
    {
        JourneyState state = cookieService.GetState();

        GrossIncome = FormatGrossIncome(state.SalaryAmount, state.SalaryPeriod);
        DaysWorkedPerWeek = state.DaysWorked?.ToString("0.##", CultureInfo.InvariantCulture);
        HoursWorkedPerWeek = state.HoursWorked?.ToString("0.##", CultureInfo.InvariantCulture);
        OverStatePensionAge = state.OverStatePensionAge switch
        {
            true => "Yes",
            false => "No",
            null => null
        };

        return Page();
    }

    private static string? FormatGrossIncome(decimal? amount, SalaryPeriod? period)
    {
        if (amount is null || period is null)
        {
            return null;
        }

        string formattedAmount = amount.Value.ToString("C", Culture).Replace(".00", string.Empty, StringComparison.Ordinal);
        return $"{formattedAmount} {PeriodLabels[period.Value]}";
    }
}
