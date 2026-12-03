using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MoneyExact;

public sealed class MoneyJsonConverter : JsonConverter<Money>
{
    private readonly CurrencyRegistry _registry;
    public MoneyJsonConverter(CurrencyRegistry registry) =>
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));

    public override void Write(Utf8JsonWriter writer, Money value, JsonSerializerOptions options)
    {
        value.EnsureValid();
        writer.WriteStartObject();
        writer.WriteString("currency", value.Currency.Identity.Id.Value);
        writer.WriteNumber("denominationVersion", value.Currency.Identity.DenominationVersion);
        writer.WriteNumber("precision", value.Currency.Identity.Precision);
        writer.WriteString("minorUnits", value.MinorUnits.ToString(CultureInfo.InvariantCulture));
        writer.WriteEndObject();
    }

    public override Money Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.StartObject)
            throw new JsonException("A monetary JSON value must be an object.");
        string? currency = null;
        int? denomination = null;
        int? precision = null;
        string? minor = null;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.EndObject)
            {
                if (seen.Count != 4) throw new JsonException("The monetary JSON object is missing mandatory properties.");
                if (currency is null || denomination is null || precision is null || minor is null)
                    throw new JsonException("A mandatory monetary JSON property is null.");
                Currency resolved;
                try { resolved = _registry.Resolve(CurrencyId.Parse(currency), denomination.Value); }
                catch (Exception ex) when (ex is ArgumentException or FormatException or KeyNotFoundException)
                { throw new JsonException("Unknown or incompatible currency identity.", ex); }
                if (resolved.Identity.Precision != precision.Value)
                    throw new JsonException("Serialized precision does not match the registered currency definition.");
                try { return MoneyParser.ParseMinorUnits(minor, resolved); }
                catch (FormatException ex) { throw new JsonException("Invalid canonical minor-unit string.", ex); }
            }
            if (reader.TokenType != JsonTokenType.PropertyName)
                throw new JsonException("Malformed monetary JSON object.");
            var name = reader.GetString();
            if (name is null || !seen.Add(name))
                throw new JsonException("Duplicate or invalid monetary JSON property.");
            if (name is not ("currency" or "denominationVersion" or "precision" or "minorUnits"))
                throw new JsonException("Unexpected monetary JSON property.");
            if (!reader.Read()) throw new JsonException("Malformed monetary JSON object.");
            switch (name)
            {
                case "currency":
                    if (reader.TokenType != JsonTokenType.String) throw new JsonException("Currency must be a JSON string.");
                    currency = reader.GetString();
                    break;
                case "denominationVersion":
                    if (reader.TokenType != JsonTokenType.Number || !reader.TryGetInt32(out var dv))
                        throw new JsonException("Denomination version must be an integer.");
                    denomination = dv;
                    break;
                case "precision":
                    if (reader.TokenType != JsonTokenType.Number || !reader.TryGetInt32(out var p))
                        throw new JsonException("Precision must be an integer.");
                    precision = p;
                    break;
                case "minorUnits":
                    if (reader.TokenType != JsonTokenType.String) throw new JsonException("Minor units must be a JSON string.");
                    minor = reader.GetString();
                    break;
            }
        }
        throw new JsonException("Unterminated monetary JSON object.");
    }
}
