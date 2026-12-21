using IncomeTax.Application.Cookies;
using IncomeTax.Domain.Journey;

namespace IncomeTax.Application.Journey;

public sealed class JourneyBackLinkResolver(CookieService cookieService)
{
    public JourneyStage? Resolve(JourneyStage currentStage, bool returnToCheckAnswers = false) =>
        currentStage switch
        {
            JourneyStage.Index => null,
            JourneyStage.CheckAnswers => JourneyStage.StatePension,
            JourneyStage.Salary or JourneyStage.HowManyDaysWorked or JourneyStage.HowManyHoursWorked or JourneyStage.StatePension
                when returnToCheckAnswers && JourneyStateRules.TryValidateComplete(cookieService, out string? _) =>
                JourneyStage.CheckAnswers,
            JourneyStage.Salary => JourneyStage.Index,
            JourneyStage.HowManyDaysWorked => JourneyStage.Salary,
            JourneyStage.HowManyHoursWorked => JourneyStage.Salary,
            JourneyStage.StatePension => ResolveStatePensionBackTarget(),
            _ => throw new ArgumentOutOfRangeException(nameof(currentStage), currentStage, "Unknown journey stage.")
        };

    private JourneyStage ResolveStatePensionBackTarget()
    {
        if (JourneyStateRules.HasPeriod(cookieService, SalaryPeriod.Day))
        {
            return JourneyStage.HowManyDaysWorked;
        }

        if (JourneyStateRules.HasPeriod(cookieService, SalaryPeriod.Hour))
        {
            return JourneyStage.HowManyHoursWorked;
        }

        return JourneyStage.Salary;
    }
}
