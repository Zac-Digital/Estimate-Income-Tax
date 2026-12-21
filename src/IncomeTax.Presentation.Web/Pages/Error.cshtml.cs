using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IncomeTax.Presentation.Web.Pages;

[IgnoreAntiforgeryToken]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class Error : PageModel
{
    public int ErrorStatusCode { get; private set; } = StatusCodes.Status500InternalServerError;

    public string Heading { get; private set; } = "Sorry, there is a problem with the service";

    public void OnGet(int? statusCode)
    {
        ErrorStatusCode = statusCode switch
        {
            StatusCodes.Status400BadRequest => StatusCodes.Status400BadRequest,
            StatusCodes.Status404NotFound => StatusCodes.Status404NotFound,
            StatusCodes.Status405MethodNotAllowed => StatusCodes.Status405MethodNotAllowed,
            _ => StatusCodes.Status500InternalServerError
        };

        Heading = ErrorStatusCode switch
        {
            StatusCodes.Status404NotFound => "Page not found",
            StatusCodes.Status400BadRequest or StatusCodes.Status405MethodNotAllowed => "There is a problem",
            _ => "Sorry, there is a problem with the service"
        };

        Response.StatusCode = ErrorStatusCode;
    }
}
