using IncomeTax.Domain.Journey;
using IncomeTax.Presentation.Web.ViewComponents;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewComponents;
using Microsoft.AspNetCore.Routing;

namespace IncomeTax.Presentation.Web.Unit.ViewComponents;

public sealed class BackLinkViewComponentTests
{
    private static BackLinkViewComponent CreateComponent(string? pageRouteValue)
    {
        RouteData routeData = new();
        if (pageRouteValue is not null)
        {
            routeData.Values["page"] = pageRouteValue;
        }

        return new BackLinkViewComponent
        {
            ViewComponentContext = new ViewComponentContext
            {
                ViewContext = new ViewContext
                {
                    HttpContext = new DefaultHttpContext(),
                    RouteData = routeData
                }
            }
        };
    }

    [Theory]
    [InlineData("/Salary", JourneyStage.Index)]
    [InlineData("/HowManyDaysWorked", JourneyStage.Salary)]
    [InlineData("/HowManyHoursWorked", JourneyStage.Salary)]
    [InlineData("/StatePension", JourneyStage.Salary)]
    [InlineData("/CheckAnswers", JourneyStage.StatePension)]
    public void Invoke_When_Page_Has_Linear_Back_Target_Returns_View_With_Target_Stage(
        string pageRouteValue,
        JourneyStage expectedStage)
    {
        BackLinkViewComponent component = CreateComponent(pageRouteValue);

        IViewComponentResult result = component.Invoke();

        ViewViewComponentResult viewResult = Assert.IsType<ViewViewComponentResult>(result);
        Assert.Equal(expectedStage, viewResult.ViewData?.Model);
    }

    [Theory]
    [InlineData("/Index")]
    [InlineData("/Unknown")]
    [InlineData(null)]
    public void Invoke_When_Page_Has_No_Back_Target_Returns_Empty_Content(string? pageRouteValue)
    {
        BackLinkViewComponent component = CreateComponent(pageRouteValue);

        IViewComponentResult result = component.Invoke();

        ContentViewComponentResult contentResult = Assert.IsType<ContentViewComponentResult>(result);
        Assert.Equal(string.Empty, contentResult.Content);
    }
}
