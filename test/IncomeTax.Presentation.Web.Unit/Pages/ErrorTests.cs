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
    public void Defaults_To_500_Service_Problem_Before_Handler_Execution()
    {
        Error page = new();

        Assert.Equal(500, page.ErrorStatusCode);
        Assert.Equal("Sorry, there is a problem with the service", page.Heading);
    }

    [Theory]
    [InlineData(400, 400, "There is a problem")]
    [InlineData(404, 404, "Page not found")]
    [InlineData(405, 405, "There is a problem")]
    [InlineData(500, 500, "Sorry, there is a problem with the service")]
    [InlineData(418, 500, "Sorry, there is a problem with the service")]
    [InlineData(null, 500, "Sorry, there is a problem with the service")]
    public void OnGet_Sets_Expected_StatusCode_ResponseStatus_And_Heading(
        int? routeStatusCode,
        int expectedStatusCode,
        string expectedHeading)
    {
        (Error page, DefaultHttpContext context) = CreatePage();

        page.OnGet(routeStatusCode);

        Assert.Equal(expectedStatusCode, page.ErrorStatusCode);
        Assert.Equal(expectedStatusCode, context.Response.StatusCode);
        Assert.Equal(expectedHeading, page.Heading);
    }
}
