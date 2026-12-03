using System.Text.Json;
using MoneyExact;

namespace MoneyExact.Tests;

public class MoneyExactTests
{
    [Fact]
    public void Group1_MoneyRepresentationAndLargeMajorUnit()
    {
        var registry = CurrencyRegistry.Create();
        var usd = registry.Resolve("USD");
        var jpy = registry.Resolve("JPY");
        Assert.Equal("123.45", Money.FromMinorUnits(12345, usd).ToMajorUnitString());
        Assert.Equal("123", Money.FromMinorUnits(123, jpy).ToMajorUnitString());
        Assert.Equal("0.00", Money.FromMinorUnits(0, usd).ToMajorUnitString());
        Assert.Throws<InvalidOperationException>(() => default(Money).ToMajorUnitString());
        Assert.Equal(Int128.MaxValue, Money.FromMinorUnits(Int128.MaxValue, usd).MinorUnits);
        Assert.Throws<OverflowException>(() => Money.FromMinorUnits(Int128.MaxValue, usd).ToDecimal());
        Assert.Equal(123.45m, Money.FromMinorUnits(12345, usd).ToDecimal());

        var unrepresentable = Money.ParseMajor("39614081257132168796771975167.50", usd);
        Assert.Throws<OverflowException>(() => unrepresentable.ToDecimal());
    }

    [Fact]
    public void Group2_CurrenciesAndRegistry()
    {
        var registry = CurrencyRegistry.Create();
        Assert.Equal(2, registry.Resolve("INR").Definition.Precision);
        Assert.Equal(0, registry.Resolve("JPY").Definition.Precision);
        Assert.Equal(3, registry.Resolve("KWD").Definition.Precision);
        Assert.Throws<KeyNotFoundException>(() => registry.Resolve("ZZZ"));

        var customId = CurrencyId.Parse("CUSTOM:EXAMPLE:POINT");
        var custom = new CurrencyDefinition(customId, "POINT", "Example Point", 8,
            symbol: "PT");
        var snapshot1 = CurrencyRegistry.Create(custom);
        var snapshot2 = CurrencyRegistry.Create(custom);
        var a = Money.FromMinorUnits(1, snapshot1.Resolve(customId));
        var b = Money.FromMinorUnits(1, snapshot2.Resolve(customId));
        Assert.Equal(a, b);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new CurrencyDefinition(customId, "POINT", "Example Point", 19));

        var conflict = new CurrencyDefinition(customId, "POINT", "Different Display Name", 8);
        Assert.Throws<ArgumentException>(() =>
            CurrencyRegistry.Create((IEnumerable<CurrencyDefinition>)new[] { custom, conflict }));

        var version1 = new CurrencyDefinition(customId, "POINT", "Point v1", 2, denominationVersion: 1);
        var version2 = new CurrencyDefinition(customId, "POINT", "Point v2", 3, denominationVersion: 2);
        var versions = new[] { version1, version2 };
        Assert.Throws<ArgumentException>(() =>
            CurrencyRegistry.Create((IEnumerable<CurrencyDefinition>)versions));

        var defaults = new Dictionary<CurrencyId, int> { [customId] = 2 };
        var versionedRegistry = CurrencyRegistry.Create(
            (IEnumerable<CurrencyDefinition>)versions, defaults);
        var reversedRegistry = CurrencyRegistry.Create(
            (IEnumerable<CurrencyDefinition>)versions.Reverse(), defaults);
        Assert.Equal(2, versionedRegistry.Resolve(customId).Identity.DenominationVersion);
        Assert.Equal(versionedRegistry.Resolve(customId).Identity, reversedRegistry.Resolve(customId).Identity);
        Assert.Equal(3, versionedRegistry.Resolve(customId, 2).Definition.Precision);
    }

    [Fact]
    public void Group3_ArithmeticAggregationAndPercentage()
    {
        var usd = CurrencyRegistry.Create().Resolve("USD");
        var a = Money.FromMinorUnits(100, usd);
        var b = Money.FromMinorUnits(-30, usd);
        Assert.Equal(70, MoneyMath.Add(a, b).MinorUnits);
        Assert.Equal(130, MoneyMath.Subtract(a, b).MinorUnits);
        Assert.Equal(2000, MoneyMath.Percentage(Money.FromMinorUnits(20000, usd), 10m).MinorUnits);
        Assert.Equal(450, MoneyMath.Multiply(Money.FromMinorUnits(300, usd), 1.5m).MinorUnits);
        Assert.Equal(150, MoneyMath.Divide(Money.FromMinorUnits(300, usd), 2m).MinorUnits);
        Assert.Equal(Money.FromMinorUnits(-30, usd), MoneyMath.Min(a, b));
        Assert.Equal(Money.FromMinorUnits(100, usd), MoneyMath.Max(a, b));
        Assert.Equal(70, MoneyMath.Sum(new[] { a, b }).MinorUnits);
        Assert.Equal(0, MoneyMath.Sum(Array.Empty<Money>(), usd).MinorUnits);

        var valuesWithInvalidTail = new[] { a, default(Money) };
        Assert.Throws<InvalidOperationException>(() => MoneyMath.Min(valuesWithInvalidTail));
        Assert.Throws<InvalidOperationException>(() => MoneyMath.Max(valuesWithInvalidTail));
    }

    [Fact]
    public void Group4_NumericBoundariesAndIntermediateArithmetic()
    {
        var usd = CurrencyRegistry.Create().Resolve("USD");
        Assert.Throws<OverflowException>(() => MoneyMath.Add(Money.FromMinorUnits(Int128.MaxValue, usd),
            Money.FromMinorUnits(1, usd)));
        Assert.Throws<OverflowException>(() => MoneyMath.Negate(Money.FromMinorUnits(Int128.MinValue, usd)));
        Assert.Throws<OverflowException>(() => MoneyMath.Abs(Money.FromMinorUnits(Int128.MinValue, usd)));
        Assert.Throws<DivideByZeroException>(() => MoneyMath.Divide(Money.FromMinorUnits(1, usd), 0m));
        var left = Money.FromMinorUnits(Int128.MaxValue, usd);
        var right = Money.FromMinorUnits(1, usd);
        Assert.Equal(Int128.MaxValue,
            MoneyMath.Sum(new[] { left, right, Money.FromMinorUnits(-1, usd) }).MinorUnits);
    }

    [Fact]
    public void Group5_CurrencyIncompatibility()
    {
        var registry = CurrencyRegistry.Create();
        var usd = registry.Resolve("USD");
        var inr = registry.Resolve("INR");
        Assert.NotEqual(Money.FromMinorUnits(100, usd), Money.FromMinorUnits(100, inr));
        Assert.Throws<CurrencyMismatchException>(() => MoneyMath.Add(
            Money.FromMinorUnits(100, usd), Money.FromMinorUnits(100, inr)));
        Assert.Throws<CurrencyMismatchException>(() => Money.FromMinorUnits(100, usd).CompareTo(
            Money.FromMinorUnits(100, inr)));
    }

    [Theory]
    [InlineData(21, RoundingMode.NearestMidpointToEven, 2)]
    [InlineData(25, RoundingMode.NearestMidpointToEven, 2)]
    [InlineData(29, RoundingMode.NearestMidpointToEven, 3)]
    [InlineData(-21, RoundingMode.NearestMidpointAwayFromZero, -2)]
    [InlineData(-25, RoundingMode.NearestMidpointAwayFromZero, -3)]
    [InlineData(25, RoundingMode.TowardsZero, 2)]
    [InlineData(-29, RoundingMode.Floor, -3)]
    [InlineData(21, RoundingMode.Ceiling, 3)]
    public void Group6_RoundingModes(int minorTenths, RoundingMode mode, int expected)
    {
        var id = CurrencyId.Parse("CUSTOM:TEST:TENTH");
        var definition = new CurrencyDefinition(id, "TENTH", "Tenth", 1);
        var currency = CurrencyRegistry.Create(definition).Resolve(id);
        var amount = Money.FromMinorUnits(minorTenths, currency);
        Assert.Equal(expected * 10, MoneyRounding.Round(amount, 0, mode).MinorUnits);
    }

    [Fact]
    public void Group7_AllocationConservationAndDeterminism()
    {
        var usd = CurrencyRegistry.Create().Resolve("USD");
        Assert.Equal(new long[] { 34, 33, 33 },
            MoneyAllocator.Equal(Money.FromMinorUnits(100, usd), 3).Select(m => (long)m.MinorUnits).ToArray());
        Assert.Equal(new long[] { -34, -33, -33 },
            MoneyAllocator.Equal(Money.FromMinorUnits(-100, usd), 3).Select(m => (long)m.MinorUnits).ToArray());
        Assert.Equal(new long[] { 1, 0, 0 },
            MoneyAllocator.Equal(Money.FromMinorUnits(1, usd), 3).Select(m => (long)m.MinorUnits).ToArray());
        Assert.Equal(100,
            MoneyAllocator.Weighted(Money.FromMinorUnits(100, usd), new[] { 1m, 1m, 1m })
                .Sum(m => (long)m.MinorUnits));
        Assert.Equal(new long[] { 0, 100 },
            MoneyAllocator.Weighted(Money.FromMinorUnits(100, usd), new[] { 0m, 1m })
                .Select(m => (long)m.MinorUnits).ToArray());
        Assert.Equal(100,
            MoneyAllocator.Percentage(Money.FromMinorUnits(100, usd), new[] { 50m, 50m })
                .Sum(m => (long)m.MinorUnits));
    }

    [Fact]
    public void Group8_CurrencyConversion()
    {
        var registry = CurrencyRegistry.Create();
        var usd = registry.Resolve("USD");
        var inr = registry.Resolve("INR");
        var rate = ExchangeRate.FromDecimal(83.25m, usd, inr, "INR-1");
        var result = new MoneyConverter().Convert(Money.FromMinorUnits(100, usd), rate);
        Assert.Equal(8325, result.Converted.MinorUnits);
        Assert.Equal("INR-1", result.AppliedRate.Identifier);

        var source = registry.Resolve("USD");
        var target = registry.Resolve("KWD");
        var rational = ExchangeRate.FromRational(1, 3, source, target);
        Assert.Equal(333, new MoneyConverter().Convert(
            Money.FromMinorUnits(100, source), rational, RoundingMode.NearestMidpointAwayFromZero).Converted.MinorUnits);
    }

    [Fact]
    public void Group9_CanonicalJson()
    {
        var registry = CurrencyRegistry.Create();
        var inr = registry.Resolve("INR");
        var converter = new MoneyJsonConverter(registry);
        var options = new JsonSerializerOptions();
        options.Converters.Add(converter);
        var money = Money.FromMinorUnits(Int128.MaxValue, inr);
        var json = JsonSerializer.Serialize(money, options);
        Assert.Contains("\"minorUnits\":\"170141183460469231731687303715884105727\"", json);
        var roundTrip = JsonSerializer.Deserialize<Money>(json, options);
        Assert.Equal(money, roundTrip);
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Money>(
            "{\"currency\":\"ISO:INR\",\"currency\":\"ISO:INR\",\"denominationVersion\":1,\"precision\":2,\"minorUnits\":\"1\"}", options));
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Money>(
            "{\"currency\":\"\",\"denominationVersion\":1,\"precision\":2,\"minorUnits\":\"1\"}", options));
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Money>(
            "{\"currency\":\"ISO:INR\",\"denominationVersion\":1,\"precision\":2,\"minorUnits\":\"\"}", options));

        Assert.False(MoneyParser.TryParseMinorUnits("", inr, out _));
        Assert.False(MoneyParser.TryParseMinorUnits("-001", inr, out _));
        Assert.Throws<FormatException>(() => MoneyParser.ParseMinorUnits("-001", inr));
        Assert.Throws<FormatException>(() => MoneyParser.ParseMinorUnits("", inr));
    }

    [Theory]
    [InlineData("1.2300", "123")]
    [InlineData("-1.23", "-123")]
    [InlineData("999999999999999999999999.99", "99999999999999999999999999")]
    public void Group10_ParsingAndFormatting(string text, string expected)
    {
        var inr = CurrencyRegistry.Create().Resolve("INR");
        var money = Money.ParseMajor(text, inr);
        Assert.Equal(Int128.Parse(expected), money.MinorUnits);
        Assert.Contains("INR", money.ToString());
    }

    [Fact]
    public void Metadata_IsDefensivelyCopiedAndCannotBeMutatedThroughReadOnlyApi()
    {
        var metadata = new Dictionary<string, string> { ["origin"] = "original" };
        var id = CurrencyId.Parse("CUSTOM:IMMUTABLE:DATA");
        var definition = new CurrencyDefinition(id, "DATA", "Immutable Data", 2, metadata: metadata);
        metadata["origin"] = "changed";
        Assert.Equal("original", definition.Metadata["origin"]);
        Assert.Throws<NotSupportedException>(() =>
            ((IDictionary<string, string>)definition.Metadata)["origin"] = "mutated");

        var registry = CurrencyRegistry.Create(definition);
        var usd = registry.Resolve("USD");
        var custom = registry.Resolve(id);
        var rateMetadata = new Dictionary<string, string> { ["provider"] = "original" };
        var rate = ExchangeRate.FromDecimal(2m, usd, custom, metadata: rateMetadata);
        rateMetadata["provider"] = "changed";
        Assert.Equal("original", rate.Metadata["provider"]);
        Assert.Throws<NotSupportedException>(() =>
            ((IDictionary<string, string>)rate.Metadata)["provider"] = "mutated");
    }
}
