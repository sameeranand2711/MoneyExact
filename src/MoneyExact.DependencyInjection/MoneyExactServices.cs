using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MoneyExact;

public interface IMoneyAllocator
{
    IReadOnlyList<Money> AllocateEqual(Money amount, int recipients);
    IReadOnlyList<Money> AllocateWeighted(Money amount, IEnumerable<decimal> weights);
    IReadOnlyList<Money> AllocatePercentage(Money amount, IEnumerable<decimal> percentages);
    IReadOnlyList<Money> AllocateCustom(Money amount, IAllocationStrategy strategy);
}

public interface IMoneyConverter
{
    MoneyConversionResult Convert(Money amount, ExchangeRate rate);
    MoneyConversionResult Convert(Money amount, ExchangeRate rate, RoundingMode roundingMode);
}

public static class MoneyExactServiceCollectionExtensions
{
    public static IServiceCollection AddMoneyExact(this IServiceCollection services) =>
        AddMoneyExact(services, configure: null);

    public static IServiceCollection AddMoneyExact(
        this IServiceCollection services,
        Action<MoneyExactOptions>? configure)
    {
        ArgumentNullException.ThrowIfNull(services);

        var options = new MoneyExactOptions();
        configure?.Invoke(options);
        var configuration = options.BuildConfiguration();

        var previousDescriptor = services.LastOrDefault(
            descriptor => descriptor.ServiceType == typeof(MoneyExactRegistrationConfiguration));
        if (previousDescriptor is not null)
        {
            var previous = (MoneyExactRegistrationConfiguration)previousDescriptor.ImplementationInstance!;
            if (!previous.IsEquivalentTo(configuration))
                throw new InvalidOperationException("MoneyExact has already been registered with a conflicting configuration.");
            return services;
        }

        services.AddSingleton(configuration);
        services.TryAddSingleton(configuration.Registry);
        foreach (var strategy in configuration.AllocationStrategies)
            services.AddSingleton(typeof(IAllocationStrategy), strategy);
        services.TryAddSingleton<IMoneyAllocator, DefaultMoneyAllocator>();
        services.TryAddSingleton<MoneyConverter>();
        services.TryAddSingleton<IMoneyConverter>(
            provider => new DefaultMoneyConverter(provider.GetRequiredService<MoneyConverter>()));
        services.TryAddSingleton<MoneyJsonConverter>(
            provider => new MoneyJsonConverter(provider.GetRequiredService<CurrencyRegistry>()));

        return services;
    }
}

internal sealed class DefaultMoneyAllocator : IMoneyAllocator
{
    public IReadOnlyList<Money> AllocateEqual(Money amount, int recipients) =>
        MoneyAllocator.Equal(amount, recipients);

    public IReadOnlyList<Money> AllocateWeighted(Money amount, IEnumerable<decimal> weights) =>
        MoneyAllocator.Weighted(amount, weights);

    public IReadOnlyList<Money> AllocatePercentage(Money amount, IEnumerable<decimal> percentages) =>
        MoneyAllocator.Percentage(amount, percentages);

    public IReadOnlyList<Money> AllocateCustom(Money amount, IAllocationStrategy strategy) =>
        MoneyAllocator.Custom(amount, strategy);
}

internal sealed class DefaultMoneyConverter(MoneyConverter converter) : IMoneyConverter
{
    public MoneyConversionResult Convert(Money amount, ExchangeRate rate) =>
        converter.Convert(amount, rate);

    public MoneyConversionResult Convert(Money amount, ExchangeRate rate, RoundingMode roundingMode) =>
        converter.Convert(amount, rate, roundingMode);
}
