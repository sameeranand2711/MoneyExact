# MoneyExact

MoneyExact is a .NET 10 library for exact monetary values, currencies, arithmetic, allocation,
conversion, parsing, formatting and canonical JSON serialization.

## Package selection

All packages are versioned together. Choose only the components you need:

| Package | Contents |
| --- | --- |
| `MoneyExact.Core` | Monetary types, currencies, ISO data, arithmetic, rounding, allocation, conversion, parsing and formatting. No external runtime package dependencies. |
| `MoneyExact.Serialization.Json` | `System.Text.Json` converter; depends on Core. |
| `MoneyExact.DependencyInjection` | Microsoft DI integration; depends on Core, JSON and `Microsoft.Extensions.DependencyInjection.Abstractions`. |
| `MoneyExact` | Aggregate package with all three components and compatibility type forwarders. |

```xml
<PackageReference Include="MoneyExact" Version="1.0.0-rc.1" />
```

For applications that do not use dependency injection or JSON, reference only
`MoneyExact.Core` (`Version="1.0.0-rc.1"`). All runtime projects target `net10.0`.

## Money and currencies

```csharp
var registry = CurrencyRegistry.Create();
var usd = registry.Resolve("USD");
var amount = Money.FromMinorUnits(12345, usd);
Console.WriteLine(amount.ToMajorUnitString()); // 123.45
```

`IsoCurrencies.All` contains ISO entries with a defined minor-unit precision. Entries whose ISO
precision is `N.A.` are exposed as `IsoCurrencies.Unsupported` and cannot be registered as money.
For a custom or synthetic currency:

```csharp
var id = CurrencyId.Parse("CUSTOM:EXAMPLE:POINT");
var definition = new CurrencyDefinition(id, "POINT", "Example Point", precision: 2);
var customRegistry = CurrencyRegistry.Create(definition);
```

Currency identity includes its canonical identifier, denomination version and precision.

## Dependency injection

`AddMoneyExact` registers the standard ISO currency snapshot, allocator, converter and
registry-aware JSON converter as singletons:

```csharp
using Microsoft.Extensions.DependencyInjection;
using MoneyExact;

var services = new ServiceCollection();
services.AddMoneyExact(options =>
{
    options.AddCurrency(new CurrencyDefinition(
        CurrencyId.Parse("CUSTOM:EXAMPLE:POINT"), "POINT", "Example Point", 2));
    options.AddAllocationStrategy(new ExampleAllocationStrategy());
});
```

Use an existing immutable registry instead of constructing one from the ISO/custom definitions:

```csharp
var existingRegistry = CurrencyRegistry.Create();
services.AddMoneyExact(options => options.UseRegistry(existingRegistry));
```

The extension registers `CurrencyRegistry`, `IMoneyAllocator`, `IMoneyConverter`,
`MoneyJsonConverter` and each configured `IAllocationStrategy`. Inject them through constructors:

```csharp
public sealed class InvoiceCalculator(IMoneyAllocator allocator, IMoneyConverter converter)
{
    public IReadOnlyList<Money> Split(Money total) => allocator.AllocateEqual(total, 3);
}
```

Services are singleton and safe to share; consumer allocation strategies must also be thread-safe
and deterministic. `TryAdd` registration allows consumer-provided service implementations to
replace defaults. Repeating an equivalent `AddMoneyExact` configuration is idempotent; a conflicting
configuration throws `InvalidOperationException`. Reusing an explicitly supplied registry requires
the same registry instance for an equivalent repeat.

Register the injected converter with `System.Text.Json`:

```csharp
var provider = services.BuildServiceProvider();
var jsonOptions = new System.Text.Json.JsonSerializerOptions();
jsonOptions.Converters.Add(provider.GetRequiredService<MoneyJsonConverter>());
```

The canonical representation keeps `minorUnits` as an invariant JSON string. Existing direct
construction and non-DI APIs remain available.

## Arithmetic, rounding and conversion

```csharp
var parsed = Money.ParseMajor("123.45", usd);
var total = MoneyMath.Add(amount, parsed);
var rounded = MoneyRounding.Round(total, 0, RoundingMode.NearestMidpointAwayFromZero);

var inr = registry.Resolve("INR");
var rate = ExchangeRate.FromDecimal(83.25m, usd, inr, "USD-INR-001");
var converted = new MoneyConverter().Convert(amount, rate);
```

Minor units use `Int128`; intermediate exact calculations use `BigInteger` when needed. No
authoritative arithmetic uses binary floating point. Arithmetic rejects mismatched currency
identities rather than converting implicitly.

## Parsing and formatting

```csharp
var parsed = Money.ParseMajor("123.45", usd);
var display = new MoneyFormatter().Format(
    parsed, CultureInfo.GetCultureInfo("de-DE"), MoneyDisplay.CurrencyCode);
```

Authoritative parsing is culture-independent; display formatting is culture-aware.

## Compatibility

The modular assemblies preserve the `MoneyExact` namespace. The aggregate `MoneyExact` assembly
forwards the existing public types to Core and JSON assemblies for binary compatibility; consumers
of individual component packages should reference the corresponding package directly.

## Build and test

```powershell
dotnet restore
dotnet build --configuration Release
dotnet test --configuration Release
```
