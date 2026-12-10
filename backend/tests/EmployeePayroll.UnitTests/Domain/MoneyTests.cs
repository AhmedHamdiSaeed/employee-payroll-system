using EmployeePayroll.Domain.ValueObjects;
using FluentAssertions;

namespace EmployeePayroll.UnitTests.Domain;

public sealed class MoneyTests
{
    [Theory]
    [InlineData(10.125, 10.13)]
    [InlineData(10.135, 10.14)]
    [InlineData(10.124, 10.12)]
    [InlineData(100.005, 100.01)]
    public void Of_ShouldApplyMidpointAwayFromZeroRoundingToTwoDecimalPlaces(decimal input, decimal expected)
    {
        var money = Money.Of(input, "usd");

        money.Amount.Should().Be(expected);
        money.Currency.Should().Be("USD");
    }

    [Fact]
    public void ArithmeticOperations_WithDifferentCurrencies_ShouldThrowInvalidOperationException()
    {
        var usd = Money.Of(100m, "USD");
        var eur = Money.Of(50m, "EUR");

        var addAction = () => usd + eur;
        var subAction = () => usd - eur;

        addAction.Should().Throw<InvalidOperationException>();
        subAction.Should().Throw<InvalidOperationException>();
    }
}

