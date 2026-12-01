using System.Numerics;

namespace MoneyExact;

public enum RoundingMode
{
    Exact,
    NearestMidpointToEven,
    NearestMidpointAwayFromZero,
    NearestMidpointTowardsZero,
    TowardsZero,
    AwayFromZero,
    Floor,
    Ceiling
}

public static class MoneyRounding
{
    public static Money Round(Money amount, int decimalPlaces, RoundingMode mode)
    {
        amount.EnsureValid();
        if (decimalPlaces is < 0 or > 18) throw new ArgumentOutOfRangeException(nameof(decimalPlaces));
        if (mode is < RoundingMode.Exact or > RoundingMode.Ceiling)
            throw new ArgumentOutOfRangeException(nameof(mode));
        if (decimalPlaces >= amount.Currency.Definition.Precision)
            throw new ArgumentOutOfRangeException(nameof(decimalPlaces), "Only rounding to a lower precision is supported.");
        var scaleSource = BigInteger.Pow(10, amount.Currency.Definition.Precision);
        var scaleDrop = BigInteger.Pow(10, amount.Currency.Definition.Precision - decimalPlaces);
        var rational = new ExactRational((BigInteger)amount.MinorUnits, scaleDrop);
        var rounded = ExactRounding.Round(rational, mode);
        var minor = Int128Arithmetic.CheckedFromBigInteger(rounded * scaleDrop);
        return new Money(minor, amount.Currency);
    }

    internal static long ValidateDisplayPrecision(int precision) =>
        precision is >= 0 and <= 18 ? precision : throw new ArgumentOutOfRangeException(nameof(precision));
}

internal static class ExactRounding
{
    public static BigInteger Round(ExactRational value, RoundingMode mode)
    {
        if (mode is < RoundingMode.Exact or > RoundingMode.Ceiling)
            throw new ArgumentOutOfRangeException(nameof(mode));
        if (value.Numerator.IsZero) return BigInteger.Zero;
        var numerator = value.Numerator;
        var denominator = value.Denominator;
        if (denominator.IsZero) throw new DivideByZeroException();

        var negative = numerator.Sign < 0;
        var absNumerator = BigInteger.Abs(numerator);
        var quotient = BigInteger.DivRem(absNumerator, denominator, out var remainder);
        if (remainder.IsZero) return negative ? -quotient : quotient;
        if (mode == RoundingMode.Exact) throw new ArithmeticException("The result has a fractional minor-unit amount.");

        if (mode == RoundingMode.TowardsZero)
            return negative ? -quotient : quotient;
        if (mode == RoundingMode.AwayFromZero)
            return negative ? -(quotient + BigInteger.One) : quotient + BigInteger.One;
        if (mode == RoundingMode.Floor)
            return negative ? -(quotient + BigInteger.One) : quotient;
        if (mode == RoundingMode.Ceiling)
            return negative ? -quotient : quotient + BigInteger.One;

        var twiceRemainder = remainder * 2;
        var compare = twiceRemainder.CompareTo(denominator);
        var increment = false;
        if (compare > 0) increment = true;
        else if (compare == 0)
        {
            if (mode == RoundingMode.NearestMidpointAwayFromZero) increment = true;
            else if (mode == RoundingMode.NearestMidpointTowardsZero) increment = false;
            else increment = !quotient.IsEven;
        }
        if (!increment) return negative ? -quotient : quotient;
        return negative ? -(quotient + BigInteger.One) : quotient + BigInteger.One;
    }
}
