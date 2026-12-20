using IncomeTax.Application.Cookies;
using IncomeTax.Domain.Journey;

namespace IncomeTax.Application.Journey;

public sealed class OnPostJourneyValidator(CookieService cookieService)
{
    public bool ShouldNavigateToCheckAnswers(string currentPage)
    {
        return currentPage switch
        {
            nameof(JourneyStage.Index) or nameof(JourneyStage.StatePension) or nameof(JourneyStage.CheckAnswers) => false,
            nameof(JourneyStage.Salary) => JourneyStateRules.TryValidateComplete(cookieService, out string? _),
            nameof(JourneyStage.HowManyDaysWorked) =>
                JourneyStateRules.HasPeriod(cookieService, SalaryPeriod.Day) &&
                JourneyStateRules.TryValidateComplete(cookieService, out string? _),
            nameof(JourneyStage.HowManyHoursWorked) =>
                JourneyStateRules.HasPeriod(cookieService, SalaryPeriod.Hour) &&
                JourneyStateRules.TryValidateComplete(cookieService, out string? _),
            _ => throw new ArgumentOutOfRangeException(nameof(currentPage))
        };
    }
}
