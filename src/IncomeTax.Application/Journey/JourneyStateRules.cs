using IncomeTax.Application.Common;
using IncomeTax.Application.Session;
using IncomeTax.Domain.Journey;

namespace IncomeTax.Application.Journey;

internal static class JourneyStateRules
{
    internal static bool HasPeriod(SessionService sessionService, string expectedPeriod)
    {
        string? period = SalarySplit.Split(sessionService.Get(JourneyStage.Salary)).Period;
        return string.Equals(period, expectedPeriod, StringComparison.OrdinalIgnoreCase);
    }

    internal static bool TryValidateBeforeStatePension(SessionService sessionService, out string? redirectPage)
    {
        string? period = SalarySplit.Split(sessionService.Get(JourneyStage.Salary)).Period;

        if (HasStaleOptionalStage(sessionService, period))
        {
            redirectPage = nameof(JourneyStage.Salary);
            return false;
        }

        if (string.Equals(period, SalaryPeriod.Day, StringComparison.OrdinalIgnoreCase))
        {
            if (!HasValue(sessionService, JourneyStage.HowManyDaysWorked))
            {
                redirectPage = nameof(JourneyStage.HowManyDaysWorked);
                return false;
            }

            redirectPage = null;
            return true;
        }

        if (string.Equals(period, SalaryPeriod.Hour, StringComparison.OrdinalIgnoreCase))
        {
            if (!HasValue(sessionService, JourneyStage.HowManyHoursWorked))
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

    internal static bool TryValidateComplete(SessionService sessionService, out string? redirectPage)
    {
        if (!TryValidateBeforeStatePension(sessionService, out redirectPage)) return false;

        if (!HasValue(sessionService, JourneyStage.StatePension))
        {
            redirectPage = nameof(JourneyStage.StatePension);
            return false;
        }

        return true;
    }

    private static bool HasStaleOptionalStage(SessionService sessionService, string? period) =>
        (HasValue(sessionService, JourneyStage.HowManyDaysWorked) &&
         !string.Equals(period, SalaryPeriod.Day, StringComparison.OrdinalIgnoreCase)) ||
        (HasValue(sessionService, JourneyStage.HowManyHoursWorked) &&
         !string.Equals(period, SalaryPeriod.Hour, StringComparison.OrdinalIgnoreCase));

    private static bool HasValue(SessionService sessionService, JourneyStage stage) =>
        !string.IsNullOrWhiteSpace(sessionService.Get(stage));

    private static bool IsCorePeriod(string? period) =>
        string.Equals(period, SalaryPeriod.Year, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(period, SalaryPeriod.Month, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(period, SalaryPeriod.EveryFourWeeks, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(period, SalaryPeriod.Week, StringComparison.OrdinalIgnoreCase);
}
