using IncomeTax.Application.Cookies;
using IncomeTax.Domain.Journey;

namespace IncomeTax.Application.Journey;

public sealed class JourneyBackLinkResolver(CookieService cookieService)
{
    public static bool TryParseChangeStage(string? stage, out JourneyStage targetStage)
    {
        if (string.Equals(stage, "salary", StringComparison.OrdinalIgnoreCase))
        {
            targetStage = JourneyStage.Salary;
            return true;
        }

        if (string.Equals(stage, "days", StringComparison.OrdinalIgnoreCase))
        {
            targetStage = JourneyStage.HowManyDaysWorked;
            return true;
        }

        if (string.Equals(stage, "hours", StringComparison.OrdinalIgnoreCase))
        {
            targetStage = JourneyStage.HowManyHoursWorked;
            return true;
        }

        if (string.Equals(stage, "state-pension", StringComparison.OrdinalIgnoreCase))
        {
            targetStage = JourneyStage.StatePension;
            return true;
        }

        targetStage = default;
        return false;
    }

    public JourneyStage BeginChange(JourneyStage targetStage)
    {
        if (targetStage is not (JourneyStage.Salary or JourneyStage.HowManyDaysWorked or JourneyStage.HowManyHoursWorked or JourneyStage.StatePension))
        {
            throw new ArgumentOutOfRangeException(nameof(targetStage), targetStage, "Stage cannot be changed from check answers.");
        }

        if (!JourneyStateRules.TryValidateComplete(cookieService, out string? redirectPage))
        {
            cookieService.ClearReturnToCheckAnswersStage();
            return Enum.Parse<JourneyStage>(redirectPage!);
        }

        if ((targetStage == JourneyStage.HowManyDaysWorked && !JourneyStateRules.HasPeriod(cookieService, SalaryPeriod.Day)) ||
            (targetStage == JourneyStage.HowManyHoursWorked && !JourneyStateRules.HasPeriod(cookieService, SalaryPeriod.Hour)))
        {
            cookieService.ClearReturnToCheckAnswersStage();
            return JourneyStage.CheckAnswers;
        }

        cookieService.SetReturnToCheckAnswersStage(targetStage);
        return targetStage;
    }

    public JourneyStage? ResolveForGet(JourneyStage currentStage)
    {
        if (cookieService.GetReturnToCheckAnswersStage() is JourneyStage pending && pending != currentStage)
        {
            cookieService.ClearReturnToCheckAnswersStage();
        }

        return Resolve(currentStage);
    }

    public JourneyStage? Resolve(JourneyStage currentStage) =>
        currentStage switch
        {
            JourneyStage.Index => null,
            JourneyStage.CheckAnswers => JourneyStage.StatePension,
            JourneyStage.Salary or JourneyStage.HowManyDaysWorked or JourneyStage.HowManyHoursWorked or JourneyStage.StatePension
                when cookieService.GetReturnToCheckAnswersStage() == currentStage &&
                     JourneyStateRules.TryValidateComplete(cookieService, out string? _) =>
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
