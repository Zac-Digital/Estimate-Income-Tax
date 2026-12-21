using IncomeTax.Application.Cookies;
using IncomeTax.Domain.Journey;

namespace IncomeTax.Application.Journey;

public sealed class OnPostJourneyValidator(CookieService cookieService)
{
    public bool ShouldNavigateToCheckAnswers(JourneyStage currentStage)
    {
        return currentStage switch
        {
            JourneyStage.Index or JourneyStage.StatePension or JourneyStage.CheckAnswers => false,
            JourneyStage.Salary => JourneyStateRules.TryValidateComplete(cookieService.GetState(), out JourneyStage? _),
            JourneyStage.HowManyDaysWorked =>
                ValidateCompleteOptionalStage(SalaryPeriod.Day),
            JourneyStage.HowManyHoursWorked =>
                ValidateCompleteOptionalStage(SalaryPeriod.Hour),
            _ => throw new ArgumentOutOfRangeException(nameof(currentStage), currentStage, "Unknown journey stage.")
        };
    }

    private bool ValidateCompleteOptionalStage(SalaryPeriod expectedPeriod)
    {
        JourneyState state = cookieService.GetState();
        return JourneyStateRules.HasPeriod(state, expectedPeriod) &&
               JourneyStateRules.TryValidateComplete(state, out JourneyStage? _);
    }
}
