using IncomeTax.Domain.Journey;
using Microsoft.AspNetCore.Mvc;

namespace IncomeTax.Presentation.Web.ViewComponents;

public sealed class BackLinkViewComponent : ViewComponent
{
    public IViewComponentResult Invoke()
    {
        string? currentPage = RouteData.Values["page"] as string;
        JourneyStage? backTarget = currentPage?.TrimStart('/') switch
        {
            nameof(JourneyStage.Salary) => JourneyStage.Index,
            nameof(JourneyStage.HowManyDaysWorked) => JourneyStage.Salary,
            nameof(JourneyStage.HowManyHoursWorked) => JourneyStage.Salary,
            nameof(JourneyStage.StatePension) => JourneyStage.Salary,
            nameof(JourneyStage.CheckAnswers) => JourneyStage.StatePension,
            _ => null
        };

        return backTarget is null ? Content(string.Empty) : View(backTarget.Value);
    }
}
