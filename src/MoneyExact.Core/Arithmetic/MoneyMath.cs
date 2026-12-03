using System.Numerics;

namespace MoneyExact;

public static class MoneyMath
{
    public static Money Add(Money left, Money right)
    {
        EnsureCompatible(left, right);
        return new Money(Int128Arithmetic.Add(left.MinorUnits, right.MinorUnits), left.Currency);
    }

    public static Money Subtract(Money left, Money right)
    {
        EnsureCompatible(left, right);
        checked { return new Money(left.MinorUnits - right.MinorUnits, left.Currency); }
    }

    public static Money Negate(Money amount)
    {
        amount.EnsureValid();
        return new Money(Int128Arithmetic.Negate(amount.MinorUnits), amount.Currency);
    }

    public static Money Abs(Money amount)
    {
        amount.EnsureValid();
        return new Money(Int128Arithmetic.Absolute(amount.MinorUnits), amount.Currency);
    }

    public static Money Multiply(Money amount, decimal factor)
        => Multiply(amount, factor, RoundingMode.Exact);

    public static Money Multiply(Money amount, decimal factor, RoundingMode roundingMode)
    {
        amount.EnsureValid();
        return MultiplyMinor(amount, ExactRational.FromDecimal(factor), roundingMode);
    }

    public static Money Divide(Money amount, decimal divisor)
        => Divide(amount, divisor, RoundingMode.Exact);

    public static Money Divide(Money amount, decimal divisor, RoundingMode roundingMode)
    {
        amount.EnsureValid();
        if (divisor == 0m) throw new DivideByZeroException("The monetary divisor cannot be zero.");
        var factor = ExactRational.FromDecimal(divisor);
        var rational = new ExactRational((BigInteger)amount.MinorUnits * factor.Denominator, factor.Numerator);
        var minor = Int128Arithmetic.RoundMinor(rational, roundingMode);
        return new Money(minor, amount.Currency);
    }

    public static Money Percentage(Money amount, decimal percent)
        => Percentage(amount, percent, RoundingMode.Exact);

    public static Money Percentage(Money amount, decimal percent, RoundingMode roundingMode)
    {
        amount.EnsureValid();
        var percentExact = ExactRational.FromDecimal(percent);
        var rational = new ExactRational((BigInteger)amount.MinorUnits * percentExact.Numerator,
            percentExact.Denominator * 100);
        var minor = Int128Arithmetic.RoundMinor(rational, roundingMode);
        return new Money(minor, amount.Currency);
    }

    private static Money MultiplyMinor(Money amount, ExactRational factor, RoundingMode roundingMode)
    {
        var rational = new ExactRational((BigInteger)amount.MinorUnits * factor.Numerator, factor.Denominator);
        var minor = Int128Arithmetic.RoundMinor(rational, roundingMode);
        return new Money(minor, amount.Currency);
    }

    public static Money Sum(IEnumerable<Money> values, Currency currency)
    {
        ArgumentNullException.ThrowIfNull(currency);
        var total = BigInteger.Zero;
        foreach (var value in values)
        {
            value.EnsureValid();
            if (!value.Currency.Identity.Equals(currency.Identity))
                throw new CurrencyMismatchException(currency.Identity, value.Currency.Identity);
            total += (BigInteger)value.MinorUnits;
        }
        return new Money(Int128Arithmetic.CheckedFromBigInteger(total), currency);
    }

    public static Money Sum(IEnumerable<Money> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        using var enumerator = values.GetEnumerator();
        if (!enumerator.MoveNext()) throw new InvalidOperationException("Currency cannot be inferred from an empty collection.");
        var first = enumerator.Current;
        first.EnsureValid();
        var total = (BigInteger)first.MinorUnits;
        while (enumerator.MoveNext())
        {
            var value = enumerator.Current;
            value.EnsureValid();
            if (!value.Currency.Identity.Equals(first.Currency.Identity))
                throw new CurrencyMismatchException(first.Currency.Identity, value.Currency.Identity);
            total += (BigInteger)value.MinorUnits;
        }
        return new Money(Int128Arithmetic.CheckedFromBigInteger(total), first.Currency);
    }

    public static Money Min(Money left, Money right)
    {
        EnsureCompatible(left, right);
        return left.MinorUnits <= right.MinorUnits ? left : right;
    }

    public static Money Max(Money left, Money right)
    {
        EnsureCompatible(left, right);
        return left.MinorUnits >= right.MinorUnits ? left : right;
    }

    public static Money Min(IEnumerable<Money> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        using var enumerator = values.GetEnumerator();
        if (!enumerator.MoveNext()) throw new ArgumentException("At least one monetary value is required.", nameof(values));
        var best = enumerator.Current;
        best.EnsureValid();
        while (enumerator.MoveNext())
        {
            var value = enumerator.Current;
            value.EnsureValid();
            if (!value.Currency.Identity.Equals(best.Currency.Identity))
                throw new CurrencyMismatchException(best.Currency.Identity, value.Currency.Identity);
            if (value.MinorUnits < best.MinorUnits) best = value;
        }
        return best;
    }

    public static Money Max(IEnumerable<Money> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        using var enumerator = values.GetEnumerator();
        if (!enumerator.MoveNext()) throw new ArgumentException("At least one monetary value is required.", nameof(values));
        var best = enumerator.Current;
        best.EnsureValid();
        while (enumerator.MoveNext())
        {
            var value = enumerator.Current;
            value.EnsureValid();
            if (!value.Currency.Identity.Equals(best.Currency.Identity))
                throw new CurrencyMismatchException(best.Currency.Identity, value.Currency.Identity);
            if (value.MinorUnits > best.MinorUnits) best = value;
        }
        return best;
    }

    public static void EnsureCompatible(Money left, Money right)
    {
        left.EnsureValid();
        right.EnsureValid();
        if (!left.Currency.Identity.Equals(right.Currency.Identity))
            throw new CurrencyMismatchException(left.Currency.Identity, right.Currency.Identity);
    }
}
