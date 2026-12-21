using IncomeTax.Domain.Journey;
using IncomeTax.Presentation.Web.Pages;
using Microsoft.AspNetCore.Mvc;

namespace IncomeTax.Presentation.Web.Unit.Pages;

public sealed class IndexModelTests
{
    [Fact]
    public void OnPost_Redirects_To_Salary()
    {
        IndexModel page = new();

        IActionResult result = page.OnPost();

        RedirectToPageResult redirect = Assert.IsType<RedirectToPageResult>(result);
        Assert.Equal(nameof(JourneyStage.Salary), redirect.PageName);
    }
}
