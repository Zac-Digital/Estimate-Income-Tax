using IncomeTax.Application.Session;
using IncomeTax.Domain.Journey;
using Microsoft.AspNetCore.Http;

namespace IncomeTax.Application.Unit.Session;

public sealed class SessionServiceTests
{
    private readonly SessionService _sessionService;

    public SessionServiceTests()
    {
        HttpContextAccessor accessor = new()
        {
            HttpContext = new DefaultHttpContext
            {
                Session = new MockSession()
            }
        };

        _sessionService = new SessionService(accessor);
    }

    [Fact]
    public void Update_And_Get_When_Stage_Is_Stored_Returns_Value()
    {
        _sessionService.Update(JourneyStage.Salary, "£32,768 a year");

        string? value = _sessionService.Get(JourneyStage.Salary);

        Assert.Equal("£32,768 a year", value);
    }

    [Fact]
    public void Get_When_Stage_Is_Not_Stored_Returns_Null()
    {
        string? value = _sessionService.Get(JourneyStage.StatePension);

        Assert.Null(value);
    }

    [Fact]
    public void Remove_When_Stage_Is_Stored_Deletes_Value()
    {
        _sessionService.Update(JourneyStage.HowManyDaysWorked, "5");

        _sessionService.Remove(JourneyStage.HowManyDaysWorked);

        Assert.Null(_sessionService.Get(JourneyStage.HowManyDaysWorked));
    }

    [Fact]
    public void Get_When_HttpContext_Is_Null_Throws_InvalidOperationException()
    {
        SessionService sessionService = new(new HttpContextAccessor { HttpContext = null });

        Assert.Throws<InvalidOperationException>(() => sessionService.Get(JourneyStage.Salary));
    }
}
