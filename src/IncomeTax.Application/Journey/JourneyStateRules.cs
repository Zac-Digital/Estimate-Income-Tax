using IncomeTax.Application.Common;
using IncomeTax.Application.Session;
using IncomeTax.Domain.Journey;

namespace IncomeTax.Application.Journey;

internal static class JourneyStateRules
{
    private static readonly HashSet<string> CorePeriods =
    [
        with(StringComparer.OrdinalIgnoreCase),
        SalaryPeriod.Year,
        SalaryPeriod.Month,
        SalaryPeriod.EveryFourWeeks,
        SalaryPeriod.Week
    ];

    internal static bool HasPeriod(SessionService sessionService, string expectedPeriod)
    {
        string? period = SalarySplit.Split(sessionService.Get(JourneyStage.Salary)).Period;
        return string.Equals(period, expectedPeriod, StringComparison.OrdinalIgnoreCase);
    }

    internal static JourneyValidationResult ValidateBeforeStatePension(SessionService sessionService)
    {
        string? period = SalarySplit.Split(sessionService.Get(JourneyStage.Salary)).Period;

        if (HasStaleOptionalStage(sessionService, period))
            return new JourneyRedirect(nameof(JourneyStage.Salary));

        if (string.Equals(period, SalaryPeriod.Day, StringComparison.OrdinalIgnoreCase))
        {
            return HasValue(sessionService, JourneyStage.HowManyDaysWorked)
                ? JourneyValid.Instance
                : new JourneyRedirect(nameof(JourneyStage.HowManyDaysWorked));
        }

        if (string.Equals(period, SalaryPeriod.Hour, StringComparison.OrdinalIgnoreCase))
        {
            return HasValue(sessionService, JourneyStage.HowManyHoursWorked)
                ? JourneyValid.Instance
                : new JourneyRedirect(nameof(JourneyStage.HowManyHoursWorked));
        }

        return IsCorePeriod(period)
            ? JourneyValid.Instance
            : new JourneyRedirect(nameof(JourneyStage.Salary));
    }

    internal static JourneyValidationResult ValidateComplete(SessionService sessionService) =>
        ValidateBeforeStatePension(sessionService) switch
        {
            JourneyValid => HasValue(sessionService, JourneyStage.StatePension)
                ? JourneyValid.Instance
                : new JourneyRedirect(nameof(JourneyStage.StatePension)),
            JourneyRedirect redirect => redirect
        };

    private static bool HasStaleOptionalStage(SessionService sessionService, string? period) =>
        (HasValue(sessionService, JourneyStage.HowManyDaysWorked) &&
         !string.Equals(period, SalaryPeriod.Day, StringComparison.OrdinalIgnoreCase)) ||
        (HasValue(sessionService, JourneyStage.HowManyHoursWorked) &&
         !string.Equals(period, SalaryPeriod.Hour, StringComparison.OrdinalIgnoreCase));

    private static bool HasValue(SessionService sessionService, JourneyStage stage) =>
        !string.IsNullOrWhiteSpace(sessionService.Get(stage));

    private static bool IsCorePeriod(string? period) =>
        period is not null && CorePeriods.Contains(period);
}
