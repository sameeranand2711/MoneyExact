using System.Collections.ObjectModel;

namespace MoneyExact;

public readonly record struct CurrencyId
{
    public string Value { get; }
    public CurrencyKind Kind { get; }

    private CurrencyId(string value, CurrencyKind kind)
    {
        Value = value;
        Kind = kind;
    }

    public static CurrencyId Parse(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        var normalized = value.Trim().ToUpperInvariant();
        if (!TryParse(normalized, out var id))
            throw new FormatException($"Malformed canonical currency identifier '{value}'.");
        return id;
    }

    public static bool TryParse(string? value, out CurrencyId id)
    {
        id = default;
        if (string.IsNullOrEmpty(value)) return false;
        var parts = value.Split(':');
        if (parts.Length < 2) return false;
        CurrencyKind kind;
        if (parts[0].Equals("ISO", StringComparison.Ordinal)) kind = CurrencyKind.Iso;
        else if (parts[0].Equals("CUSTOM", StringComparison.Ordinal)) kind = CurrencyKind.Custom;
        else if (parts[0].Equals("SYNTHETIC", StringComparison.Ordinal)) kind = CurrencyKind.Synthetic;
        else return false;

        foreach (var part in parts)
        {
            if (part.Length == 0) return false;
            foreach (var c in part)
                if (!(char.IsAsciiLetterOrDigit(c) || c == '_' || c == '-')) return false;
        }
        var canonical = kind switch
        {
            CurrencyKind.Iso => "ISO:" + parts[1].ToUpperInvariant(),
            CurrencyKind.Custom => "CUSTOM:" + string.Join(":", parts.Skip(1)).ToUpperInvariant(),
            CurrencyKind.Synthetic => "SYNTHETIC:" + string.Join(":", parts.Skip(1)).ToUpperInvariant(),
            _ => ""
        };
        id = new CurrencyId(canonical, kind);
        return kind == CurrencyKind.Iso
            ? parts.Length == 2
            : parts.Length >= 2;
    }

    public override string ToString() => Value;
}

public enum CurrencyKind
{
    Iso,
    Custom,
    Synthetic
}

public sealed class CurrencyDefinition
{
    public CurrencyId Id { get; }
    public string Code { get; }
    public string? IsoNumericCode { get; }
    public string Name { get; }
    public string? Symbol { get; }
    public int Precision { get; }
    public CurrencyKind Kind => Id.Kind;
    public int DenominationVersion { get; }
    private readonly IReadOnlyDictionary<string, string> _metadata;
    public IReadOnlyDictionary<string, string> Metadata => _metadata;

    public CurrencyDefinition(CurrencyId id, string code, string name, int precision, int denominationVersion = 1,
        string? symbol = null, string? isoNumericCode = null, IReadOnlyDictionary<string, string>? metadata = null)
    {
        if (precision is < 0 or > 18) throw new ArgumentOutOfRangeException(nameof(precision));
        if (denominationVersion <= 0) throw new ArgumentOutOfRangeException(nameof(denominationVersion));
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if ((id.Kind == CurrencyKind.Iso) != (isoNumericCode is not null))
            throw new ArgumentException("ISO currencies require an ISO numeric code; non-ISO currencies must not provide one.");
        if (id.Kind == CurrencyKind.Iso && id.Value != "ISO:" + code.ToUpperInvariant())
            throw new ArgumentException("ISO identifier and alphabetic code must agree.");
        _metadata = new ReadOnlyDictionary<string, string>(
            metadata is null
                ? new Dictionary<string, string>(StringComparer.Ordinal)
                : new Dictionary<string, string>(metadata, StringComparer.Ordinal));
        Id = id;
        Code = code.ToUpperInvariant();
        Name = name;
        Symbol = symbol;
        Precision = precision;
        DenominationVersion = denominationVersion;
        IsoNumericCode = isoNumericCode;
    }
}

public readonly record struct CurrencyIdentity : IEquatable<CurrencyIdentity>
{
    public CurrencyId Id { get; }
    public int DenominationVersion { get; }
    public int Precision { get; }
    public CurrencyIdentity(CurrencyId id, int denominationVersion, int precision)
    {
        if (denominationVersion <= 0) throw new ArgumentOutOfRangeException(nameof(denominationVersion));
        if (precision is < 0 or > 18) throw new ArgumentOutOfRangeException(nameof(precision));
        Id = id;
        DenominationVersion = denominationVersion;
        Precision = precision;
    }
}

public sealed class Currency
{
    public CurrencyIdentity Identity { get; }
    public CurrencyDefinition Definition { get; }
    internal Currency(CurrencyDefinition definition)
    {
        Definition = definition;
        Identity = new CurrencyIdentity(definition.Id, definition.DenominationVersion, definition.Precision);
    }
}

