using IncomeTax.Application.Journey;
using IncomeTax.Domain.Journey;
using IncomeTax.Presentation.Web.Pages;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IncomeTax.Presentation.Web.Filters;

public sealed class JourneyFilter(
    OnGetJourneyValidator onGetJourneyValidator,
    OnPostJourneyValidator onPostJourneyValidator) : IAuthorizationFilter, IPageFilter
{
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        string method = context.HttpContext.Request.Method;
        if (HttpMethods.IsGet(method) || HttpMethods.IsHead(method))
        {
            return;
        }

        bool allowsPost = TryGetJourneyStage(context.ActionDescriptor, out JourneyStage stage) &&
                          PageAcceptsPost(stage);

        if (allowsPost && HttpMethods.IsPost(method))
        {
            return;
        }

        context.HttpContext.Response.Headers.Allow = allowsPost ? "GET, HEAD, POST" : "GET, HEAD";
        context.Result = new StatusCodeResult(StatusCodes.Status405MethodNotAllowed);
    }

    public void OnPageHandlerExecuting(PageHandlerExecutingContext context)
    {
        if (!TryGetJourneyStage(context.ActionDescriptor, out JourneyStage currentStage))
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

        if (TryGetJourneyStage(context.ActionDescriptor, out JourneyStage currentStage) &&
            onPostJourneyValidator.ShouldNavigateToCheckAnswers(currentStage))
        {
            context.Result = new RedirectToPageResult(nameof(CheckAnswers));
        }
    }

    private static bool TryGetJourneyStage(ActionDescriptor actionDescriptor, out JourneyStage stage)
    {
        string? pageName = (actionDescriptor as PageActionDescriptor)?.ViewEnginePath.TrimStart('/');
        return Enum.TryParse(pageName, ignoreCase: false, out stage) && Enum.IsDefined(stage);
    }

    private static bool PageAcceptsPost(JourneyStage stage) =>
        stage is JourneyStage.Salary
            or JourneyStage.HowManyDaysWorked
            or JourneyStage.HowManyHoursWorked
            or JourneyStage.StatePension;
}
