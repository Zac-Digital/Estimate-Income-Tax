using IncomeTax.Domain.Journey;

namespace IncomeTax.Application.Unit.Journey;

public sealed class JourneyStateTests
{
    [Fact]
    public void Empty_Has_IsEmpty_True()
    {
        Assert.True(JourneyState.Empty.IsEmpty);
    }

    [Fact]
    public void IsEmpty_Returns_False_When_Any_Property_Is_Set()
    {
        Assert.False(new JourneyState(SalaryAmount: 100m).IsEmpty);
        Assert.False(new JourneyState(SalaryPeriod: SalaryPeriod.Year).IsEmpty);
        Assert.False(new JourneyState(DaysWorked: 5m).IsEmpty);
        Assert.False(new JourneyState(HoursWorked: 40m).IsEmpty);
        Assert.False(new JourneyState(OverStatePensionAge: true).IsEmpty);
    }

    [Fact]
    public void WithSalary_When_Period_Is_Day_Preserves_Days_And_Evicts_Hours()
    {
        JourneyState initial = new(
            SalaryAmount: 20m,
            SalaryPeriod: SalaryPeriod.Hour,
            DaysWorked: 4m,
            HoursWorked: 37.5m,
            OverStatePensionAge: false);

        JourneyState updated = initial.WithSalary(450m, SalaryPeriod.Day);

        Assert.Equal(450m, updated.SalaryAmount);
        Assert.Equal(SalaryPeriod.Day, updated.SalaryPeriod);
        Assert.Equal(4m, updated.DaysWorked);
        Assert.Null(updated.HoursWorked);
        Assert.False(updated.OverStatePensionAge);
    }

    [Fact]
    public void WithSalary_When_Period_Is_Hour_Preserves_Hours_And_Evicts_Days()
    {
        JourneyState initial = new(
            SalaryAmount: 450m,
            SalaryPeriod: SalaryPeriod.Day,
            DaysWorked: 3.5m,
            HoursWorked: 37.5m,
            OverStatePensionAge: true);

        JourneyState updated = initial.WithSalary(18.50m, SalaryPeriod.Hour);

        Assert.Equal(18.50m, updated.SalaryAmount);
        Assert.Equal(SalaryPeriod.Hour, updated.SalaryPeriod);
        Assert.Null(updated.DaysWorked);
        Assert.Equal(37.5m, updated.HoursWorked);
        Assert.True(updated.OverStatePensionAge);
    }

    [Theory]
    [InlineData(SalaryPeriod.Year)]
    [InlineData(SalaryPeriod.Month)]
    [InlineData(SalaryPeriod.EveryFourWeeks)]
    [InlineData(SalaryPeriod.Week)]
    public void WithSalary_When_Period_Is_Core_Evicts_Both_Days_And_Hours(SalaryPeriod corePeriod)
    {
        JourneyState initial = new(
            SalaryAmount: 450m,
            SalaryPeriod: SalaryPeriod.Day,
            DaysWorked: 3.5m,
            HoursWorked: 37.5m,
            OverStatePensionAge: false);

        JourneyState updated = initial.WithSalary(50000m, corePeriod);

        Assert.Equal(50000m, updated.SalaryAmount);
        Assert.Equal(corePeriod, updated.SalaryPeriod);
        Assert.Null(updated.DaysWorked);
        Assert.Null(updated.HoursWorked);
        Assert.False(updated.OverStatePensionAge);
    }
}
