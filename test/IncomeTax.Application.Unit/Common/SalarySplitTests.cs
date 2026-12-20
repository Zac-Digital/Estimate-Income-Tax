using IncomeTax.Application.Common;

namespace IncomeTax.Application.Unit.Common;

public sealed class SalarySplitTests
{
    public static TheoryData<string, decimal, string> ValidSalaries => new()
    {
        { "£32,768 a year", 32768m, "a year" },
        { "£32,768.64 a year", 32768.64m, "a year" },
        { "£2048 a month", 2048m, "a month" },
        { "£2048.32 a month", 2048.32m, "a month" },
        { "£2048 every 4 weeks", 2048m, "every 4 weeks" },
        { "£2048.32 every 4 weeks", 2048.32m, "every 4 weeks" },
        { "£512 a week", 512m, "a week" },
        { "£512.16 a week", 512.16m, "a week" },
        { "£128 a day", 128m, "a day" },
        { "£128.80 a day", 128.80m, "a day" },
        { "£32 an hour", 32m, "an hour" },
        { "£32.40 an hour", 32.40m, "an hour" },
        { "£0.01 a year", 0.01m, "a year" },
        { "1 a year", 1m, "a year" },
        { " £100 a year ", 100m, "a year" },
        { "£100  a day", 100m, "a day" },
        { "£9007199254740993 a year", 9007199254740993m, "a year" }
    };

    [Theory]
    [MemberData(nameof(ValidSalaries))]
    public void Split_When_Salary_Is_Valid_Returns_Amount_And_Period(string salary, decimal expectedAmount,
        string expectedPeriod)
    {
        (decimal? Amount, string? Period) salarySplit = SalarySplit.Split(salary);

        Assert.Equal(expectedAmount, salarySplit.Amount);
        Assert.Equal(expectedPeriod, salarySplit.Period);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("    ")]
    public void Split_When_Salary_IsNullOrWhiteSpace_Returns_Null(string? salary)
    {
        (decimal? Amount, string? Period) salarySplit = SalarySplit.Split(salary);

        Assert.Null(salarySplit.Amount);
        Assert.Null(salarySplit.Period);
    }

    [Theory]
    [InlineData("£32,768")]
    [InlineData("£100 ")]
    [InlineData("abc a year")]
    [InlineData("$100 a year")]
    [InlineData("£0 a year")]
    [InlineData("-£100 a year")]
    [InlineData("(£100) a year")]
    [InlineData("£100- a year")]
    [InlineData("∞ a year")]
    [InlineData("NaN a year")]
    public void Split_When_Salary_Is_Malformed_Or_NonPositive_Returns_Null(string salary)
    {
        (decimal? Amount, string? Period) salarySplit = SalarySplit.Split(salary);

        Assert.Null(salarySplit.Amount);
        Assert.Null(salarySplit.Period);
    }
}
