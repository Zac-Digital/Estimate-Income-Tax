using IncomeTax.Application.Journey;
using IncomeTax.Domain.Journey;
using IncomeTax.Presentation.Web.Pages;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace IncomeTax.Presentation.Web.Filters;

public sealed class JourneyFilter(
    OnGetJourneyValidator onGetJourneyValidator,
    OnPostJourneyValidator onPostJourneyValidator) : IPageFilter
{
    public void OnPageHandlerExecuting(PageHandlerExecutingContext context)
    {
        if (!TryGetJourneyStage(context.ActionDescriptor.ViewEnginePath, out JourneyStage currentStage))
        {
            return;
        }

        if (!onGetJourneyValidator.IsValid(currentStage, out JourneyStage? redirectStage))
        {
            context.Result = new RedirectToPageResult(redirectStage!.Value.ToString());
        }
    }

    public void OnPageHandlerSelected(PageHandlerSelectedContext context) { }

    public void OnPageHandlerExecuted(PageHandlerExecutedContext context)
    {
        if (!HttpMethods.IsPost(context.HttpContext.Request.Method) ||
            !context.ModelState.IsValid ||
            context.Exception is not null ||
            context.Result is not RedirectToPageResult)
        {
            return;
        }

        if (TryGetJourneyStage(context.ActionDescriptor.ViewEnginePath, out JourneyStage currentStage) &&
            onPostJourneyValidator.ShouldNavigateToCheckAnswers(currentStage))
        {
            context.Result = new RedirectToPageResult(nameof(CheckAnswers));
        }
    }

    private static bool TryGetJourneyStage(string viewEnginePath, out JourneyStage stage)
    {
        string pageName = viewEnginePath.TrimStart('/');
        return Enum.TryParse(pageName, ignoreCase: false, out stage) && Enum.IsDefined(stage);
    }
}
