using IncomeTax.Application.Cookies;
using IncomeTax.Domain.Journey;

namespace IncomeTax.Application.Journey;

public sealed class OnGetJourneyValidator(CookieService cookieService)
{
    public bool IsValid(JourneyStage currentStage, out JourneyStage? redirectStage)
    {
        return currentStage switch
        {
            JourneyStage.Index or JourneyStage.Salary => AlwaysValid(out redirectStage),
            JourneyStage.HowManyDaysWorked => ValidateOptionalStage(SalaryPeriod.Day, out redirectStage),
            JourneyStage.HowManyHoursWorked => ValidateOptionalStage(SalaryPeriod.Hour, out redirectStage),
            JourneyStage.StatePension => JourneyStateRules.TryValidateBeforeStatePension(cookieService.GetState(), out redirectStage),
            JourneyStage.CheckAnswers => JourneyStateRules.TryValidateComplete(cookieService.GetState(), out redirectStage),
            _ => throw new ArgumentOutOfRangeException(nameof(currentStage), currentStage, "Unknown journey stage.")
        };
    }

    private static bool AlwaysValid(out JourneyStage? redirectStage)
    {
        redirectStage = null;
        return true;
    }

    private bool ValidateOptionalStage(SalaryPeriod expectedPeriod, out JourneyStage? redirectStage)
    {
        if (JourneyStateRules.HasPeriod(cookieService.GetState(), expectedPeriod))
        {
            redirectStage = null;
            return true;
        }

        redirectStage = JourneyStage.Salary;
        return false;
    }
}
