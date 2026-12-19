using IncomeTax.Application.Common;
using IncomeTax.Application.Session;
using IncomeTax.Domain.Journey;

namespace IncomeTax.Application.Journey;

public sealed class OnGetJourneyValidator(SessionService sessionService)
{
    public bool IsValid(string currentPage, out string? redirectPage)
    {
        return currentPage switch
        {
            nameof(JourneyStage.Index) or nameof(JourneyStage.Salary) => AlwaysValid(out redirectPage),
            nameof(JourneyStage.HowManyDaysWorked) => IsSalaryOptionalValid(SalaryPeriod.Day, out redirectPage),
            nameof(JourneyStage.HowManyHoursWorked) => IsSalaryOptionalValid(SalaryPeriod.Hour, out redirectPage),
            nameof(JourneyStage.StatePension) => IsStatePensionValid(out redirectPage),
            nameof(JourneyStage.CheckAnswers) => IsCheckAnswersValid(out redirectPage),
            _ => throw new ArgumentOutOfRangeException(nameof(currentPage))
        };
    }

    private static bool AlwaysValid(out string? redirectPage)
    {
        redirectPage = null;
        return true;
    }

    private bool IsSalaryOptionalValid(string validPeriod, out string? redirectPage)
    {
        string? period = SalarySplit.Split(sessionService.Get(JourneyStage.Salary)).Period;

        if (!string.Equals(period, validPeriod, StringComparison.OrdinalIgnoreCase))
        {
            redirectPage = nameof(JourneyStage.Salary);
            return false;
        }

        redirectPage = null;
        return true;
    }

    private bool IsStatePensionValid(out string? redirectPage)
    {
        string? period = SalarySplit.Split(sessionService.Get(JourneyStage.Salary)).Period;

        if (HasStaleOptionalStage(period))
        {
            redirectPage = nameof(JourneyStage.Salary);
            return false;
        }

        if (string.Equals(period, SalaryPeriod.Day, StringComparison.OrdinalIgnoreCase))
        {
            if (!HasValue(JourneyStage.HowManyDaysWorked))
            {
                redirectPage = nameof(JourneyStage.HowManyDaysWorked);
                return false;
            }

            redirectPage = null;
            return true;
        }

        if (string.Equals(period, SalaryPeriod.Hour, StringComparison.OrdinalIgnoreCase))
        {
            if (!HasValue(JourneyStage.HowManyHoursWorked))
            {
                redirectPage = nameof(JourneyStage.HowManyHoursWorked);
                return false;
            }

            redirectPage = null;
            return true;
        }

        if (IsCorePeriod(period))
        {
            redirectPage = null;
            return true;
        }

        redirectPage = nameof(JourneyStage.Salary);
        return false;
    }

    private bool IsCheckAnswersValid(out string? redirectPage)
    {
        if (!IsStatePensionValid(out redirectPage)) return false;

        if (!HasValue(JourneyStage.StatePension))
        {
            redirectPage = nameof(JourneyStage.StatePension);
            return false;
        }

        return true;
    }

    private bool HasStaleOptionalStage(string? period) =>
        (HasValue(JourneyStage.HowManyDaysWorked) &&
         !string.Equals(period, SalaryPeriod.Day, StringComparison.OrdinalIgnoreCase)) ||
        (HasValue(JourneyStage.HowManyHoursWorked) &&
         !string.Equals(period, SalaryPeriod.Hour, StringComparison.OrdinalIgnoreCase));

    private bool HasValue(JourneyStage stage) =>
        !string.IsNullOrWhiteSpace(sessionService.Get(stage));

    private static bool IsCorePeriod(string? period) =>
        string.Equals(period, SalaryPeriod.Year, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(period, SalaryPeriod.Month, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(period, SalaryPeriod.EveryFourWeeks, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(period, SalaryPeriod.Week, StringComparison.OrdinalIgnoreCase);
}
