namespace IncomeTax.Application.Journey;

public sealed record JourneyValid
{
    public static JourneyValid Instance { get; } = new();

    private JourneyValid() { }
}

public sealed record JourneyRedirect(string Page);

public union JourneyValidationResult(JourneyValid, JourneyRedirect);
