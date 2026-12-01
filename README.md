# MoneyExact

MoneyExact is a pure computational .NET 10 library for exact monetary values, currencies, rounding,
allocation, exchange-rate conversion, parsing, formatting and canonical JSON serialization.

## Install

Reference the locally generated package:

```xml
<PackageReference Include="MoneyExact" Version="0.1.0" />
```

## Currency and money

```csharp
var registry = CurrencyRegistry.Create();
var usd = registry.Resolve("USD");
var amount = Money.FromMinorUnits(12345, usd);
Console.WriteLine(amount.ToMajorUnitString()); // 123.45

var parsed = Money.ParseMajor("123.45", usd);
var inr = registry.Resolve("INR");
```

Use `CurrencyId.Parse("CUSTOM:EXAMPLE:POINT")` and `CurrencyDefinition` for custom currencies.
Synthetic identifiers use `SYNTHETIC:`. Currency identity includes the identifier, denomination
version and precision, and remains compatible across independent registry snapshots.

`IsoCurrencies.All` contains current ISO entries with a defined minor-unit precision.
Entries whose ISO precision is `N.A.` are exposed through `IsoCurrencies.Unsupported` and are not
registered for monetary construction.

## Arithmetic

```csharp
var total = MoneyMath.Add(amount, parsed);
var percent = MoneyMath.Percentage(amount, 10m);
var sum = MoneyMath.Sum(new[] { amount, parsed });
```

Different currencies or denomination versions are rejected for arithmetic and ordering.
All arithmetic is checked and never uses binary floating-point values.

## Rounding and allocation

```csharp
var rounded = MoneyRounding.Round(amount, 0, RoundingMode.NearestMidpointAwayFromZero);
var equal = MoneyAllocator.Equal(amount, 3);
var weighted = MoneyAllocator.Weighted(amount, new[] { 1m, 2m, 1m });
var percentage = MoneyAllocator.Percentage(amount, new[] { 50m, 50m });
```

Use `RoundingMode.Exact` by default. Exact mode rejects fractional minor-unit results.

## Currency conversion

```csharp
var rate = ExchangeRate.FromDecimal(83.25m, usd, inr, "INR-USD-001");
var converted = new MoneyConverter().Convert(amount, rate);
```

Rates are exact positive rationals. Conversion never fetches or triangulates exchange rates.

## JSON

```csharp
var options = new JsonSerializerOptions();
options.Converters.Add(new MoneyJsonConverter(registry));
var json = JsonSerializer.Serialize(parsed, options);
var restored = JsonSerializer.Deserialize<Money>(json, options);
```

The converter requires the canonical properties `currency`, `denominationVersion`, `precision`
and string-valued `minorUnits`.

## Formatting

```csharp
var formatter = new MoneyFormatter();
Console.WriteLine(formatter.Format(amount, CultureInfo.GetCultureInfo("de-DE"),
    MoneyDisplay.CurrencyCode));
```

Formatting is culture-aware. Authoritative parsing and JSON serialization remain culture-independent.

## Range and failures

Minor units use `Int128`, with precision from 0 through 18 decimal places. Overflow throws
`OverflowException`; division by zero throws `DivideByZeroException`; currency mismatch throws
`CurrencyMismatchException`; malformed input throws `FormatException`; malformed JSON throws
`JsonException`.

Registry snapshots and monetary values are immutable. Consumer allocation strategies are
responsible for their own thread safety and determinism.

## Non-goals

MoneyExact does not provide accounting ledgers, payments, tax or fee policies, exchange-rate feeds,
databases, services, UI frameworks or asynchronous wrappers.

## Build

```powershell
dotnet restore
dotnet build --configuration Release
dotnet test --configuration Release
dotnet pack --configuration Release
```
