using IncomeTax.Application.Session;
using IncomeTax.Domain.Journey;

namespace IncomeTax.Application.Journey;

public sealed class OnGetJourneyValidator(SessionService sessionService)
{
    public JourneyValidationResult Validate(string currentPage)
    {
        return currentPage switch
        {
            nameof(JourneyStage.Index) or nameof(JourneyStage.Salary) => JourneyValid.Instance,
            nameof(JourneyStage.HowManyDaysWorked) => ValidateOptionalStage(SalaryPeriod.Day),
            nameof(JourneyStage.HowManyHoursWorked) => ValidateOptionalStage(SalaryPeriod.Hour),
            nameof(JourneyStage.StatePension) => JourneyStateRules.ValidateBeforeStatePension(sessionService),
            nameof(JourneyStage.CheckAnswers) => JourneyStateRules.ValidateComplete(sessionService),
            _ => throw new ArgumentOutOfRangeException(nameof(currentPage))
        };
    }

    private JourneyValidationResult ValidateOptionalStage(string expectedPeriod) =>
        JourneyStateRules.HasPeriod(sessionService, expectedPeriod)
            ? JourneyValid.Instance
            : new JourneyRedirect(nameof(JourneyStage.Salary));
}
