using IncomeTax.Application.Cookies;
using IncomeTax.Application.Journey;
using IncomeTax.Domain.Journey;
using IncomeTax.Presentation.Web.Filters;
using IncomeTax.Presentation.Web.Pages;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Routing;

namespace IncomeTax.Presentation.Web.Unit.Filters;

public sealed class JourneyFilterTests
{
    private readonly CookieService _cookieService = TestCookieServiceFactory.Create();
    private readonly JourneyFilter _filter;

    public JourneyFilterTests()
    {
        _filter = new JourneyFilter(
            new OnGetJourneyValidator(_cookieService),
            new OnPostJourneyValidator(_cookieService));
    }

    private static PageHandlerExecutingContext CreateExecutingContext(string viewEnginePath)
    {
        DefaultHttpContext httpContext = new();
        CompiledPageActionDescriptor descriptor = new() { ViewEnginePath = viewEnginePath };
        PageContext pageContext = new(new ActionContext(httpContext, new RouteData(), descriptor));
        return new PageHandlerExecutingContext(pageContext, [], null, new Dictionary<string, object?>(), new object());
    }

    private static PageHandlerExecutedContext CreateExecutedContext(
        string method,
        string viewEnginePath,
        IActionResult? result = null,
        bool modelStateValid = true,
        Exception? exception = null)
    {
        DefaultHttpContext httpContext = new();
        httpContext.Request.Method = method;
        CompiledPageActionDescriptor descriptor = new() { ViewEnginePath = viewEnginePath };
        ModelStateDictionary modelState = new();
        if (!modelStateValid)
        {
            modelState.AddModelError("Amount", "Invalid");
        }

        PageContext pageContext = new(new ActionContext(httpContext, new RouteData(), descriptor, modelState));
        return new PageHandlerExecutedContext(pageContext, [], null, new object())
        {
            Result = result ?? new RedirectToPageResult(nameof(StatePension)),
            Exception = exception
        };
    }

    [Theory]
    [InlineData("/Error")]
    [InlineData("/999")]
    [InlineData("/checkanswers")]
    public void OnPageHandlerExecuting_When_Page_Is_NonJourney_Bypasses_Validation(string viewEnginePath)
    {
        PageHandlerExecutingContext context = CreateExecutingContext(viewEnginePath);

        _filter.OnPageHandlerExecuting(context);

        Assert.Null(context.Result);
    }

    [Fact]
    public void OnPageHandlerExecuting_When_Journey_Stage_Is_Valid_Allows_Execution()
    {
        _cookieService.SaveState(new JourneyState(SalaryAmount: 50000m, SalaryPeriod: SalaryPeriod.Year));
        PageHandlerExecutingContext context = CreateExecutingContext("/StatePension");

        _filter.OnPageHandlerExecuting(context);

        Assert.Null(context.Result);
    }

    [Fact]
    public void OnPageHandlerExecuting_When_Journey_Stage_Is_Invalid_Redirects_To_Required_Stage()
    {
        PageHandlerExecutingContext context = CreateExecutingContext("/CheckAnswers");

        _filter.OnPageHandlerExecuting(context);

        RedirectToPageResult redirect = Assert.IsType<RedirectToPageResult>(context.Result);
        Assert.Equal(nameof(JourneyStage.Salary), redirect.PageName);
    }

    [Fact]
    public void OnPageHandlerSelected_Is_NoOp()
    {
        DefaultHttpContext httpContext = new();
        CompiledPageActionDescriptor descriptor = new() { ViewEnginePath = "/Salary" };
        PageContext pageContext = new(new ActionContext(httpContext, new RouteData(), descriptor));
        PageHandlerSelectedContext context = new(pageContext, [], new object());

        _filter.OnPageHandlerSelected(context);

        Assert.Null(context.HandlerMethod);
    }

    [Fact]
    public void OnPageHandlerExecuted_When_Valid_Post_On_Complete_Journey_Redirects_To_CheckAnswers()
    {
        _cookieService.SaveState(new JourneyState(SalaryAmount: 50000m, SalaryPeriod: SalaryPeriod.Year, OverStatePensionAge: false));
        PageHandlerExecutedContext context = CreateExecutedContext("POST", "/Salary");

        _filter.OnPageHandlerExecuted(context);

        RedirectToPageResult redirect = Assert.IsType<RedirectToPageResult>(context.Result);
        Assert.Equal(nameof(CheckAnswers), redirect.PageName);
    }

    [Fact]
    public void OnPageHandlerExecuted_When_Post_Journey_Incomplete_Keeps_Original_Redirect()
    {
        _cookieService.SaveState(new JourneyState(SalaryAmount: 50000m, SalaryPeriod: SalaryPeriod.Year));
        PageHandlerExecutedContext context = CreateExecutedContext("POST", "/Salary");

        _filter.OnPageHandlerExecuted(context);

        RedirectToPageResult redirect = Assert.IsType<RedirectToPageResult>(context.Result);
        Assert.Equal(nameof(StatePension), redirect.PageName);
    }

    [Fact]
    public void OnPageHandlerExecuted_When_Not_Post_Or_Invalid_Or_Exception_Or_NonRedirect_Or_NonJourney_Does_Not_Override_Result()
    {
        _cookieService.SaveState(new JourneyState(SalaryAmount: 50000m, SalaryPeriod: SalaryPeriod.Year, OverStatePensionAge: false));

        PageHandlerExecutedContext getContext = CreateExecutedContext("GET", "/Salary");
        _filter.OnPageHandlerExecuted(getContext);
        Assert.Equal(nameof(StatePension), Assert.IsType<RedirectToPageResult>(getContext.Result).PageName);

        PageHandlerExecutedContext invalidContext = CreateExecutedContext("POST", "/Salary", modelStateValid: false);
        _filter.OnPageHandlerExecuted(invalidContext);
        Assert.Equal(nameof(StatePension), Assert.IsType<RedirectToPageResult>(invalidContext.Result).PageName);

        PageHandlerExecutedContext exceptionContext = CreateExecutedContext("POST", "/Salary", exception: new InvalidOperationException());
        _filter.OnPageHandlerExecuted(exceptionContext);
        Assert.Equal(nameof(StatePension), Assert.IsType<RedirectToPageResult>(exceptionContext.Result).PageName);

        PageResult pageResult = new();
        PageHandlerExecutedContext nonRedirectContext = CreateExecutedContext("POST", "/Salary", result: pageResult);
        _filter.OnPageHandlerExecuted(nonRedirectContext);
        Assert.Same(pageResult, nonRedirectContext.Result);

        PageHandlerExecutedContext nonJourneyContext = CreateExecutedContext("POST", "/Error");
        _filter.OnPageHandlerExecuted(nonJourneyContext);
        Assert.Equal(nameof(StatePension), Assert.IsType<RedirectToPageResult>(nonJourneyContext.Result).PageName);
    }
}
