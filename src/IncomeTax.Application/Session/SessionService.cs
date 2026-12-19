using System.Diagnostics.CodeAnalysis;
using IncomeTax.Domain.Journey;
using Microsoft.AspNetCore.Http;

namespace IncomeTax.Application.Session;

[ExcludeFromCodeCoverage(Justification = "Wrapper Class - Session Storage")]
public sealed class SessionService(IHttpContextAccessor accessor)
{
    private ISession Session =>
        accessor.HttpContext?.Session ?? throw new InvalidOperationException("No active HTTP context is available.");

    public void Update(JourneyStage stage, string value) =>
        Session.SetString(stage.ToString(), value);

    public string? Get(JourneyStage stage) =>
        Session.GetString(stage.ToString());

    public void Remove(JourneyStage stage) =>
        Session.Remove(stage.ToString());
}
