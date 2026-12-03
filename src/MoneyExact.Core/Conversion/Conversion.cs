using System.Numerics;
using System.Collections.ObjectModel;

namespace MoneyExact;

public sealed class ExchangeRate
{
    public Currency Source { get; }
    public Currency Target { get; }
    public BigInteger Numerator { get; }
    public BigInteger Denominator { get; }
    public string? Identifier { get; }
    public DateTimeOffset? Timestamp { get; }
    private readonly IReadOnlyDictionary<string, string> _metadata;
    public IReadOnlyDictionary<string, string> Metadata => _metadata;

    private ExchangeRate(Currency source, Currency target, BigInteger numerator, BigInteger denominator,
        string? identifier, DateTimeOffset? timestamp, IReadOnlyDictionary<string, string>? metadata)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);
        if (numerator.Sign <= 0) throw new ArgumentOutOfRangeException(nameof(numerator), "Exchange-rate numerator must be positive.");
        if (denominator.Sign <= 0) throw new ArgumentOutOfRangeException(nameof(denominator), "Exchange-rate denominator must be positive.");
        var gcd = BigInteger.GreatestCommonDivisor(numerator, denominator);
        Numerator = numerator / gcd;
        Denominator = denominator / gcd;
        if (source.Identity.Equals(target.Identity) && (Numerator != BigInteger.One || Denominator != BigInteger.One))
            throw new ArgumentException("Identity currency conversion requires an exact rate of one.");
        Source = source;
        Target = target;
        Identifier = identifier;
        Timestamp = timestamp;
        _metadata = new ReadOnlyDictionary<string, string>(
            metadata is null
                ? new Dictionary<string, string>(StringComparer.Ordinal)
                : new Dictionary<string, string>(metadata, StringComparer.Ordinal));
    }

    public static ExchangeRate FromDecimal(decimal rate, Currency source, Currency target,
        string? identifier = null, DateTimeOffset? timestamp = null,
        IReadOnlyDictionary<string, string>? metadata = null)
    {
        if (rate <= 0m) throw new ArgumentOutOfRangeException(nameof(rate), "Exchange rate must be positive.");
        var exact = ExactRational.FromDecimal(rate);
        return new ExchangeRate(source, target, exact.Numerator, exact.Denominator, identifier, timestamp, metadata);
    }

    public static ExchangeRate FromRational(long numerator, long denominator, Currency source, Currency target,
        string? identifier = null, DateTimeOffset? timestamp = null,
        IReadOnlyDictionary<string, string>? metadata = null)
    {
        if (numerator <= 0) throw new ArgumentOutOfRangeException(nameof(numerator));
        if (denominator <= 0) throw new ArgumentOutOfRangeException(nameof(denominator));
        return new ExchangeRate(source, target, numerator, denominator, identifier, timestamp, metadata);
    }
}

public sealed class MoneyConversionResult
{
    public Money Original { get; }
    public Money Converted { get; }
    public ExchangeRate AppliedRate { get; }
    public RoundingMode RoundingMode { get; }

    public MoneyConversionResult(Money original, Money converted, ExchangeRate appliedRate, RoundingMode roundingMode)
    {
        Original = original;
        Converted = converted;
        AppliedRate = appliedRate;
        RoundingMode = roundingMode;
    }
}

public sealed class MoneyConverter
{
    public MoneyConversionResult Convert(Money amount, ExchangeRate rate, RoundingMode roundingMode)
    {
        amount.EnsureValid();
        ArgumentNullException.ThrowIfNull(rate);
        if (!amount.Currency.Identity.Equals(rate.Source.Identity))
            throw new CurrencyMismatchException(amount.Currency.Identity, rate.Source.Identity);
        if (roundingMode is < RoundingMode.Exact or > RoundingMode.Ceiling)
            throw new ArgumentOutOfRangeException(nameof(roundingMode));

        var numerator = (BigInteger)amount.MinorUnits * rate.Numerator *
            BigInteger.Pow(10, rate.Target.Definition.Precision);
        var denominator = rate.Denominator *
            BigInteger.Pow(10, rate.Source.Definition.Precision);
        var minor = Int128Arithmetic.RoundMinor(new ExactRational(numerator, denominator), roundingMode);
        var converted = new Money(minor, rate.Target);
        return new MoneyConversionResult(amount, converted, rate, roundingMode);
    }

    public MoneyConversionResult Convert(Money amount, ExchangeRate rate) =>
        Convert(amount, rate, RoundingMode.Exact);
}
