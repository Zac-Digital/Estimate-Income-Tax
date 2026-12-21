using IncomeTax.Application.Journey;
using IncomeTax.Domain.Journey;
using IncomeTax.Presentation.Web.Pages;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IncomeTax.Presentation.Web.Filters;

public sealed class JourneyFilter(
    OnGetJourneyValidator onGetJourneyValidator,
    OnPostJourneyValidator onPostJourneyValidator) : IOrderedFilter, IAuthorizationFilter, IPageFilter
{
    // Run before antiforgery validation so disallowed HTTP verbs return 405 Method Not Allowed rather than 400.
    public int Order => int.MinValue;

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        if (context.HttpContext.Features.Get<IStatusCodeReExecuteFeature>() is not null ||
            context.HttpContext.Features.Get<IExceptionHandlerPathFeature>() is not null)
        {
            return;
        }

        string method = context.HttpContext.Request.Method;
        string? viewEnginePath = (context.ActionDescriptor as PageActionDescriptor)?.ViewEnginePath;
        bool allowsPost = TryResolveStage(viewEnginePath, out JourneyStage stage) && AllowsPost(stage);

        if (HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || (allowsPost && HttpMethods.IsPost(method)))
        {
            return;
        }

        context.HttpContext.Response.Headers.Allow = allowsPost ? "GET, HEAD, POST" : "GET, HEAD";
        context.Result = new StatusCodeResult(StatusCodes.Status405MethodNotAllowed);
    }

    public void OnPageHandlerExecuting(PageHandlerExecutingContext context)
    {
        if (TryResolveStage(context.ActionDescriptor.ViewEnginePath, out JourneyStage currentStage) &&
            !onGetJourneyValidator.IsValid(currentStage, out JourneyStage? redirectStage))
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

        if (TryResolveStage(context.ActionDescriptor.ViewEnginePath, out JourneyStage currentStage) &&
            onPostJourneyValidator.ShouldNavigateToCheckAnswers(currentStage))
        {
            context.Result = new RedirectToPageResult(nameof(CheckAnswers));
        }
    }

    private static bool TryResolveStage(string? viewEnginePath, out JourneyStage stage)
    {
        string? trimmed = viewEnginePath?.TrimStart('/');
        return Enum.TryParse(trimmed, ignoreCase: false, out stage) && Enum.IsDefined(stage);
    }

    private static bool AllowsPost(JourneyStage stage) =>
        stage is JourneyStage.Salary
            or JourneyStage.HowManyDaysWorked
            or JourneyStage.HowManyHoursWorked
            or JourneyStage.StatePension;
}
