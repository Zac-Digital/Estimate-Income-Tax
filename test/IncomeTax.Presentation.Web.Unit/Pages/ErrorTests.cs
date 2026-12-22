using IncomeTax.Presentation.Web.Pages;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Routing;

namespace IncomeTax.Presentation.Web.Unit.Pages;

public sealed class ErrorTests
{
    private static (Error Page, DefaultHttpContext Context) CreatePage()
    {
        DefaultHttpContext httpContext = new();
        CompiledPageActionDescriptor descriptor = new() { ViewEnginePath = "/Error" };
        PageContext pageContext = new(new ActionContext(httpContext, new RouteData(), descriptor));
        return (new Error { PageContext = pageContext }, httpContext);
    }

    [Fact]
    public void IsNotFound_Defaults_To_False_Before_Handler_Execution()
    {
        Error page = new();

        Assert.False(page.IsNotFound);
    }

    [Theory]
    [InlineData(399, 500, false)]
    [InlineData(400, 400, false)]
    [InlineData(404, 404, true)]
    [InlineData(405, 405, false)]
    [InlineData(500, 500, false)]
    [InlineData(599, 599, false)]
    [InlineData(600, 500, false)]
    [InlineData(null, 500, false)]
    public void OnGet_Sets_Expected_ResponseStatus_And_IsNotFound(
        int? routeStatusCode,
        int expectedStatusCode,
        bool expectedIsNotFound)
    {
        (Error page, DefaultHttpContext context) = CreatePage();

        page.OnGet(routeStatusCode);

        Assert.Equal(expectedStatusCode, context.Response.StatusCode);
        Assert.Equal(expectedIsNotFound, page.IsNotFound);
    }

    [Theory]
    [InlineData(400, 400, false)]
    [InlineData(404, 404, true)]
    [InlineData(null, 500, false)]
    public void OnPost_Delegates_To_OnGet(
        int? routeStatusCode,
        int expectedStatusCode,
        bool expectedIsNotFound)
    {
        (Error page, DefaultHttpContext context) = CreatePage();

        page.OnPost(routeStatusCode);

        Assert.Equal(expectedStatusCode, context.Response.StatusCode);
        Assert.Equal(expectedIsNotFound, page.IsNotFound);
    }
}
