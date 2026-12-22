using IncomeTax.Domain.Journey;

namespace IncomeTax.Application.Journey;

internal static class JourneyStateRules
{
    internal static bool HasPeriod(JourneyState state, SalaryPeriod expectedPeriod) =>
        state.SalaryAmount is > 0 && state.SalaryPeriod == expectedPeriod;

    internal static bool TryValidateBeforeStatePension(JourneyState state, out JourneyStage? redirectStage)
    {
        if (state.SalaryAmount is not > 0 ||
            state.SalaryPeriod is null ||
            HasStaleOptionalStage(state))
        {
            redirectStage = JourneyStage.Salary;
            return false;
        }

        if (state.SalaryPeriod == SalaryPeriod.Day)
        {
            if (state.DaysWorked is not > 0)
            {
                redirectStage = JourneyStage.HowManyDaysWorked;
                return false;
            }

            redirectStage = null;
            return true;
        }

        if (state.SalaryPeriod == SalaryPeriod.Hour)
        {
            if (state.HoursWorked is not > 0)
            {
                redirectStage = JourneyStage.HowManyHoursWorked;
                return false;
            }

            redirectStage = null;
            return true;
        }

        redirectStage = null;
        return true;
    }

    internal static bool TryValidateComplete(JourneyState state, out JourneyStage? redirectStage)
    {
        if (!TryValidateBeforeStatePension(state, out redirectStage))
        {
            return false;
        }

        if (state.OverStatePensionAge is null)
        {
            redirectStage = JourneyStage.StatePension;
            return false;
        }

        return true;
    }

    private static bool HasStaleOptionalStage(JourneyState state) =>
        (state.DaysWorked is not null && state.SalaryPeriod != SalaryPeriod.Day) ||
        (state.HoursWorked is not null && state.SalaryPeriod != SalaryPeriod.Hour);
}
