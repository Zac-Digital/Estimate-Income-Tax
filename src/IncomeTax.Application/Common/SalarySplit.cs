using System.Globalization;

namespace IncomeTax.Application.Common;

public static class SalarySplit
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-GB");

    // Restrict currency parsing so negative signs, parentheses, and exponents are rejected.
    private const NumberStyles CurrencyStyles =
        NumberStyles.AllowCurrencySymbol | NumberStyles.AllowThousands | NumberStyles.AllowDecimalPoint;

    /// <summary>
    /// Splits a stored salary string (for example, "£32,768.64 a year" or "£2,048 every 4 weeks")
    /// into its positive numeric amount and pay period, or returns (null, null) if the value is malformed.
    /// </summary>
    public static (decimal? Amount, string? Period) Split(string? salary)
    {
        if (string.IsNullOrWhiteSpace(salary)) return (null, null);

        // Split on the first space: everything before it is the formatted currency amount,
        // and everything after it is the pay period (which may itself contain spaces).
        ReadOnlySpan<char> span = salary.AsSpan().Trim();
        int separatorIndex = span.IndexOf(' ');
        if (separatorIndex == -1) return (null, null);

        ReadOnlySpan<char> amountSpan = span[..separatorIndex];
        if (!decimal.TryParse(amountSpan, CurrencyStyles, Culture, out decimal amount) || amount <= 0)
            return (null, null);

        string period = span[(separatorIndex + 1)..].TrimStart().ToString();
        return (amount, period);
    }
}