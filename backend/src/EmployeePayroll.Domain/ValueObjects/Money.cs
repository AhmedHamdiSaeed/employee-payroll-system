namespace EmployeePayroll.Domain.ValueObjects;

/// <summary>
/// Represents a monetary amount with explicit currency and financial rounding rules.
/// Uses <see cref="MidpointRounding.AwayFromZero"/> to 2 decimal places for all financial operations.
/// </summary>
public readonly record struct Money : IComparable<Money>
{
    public const MidpointRounding StandardRounding = MidpointRounding.AwayFromZero;
    public const int DecimalPlaces = 2;

    public decimal Amount { get; }
    public string Currency { get; }

    private Money(decimal amount, string currency)
    {
        Amount = Round(amount);
        Currency = string.IsNullOrWhiteSpace(currency)
            ? throw new ArgumentException("Currency code is required.", nameof(currency))
            : currency.Trim().ToUpperInvariant();
    }

    public static Money Zero(string currency = "USD") => new(0m, currency);

    public static Money Of(decimal amount, string currency = "USD") => new(amount, currency);

    public static decimal Round(decimal value) =>
        Math.Round(value, DecimalPlaces, StandardRounding);

    public Money Add(Money other)
    {
        EnsureSameCurrency(other);
        return new Money(Amount + other.Amount, Currency);
    }

    public Money Subtract(Money other)
    {
        EnsureSameCurrency(other);
        return new Money(Amount - other.Amount, Currency);
    }

    public Money Multiply(decimal factor) => new(Amount * factor, Currency);

    public static Money Min(Money left, Money right)
    {
        left.EnsureSameCurrency(right);
        return left.Amount <= right.Amount ? left : right;
    }

    public static Money operator +(Money left, Money right) => left.Add(right);
    public static Money operator -(Money left, Money right) => left.Subtract(right);
    public static Money operator *(Money left, decimal factor) => left.Multiply(factor);
    public static bool operator <(Money left, Money right) => left.CompareTo(right) < 0;
    public static bool operator >(Money left, Money right) => left.CompareTo(right) > 0;
    public static bool operator <=(Money left, Money right) => left.CompareTo(right) <= 0;
    public static bool operator >=(Money left, Money right) => left.CompareTo(right) >= 0;

    public int CompareTo(Money other)
    {
        EnsureSameCurrency(other);
        return Amount.CompareTo(other.Amount);
    }

    private void EnsureSameCurrency(Money other)
    {
        if (!string.Equals(Currency, other.Currency, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Cannot perform monetary arithmetic across currencies '{Currency}' and '{other.Currency}'.");
        }
    }

    public override string ToString() => $"{Amount:F2} {Currency}";
}

