using IncomeTax.Application.Journey;
using IncomeTax.Domain.Journey;

namespace IncomeTax.Application.Unit.Journey;

public sealed class JourneyInputParserTests
{
    public static TheoryData<string, decimal> ValidSalaryAmounts => new()
    {
        { "0.01", 0.01m },
        { "£0.01", 0.01m },
        { "18.5", 18.5m },
        { "£18.50", 18.50m },
        { "35000", 35000m },
        { "50,000", 50000m },
        { "£50,000.00", 50000.00m },
        { "9999999.99", 9999999.99m },
        { "£9,999,999.99", 9999999.99m },
        { "  £1,234.56  ", 1234.56m },
        { "100.00", 100.00m }
    };

    [Theory]
    [MemberData(nameof(ValidSalaryAmounts))]
    public void TryParseSalaryAmount_When_Input_Is_Valid_Returns_True_With_Amount(string raw, decimal expectedAmount)
    {
        bool parsed = JourneyInputParser.TryParseSalaryAmount(raw, out decimal amount, out string? errorMessage);

        Assert.True(parsed);
        Assert.Equal(expectedAmount, amount);
        Assert.Null(errorMessage);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\r\n")]
    public void TryParseSalaryAmount_When_Input_Is_Missing_Returns_Missing_Error(string? raw)
    {
        bool parsed = JourneyInputParser.TryParseSalaryAmount(raw, out decimal amount, out string? errorMessage);

        Assert.False(parsed);
        Assert.Equal(0m, amount);
        Assert.Equal("Enter your gross income", errorMessage);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("1e2")]
    [InlineData("+100")]
    [InlineData("£+100")]
    [InlineData("1,2.5")]
    [InlineData("1,23")]
    [InlineData("1,2345")]
    [InlineData("1234,567")]
    [InlineData("0,500")]
    [InlineData("00,100")]
    [InlineData("0,000")]
    [InlineData("-0,500")]
    [InlineData("£0,500")]
    [InlineData("££10")]
    [InlineData("--10")]
    [InlineData("-£-10")]
    [InlineData("£-£10")]
    [InlineData(".5")]
    [InlineData("100.")]
    [InlineData("£")]
    [InlineData("-")]
    [InlineData("-£")]
    [InlineData("£-")]
    [InlineData("$100")]
    [InlineData("١٢٣")]
    [InlineData("١٢٣.١٢٣")]
    [InlineData("１００")]
    public void TryParseSalaryAmount_When_Input_Is_Malformed_Returns_Malformed_Error(string raw)
    {
        bool parsed = JourneyInputParser.TryParseSalaryAmount(raw, out decimal amount, out string? errorMessage);

        Assert.False(parsed);
        Assert.Equal(0m, amount);
        Assert.Equal("Gross amount must be a number, like 35000 or 18.50", errorMessage);
    }

    [Theory]
    [InlineData("100.000")]
    [InlineData("18.555")]
    [InlineData("0.001")]
    [InlineData("0.000")]
    [InlineData("-10.123")]
    [InlineData("10000000.001")]
    [InlineData("999999999999999999999999999999.999")]
    public void TryParseSalaryAmount_When_Input_Has_More_Than_Two_Decimal_Places_Returns_Precision_Error_Before_Range(string raw)
    {
        bool parsed = JourneyInputParser.TryParseSalaryAmount(raw, out decimal amount, out string? errorMessage);

        Assert.False(parsed);
        Assert.Equal(0m, amount);
        Assert.Equal("Gross amount must have 2 decimal places or fewer, like 18.50", errorMessage);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("0.00")]
    [InlineData("£0")]
    [InlineData("-0.01")]
    [InlineData("-10")]
    [InlineData("-£10")]
    [InlineData("£-10")]
    [InlineData("-1,000.50")]
    [InlineData("-999999999999999999999999999999")]
    [InlineData("-£999999999999999999999999999999")]
    public void TryParseSalaryAmount_When_Input_Is_Zero_Negative_Or_Negative_Overflow_Returns_Minimum_Error(string raw)
    {
        bool parsed = JourneyInputParser.TryParseSalaryAmount(raw, out decimal amount, out string? errorMessage);

        Assert.False(parsed);
        Assert.Equal(0m, amount);
        Assert.Equal("Gross amount must be £0.01 or more", errorMessage);
    }

    [Theory]
    [InlineData("10000000")]
    [InlineData("10000000.00")]
    [InlineData("£10,000,000")]
    [InlineData("999999999999999999999999999999")]
    [InlineData("£999,999,999,999,999,999,999,999,999,999")]
    public void TryParseSalaryAmount_When_Input_Exceeds_Maximum_Or_Overflows_Returns_Maximum_Error(string raw)
    {
        bool parsed = JourneyInputParser.TryParseSalaryAmount(raw, out decimal amount, out string? errorMessage);

        Assert.False(parsed);
        Assert.Equal(0m, amount);
        Assert.Equal("Gross amount must be £9,999,999.99 or less", errorMessage);
    }

    [Theory]
    [InlineData(SalaryPeriod.Year, SalaryPeriod.Year)]
    [InlineData(SalaryPeriod.Month, SalaryPeriod.Month)]
    [InlineData(SalaryPeriod.EveryFourWeeks, SalaryPeriod.EveryFourWeeks)]
    [InlineData(SalaryPeriod.Week, SalaryPeriod.Week)]
    [InlineData(SalaryPeriod.Day, SalaryPeriod.Day)]
    [InlineData(SalaryPeriod.Hour, SalaryPeriod.Hour)]
    [InlineData(" a year ", SalaryPeriod.Year)]
    public void TryParseSalaryPeriod_When_Input_Is_Valid_Returns_True_With_Period(string raw, string expectedPeriod)
    {
        bool parsed = JourneyInputParser.TryParseSalaryPeriod(raw, out string? period, out string? errorMessage);

        Assert.True(parsed);
        Assert.Equal(expectedPeriod, period);
        Assert.Null(errorMessage);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("A YEAR")]
    [InlineData("A Year")]
    [InlineData("0")]
    [InlineData("yearly")]
    [InlineData("invalid")]
    public void TryParseSalaryPeriod_When_Input_Is_Invalid_Returns_Period_Error(string? raw)
    {
        bool parsed = JourneyInputParser.TryParseSalaryPeriod(raw, out string? period, out string? errorMessage);

        Assert.False(parsed);
        Assert.Null(period);
        Assert.Equal("Select how often you are paid this amount", errorMessage);
    }

    public static TheoryData<string, decimal> ValidDaysWorked => new()
    {
        { "1", 1m },
        { "1.00", 1.00m },
        { "1.01", 1.01m },
        { "3.50", 3.50m },
        { "5.00", 5.00m },
        { "7", 7m },
        { "7.00", 7.00m },
        { "  3.5  ", 3.5m }
    };

    [Theory]
    [MemberData(nameof(ValidDaysWorked))]
    public void TryParseDaysWorked_When_Input_Is_Valid_Returns_True_With_Days(string raw, decimal expectedDays)
    {
        bool parsed = JourneyInputParser.TryParseDaysWorked(raw, out decimal days, out string? errorMessage);

        Assert.True(parsed);
        Assert.Equal(expectedDays, days);
        Assert.Null(errorMessage);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void TryParseDaysWorked_When_Input_Is_Missing_Returns_Missing_Error(string? raw)
    {
        bool parsed = JourneyInputParser.TryParseDaysWorked(raw, out decimal days, out string? errorMessage);

        Assert.False(parsed);
        Assert.Equal(0m, days);
        Assert.Equal("Enter how many days a week you usually work", errorMessage);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("1e1")]
    [InlineData("+3")]
    [InlineData("3,5")]
    [InlineData(".5")]
    [InlineData("5.")]
    [InlineData("--3")]
    [InlineData("£3")]
    [InlineData("٥")]
    [InlineData("٥.١٢٣")]
    [InlineData("５")]
    public void TryParseDaysWorked_When_Input_Is_Malformed_Returns_Malformed_Error(string raw)
    {
        bool parsed = JourneyInputParser.TryParseDaysWorked(raw, out decimal days, out string? errorMessage);

        Assert.False(parsed);
        Assert.Equal(0m, days);
        Assert.Equal("Days worked a week must be a number, like 5 or 3.5", errorMessage);
    }

    [Theory]
    [InlineData("3.555")]
    [InlineData("5.000")]
    [InlineData("0.001")]
    [InlineData("-1.000")]
    [InlineData("8.001")]
    [InlineData("999999999999999999999999999999.999")]
    public void TryParseDaysWorked_When_Input_Has_More_Than_Two_Decimal_Places_Returns_Precision_Error_Before_Range(string raw)
    {
        bool parsed = JourneyInputParser.TryParseDaysWorked(raw, out decimal days, out string? errorMessage);

        Assert.False(parsed);
        Assert.Equal(0m, days);
        Assert.Equal("Days worked a week must have 2 decimal places or fewer, like 3.5", errorMessage);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("0.00")]
    [InlineData("0.01")]
    [InlineData("0.5")]
    [InlineData("0.99")]
    [InlineData("-0.01")]
    [InlineData("-1")]
    [InlineData("7.01")]
    [InlineData("8")]
    [InlineData("999999999999999999999999999999")]
    [InlineData("-999999999999999999999999999999")]
    public void TryParseDaysWorked_When_Input_Is_Out_Of_Range_Or_Overflows_Returns_Range_Error(string raw)
    {
        bool parsed = JourneyInputParser.TryParseDaysWorked(raw, out decimal days, out string? errorMessage);

        Assert.False(parsed);
        Assert.Equal(0m, days);
        Assert.Equal("Days worked a week must be between 1 and 7", errorMessage);
    }

    public static TheoryData<string, decimal> ValidHoursWorked => new()
    {
        { "1", 1m },
        { "1.00", 1.00m },
        { "1.01", 1.01m },
        { "37.50", 37.50m },
        { "40.00", 40.00m },
        { "168", 168m },
        { "168.00", 168.00m },
        { "  37.5  ", 37.5m }
    };

    [Theory]
    [MemberData(nameof(ValidHoursWorked))]
    public void TryParseHoursWorked_When_Input_Is_Valid_Returns_True_With_Hours(string raw, decimal expectedHours)
    {
        bool parsed = JourneyInputParser.TryParseHoursWorked(raw, out decimal hours, out string? errorMessage);

        Assert.True(parsed);
        Assert.Equal(expectedHours, hours);
        Assert.Null(errorMessage);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void TryParseHoursWorked_When_Input_Is_Missing_Returns_Missing_Error(string? raw)
    {
        bool parsed = JourneyInputParser.TryParseHoursWorked(raw, out decimal hours, out string? errorMessage);

        Assert.False(parsed);
        Assert.Equal(0m, hours);
        Assert.Equal("Enter how many hours a week you usually work", errorMessage);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("4e1")]
    [InlineData("+40")]
    [InlineData("37,5")]
    [InlineData(".5")]
    [InlineData("40.")]
    [InlineData("--40")]
    [InlineData("£40")]
    [InlineData("٤٠")]
    [InlineData("٤٠.١٢٣")]
    [InlineData("４０")]
    public void TryParseHoursWorked_When_Input_Is_Malformed_Returns_Malformed_Error(string raw)
    {
        bool parsed = JourneyInputParser.TryParseHoursWorked(raw, out decimal hours, out string? errorMessage);

        Assert.False(parsed);
        Assert.Equal(0m, hours);
        Assert.Equal("Hours worked a week must be a number, like 40 or 37.5", errorMessage);
    }

    [Theory]
    [InlineData("37.555")]
    [InlineData("40.000")]
    [InlineData("0.001")]
    [InlineData("-1.000")]
    [InlineData("200.001")]
    [InlineData("999999999999999999999999999999.999")]
    public void TryParseHoursWorked_When_Input_Has_More_Than_Two_Decimal_Places_Returns_Precision_Error_Before_Range(string raw)
    {
        bool parsed = JourneyInputParser.TryParseHoursWorked(raw, out decimal hours, out string? errorMessage);

        Assert.False(parsed);
        Assert.Equal(0m, hours);
        Assert.Equal("Hours worked a week must have 2 decimal places or fewer, like 37.5", errorMessage);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("0.00")]
    [InlineData("0.01")]
    [InlineData("0.5")]
    [InlineData("0.99")]
    [InlineData("-0.01")]
    [InlineData("-1")]
    [InlineData("168.01")]
    [InlineData("180")]
    [InlineData("999999999999999999999999999999")]
    [InlineData("-999999999999999999999999999999")]
    public void TryParseHoursWorked_When_Input_Is_Out_Of_Range_Or_Overflows_Returns_Range_Error(string raw)
    {
        bool parsed = JourneyInputParser.TryParseHoursWorked(raw, out decimal hours, out string? errorMessage);

        Assert.False(parsed);
        Assert.Equal(0m, hours);
        Assert.Equal("Hours worked a week must be between 1 and 168", errorMessage);
    }

    [Theory]
    [InlineData("true", true)]
    [InlineData("TRUE", true)]
    [InlineData("  true  ", true)]
    [InlineData("false", false)]
    [InlineData("FALSE", false)]
    [InlineData("  false  ", false)]
    public void TryParseStatePension_When_Input_Is_Valid_Returns_True_With_Boolean(string raw, bool expected)
    {
        bool parsed = JourneyInputParser.TryParseStatePension(raw, out bool overStatePensionAge, out string? errorMessage);

        Assert.True(parsed);
        Assert.Equal(expected, overStatePensionAge);
        Assert.Null(errorMessage);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("yes")]
    [InlineData("no")]
    [InlineData("1")]
    [InlineData("0")]
    [InlineData("invalid")]
    public void TryParseStatePension_When_Input_Is_Invalid_Returns_Error(string? raw)
    {
        bool parsed = JourneyInputParser.TryParseStatePension(raw, out bool overStatePensionAge, out string? errorMessage);

        Assert.False(parsed);
        Assert.False(overStatePensionAge);
        Assert.Equal("Select yes if you are over the State Pension age", errorMessage);
    }
}
