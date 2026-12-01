using System.Collections.Immutable;

namespace MoneyExact;

public sealed class CurrencyRegistry
{
    private readonly IReadOnlyDictionary<string, CurrencyDefinition> _exact;
    private readonly IReadOnlyDictionary<string, CurrencyDefinition> _default;

    private CurrencyRegistry(IReadOnlyDictionary<string, CurrencyDefinition> exact,
        IReadOnlyDictionary<string, CurrencyDefinition> defaultValues)
    {
        _exact = exact;
        _default = defaultValues;
    }

    public static CurrencyRegistry Create(params CurrencyDefinition[] definitions)
        => Create((IEnumerable<CurrencyDefinition>)IsoCurrencies.All.Concat(definitions));

    public static CurrencyRegistry Create(IEnumerable<CurrencyDefinition> definitions)
    {
        var defaults = new Dictionary<string, CurrencyDefinition>(StringComparer.Ordinal);
        var exactComposite = new Dictionary<string, CurrencyDefinition>(StringComparer.Ordinal);
        foreach (var definition in definitions)
        {
            var key = ExactKey(definition.Id, definition.DenominationVersion);
            if (exactComposite.TryGetValue(key, out var existing) &&
                existing.Precision != definition.Precision)
                throw new ArgumentException("Conflicting precision for the same identifier and denomination version.");
            exactComposite[key] = definition;
            var defaultKey = definition.Id.Value;
            if (defaults.TryGetValue(defaultKey, out var current))
            {
                if (current.Precision == definition.Precision &&
                    current.DenominationVersion != definition.DenominationVersion)
                    throw new ArgumentException($"Currency {defaultKey} has ambiguous default denomination versions.");
            }
            else defaults[defaultKey] = definition;
        }
        return new CurrencyRegistry(exactComposite, defaults);
    }

    public Currency Resolve(CurrencyId id)
    {
        if (!_default.TryGetValue(id.Value, out var definition))
            throw new KeyNotFoundException($"Unknown currency '{id}'.");
        return new Currency(definition);
    }

    public Currency Resolve(string identifier)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identifier);
        var normalized = identifier.Trim();
        if (!normalized.Contains(':')) normalized = "ISO:" + normalized.ToUpperInvariant();
        return Resolve(CurrencyId.Parse(normalized));
    }

    public Currency Resolve(CurrencyId id, int denominationVersion)
    {
        if (!_exact.TryGetValue(ExactKey(id, denominationVersion), out var definition))
            throw new KeyNotFoundException($"Unknown currency '{id}' denomination version {denominationVersion}.");
        return new Currency(definition);
    }

    private static string ExactKey(CurrencyId id, int version) => id.Value + "|" + version.ToString(System.Globalization.CultureInfo.InvariantCulture);

}
