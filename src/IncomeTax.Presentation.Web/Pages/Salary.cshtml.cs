using IncomeTax.Application.Common;
using IncomeTax.Application.Cookies;
using IncomeTax.Application.Journey;
using IncomeTax.Domain.Journey;
using IncomeTax.Presentation.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IncomeTax.Presentation.Web.Pages;

public sealed class Salary(
    CookieService cookieService,
    JourneyBackLinkResolver backLinkResolver) : PageModel
{
    [BindProperty]
    public string? Amount { get; set; }

    [BindProperty]
    public string? Period { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? From { get; set; }

    public JourneyStage? BackLinkStage { get; private set; }

    public string? AmountError { get; private set; }

    public string? PeriodError { get; private set; }

    public IReadOnlyList<ErrorSummaryItem> Errors { get; private set; } = [];

    public bool IsReturnToCheckAnswers =>
        string.Equals(From, "check-answers", StringComparison.Ordinal);

    public void OnGet()
    {
        (decimal? amount, string? period) = SalarySplit.Split(cookieService.Get(JourneyStage.Salary));
        if (amount is not null)
        {
            Amount = JourneyDisplayFormatter.FormatSalaryInput(amount.Value);
        }

        Period = period;
        BackLinkStage = backLinkResolver.Resolve(JourneyStage.Salary, IsReturnToCheckAnswers);
    }

    public IActionResult OnPost()
    {
        List<ErrorSummaryItem> errors = [];

        bool amountValid = JourneyInputParser.TryParseSalaryAmount(Amount, out decimal parsedAmount, out string? amountError);
        if (!amountValid)
        {
            AmountError = amountError;
            ModelState.AddModelError(nameof(Amount), amountError!);
            errors.Add(new ErrorSummaryItem("amount", amountError!));
        }

        bool periodValid = JourneyInputParser.TryParseSalaryPeriod(Period, out string? parsedPeriod, out string? periodError);
        if (!periodValid)
        {
            PeriodError = periodError;
            ModelState.AddModelError(nameof(Period), periodError!);
            errors.Add(new ErrorSummaryItem("period", periodError!));
        }

        if (errors.Count > 0)
        {
            Errors = errors;
            BackLinkStage = backLinkResolver.Resolve(JourneyStage.Salary, IsReturnToCheckAnswers);
            return Page();
        }

        cookieService.Update(JourneyStage.Salary, JourneyDisplayFormatter.FormatSalary(parsedAmount, parsedPeriod!));

        switch (parsedPeriod)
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
