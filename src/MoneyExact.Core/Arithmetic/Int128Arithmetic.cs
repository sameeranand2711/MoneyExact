using System.Globalization;
using System.Numerics;

namespace MoneyExact;

internal static class Int128Arithmetic
{
    public static Int128 CheckedFromBigInteger(BigInteger value)
    {
        if (value < (BigInteger)Int128.MinValue || value > (BigInteger)Int128.MaxValue)
            throw new OverflowException("The monetary result exceeds the Int128 storage range.");
        return (Int128)value;
    }

    public static BigInteger ToBigInteger(Int128 value) => (BigInteger)value;

    public static Int128 RoundMinor(ExactRational rational, RoundingMode mode)
        => CheckedFromBigInteger(ExactRounding.Round(rational, mode));

    public static Int128 Add(Int128 left, Int128 right)
    {
        checked { return left + right; }
    }

    public static Int128 Negate(Int128 value)
    {
        checked { return -value; }
    }

    public static Int128 Absolute(Int128 value)
    {
        if (value == Int128.MinValue) throw new OverflowException("Absolute value of Int128.MinValue is outside the representable range.");
        return value < 0 ? checked(-value) : value;
    }
}
