using IncomeTax.Application.Cookies;
using IncomeTax.Domain.Journey;

namespace IncomeTax.Application.Journey;

public sealed class OnGetJourneyValidator(CookieService cookieService)
{
    public bool IsValid(string currentPage, out string? redirectPage)
    {
        return currentPage switch
        {
            nameof(JourneyStage.Index) or nameof(JourneyStage.Salary) => AlwaysValid(out redirectPage),
            nameof(JourneyStage.HowManyDaysWorked) => ValidateOptionalStage(SalaryPeriod.Day, out redirectPage),
            nameof(JourneyStage.HowManyHoursWorked) => ValidateOptionalStage(SalaryPeriod.Hour, out redirectPage),
            nameof(JourneyStage.StatePension) => JourneyStateRules.TryValidateBeforeStatePension(cookieService, out redirectPage),
            nameof(JourneyStage.CheckAnswers) => JourneyStateRules.TryValidateComplete(cookieService, out redirectPage),
            _ => throw new ArgumentOutOfRangeException(nameof(currentPage))
        };
    }

    private static bool AlwaysValid(out string? redirectPage)
    {
        redirectPage = null;
        return true;
    }

    private bool ValidateOptionalStage(string expectedPeriod, out string? redirectPage)
    {
        if (JourneyStateRules.HasPeriod(cookieService, expectedPeriod))
        {
            redirectPage = null;
            return true;
        }

        redirectPage = nameof(JourneyStage.Salary);
        return false;
    }
}
