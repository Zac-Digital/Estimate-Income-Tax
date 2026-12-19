using System.Globalization;

namespace IncomeTax.Application.Common;

public static class SalarySplit
{
    private static readonly CultureInfo UkCulture = CultureInfo.GetCultureInfo("en-GB");

    private const NumberStyles CurrencyStyles =
        NumberStyles.AllowCurrencySymbol | NumberStyles.AllowThousands | NumberStyles.AllowDecimalPoint;

    public static (decimal? Amount, string? Period) Split(string? salary)
    {
        if (string.IsNullOrWhiteSpace(salary)) return (null, null);

        ReadOnlySpan<char> span = salary.AsSpan().Trim();
        int separatorIndex = span.IndexOf(' ');
        if (separatorIndex == -1) return (null, null);

        ReadOnlySpan<char> amountSpan = span[..separatorIndex];
        if (!decimal.TryParse(amountSpan, CurrencyStyles, UkCulture, out decimal amount) || amount <= 0)
            return (null, null);

        string period = span[(separatorIndex + 1)..].TrimStart().ToString();
        return (amount, period);
    }
}