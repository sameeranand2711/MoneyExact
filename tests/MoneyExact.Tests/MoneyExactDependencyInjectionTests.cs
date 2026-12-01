using Microsoft.Extensions.DependencyInjection;
using MoneyExact;

namespace MoneyExact.Tests;

public class MoneyExactDependencyInjectionTests
{
    [Fact]
    public void AddMoneyExact_RegistersConfiguredServicesAndJsonConverterIdempotently()
    {
        var id = CurrencyId.Parse("CUSTOM:DI:POINT");
        var definition = new CurrencyDefinition(id, "POINT", "DI Point", 2, symbol: "PT");
        var strategy = new SingleRecipientStrategy();
        var services = new ServiceCollection();

        services.AddMoneyExact(options =>
        {
            options.AddCurrency(definition);
            options.AddAllocationStrategy(strategy);
        });
        services.AddMoneyExact(options =>
        {
            options.AddCurrency(new CurrencyDefinition(id, "POINT", "DI Point", 2, symbol: "PT"));
            options.AddAllocationStrategy(strategy);
        });

        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(CurrencyRegistry));
        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(IMoneyAllocator));
        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(IMoneyConverter));
        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(MoneyJsonConverter));
        Assert.All(services.Where(descriptor =>
                descriptor.ServiceType == typeof(CurrencyRegistry) ||
                descriptor.ServiceType == typeof(IMoneyAllocator) ||
                descriptor.ServiceType == typeof(IMoneyConverter) ||
                descriptor.ServiceType == typeof(MoneyJsonConverter)),
            descriptor => Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime));

        using var provider = services.BuildServiceProvider();
        var registry = provider.GetRequiredService<CurrencyRegistry>();
        var point = registry.Resolve(id);
        Assert.Equal("USD", registry.Resolve("USD").Definition.Code);

        var amount = Money.FromMinorUnits(100, point);
        var allocator = provider.GetRequiredService<IMoneyAllocator>();
        Assert.Equal(new Int128[] { 34, 33, 33 },
            allocator.AllocateEqual(amount, 3).Select(value => value.MinorUnits).ToArray());
        Assert.Equal(new Int128[] { 100 },
            allocator.AllocateCustom(amount, provider.GetServices<IAllocationStrategy>().Single())
                .Select(value => value.MinorUnits).ToArray());

        var usd = registry.Resolve("USD");
        var inr = registry.Resolve("INR");
        var rate = ExchangeRate.FromDecimal(83.25m, usd, inr);
        Assert.Equal(8325, provider.GetRequiredService<IMoneyConverter>()
            .Convert(Money.FromMinorUnits(100, usd), rate).Converted.MinorUnits);

        var converter = provider.GetRequiredService<MoneyJsonConverter>();
        var jsonOptions = new System.Text.Json.JsonSerializerOptions();
        jsonOptions.Converters.Add(converter);
        var json = System.Text.Json.JsonSerializer.Serialize(amount, jsonOptions);
        Assert.Equal(amount, System.Text.Json.JsonSerializer.Deserialize<Money>(json, jsonOptions));
    }

    [Fact]
    public void AddMoneyExact_RejectsConflictingConfigurationAndPreservesConsumerReplacement()
    {
        var services = new ServiceCollection();
        var replacement = new ReplacementAllocator();
        services.AddSingleton<IMoneyAllocator>(replacement);
        services.AddMoneyExact();
        services.AddMoneyExact();

        using (var provider = services.BuildServiceProvider())
            Assert.Same(replacement, provider.GetRequiredService<IMoneyAllocator>());

        var conflict = new ServiceCollection();
        var firstId = CurrencyId.Parse("CUSTOM:DI:FIRST");
        var secondId = CurrencyId.Parse("CUSTOM:DI:SECOND");
        var firstRegistry = CurrencyRegistry.Create(new CurrencyDefinition(firstId, "FIRST", "First", 2));
        var secondRegistry = CurrencyRegistry.Create(new CurrencyDefinition(secondId, "SECOND", "Second", 2));
        conflict.AddMoneyExact(options => options.UseRegistry(firstRegistry));
        using (var provider = conflict.BuildServiceProvider())
            Assert.Same(firstRegistry, provider.GetRequiredService<CurrencyRegistry>());

        Assert.Throws<InvalidOperationException>(
            () => conflict.AddMoneyExact(options => options.UseRegistry(secondRegistry)));
        Assert.Single(conflict, descriptor => descriptor.ServiceType == typeof(CurrencyRegistry));
    }

    private sealed class SingleRecipientStrategy : IAllocationStrategy
    {
        public IReadOnlyList<Int128> Allocate(Money amount) => new[] { amount.MinorUnits };
    }

    private sealed class ReplacementAllocator : IMoneyAllocator
    {
        public IReadOnlyList<Money> AllocateEqual(Money amount, int recipients) => Array.Empty<Money>();
        public IReadOnlyList<Money> AllocateWeighted(Money amount, IEnumerable<decimal> weights) => Array.Empty<Money>();
        public IReadOnlyList<Money> AllocatePercentage(Money amount, IEnumerable<decimal> percentages) => Array.Empty<Money>();
        public IReadOnlyList<Money> AllocateCustom(Money amount, IAllocationStrategy strategy) => Array.Empty<Money>();
    }
}
