using IncomeTax.Application.Common;
using IncomeTax.Application.Cookies;
using IncomeTax.Domain.Journey;

namespace IncomeTax.Application.Journey;

internal static class JourneyStateRules
{
    internal static bool HasPeriod(CookieService cookieService, string expectedPeriod)
    {
        string? period = SalarySplit.Split(cookieService.Get(JourneyStage.Salary)).Period;
        return string.Equals(period, expectedPeriod, StringComparison.OrdinalIgnoreCase);
    }

    internal static bool TryValidateBeforeStatePension(CookieService cookieService, out string? redirectPage)
    {
        string? period = SalarySplit.Split(cookieService.Get(JourneyStage.Salary)).Period;

        if (HasStaleOptionalStage(cookieService, period))
        {
            redirectPage = nameof(JourneyStage.Salary);
            return false;
        }

        if (string.Equals(period, SalaryPeriod.Day, StringComparison.OrdinalIgnoreCase))
        {
            if (!HasValue(cookieService, JourneyStage.HowManyDaysWorked))
            {
                redirectPage = nameof(JourneyStage.HowManyDaysWorked);
                return false;
            }

            redirectPage = null;
            return true;
        }

        if (string.Equals(period, SalaryPeriod.Hour, StringComparison.OrdinalIgnoreCase))
        {
            if (!HasValue(cookieService, JourneyStage.HowManyHoursWorked))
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

    internal static bool TryValidateComplete(CookieService cookieService, out string? redirectPage)
    {
        if (!TryValidateBeforeStatePension(cookieService, out redirectPage)) return false;

        if (!HasValue(cookieService, JourneyStage.StatePension))
        {
            redirectPage = nameof(JourneyStage.StatePension);
            return false;
        }

        return true;
    }

    private static bool HasStaleOptionalStage(CookieService cookieService, string? period) =>
        (HasValue(cookieService, JourneyStage.HowManyDaysWorked) &&
         !string.Equals(period, SalaryPeriod.Day, StringComparison.OrdinalIgnoreCase)) ||
        (HasValue(cookieService, JourneyStage.HowManyHoursWorked) &&
         !string.Equals(period, SalaryPeriod.Hour, StringComparison.OrdinalIgnoreCase));

    private static bool HasValue(CookieService cookieService, JourneyStage stage) =>
        !string.IsNullOrWhiteSpace(cookieService.Get(stage));

    private static bool IsCorePeriod(string? period) =>
        string.Equals(period, SalaryPeriod.Year, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(period, SalaryPeriod.Month, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(period, SalaryPeriod.EveryFourWeeks, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(period, SalaryPeriod.Week, StringComparison.OrdinalIgnoreCase);
}
