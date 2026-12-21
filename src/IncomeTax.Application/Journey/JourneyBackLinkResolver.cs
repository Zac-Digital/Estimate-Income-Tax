using IncomeTax.Application.Cookies;
using IncomeTax.Domain.Journey;

namespace IncomeTax.Application.Journey;

public sealed class JourneyBackLinkResolver(CookieService cookieService)
{
    public JourneyStage? Resolve(JourneyStage currentStage) =>
        currentStage switch
        {
            JourneyStage.Index => null,
            JourneyStage.Salary => JourneyStage.Index,
            JourneyStage.HowManyDaysWorked => JourneyStage.Salary,
            JourneyStage.HowManyHoursWorked => JourneyStage.Salary,
            JourneyStage.StatePension => ResolveStatePensionBackTarget(),
            JourneyStage.CheckAnswers => JourneyStage.StatePension,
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
