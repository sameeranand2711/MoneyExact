using System.Globalization;
using System.Numerics;

namespace MoneyExact;

public readonly struct Money : IEquatable<Money>, IComparable<Money>, IFormattable
{
    public Int128 MinorUnits { get; }
    public Currency Currency { get; }
    public bool IsValid => Currency is not null;

    public Money(Int128 minorUnits, Currency currency)
    {
        Currency = currency ?? throw new ArgumentNullException(nameof(currency));
        MinorUnits = minorUnits;
    }

    public static Money FromMinorUnits(Int128 minorUnits, Currency currency) => new(minorUnits, currency);

    public static Money FromMajorUnits(decimal majorUnits, Currency currency)
        => FromMajorUnits(majorUnits, currency, RoundingMode.Exact);

    public static Money FromMajorUnits(decimal majorUnits, Currency currency, RoundingMode roundingMode)
    {
        ArgumentNullException.ThrowIfNull(currency);
        var rational = ExactRational.FromDecimal(majorUnits);
        var scale = BigInteger.Pow(10, currency.Definition.Precision);
        var minor = Int128Arithmetic.RoundMinor(new ExactRational(rational.Numerator * scale, rational.Denominator), roundingMode);
        return new Money(minor, currency);
    }

    public static Money ParseMajor(string text, Currency currency)
        => ParseMajor(text, currency, RoundingMode.Exact);

    public static Money ParseMajor(string text, Currency currency, RoundingMode roundingMode)
    {
        ArgumentNullException.ThrowIfNull(currency);
        if (text is null) throw new ArgumentNullException(nameof(text));
        if (text.Length == 0) throw new FormatException("Monetary major-unit text is empty.");
        if (text[0] == '+') throw new FormatException("Leading plus signs are not accepted.");
        if (text.Contains(' ') || text.Contains('\t') || text.Contains('\r') || text.Contains('\n')) throw new FormatException("Whitespace is not accepted.");

        var split = text.Split('.');
        if (split.Length > 2) throw new FormatException("Malformed monetary major-unit text.");
        if (split[0].Length == 0 || (split[0] == "-" && split.Length > 0)) throw new FormatException("Malformed monetary major-unit text.");
        var negative = split[0].StartsWith("-", StringComparison.Ordinal);
        var integerText = negative ? split[0][1..] : split[0];
        if (integerText.Length == 0 || !integerText.All(c => c is >= '0' and <= '9')) throw new FormatException("Malformed monetary major-unit text.");
        var fraction = split.Length == 2 ? split[1] : "";
        if (split.Length == 2 && (fraction.Length == 0 || !fraction.All(c => c is >= '0' and <= '9'))) throw new FormatException("Malformed monetary major-unit text.");

        var digits = integerText + fraction;
        var numerator = BigInteger.Parse(digits, NumberStyles.None, CultureInfo.InvariantCulture);
        if (negative) numerator = -numerator;
        var denominator = BigInteger.Pow(10, fraction.Length);
        var scale = BigInteger.Pow(10, currency.Definition.Precision);
        var minorRational = new ExactRational(numerator * scale, denominator);
        var minor = Int128Arithmetic.RoundMinor(minorRational, roundingMode);
        return new Money(minor, currency);
    }

    public void EnsureValid()
    {
        if (!IsValid) throw new InvalidOperationException("The default or otherwise invalid Money value cannot be used.");
    }

    public string ToMajorUnitString()
    {
        EnsureValid();
        return FormatExactMajor(MinorUnits, Currency.Definition.Precision);
    }

    public decimal ToDecimal()
    {
        EnsureValid();
        var major = new ExactRational((BigInteger)MinorUnits, BigInteger.Pow(10, Currency.Definition.Precision));
        if (major.Denominator == BigInteger.One)
        {
            if (major.Numerator > (BigInteger)decimal.MaxValue || major.Numerator < (BigInteger)decimal.MinValue)
                throw new OverflowException("The exact major-unit value is outside decimal range.");
            return (decimal)major.Numerator;
        }
        if (major.Numerator > (BigInteger)decimal.MaxValue || major.Numerator < (BigInteger)decimal.MinValue)
            throw new OverflowException("The exact major-unit value is outside decimal range.");
        var numerator = major.Numerator;
        var denominator = major.Denominator;
        var scale = Currency.Definition.Precision;
        // Convert exactly only if decimal's 28/29 digit coefficient and scale can represent the value.
        var coefficient = numerator;
        while (coefficient != 0 && (coefficient.ToString(CultureInfo.InvariantCulture).TrimStart('-').Length > 29))
        {
            throw new OverflowException("The exact major-unit value is outside decimal range.");
        }
        try
        {
            var sign = numerator.Sign < 0 ? -1 : 1;
            var abs = BigInteger.Abs(numerator);
            var decimalCoefficient = (decimal)abs;
            if (sign < 0) decimalCoefficient = -decimalCoefficient;
            return decimalCoefficient / (decimal)denominator;
        }
        catch (OverflowException) { throw; }
    }

    internal static string FormatExactMajor(Int128 minorUnits, int precision)
    {
        var negative = minorUnits < 0;
        var magnitude = negative ? -(BigInteger)minorUnits : (BigInteger)minorUnits;
        var scale = BigInteger.Pow(10, precision);
        var quotient = BigInteger.DivRem(magnitude, scale, out var remainder);
        var integer = quotient.ToString(CultureInfo.InvariantCulture);
        if (precision == 0) return (negative ? "-" : "") + integer;
        var fraction = remainder.ToString("D" + precision, CultureInfo.InvariantCulture);
        if (fraction.Length < precision) fraction = fraction.PadLeft(precision, '0');
        return (negative ? "-" : "") + integer + "." + fraction;
    }

    public bool Equals(Money other) =>
        IsValid && other.IsValid
            ? MinorUnits == other.MinorUnits && Currency.Identity.Equals(other.Currency.Identity)
            : !IsValid && !other.IsValid;

    public override bool Equals(object? obj) => obj is Money other && Equals(other);

    public override int GetHashCode()
    {
        if (!IsValid) return 0;
        return HashCode.Combine(MinorUnits.GetHashCode(), Currency.Identity);
    }

    public int CompareTo(Money other)
    {
        EnsureValid();
        other.EnsureValid();
        if (!Currency.Identity.Equals(other.Currency.Identity))
            throw new CurrencyMismatchException(Currency.Identity, other.Currency.Identity);
        return MinorUnits.CompareTo(other.MinorUnits);
    }

    public static bool operator ==(Money left, Money right) => left.Equals(right);
    public static bool operator !=(Money left, Money right) => !left.Equals(right);
    public static bool operator <(Money left, Money right) => left.CompareTo(right) < 0;
    public static bool operator >(Money left, Money right) => left.CompareTo(right) > 0;
    public static bool operator <=(Money left, Money right) => left.CompareTo(right) <= 0;
    public static bool operator >=(Money left, Money right) => left.CompareTo(right) >= 0;

    public override string ToString() => IsValid
        ? Currency.Definition.Code + " " + ToMajorUnitString()
        : "<invalid Money>";
    public string ToString(string? format, IFormatProvider? formatProvider) =>
        IsValid ? ToMajorUnitString() : "<invalid Money>";
}
