using IncomeTax.Application.Cookies;
using IncomeTax.Application.Journey;
using IncomeTax.Domain.Journey;
using IncomeTax.Presentation.Web.Filters;
using IncomeTax.Presentation.Web.Pages;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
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

    private sealed class DummyStatusCodeReExecuteFeature : IStatusCodeReExecuteFeature
    {
        public string OriginalPathBase { get; set; } = string.Empty;
        public string OriginalPath { get; set; } = "/missing";
        public string? OriginalQueryString { get; set; }
    }

    private sealed class DummyExceptionHandlerPathFeature : IExceptionHandlerPathFeature
    {
        public Exception Error { get; } = new InvalidOperationException("Boom");
        public string Path { get; } = "/salary";
    }

    private static AuthorizationFilterContext CreateAuthContext(
        string method,
        string? viewEnginePath,
        bool isPageDescriptor = true,
        bool hasReExecuteFeature = false,
        bool hasExceptionFeature = false)
    {
        DefaultHttpContext httpContext = new();
        httpContext.Request.Method = method;
        if (hasReExecuteFeature)
        {
            httpContext.Features.Set<IStatusCodeReExecuteFeature>(new DummyStatusCodeReExecuteFeature());
        }

        if (hasExceptionFeature)
        {
            httpContext.Features.Set<IExceptionHandlerPathFeature>(new DummyExceptionHandlerPathFeature());
        }

        ActionDescriptor descriptor = isPageDescriptor
            ? new PageActionDescriptor { ViewEnginePath = viewEnginePath ?? string.Empty }
            : new ActionDescriptor();

        ActionContext actionContext = new(httpContext, new RouteData(), descriptor);
        return new AuthorizationFilterContext(actionContext, []);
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

    [Fact]
    public void Order_Is_IntMinValue_So_Filter_Runs_Before_Antiforgery()
    {
        Assert.Equal(int.MinValue, _filter.Order);
    }

    [Theory]
    [InlineData("GET", "/Index")]
    [InlineData("HEAD", "/Index")]
    [InlineData("GET", "/CheckAnswers")]
    [InlineData("HEAD", "/CheckAnswers")]
    [InlineData("GET", "/Error")]
    [InlineData("HEAD", "/Error")]
    [InlineData("GET", "/Salary")]
    [InlineData("HEAD", "/Salary")]
    [InlineData("POST", "/Salary")]
    [InlineData("POST", "/HowManyDaysWorked")]
    [InlineData("POST", "/HowManyHoursWorked")]
    [InlineData("POST", "/StatePension")]
    public void OnAuthorization_When_Method_Is_Allowed_Does_Not_Set_Result(string method, string viewEnginePath)
    {
        AuthorizationFilterContext context = CreateAuthContext(method, viewEnginePath);

        _filter.OnAuthorization(context);

        Assert.Null(context.Result);
        Assert.Empty(context.HttpContext.Response.Headers.Allow.ToArray());
    }

    [Theory]
    [InlineData("POST", "/Index", "GET, HEAD")]
    [InlineData("POST", "/CheckAnswers", "GET, HEAD")]
    [InlineData("DELETE", "/CheckAnswers", "GET, HEAD")]
    [InlineData("POST", "/Error", "GET, HEAD")]
    [InlineData("POST", "/salary", "GET, HEAD")]
    [InlineData("POST", "/999", "GET, HEAD")]
    [InlineData("POST", "", "GET, HEAD")]
    [InlineData("DELETE", "/Salary", "GET, HEAD, POST")]
    [InlineData("PUT", "/HowManyDaysWorked", "GET, HEAD, POST")]
    [InlineData("PATCH", "/HowManyHoursWorked", "GET, HEAD, POST")]
    [InlineData("OPTIONS", "/StatePension", "GET, HEAD, POST")]
    public void OnAuthorization_When_Method_Is_Disallowed_Returns_405_With_Allow_Header(
        string method, string viewEnginePath, string expectedAllow)
    {
        AuthorizationFilterContext context = CreateAuthContext(method, viewEnginePath);

        _filter.OnAuthorization(context);

        StatusCodeResult statusCodeResult = Assert.IsType<StatusCodeResult>(context.Result);
        Assert.Equal(StatusCodes.Status405MethodNotAllowed, statusCodeResult.StatusCode);
        Assert.Equal(expectedAllow, context.HttpContext.Response.Headers.Allow.ToString());
    }

    [Fact]
    public void OnAuthorization_When_ActionDescriptor_Is_Not_Page_Allows_Get_And_Rejects_Post_With_Get_Head_Allow()
    {
        AuthorizationFilterContext getContext = CreateAuthContext("GET", null, isPageDescriptor: false);
        _filter.OnAuthorization(getContext);
        Assert.Null(getContext.Result);

        AuthorizationFilterContext postContext = CreateAuthContext("POST", null, isPageDescriptor: false);

        _filter.OnAuthorization(postContext);

        StatusCodeResult statusCodeResult = Assert.IsType<StatusCodeResult>(postContext.Result);
        Assert.Equal(StatusCodes.Status405MethodNotAllowed, statusCodeResult.StatusCode);
        Assert.Equal("GET, HEAD", postContext.HttpContext.Response.Headers.Allow.ToString());
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void OnAuthorization_During_StatusCode_Or_Exception_ReExecution_Bypasses_Method_Check(
        bool hasReExecuteFeature, bool hasExceptionFeature)
    {
        AuthorizationFilterContext context = CreateAuthContext(
            "DELETE",
            "/Error",
            hasReExecuteFeature: hasReExecuteFeature,
            hasExceptionFeature: hasExceptionFeature);

        _filter.OnAuthorization(context);

        Assert.Null(context.Result);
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
