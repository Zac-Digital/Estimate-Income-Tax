using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IncomeTax.Presentation.Web.Pages;

// ASP.NET Core preserves POST on error re-execution; Error is read-only and follows Microsoft's Razor Pages template pattern.
#pragma warning disable S4502
[IgnoreAntiforgeryToken]
#pragma warning restore S4502
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class Error : PageModel
{
    public bool IsNotFound { get; private set; }

    public void OnGet(int? statusCode)
    {
        int resolvedStatusCode = statusCode is >= 400 and <= 599
            ? statusCode.Value
            : StatusCodes.Status500InternalServerError;

        IsNotFound = resolvedStatusCode == StatusCodes.Status404NotFound;
        Response.StatusCode = resolvedStatusCode;
    }

    public void OnPost(int? statusCode) => OnGet(statusCode);
}
