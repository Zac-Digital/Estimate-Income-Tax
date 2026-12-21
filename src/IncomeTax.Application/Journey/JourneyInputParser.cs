using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.RegularExpressions;
using IncomeTax.Domain.Journey;

namespace IncomeTax.Application.Journey;

public static partial class JourneyInputParser
{
    private static readonly decimal MinSalaryAmount = 0.01m;
    private static readonly decimal MaxSalaryAmount = 9_999_999.99m;
    private static readonly decimal MinMeasure = 0.01m;
    private const int MaxDecimalPlaces = 2;

    private static readonly DecimalMeasureSpec DaysWorkedSpec = new(
        7m,
        "Enter how many days a week you usually work",
        "Days worked a week must be a number, like 5 or 3.5",
        "Days worked a week must have 2 decimal places or fewer, like 3.5",
        "Days worked a week must be between 0.01 and 7");

    private static readonly DecimalMeasureSpec HoursWorkedSpec = new(
        168m,
        "Enter how many hours a week you usually work",
        "Hours worked a week must be a number, like 40 or 37.5",
        "Hours worked a week must have 2 decimal places or fewer, like 37.5",
        "Hours worked a week must be between 0.01 and 168");

    private const NumberStyles DecimalNumberStyles =
        NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;

    public static bool TryParseSalaryAmount(
        string? raw,
        out decimal amount,
        [NotNullWhen(false)] out string? errorMessage)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            amount = 0m;
            errorMessage = "Enter your gross income";
            return false;
        }

        string trimmed = raw.Trim();
        Match match = SalaryAmountRegex().Match(trimmed);
        if (!match.Success)
        {
            amount = 0m;
            errorMessage = "Gross amount must be a number, like 35000 or 18.50";
            return false;
        }

        if (match.Groups["frac"].Length > MaxDecimalPlaces)
        {
            amount = 0m;
            errorMessage = "Gross amount must have 2 decimal places or fewer, like 18.50";
            return false;
        }

        string normalised = trimmed
            .Replace("£", string.Empty, StringComparison.Ordinal)
            .Replace(",", string.Empty, StringComparison.Ordinal);

        if (!decimal.TryParse(normalised, DecimalNumberStyles, CultureInfo.InvariantCulture, out decimal parsed))
        {
            amount = 0m;
            errorMessage = normalised.StartsWith('-')
                ? "Gross amount must be £0.01 or more"
                : "Gross amount must be £9,999,999.99 or less";
            return false;
        }

        if (parsed < MinSalaryAmount)
        {
            amount = 0m;
            errorMessage = "Gross amount must be £0.01 or more";
            return false;
        }

        if (parsed > MaxSalaryAmount)
        {
            amount = 0m;
            errorMessage = "Gross amount must be £9,999,999.99 or less";
            return false;
        }

        amount = parsed;
        errorMessage = null;
        return true;
    }

    public static bool TryParseSalaryPeriod(
        string? raw,
        [NotNullWhen(true)] out string? period,
        [NotNullWhen(false)] out string? errorMessage)
    {
        if (!string.IsNullOrWhiteSpace(raw))
        {
            string trimmed = raw.Trim();
            period = trimmed switch
            {
                SalaryPeriod.Year => SalaryPeriod.Year,
                SalaryPeriod.Month => SalaryPeriod.Month,
                SalaryPeriod.EveryFourWeeks => SalaryPeriod.EveryFourWeeks,
                SalaryPeriod.Week => SalaryPeriod.Week,
                SalaryPeriod.Day => SalaryPeriod.Day,
                SalaryPeriod.Hour => SalaryPeriod.Hour,
                _ => null
            };

            if (period is not null)
            {
                errorMessage = null;
                return true;
            }
        }

        period = null;
        errorMessage = "Select how often you are paid this amount";
        return false;
    }

    public static bool TryParseDaysWorked(
        string? raw,
        out decimal days,
        [NotNullWhen(false)] out string? errorMessage) =>
        TryParseDecimalMeasure(raw, DaysWorkedSpec, out days, out errorMessage);

    public static bool TryParseHoursWorked(
        string? raw,
        out decimal hours,
        [NotNullWhen(false)] out string? errorMessage) =>
        TryParseDecimalMeasure(raw, HoursWorkedSpec, out hours, out errorMessage);

    public static bool TryParseStatePension(
        string? raw,
        out bool overStatePensionAge,
        [NotNullWhen(false)] out string? errorMessage)
    {
        if (!string.IsNullOrWhiteSpace(raw))
        {
            string trimmed = raw.Trim();
            if (string.Equals(trimmed, "true", StringComparison.OrdinalIgnoreCase))
            {
                overStatePensionAge = true;
                errorMessage = null;
                return true;
            }

            if (string.Equals(trimmed, "false", StringComparison.OrdinalIgnoreCase))
            {
                overStatePensionAge = false;
                errorMessage = null;
                return true;
            }
        }

        overStatePensionAge = false;
        errorMessage = "Select yes if you are over the State Pension age";
        return false;
    }

    private static bool TryParseDecimalMeasure(
        string? raw,
        DecimalMeasureSpec spec,
        out decimal value,
        [NotNullWhen(false)] out string? errorMessage)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            value = 0m;
            errorMessage = spec.MissingMessage;
            return false;
        }

        string trimmed = raw.Trim();
        Match match = DecimalMeasureRegex().Match(trimmed);
        if (!match.Success)
        {
            value = 0m;
            errorMessage = spec.MalformedMessage;
            return false;
        }

        if (match.Groups["frac"].Length > MaxDecimalPlaces)
        {
            value = 0m;
            errorMessage = spec.TooManyDecimalPlacesMessage;
            return false;
        }

        if (!decimal.TryParse(trimmed, DecimalNumberStyles, CultureInfo.InvariantCulture, out decimal parsed) ||
            parsed < MinMeasure ||
            parsed > spec.MaxValue)
        {
            value = 0m;
            errorMessage = spec.OutOfRangeMessage;
            return false;
        }

        value = parsed;
        errorMessage = null;
        return true;
    }

    [GeneratedRegex(@"^(?:-£|£-|-|£)?(?:[1-9][0-9]{0,2}(?:,[0-9]{3})+|[0-9]+)(?:\.(?<frac>[0-9]+))?$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex SalaryAmountRegex();

    [GeneratedRegex(@"^-?[0-9]+(?:\.(?<frac>[0-9]+))?$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex DecimalMeasureRegex();

    private sealed record DecimalMeasureSpec(
        decimal MaxValue,
        string MissingMessage,
        string MalformedMessage,
        string TooManyDecimalPlacesMessage,
        string OutOfRangeMessage);
}
