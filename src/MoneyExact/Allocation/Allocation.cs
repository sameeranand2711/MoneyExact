using System.Numerics;

namespace MoneyExact;

public interface IAllocationStrategy
{
    IReadOnlyList<Int128> Allocate(Money amount);
}

public sealed class MoneyAllocationResult
{
    public IReadOnlyList<Money> Allocations { get; }
    public MoneyAllocationResult(IReadOnlyList<Money> allocations) =>
        Allocations = Array.AsReadOnly(allocations.ToArray());
}

public static class MoneyAllocator
{
    public static IReadOnlyList<Money> Equal(Money amount, int recipients)
    {
        if (recipients <= 0) throw new ArgumentOutOfRangeException(nameof(recipients), "Recipient count must be positive.");
        return AllocateLargestRemainder(amount, Enumerable.Repeat(BigInteger.One, recipients).ToArray());
    }

    public static IReadOnlyList<Money> Weighted(Money amount, IEnumerable<decimal> weights)
    {
        ArgumentNullException.ThrowIfNull(weights);
        var exact = weights.Select(ExactRational.FromDecimal).ToArray();
        if (exact.Length == 0) throw new ArgumentException("At least one weight is required.", nameof(weights));
        if (exact.Any(w => w.Numerator.Sign < 0)) throw new ArgumentException("Weights cannot be negative.", nameof(weights));
        if (exact.All(w => w.Numerator.IsZero)) throw new ArgumentException("At least one weight must be positive.", nameof(weights));
        return WeightedByRational(amount, exact);
    }

    public static IReadOnlyList<Money> Percentage(Money amount, IEnumerable<decimal> percentages)
    {
        ArgumentNullException.ThrowIfNull(percentages);
        var exact = percentages.Select(ExactRational.FromDecimal).ToArray();
        if (exact.Length == 0) throw new ArgumentException("At least one percentage is required.", nameof(percentages));
        if (exact.Any(p => p.Numerator.Sign < 0)) throw new ArgumentException("Percentages cannot be negative.", nameof(percentages));
        var total = exact.Aggregate(new ExactRational(BigInteger.Zero, BigInteger.One), (sum, value) => sum.Add(value));
        if (total.Numerator != 100 || total.Denominator != 1)
            throw new ArgumentException("Percentages must total exactly 100.", nameof(percentages));
        return WeightedByRational(amount, exact);
    }

    public static IReadOnlyList<Money> Custom(Money amount, IAllocationStrategy strategy)
    {
        ArgumentNullException.ThrowIfNull(strategy);
        amount.EnsureValid();
        var amounts = strategy.Allocate(amount);
        if (amounts is null) throw new InvalidOperationException("The custom allocation strategy returned null.");
        var copy = amounts.ToArray();
        if (copy.Length == 0) throw new InvalidOperationException("The custom allocation strategy returned no allocations.");
        return ValidateCustom(amount, copy);
    }

    private static IReadOnlyList<Money> WeightedByRational(Money amount, ExactRational[] weights)
    {
        amount.EnsureValid();
        var weightsBig = weights.Select(w => w.Numerator).ToArray();
        var denominators = weights.Select(w => w.Denominator).ToArray();
        var common = LeastCommonMultiple(denominators);
        var integerWeights = weights.Select((w, i) => w.Numerator * (common / w.Denominator)).ToArray();
        return AllocateLargestRemainder(amount, integerWeights);
    }

    private static IReadOnlyList<Money> AllocateLargestRemainder(Money amount, BigInteger[] weights)
    {
        amount.EnsureValid();
        if (weights.Length == 0) throw new ArgumentException("At least one recipient is required.", nameof(weights));
        if (weights.Any(w => w.Sign < 0)) throw new ArgumentException("Weights cannot be negative.", nameof(weights));
        var weightTotal = weights.Aggregate(BigInteger.Zero, (sum, w) => sum + w);
        if (weightTotal.IsZero) throw new ArgumentException("At least one weight must be positive.", nameof(weights));

        var negative = amount.MinorUnits < 0;
        var magnitude = negative ? -(BigInteger)amount.MinorUnits : (BigInteger)amount.MinorUnits;
        var whole = new BigInteger[weights.Length];
        var remainders = new BigInteger[weights.Length];
        var distributed = BigInteger.Zero;
        for (var i = 0; i < weights.Length; i++)
        {
            if (weights[i].IsZero) continue;
            var product = magnitude * weights[i];
            whole[i] = product / weightTotal;
            remainders[i] = product % weightTotal;
            distributed += whole[i];
        }
        var remaining = magnitude - distributed;
        var order = Enumerable.Range(0, weights.Length)
            .Where(i => !weights[i].IsZero)
            .OrderByDescending(i => remainders[i])
            .ThenBy(i => i)
            .ToArray();
        var index = 0;
        while (remaining > 0)
        {
            whole[order[index % order.Length]]++;
            remaining -= BigInteger.One;
            index++;
        }

        var result = new Money[weights.Length];
        for (var i = 0; i < result.Length; i++)
        {
            var value = negative ? -whole[i] : whole[i];
            result[i] = new Money(Int128Arithmetic.CheckedFromBigInteger(value), amount.Currency);
        }
        ValidateConservation(amount, result);
        return Array.AsReadOnly(result);
    }

    private static IReadOnlyList<Money> ValidateCustom(Money amount, Int128[] values)
    {
        amount.EnsureValid();
        var result = new Money[values.Length];
        var total = BigInteger.Zero;
        for (var i = 0; i < values.Length; i++)
        {
            result[i] = new Money(values[i], amount.Currency);
            total += (BigInteger)values[i];
        }
        if (total != (BigInteger)amount.MinorUnits)
            throw new InvalidOperationException("Custom allocation does not conserve the original monetary total.");
        if (amount.MinorUnits > 0 && values.Any(v => v < 0))
            throw new InvalidOperationException("A positive total cannot produce negative custom allocations.");
        if (amount.MinorUnits < 0 && values.Any(v => v > 0))
            throw new InvalidOperationException("A negative total cannot produce positive custom allocations.");
        if (amount.MinorUnits == 0 && values.Any(v => v != 0))
            throw new InvalidOperationException("A zero total can only produce zero custom allocations.");
        return Array.AsReadOnly(result);
    }

    private static void ValidateConservation(Money amount, Money[] allocations)
    {
        var total = allocations.Aggregate(BigInteger.Zero, (sum, m) => sum + (BigInteger)m.MinorUnits);
        if (total != (BigInteger)amount.MinorUnits)
            throw new InvalidOperationException("Allocation failed to conserve the original monetary total.");
    }

    private static BigInteger LeastCommonMultiple(IEnumerable<BigInteger> denominators)
    {
        var lcm = BigInteger.One;
        foreach (var denominator in denominators)
            lcm = lcm * (denominator / BigInteger.GreatestCommonDivisor(lcm, denominator));
        return lcm;
    }
}
