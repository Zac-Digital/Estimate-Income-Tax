using IncomeTax.Domain.Journey;

namespace IncomeTax.Application.Journey;

public sealed class OnPostJourneyValidator(OnGetJourneyValidator onGetJourneyValidator)
{
    public bool ShouldNavigateToCheckAnswers(string currentPage)
    {
        return currentPage switch
        {
            nameof(JourneyStage.Index) or nameof(JourneyStage.StatePension) or nameof(JourneyStage.CheckAnswers) => false,
            nameof(JourneyStage.Salary) or nameof(JourneyStage.HowManyDaysWorked) or nameof(JourneyStage.HowManyHoursWorked) =>
                onGetJourneyValidator.IsValid(currentPage, out string? _) &&
                onGetJourneyValidator.IsValid(nameof(JourneyStage.CheckAnswers), out string? _),
            _ => throw new ArgumentOutOfRangeException(nameof(currentPage))
        };
    }
}
