using System.Globalization;

namespace IncomeTax.Application.Journey;

public static class JourneyDisplayFormatter
{
    private static readonly CultureInfo EnGbCulture = CultureInfo.GetCultureInfo("en-GB");

    public static string FormatSalary(decimal amount, string period)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(period);

        string formattedAmount = amount.ToString("C2", EnGbCulture);
        if (formattedAmount.EndsWith(".00", StringComparison.Ordinal))
        {
            formattedAmount = formattedAmount[..^3];
        }

        return $"{formattedAmount} {period}";
    }

    public static string FormatSalaryInput(decimal amount)
    {
        string formattedAmount = amount.ToString("0.00", CultureInfo.InvariantCulture);
        return formattedAmount.EndsWith(".00", StringComparison.Ordinal)
            ? formattedAmount[..^3]
            : formattedAmount;
    }

    public static string FormatDecimalMeasure(decimal value) =>
        value.ToString("0.##", CultureInfo.InvariantCulture);

    public static string FormatStatePension(bool overStatePensionAge) =>
        overStatePensionAge ? "Yes" : "No";
}
