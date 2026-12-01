using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Xml;
using System.Xml.Linq;

namespace MoneyExact;

public sealed record UnsupportedIsoCurrency(
    CurrencyId Id,
    string Code,
    string NumericCode,
    string Name,
    string MinorUnitPrecision,
    string UnsupportedReason);

public static class IsoCurrencies
{
    public const string SourceIdentity = "SIX Financial Information, ISO 4217 Maintenance Agency";
    public const string SourceUrl = "https://www.six-group.com/dam/download/financial-information/data-center/iso-currrency/lists/list-one.xml";
    public const string ReferenceUrl = "https://www.six-group.com/en/products-services/financial-information/market-reference-data/data-standards.html";
    public const string DatasetPublicationDate = "2026-09-17";
    public const string DatasetRetrievalDate = "2026-12-01";
    public const string DatasetSha256 = "33139B438657D1CEE116BA737807EA71D19D6DE4B90F799A09C56F0CC6A1B0FF";
    public const string DatasetVersion = DatasetPublicationDate;
    public const string DatasetHash = DatasetSha256;
    public const string DatasetTransformation =
        "Embedded the unmodified official List One XML. Trim surrounding XML whitespace from field text, deduplicate country/territory rows by alphabetic currency code, retain the first source occurrence after verifying all duplicate currency fields agree, preserve numeric codes as strings, and exclude rows without currency identifiers. N.A. minor-unit entries are listed as unsupported and are not assigned a precision.";

    private const string ResourceName = "MoneyExact.Currencies.Data.list-one.xml";
    private const string UnsupportedPrecisionReason =
        "The ISO 4217 dataset defines the minor-unit precision as N.A.; this entry cannot be used to construct Money.";

    private static readonly Dataset Data = LoadDataset();

    public static IReadOnlyList<CurrencyDefinition> All => Data.Supported;
    public static IReadOnlyList<UnsupportedIsoCurrency> Unsupported => Data.Unsupported;

    public static CurrencyDefinition Usd => All.Single(v => v.Code == "USD");
    public static CurrencyDefinition Inr => All.Single(v => v.Code == "INR");
    public static CurrencyDefinition Jpy => All.Single(v => v.Code == "JPY");
    public static CurrencyDefinition Kwd => All.Single(v => v.Code == "KWD");

    private static Dataset LoadDataset()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Bundled ISO currency dataset resource '{ResourceName}' is missing.");
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        var sourceBytes = memory.ToArray();
        var actualHash = Convert.ToHexString(SHA256.HashData(sourceBytes));
        if (!string.Equals(actualHash, DatasetSha256, StringComparison.Ordinal))
            throw new InvalidOperationException("The bundled ISO dataset does not match its recorded SHA-256 hash.");

        using var source = new MemoryStream(sourceBytes, writable: false);
        using var reader = XmlReader.Create(source, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null
        });
        var document = XDocument.Load(reader);
        var publicationDate = (string?)document.Root?.Attribute("Pblshd");
        if (!string.Equals(publicationDate, DatasetPublicationDate, StringComparison.Ordinal))
            throw new InvalidOperationException("The bundled ISO dataset publication date does not match its provenance metadata.");

        var entries = document.Descendants("CcyNtry")
            .Select(entry => new SourceEntry(
                Field(entry, "Ccy"),
                Field(entry, "CcyNbr"),
                Field(entry, "CcyNm"),
                Field(entry, "CcyMnrUnts")))
            .Where(entry => entry.Code.Length != 0 && entry.NumericCode.Length != 0)
            .GroupBy(entry => entry.Code, StringComparer.Ordinal);

        var supported = new List<CurrencyDefinition>();
        var unsupported = new List<UnsupportedIsoCurrency>();
        foreach (var group in entries)
        {
            var first = group.First();
            if (group.Skip(1).Any(entry => entry != first))
                throw new InvalidOperationException($"Conflicting ISO currency data appears under code '{group.Key}'.");

            var id = CurrencyId.Parse("ISO:" + first.Code);
            if (first.MinorUnitPrecision == "N.A.")
            {
                unsupported.Add(new UnsupportedIsoCurrency(
                    id, first.Code, first.NumericCode, first.Name, first.MinorUnitPrecision, UnsupportedPrecisionReason));
                continue;
            }

            if (!int.TryParse(first.MinorUnitPrecision, NumberStyles.None, CultureInfo.InvariantCulture, out var precision) ||
                precision is < 0 or > 18)
                throw new InvalidOperationException($"Invalid ISO minor-unit precision '{first.MinorUnitPrecision}' for '{first.Code}'.");

            supported.Add(new CurrencyDefinition(
                id,
                first.Code,
                first.Name,
                precision,
                isoNumericCode: first.NumericCode));
        }

        return new Dataset(
            Array.AsReadOnly(supported.ToArray()),
            Array.AsReadOnly(unsupported.ToArray()));
    }

    private static string Field(XElement entry, string name) =>
        ((string?)entry.Element(name) ?? string.Empty).Trim();

    private sealed record SourceEntry(string Code, string NumericCode, string Name, string MinorUnitPrecision);

    private sealed record Dataset(
        IReadOnlyList<CurrencyDefinition> Supported,
        IReadOnlyList<UnsupportedIsoCurrency> Unsupported);
}
