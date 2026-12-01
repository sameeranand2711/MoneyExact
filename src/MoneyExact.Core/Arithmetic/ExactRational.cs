using System.Globalization;
using System.Numerics;

namespace MoneyExact;

internal readonly record struct ExactRational
{
    public BigInteger Numerator { get; }
    public BigInteger Denominator { get; }
    public ExactRational(BigInteger numerator, BigInteger denominator)
    {
        if (denominator.IsZero) throw new DivideByZeroException("Rational denominator cannot be zero.");
        if (denominator.Sign < 0) { numerator = -numerator; denominator = -denominator; }
        var gcd = BigInteger.GreatestCommonDivisor(numerator.IsZero ? BigInteger.One : BigInteger.Abs(numerator), denominator);
        Numerator = numerator / gcd;
        Denominator = denominator / gcd;
    }

    public static ExactRational FromDecimal(decimal value)
    {
        var bits = decimal.GetBits(value);
        var low = (uint)bits[0];
        var mid = (uint)bits[1];
        var high = (uint)bits[2];
        var coefficient = new BigInteger(high) << 64;
        coefficient += ((BigInteger)mid << 32) + low;
        if ((bits[3] & unchecked((int)0x80000000)) != 0) coefficient = -coefficient;
        var scale = (bits[3] >> 16) & 0xff;
        return new ExactRational(coefficient, BigInteger.Pow(10, scale));
    }

    public static ExactRational FromInt128(Int128 value) => new(value >= 0 ? (BigInteger)value : -(BigInteger)(-(value)), BigInteger.One);

    public static ExactRational FromInt64(long value) => new(value, BigInteger.One);

    public static ExactRational Parse(string text)
    {
        if (text.Length == 0) throw new FormatException("Empty rational value.");
        if (text[0] == '+') text = text[1..];
        if (text.Length == 0) throw new FormatException("Malformed rational value.");
        var parts = text.Split('.');
        if (parts.Length > 2) throw new FormatException("Malformed rational value.");
        if (!parts.All(p => p.Length > 0 && p.All(c => c is >= '0' and <= '9')) &&
            !(parts.Length == 1 && text.Length > 0))
            throw new FormatException("Malformed rational value.");
        var negative = text.StartsWith("-", StringComparison.Ordinal);
        if (negative) text = text[1..];
        var sign = negative ? -BigInteger.One : BigInteger.One;
        if (text.Length == 0) throw new FormatException("Malformed rational value.");
        var integer = parts[0];
        if (!integer.All(c => c is >= '0' and <= '9')) throw new FormatException("Malformed rational value.");
        var numeratorText = integer + (parts.Length == 2 ? parts[1] : "");
        var numerator = BigInteger.Parse(numeratorText, NumberStyles.None, CultureInfo.InvariantCulture) * sign;
        var denominator = parts.Length == 2 ? BigInteger.Pow(10, parts[1].Length) : BigInteger.One;
        return new ExactRational(numerator, denominator);
    }

    public ExactRational Add(ExactRational other)
        => new(Numerator * other.Denominator + other.Numerator * Denominator, Denominator * other.Denominator);
    public ExactRational Multiply(ExactRational other)
        => new(Numerator * other.Numerator, Denominator * other.Denominator);
    public ExactRational Divide(ExactRational other)
        => new(Numerator * other.Denominator, Denominator * other.Numerator);
    public ExactRational Negate() => new(-Numerator, Denominator);
}
