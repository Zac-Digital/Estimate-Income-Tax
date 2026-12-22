using System.Diagnostics.CodeAnalysis;
using IncomeTax.Application.Journey;
using IncomeTax.Domain.Journey;
using IncomeTax.Presentation.Web.Pages;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace IncomeTax.Presentation.Web.Filters;

[ExcludeFromCodeCoverage(Justification = """
                                         Very simple filtering logic, would effectively be testing .NET itself.
                                         
                                         JourneyValidators are extensively tested already.
                                         """)]
public sealed class JourneyFilter(
    OnGetJourneyValidator onGetJourneyValidator,
    OnPostJourneyValidator onPostJourneyValidator) : IAuthorizationFilter, IPageFilter
{
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        string method = context.HttpContext.Request.Method;
        if (!HttpMethods.IsGet(method) && !HttpMethods.IsHead(method) && !HttpMethods.IsPost(method))
        {
            context.HttpContext.Response.Headers.Allow = "GET, HEAD, POST";
            context.Result = new StatusCodeResult(StatusCodes.Status405MethodNotAllowed);
        }
    }

    public void OnPageHandlerExecuting(PageHandlerExecutingContext context)
    {
        JourneyStage currentStage = Enum.Parse<JourneyStage>(context.ActionDescriptor.ViewEnginePath.TrimStart('/'));
        if (onGetJourneyValidator.IsValid(currentStage, out JourneyStage? redirectStage)) return;
        context.Result = new RedirectToPageResult(redirectStage!.Value.ToString());
    }

    public void OnPageHandlerSelected(PageHandlerSelectedContext context) { }

    public void OnPageHandlerExecuted(PageHandlerExecutedContext context)
    {
        if (!HttpMethods.IsPost(context.HttpContext.Request.Method)) return;
        if (!context.ModelState.IsValid || context.Exception is not null || context.Result is not RedirectToPageResult) return;

        JourneyStage currentStage = Enum.Parse<JourneyStage>(context.ActionDescriptor.ViewEnginePath.TrimStart('/'));
        if (onPostJourneyValidator.ShouldNavigateToCheckAnswers(currentStage))
            context.Result = new RedirectToPageResult(nameof(CheckAnswers));
    }
}