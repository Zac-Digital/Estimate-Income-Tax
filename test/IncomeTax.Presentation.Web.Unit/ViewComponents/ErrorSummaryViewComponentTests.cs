using IncomeTax.Presentation.Web.ViewComponents;
using IncomeTax.Presentation.Web.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewComponents;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace IncomeTax.Presentation.Web.Unit.ViewComponents;

public sealed class ErrorSummaryViewComponentTests
{
    private static ErrorSummaryViewComponent CreateComponent(ModelStateDictionary modelState)
    {
        ViewDataDictionary viewData = new(new EmptyModelMetadataProvider(), modelState);
        return new ErrorSummaryViewComponent
        {
            ViewComponentContext = new ViewComponentContext
            {
                ViewContext = new ViewContext
                {
                    HttpContext = new DefaultHttpContext(),
                    ViewData = viewData
                }
            }
        };
    }

    [Fact]
    public void Invoke_When_ModelState_Is_Valid_Returns_Empty_Content()
    {
        ModelStateDictionary modelState = new();
        ErrorSummaryViewComponent component = CreateComponent(modelState);

        IViewComponentResult result = component.Invoke();

        ContentViewComponentResult contentResult = Assert.IsType<ContentViewComponentResult>(result);
        Assert.Equal(string.Empty, contentResult.Content);
    }

    [Fact]
    public void Invoke_When_ModelState_Has_Errors_Returns_First_Error_Per_Field_With_KebabCase_FieldIds()
    {
        ModelStateDictionary modelState = new();
        modelState.SetModelValue("ValidField", "ok", "ok");
        modelState.AddModelError("Amount", "Enter your gross income");
        modelState.AddModelError("Amount", "Second amount error ignored");
        modelState.AddModelError("Period", "Select how often you are paid this amount");
        modelState.AddModelError("DaysWorked", "Days worked a week must be between 1 and 7");
        modelState.AddModelError("HoursWorked", "Hours worked a week must be between 1 and 168");
        modelState.AddModelError("Pensioner", "Select yes if you are over the State Pension age");

        ErrorSummaryViewComponent component = CreateComponent(modelState);

        IViewComponentResult result = component.Invoke();

        ViewViewComponentResult viewResult = Assert.IsType<ViewViewComponentResult>(result);
        IReadOnlyList<ErrorSummaryItem> items = Assert.IsType<IReadOnlyList<ErrorSummaryItem>>(viewResult.ViewData?.Model, exactMatch: false);
        Assert.Equal(5, items.Count);
        Assert.Equal(new ErrorSummaryItem("amount", "Enter your gross income"), items[0]);
        Assert.Equal(new ErrorSummaryItem("period", "Select how often you are paid this amount"), items[1]);
        Assert.Contains(new ErrorSummaryItem("days-worked", "Days worked a week must be between 1 and 7"), items);
        Assert.Contains(new ErrorSummaryItem("hours-worked", "Hours worked a week must be between 1 and 168"), items);
        Assert.Contains(new ErrorSummaryItem("pensioner", "Select yes if you are over the State Pension age"), items);
    }

    [Fact]
    public void Invoke_When_ModelState_Only_Has_Whitespace_Error_Messages_Returns_Empty_Content()
    {
        ModelStateDictionary modelState = new();
        modelState.AddModelError("Amount", "   ");
        ErrorSummaryViewComponent component = CreateComponent(modelState);

        IViewComponentResult result = component.Invoke();

        ContentViewComponentResult contentResult = Assert.IsType<ContentViewComponentResult>(result);
        Assert.Equal(string.Empty, contentResult.Content);
    }
}
