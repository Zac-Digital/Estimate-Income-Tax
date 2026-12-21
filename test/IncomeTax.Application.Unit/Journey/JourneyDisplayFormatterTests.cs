using IncomeTax.Application.Common;
using IncomeTax.Application.Journey;
using IncomeTax.Domain.Journey;

namespace IncomeTax.Application.Unit.Journey;

public sealed class JourneyDisplayFormatterTests
{
    public static TheoryData<decimal, string, string> FormattedSalaries => new()
    {
        { 50000m, SalaryPeriod.Year, "£50,000 a year" },
        { 50000.00m, SalaryPeriod.Year, "£50,000 a year" },
        { 450m, SalaryPeriod.Day, "£450 a day" },
        { 18.5m, SalaryPeriod.Hour, "£18.50 an hour" },
        { 18.50m, SalaryPeriod.Hour, "£18.50 an hour" },
        { 0.01m, SalaryPeriod.Year, "£0.01 a year" },
        { 32768.64m, SalaryPeriod.EveryFourWeeks, "£32,768.64 every 4 weeks" },
        { 9999999.99m, SalaryPeriod.Year, "£9,999,999.99 a year" }
    };

    [Theory]
    [MemberData(nameof(FormattedSalaries))]
    public void FormatSalary_Formats_Currency_And_RoundTrips_With_SalarySplit(
        decimal amount,
        string period,
        string expected)
    {
        string formatted = JourneyDisplayFormatter.FormatSalary(amount, period);

        Assert.Equal(expected, formatted);

        (decimal? splitAmount, string? splitPeriod) = SalarySplit.Split(formatted);
        Assert.Equal(amount, splitAmount);
        Assert.Equal(period, splitPeriod);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void FormatSalary_When_Period_Is_NullOrWhiteSpace_Throws_ArgumentException(string? period)
    {
        ArgumentException exception = Assert.ThrowsAny<ArgumentException>(() =>
            JourneyDisplayFormatter.FormatSalary(50000m, period!));

        Assert.Equal("period", exception.ParamName);
    }

    public static TheoryData<decimal, string> FormattedSalaryInputs => new()
    {
        { 450m, "450" },
        { 50000.00m, "50000" },
        { 18.5m, "18.50" },
        { 18.50m, "18.50" },
        { 0.01m, "0.01" },
        { 32768.64m, "32768.64" },
        { 9999999.99m, "9999999.99" }
    };

    [Theory]
    [MemberData(nameof(FormattedSalaryInputs))]
    public void FormatSalaryInput_Strips_Trailing_Zero_Pence_And_Preserves_Fractional_Pence(
        decimal amount,
        string expected)
    {
        string formatted = JourneyDisplayFormatter.FormatSalaryInput(amount);

        Assert.Equal(expected, formatted);
    }

    public static TheoryData<decimal, string> FormattedDecimalMeasures => new()
    {
        { 0.01m, "0.01" },
        { 3.50m, "3.5" },
        { 3.25m, "3.25" },
        { 5.00m, "5" },
        { 7m, "7" },
        { 37.50m, "37.5" },
        { 40.00m, "40" },
        { 168m, "168" }
    };

    [Theory]
    [MemberData(nameof(FormattedDecimalMeasures))]
    public void FormatDecimalMeasure_Trims_Insignificant_Trailing_Zeros(decimal value, string expected)
    {
        string formatted = JourneyDisplayFormatter.FormatDecimalMeasure(value);

        Assert.Equal(expected, formatted);
    }

    [Theory]
    [InlineData(true, "Yes")]
    [InlineData(false, "No")]
    public void FormatStatePension_Returns_Yes_Or_No(bool overStatePensionAge, string expected)
    {
        string formatted = JourneyDisplayFormatter.FormatStatePension(overStatePensionAge);

        Assert.Equal(expected, formatted);
    }
}
