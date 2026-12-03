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
    {
        ArgumentNullException.ThrowIfNull(definitions);
        return CreateCore(IsoCurrencies.All.Concat(definitions), null);
    }

    public static CurrencyRegistry Create(IEnumerable<CurrencyDefinition> definitions)
    {
        return CreateCore(definitions, null);
    }

    public static CurrencyRegistry Create(
        IEnumerable<CurrencyDefinition> definitions,
        IReadOnlyDictionary<CurrencyId, int> defaultDenominationVersions)
    {
        ArgumentNullException.ThrowIfNull(defaultDenominationVersions);
        return CreateCore(definitions, defaultDenominationVersions);
    }

    private static CurrencyRegistry CreateCore(
        IEnumerable<CurrencyDefinition> definitions,
        IReadOnlyDictionary<CurrencyId, int>? defaultDenominationVersions)
    {
        ArgumentNullException.ThrowIfNull(definitions);
        var defaults = new Dictionary<string, CurrencyDefinition>(StringComparer.Ordinal);
        var exactComposite = new Dictionary<string, CurrencyDefinition>(StringComparer.Ordinal);
        var byIdentifier = new Dictionary<CurrencyId, List<CurrencyDefinition>>();
        foreach (var definition in definitions)
        {
            ArgumentNullException.ThrowIfNull(definition);
            var key = ExactKey(definition.Id, definition.DenominationVersion);
            if (exactComposite.TryGetValue(key, out var existing))
            {
                if (!SameDefinition(existing, definition))
                    throw new ArgumentException(
                        $"Conflicting currency definitions for '{definition.Id}' denomination version {definition.DenominationVersion}.",
                        nameof(definitions));
                continue;
            }

            exactComposite[key] = definition;
            if (!byIdentifier.TryGetValue(definition.Id, out var versions))
                byIdentifier.Add(definition.Id, versions = new List<CurrencyDefinition>());
            versions.Add(definition);
        }

        foreach (var (id, versions) in byIdentifier)
        {
            CurrencyDefinition selected;
            if (defaultDenominationVersions is not null &&
                defaultDenominationVersions.TryGetValue(id, out var requestedVersion))
            {
                selected = versions.FirstOrDefault(definition => definition.DenominationVersion == requestedVersion)
                    ?? throw new ArgumentException(
                        $"Default denomination version {requestedVersion} is not registered for '{id}'.",
                        nameof(defaultDenominationVersions));
            }
            else if (versions.Count == 1)
            {
                selected = versions[0];
            }
            else
            {
                throw new ArgumentException(
                    $"Currency '{id}' has multiple denomination versions; specify an explicit default version.",
                    nameof(defaultDenominationVersions));
            }

            defaults.Add(id.Value, selected);
        }

        if (defaultDenominationVersions is not null)
        {
            foreach (var id in defaultDenominationVersions.Keys)
            {
                if (!byIdentifier.ContainsKey(id))
                    throw new ArgumentException($"Default currency '{id}' has no registered definitions.",
                        nameof(defaultDenominationVersions));
            }
        }

        return new CurrencyRegistry(exactComposite, defaults);
    }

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
