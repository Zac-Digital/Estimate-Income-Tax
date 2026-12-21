using IncomeTax.Presentation.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace IncomeTax.Presentation.Web.ViewComponents;

public sealed class ErrorSummaryViewComponent : ViewComponent
{
    public IViewComponentResult Invoke()
    {
        if (ViewData.ModelState.IsValid)
        {
            return Content(string.Empty);
        }

        List<ErrorSummaryItem> errors = [];
        foreach ((string key, ModelStateEntry entry) in ViewData.ModelState)
        {
            if (entry.Errors.Count == 0)
            {
                continue;
            }

            string message = entry.Errors[0].ErrorMessage;
            if (string.IsNullOrWhiteSpace(message))
            {
                continue;
            }

            errors.Add(new ErrorSummaryItem(ToFieldId(key), message));
        }

        return errors.Count == 0 ? Content(string.Empty) : View(errors);
    }

    private static string ToFieldId(string key) =>
        string.Concat(key.Select((ch, index) =>
            index > 0 && char.IsUpper(ch) ? $"-{char.ToLowerInvariant(ch)}" : char.ToLowerInvariant(ch).ToString()));
}
