namespace MoneyExact;

public sealed class MoneyExactOptions
{
    private CurrencyRegistry? _registry;
    private readonly List<CurrencyDefinition> _customCurrencies = new();
    private readonly List<IAllocationStrategy> _allocationStrategies = new();

    public bool IncludeStandardIsoCurrencies { get; set; } = true;
    public IReadOnlyList<CurrencyDefinition> CustomCurrencies => _customCurrencies;
    public IReadOnlyList<IAllocationStrategy> AllocationStrategies => _allocationStrategies;
    public CurrencyRegistry? Registry => _registry;

    public MoneyExactOptions AddCurrency(CurrencyDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        if (_registry is not null)
            throw new InvalidOperationException("Custom currency definitions cannot be combined with an existing registry.");
        _customCurrencies.Add(definition);
        return this;
    }

    public MoneyExactOptions UseRegistry(CurrencyRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        if (_customCurrencies.Count != 0)
            throw new InvalidOperationException("An existing registry cannot be combined with custom currency definitions.");
        if (_registry is not null && !ReferenceEquals(_registry, registry))
            throw new InvalidOperationException("Only one existing currency registry can be configured.");
        _registry = registry;
        IncludeStandardIsoCurrencies = false;
        return this;
    }

    public MoneyExactOptions AddAllocationStrategy(IAllocationStrategy strategy)
    {
        ArgumentNullException.ThrowIfNull(strategy);
        _allocationStrategies.Add(strategy);
        return this;
    }

    internal MoneyExactRegistrationConfiguration BuildConfiguration()
    {
        CurrencyRegistry registry;
        if (_registry is not null)
        {
            if (IncludeStandardIsoCurrencies || _customCurrencies.Count != 0)
                throw new InvalidOperationException("An existing registry is exclusive; use UseRegistry without adding other currencies.");
            registry = _registry;
        }
        else
        {
            var definitions = IncludeStandardIsoCurrencies
                ? IsoCurrencies.All.Concat(_customCurrencies)
                : _customCurrencies;
            registry = CurrencyRegistry.Create(definitions);
        }

        return new MoneyExactRegistrationConfiguration(
            IncludeStandardIsoCurrencies,
            _registry,
            _customCurrencies.ToArray(),
            _allocationStrategies.ToArray(),
            registry);
    }
}

internal sealed class MoneyExactRegistrationConfiguration(
    bool includeStandardIsoCurrencies,
    CurrencyRegistry? suppliedRegistry,
    CurrencyDefinition[] customCurrencies,
    IAllocationStrategy[] allocationStrategies,
    CurrencyRegistry registry)
{
    public CurrencyRegistry Registry { get; } = registry;
    public IReadOnlyList<IAllocationStrategy> AllocationStrategies { get; } = Array.AsReadOnly(allocationStrategies);

    public bool IsEquivalentTo(MoneyExactRegistrationConfiguration other) =>
        includeStandardIsoCurrencies == other.GetIncludeStandardIsoCurrencies() &&
        (suppliedRegistry is null && other.GetSuppliedRegistry() is null ||
         ReferenceEquals(suppliedRegistry, other.GetSuppliedRegistry())) &&
        customCurrencies.Length == other.GetCustomCurrencies().Length &&
        customCurrencies.Zip(other.GetCustomCurrencies()).All(pair => SameDefinition(pair.First, pair.Second)) &&
        allocationStrategies.Length == other.GetAllocationStrategies().Length &&
        allocationStrategies.Zip(other.GetAllocationStrategies()).All(pair => ReferenceEquals(pair.First, pair.Second));

    private bool GetIncludeStandardIsoCurrencies() => includeStandardIsoCurrencies;
    private CurrencyRegistry? GetSuppliedRegistry() => suppliedRegistry;
    private CurrencyDefinition[] GetCustomCurrencies() => customCurrencies;
    private IAllocationStrategy[] GetAllocationStrategies() => allocationStrategies;

    private static bool SameDefinition(CurrencyDefinition left, CurrencyDefinition right) =>
        left.Id == right.Id &&
        left.Code == right.Code &&
        left.IsoNumericCode == right.IsoNumericCode &&
        left.Name == right.Name &&
        left.Symbol == right.Symbol &&
        left.Precision == right.Precision &&
        left.DenominationVersion == right.DenominationVersion &&
        left.Metadata.Count == right.Metadata.Count &&
        left.Metadata.OrderBy(pair => pair.Key, StringComparer.Ordinal)
            .SequenceEqual(right.Metadata.OrderBy(pair => pair.Key, StringComparer.Ordinal));
}
