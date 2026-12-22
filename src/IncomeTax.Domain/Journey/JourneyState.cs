using System.Text.Json.Serialization;

namespace IncomeTax.Domain.Journey;

public sealed record JourneyState(
    decimal? SalaryAmount = null,
    SalaryPeriod? SalaryPeriod = null,
    decimal? DaysWorked = null,
    decimal? HoursWorked = null,
    bool? OverStatePensionAge = null)
{
    public static JourneyState Empty { get; } = new();

    [JsonIgnore]
    public bool IsEmpty =>
        SalaryAmount is null &&
        SalaryPeriod is null &&
        DaysWorked is null &&
        HoursWorked is null &&
        OverStatePensionAge is null;

    public JourneyState WithSalary(decimal amount, SalaryPeriod period) =>
        this with
        {
            SalaryAmount = amount,
            SalaryPeriod = period,
            DaysWorked = period == Journey.SalaryPeriod.Day ? DaysWorked : null,
            HoursWorked = period == Journey.SalaryPeriod.Hour ? HoursWorked : null
        };
}
