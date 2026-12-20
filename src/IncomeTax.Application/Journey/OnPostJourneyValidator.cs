using IncomeTax.Application.Session;
using IncomeTax.Domain.Journey;

namespace IncomeTax.Application.Journey;

public sealed class OnPostJourneyValidator(SessionService sessionService)
{
    public bool ShouldNavigateToCheckAnswers(string currentPage)
    {
        return currentPage switch
        {
            nameof(JourneyStage.Index) or nameof(JourneyStage.StatePension) or nameof(JourneyStage.CheckAnswers) => false,
            nameof(JourneyStage.Salary) => JourneyStateRules.ValidateComplete(sessionService) is JourneyValid,
            nameof(JourneyStage.HowManyDaysWorked) =>
                JourneyStateRules.HasPeriod(sessionService, SalaryPeriod.Day) &&
                JourneyStateRules.ValidateComplete(sessionService) is JourneyValid,
            nameof(JourneyStage.HowManyHoursWorked) =>
                JourneyStateRules.HasPeriod(sessionService, SalaryPeriod.Hour) &&
                JourneyStateRules.ValidateComplete(sessionService) is JourneyValid,
            _ => throw new ArgumentOutOfRangeException(nameof(currentPage))
        };
    }
}
