# SchwiftyNET

> SchwiftyNET is a .NET port of the Python library
> [**schwifty**](https://github.com/mdomke/schwifty) by Martin Domke.
> Its behavior, algorithms and registry snapshots are adapted from schwifty
> commit [`20ea643e4c1c9f0adec4d5529977a47df13f3af1`](https://github.com/mdomke/schwifty/tree/20ea643e4c1c9f0adec4d5529977a47df13f3af1).
>
> - SchwiftyNET license: [MIT](LICENSE)
> - Third-party licenses, data provenance and open rights questions:
>   [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)
> - Upstream schwifty license: [MIT](https://github.com/mdomke/schwifty/blob/20ea643e4c1c9f0adec4d5529977a47df13f3af1/LICENSE)
>   (full text in [Upstream software license](#upstream-software-license))

A .NET library for IBAN, BBAN and BIC parsing and validation, national
checksums, IBAN-to-BIC lookup and SEPA participation lookup.

> [!WARNING]
> SchwiftyNET is a work in progress and is **not yet approved for public
> release**. Redistribution rights for the bundled bank, IBAN and SEPA data
> are still under review; see [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

## Contents

- [Requirements and installation](#requirements-and-installation)
- [Quick start](#quick-start)
- [Core concepts](#core-concepts)
  - [Namespaces](#namespaces)
  - [Validation levels](#validation-levels)
  - [Built-in registries](#built-in-registries)
  - [Normalization](#normalization)
  - [Equality, ordering and hashing](#equality-ordering-and-hashing)
  - [Error handling](#error-handling)
- [API reference](#api-reference)
  - [`Iban`](#iban)
  - [`Bban`](#bban)
  - [`AccountNumber` (shared IBAN/BBAN members)](#accountnumber-shared-ibanbban-members)
  - [`Bic`](#bic)
  - [`IbanSpecification`, `ComponentRange`, `BbanComponent`](#ibanspecification-componentrange-bbancomponent)
  - [`IbanSpecificationRegistry`](#ibanspecificationregistry)
  - [`Bank`, `BankStatus`, `BankRegistry`](#bank-bankstatus-bankregistry)
  - [SEPA participation](#sepa-participation)
  - [Countries](#countries)
  - [National checksums](#national-checksums)
  - [Checksum-aware construction](#checksum-aware-construction)
  - [Constrained random generation](#constrained-random-generation)
  - [`IbanCheckDigits`](#ibancheckdigits)
  - [Type converters](#type-converters)
  - [Exceptions](#exceptions)
- [Limitations and caveats](#limitations-and-caveats)
- [Data sources](#data-sources)
- [Development](#development)
- [Publishing](#publishing)
- [License](#license)

## Requirements and installation

- Target frameworks: **.NET 10** and **.NET 11** (`net10.0`, `net11.0`).
- Nullable reference types are enabled throughout the public API.
- No runtime dependencies: no Python, network access, JSON or external data
  files. All registry data is compiled into the assembly.

The package is not yet published. Once the owner publishes it:

```powershell
dotnet add package SchwiftyNET
```

Until then, build from this repository (see [Development](#development)).

## Quick start

Runnable examples: [`QuickStartExamples.cs`](SchwiftyNET.Tests/Examples/QuickStartExamples.cs)

```csharp
using SchwiftyNET;

// Parse and validate against the built-in country layouts.
var iban = IbanSpecificationRegistry.Default.ParseIban("DE89 3704 0044 0532 0130 00");
Console.WriteLine(iban.Value);     // DE89370400440532013000
Console.WriteLine(iban.Formatted); // DE89 3704 0044 0532 0130 00

// Look up the bank, BIC and SEPA schemes.
var specification = IbanSpecificationRegistry.Default.GetSpecification(iban.CountryCode.Value)!;
var bic = iban.FindBic(specification);            // COBADEFF
var schemes = iban.GetSepaSchemes(specification); // SCT, COR, B2B, SCC

// Explicitly verify the national checksum.
var status = iban.ValidateNationalChecksum(specification); // Valid

// Parse a BIC.
if (Bic.TryParse("COBADEFFXXX", out var parsedBic))
{
    Console.WriteLine(parsedBic!.CanonicalValue); // COBADEFF
}
```

## Core concepts

### Namespaces

| Namespace | Contents |
| --- | --- |
| `SchwiftyNET` | Domain types (`Iban`, `Bban`, `Bic`, `Country`, registries, enums, exceptions), plus `IbanCheckDigits` and `SepaSchemeCodes`. |
| `SchwiftyNET.Tools` | `NationalChecksum`, `NationalChecksumPrimitives`, `IbanTypeConverter`, `BicTypeConverter`. |

### Validation levels

Runnable examples: [`ValidationLevelExamples.cs`](SchwiftyNET.Tests/Examples/ValidationLevelExamples.cs)

Each level is opt-in; a lower level never implies a higher one.

| Level | What is checked | APIs |
| --- | --- | --- |
| 1. Generic | IBAN: ASCII letters/digits, length 15–34, two-letter country and ISO 7064 check digits. BBAN: two-letter country and ASCII letters/digits only | `Iban.Parse(value)`, `Iban.TryParse(value, out …)`, `Bban.Parse(country, value)` |
| 2. Country layout | Level 1 plus country, exact length and BBAN character format | `IbanSpecificationRegistry.ParseIban`, `Iban.Parse(value, specification)`, `Validate(specification)` |
| 3. National checksum | Country- or bank-specific domestic check digits | `Iban.ValidateNationalChecksum`, `Bban.ValidateNationalChecksum`, `NationalChecksum` |

- Parsing never applies national checksums; call `ValidateNationalChecksum`
  explicitly.
- Invalid IBANs cannot be represented as `Iban` values. There is no unchecked
  `allow_invalid` mode as in schwifty.
- BIC parsing checks structure only. Country assignment and the strict SWIFT
  party prefix are separate opt-in checks.
- **No level proves that an account exists, is owned by anyone, or is
  reachable for payments.**

### Built-in registries

Runnable examples: [`BuiltInRegistryExamples.cs`](SchwiftyNET.Tests/Examples/BuiltInRegistryExamples.cs)

Every registry has an immutable, lazily created `Default` instance that is
compiled into the library. The bank, IBAN and SEPA data come from the pinned
schwifty snapshot; the country records come from Wikidata (see
[Data sources](#data-sources)). Any API that takes a registry parameter uses
the matching `Default` when the argument is omitted or `null`; pass your own
registry to override it.

| Registry | Contents of `Default` | Created from |
| --- | --- | --- |
| `IbanSpecificationRegistry` | 127 country/territory layouts, including 22 aspirational | `IEnumerable<IbanSpecification>` |
| `BankRegistry` | 34,142 bank records across 47 countries | `IEnumerable<Bank>` |
| `SepaRegistry` | 4,724 SCL BICs across 49 countries; 13,166 memberships (SCT 4,704 · COR 3,616 · B2B 2,988 · SCC 1,858) | `IEnumerable<SepaRegistryEntry>` |
| `CountryRegistry` | 249 country records | `IEnumerable<Country>` |

**Aspirational layouts** belong to countries that use IBANs without being
part of the SWIFT IBAN registry. Their IBANs are syntactically valid but may
be rejected by banking systems; the layout is not evidence of adoption.

To use your own data, create the specifications and registries yourself (the
values below are fictitious):

```csharp
var specification = new IbanSpecification(
    "ZZ", "2!n13!n", 15, "ZZ2!n2!n13!n", 19, false,
    new Dictionary<BbanComponent, ComponentRange>
    {
        [BbanComponent.BankCode] = new(0, 2)
    });
var banks = new BankRegistry([new Bank("ZZ", "01", "AAAAZZ01", "Example Bank")]);

var iban = Iban.FromBban(new Bban("ZZ", "010000000000000"), specification);
var candidates = iban.GetBicCandidates(specification, banks); // AAAAZZ01
```

### Normalization

Runnable examples: [`NormalizationExamples.cs`](SchwiftyNET.Tests/Examples/NormalizationExamples.cs)

Applies to IBAN, BBAN, BIC and country-code inputs:

- The 25 Unicode `White_Space` characters are removed.
- Letters are uppercased with invariant .NET casing; current culture is never
  used.
- The result must be ASCII. Rejected inputs include:
  - U+001C–U+001F (schwifty strips these);
  - sharp s, ligatures and other multi-character uppercase expansions;
  - Turkish dotless/dotted I;
  - compatibility forms (no compatibility normalization is applied).
- Long s (U+017F) is accepted where its invariant uppercase `S` produces a
  valid code.
- Leading zeros are always preserved.

### Equality, ordering and hashing

Runnable examples: [`EqualityAndOrderingExamples.cs`](SchwiftyNET.Tests/Examples/EqualityAndOrderingExamples.cs)

| Type | Equality | Ordering |
| --- | --- | --- |
| `Iban` | Normalized value | Ordinal by value |
| `Bban` | Country **and** normalized value | Ordinal by country, then value |
| `Bic` | Normalized value; `COBADEFF` ≠ `COBADEFFXXX` even though `CanonicalValue` matches | Ordinal by value |

- `Iban`, `Bban` and `Bic` implement `IEquatable<T>` and `IComparable<T>`
  with `Equals`, `==`, `!=`, `CompareTo` and `GetHashCode`.
- Equality is typed: an `Iban` never equals a `string`.
- `null` sorts before any value.
- `Bank`, `Country`, `CountryCode` and `ComponentRange` are records with
  value equality.
- Hash codes are for in-process collections only. Do not persist them or
  compare them across processes or with Python.

### Error handling

Runnable examples: [`ErrorHandlingExamples.cs`](SchwiftyNET.Tests/Examples/ErrorHandlingExamples.cs)

| Situation | Exception |
| --- | --- |
| Malformed IBAN or layout mismatch | `IbanFormatException` (a `FormatException`) |
| Malformed BBAN or layout mismatch | `BbanFormatException` (a `FormatException`) |
| Malformed BIC, unassigned BIC country, invalid SWIFT prefix | `FormatException` |
| Null, empty or otherwise invalid arguments (country codes, registries, components, an empty BBAN value) | `ArgumentNullException`, `ArgumentException`, `ArgumentOutOfRangeException` |
| Unknown bank code where a bank is required; no country or specification available for random country selection | `KeyNotFoundException` |
| Unregistered or unsupported checksum method or layout | `NotSupportedException` |
| Random generation exhausted its attempts | `BbanGenerationException` (an `InvalidOperationException`) |

`TryParse`-style methods return `false` with a `null` result for malformed
input, but still throw for invalid dependencies (for example a `null`
specification).

Members that take an `IbanSpecification` (`GetComponent`, `FindBank`,
`FindBic`, `GetBicCandidates`, `GetSepaSchemes`, `IsInSepaZone`, …) first
validate the account number against it and throw `IbanFormatException` or
`BbanFormatException` on a mismatch.

## API reference

All types are in namespace `SchwiftyNET` unless stated otherwise. Optional
registry parameters default to the built-in registry.

Every section links to a file of runnable examples in
[SchwiftyNET.Tests/Examples](SchwiftyNET.Tests/Examples). Each example is a
short unit test for one documented feature, so the examples stay in step with
the library.

### `Iban`

Runnable examples: [`IbanExamples.cs`](SchwiftyNET.Tests/Examples/IbanExamples.cs)

`public sealed class Iban : AccountNumber, IEquatable<Iban>, IComparable<Iban>`

An IBAN validated for generic structure and ISO 7064 check digits. Decorated
with `[TypeConverter(typeof(IbanTypeConverter))]`.

#### Properties

| Member | Description |
| --- | --- |
| `string Value` | Normalized IBAN without spaces. |
| `CountryCode CountryCode` | Two-letter country code. |
| `string ChecksumDigits` | The two ISO 7064 check digits. |
| `Bban Bban` | The BBAN part. |
| `int Length`, `string Formatted` | Inherited; see [`AccountNumber`](#accountnumber-shared-ibanbban-members). |

#### Parsing

| Member | Description |
| --- | --- |
| `Iban(string value)` | Normalizes and validates generic structure and check digits. |
| `static Iban Parse(string value)` | Same as the constructor. |
| `static Iban Parse(string value, IbanSpecification specification)` | Also validates the country layout. |
| `static bool TryParse(string? value, out Iban? iban)` | Non-throwing generic parse. |
| `static bool TryParse(string? value, IbanSpecification specification, out Iban? iban)` | Non-throwing layout-checked parse. |

#### Construction

| Member | Description |
| --- | --- |
| `static Iban FromBban(string countryCode, Bban bban)` | Calculates check digits; the country must match the BBAN. |
| `static Iban FromBban(Bban bban, IbanSpecification specification)` | Also validates the result against the layout. |
| `static Iban FromComponents(IbanSpecification specification, IReadOnlyDictionary<BbanComponent, string> components)` | See [Checksum-aware construction](#checksum-aware-construction). |
| `static Iban FromComponents(IbanSpecification specification, IReadOnlyDictionary<BbanComponent, string> components, BankRegistry? bankRegistry = null)` | Same, with an explicit bank registry. |
| `static Iban GenerateRandom(...)` | Five overloads; see [Constrained random generation](#constrained-random-generation). |

#### Validation

| Member | Description |
| --- | --- |
| `void Validate(IbanSpecification specification)` | Throws `IbanFormatException` on a country, length or BBAN-format mismatch. |
| `NationalChecksumStatus ValidateNationalChecksum(IbanSpecification specification, BankRegistry? bankRegistry = null)` | Validates the layout, then the national checksum. |

The lookup members (`GetComponent`, `FindBank`, `FindBic`, `GetBicCandidates`,
`GetSepaSchemes`, …) are shared with `Bban` and described under
[`AccountNumber`](#accountnumber-shared-ibanbban-members).

```csharp
var iban = Iban.Parse("DE89 3704 0044 0532 0130 00");
var fromBban = Iban.FromBban("DE", new Bban("DE", "370400440532013000"));
bool same = iban == fromBban; // true
```

### `Bban`

Runnable examples: [`BbanExamples.cs`](SchwiftyNET.Tests/Examples/BbanExamples.cs)

`public sealed class Bban : AccountNumber, IEquatable<Bban>, IComparable<Bban>`

A normalized BBAN bound to a country.

| Member | Description |
| --- | --- |
| `Bban(string countryCode, string value)` | Normalizes; requires a two-letter country and ASCII letters/digits. |
| `string Value`, `CountryCode CountryCode` | Normalized value and country. |
| `static Bban Parse(string countryCode, string value)` | Basic validation only. |
| `static Bban Parse(string countryCode, string value, IbanSpecification specification)` | Also validates the layout. |
| `static bool TryParse(string? countryCode, string? value, out Bban? bban)` | Non-throwing basic parse. |
| `static bool TryParse(string? countryCode, string? value, IbanSpecification specification, out Bban? bban)` | Non-throwing layout-checked parse. |
| `static Bban FromComponents(IbanSpecification specification, IReadOnlyDictionary<BbanComponent, string> components)` | See [Checksum-aware construction](#checksum-aware-construction). |
| `static Bban FromComponents(IbanSpecification specification, IReadOnlyDictionary<BbanComponent, string> components, BankRegistry? bankRegistry = null)` | Same, with an explicit bank registry. |
| `static Bban GenerateRandom(...)` | Five overloads; see [Constrained random generation](#constrained-random-generation). |
| `void Validate(IbanSpecification specification)` | Throws `BbanFormatException` on a country or format mismatch. |
| `NationalChecksumStatus ValidateNationalChecksum(IbanSpecification specification, BankRegistry? bankRegistry = null)` | Explicit national checksum validation. |

### `AccountNumber` (shared IBAN/BBAN members)

Runnable examples: [`AccountNumberExamples.cs`](SchwiftyNET.Tests/Examples/AccountNumberExamples.cs)

`public abstract class AccountNumber` — the base class of `Iban` and `Bban`.

| Member | Description |
| --- | --- |
| `string Value` | Normalized value without spaces. |
| `CountryCode CountryCode` | Two-letter country code. |
| `int Length` | Number of characters in `Value`. |
| `string Formatted` | `Value` in groups of four characters. |
| `string ToString()` | Returns `Value`. |
| `Country? GetCountry()` | Built-in country record, or `null` when the code is not listed (for example `XK`). |
| `bool IsInSepaZone(IbanSpecification specification)` | Country-level SEPA-zone flag; says nothing about bank participation. |
| `bool IsAspirational(IbanSpecification specification)` | Whether the layout is aspirational (see [Built-in registries](#built-in-registries)). |
| `string GetComponent(IbanSpecification specification, BbanComponent component)` | Component value, or `""` if the layout has no position for it. |
| `Bank? FindBank(IbanSpecification specification, BankRegistry? registry = null)` | Highest-ranked matching bank, or `null`. |
| `string? FindBic(IbanSpecification specification, BankRegistry? registry = null)` | Highest-ranked available canonical BIC, or `null`. |
| `IReadOnlyList<string> GetBicCandidates(IbanSpecification specification, BankRegistry? registry = null)` | Ranked, distinct canonical BICs; empty when there is no mapping. |
| `IReadOnlySet<SepaScheme> GetSepaSchemes(IbanSpecification specification, BankRegistry? bankRegistry = null, SepaRegistry? sepaRegistry = null)` | Schemes of the BIC found by `FindBic`; empty when unknown. |

Every member that takes a specification validates the account number against
it first and throws `IbanFormatException` or `BbanFormatException` on a
mismatch.

**Bank lookup key.** The key is the concatenation of the layout's ordered
`BicLookupComponents` (default: `BankCode`; Slovenia uses bank and branch).
Missing mappings or absent lookup positions return no bank, no BIC and an
empty candidate list. A known bank can have no BIC.

**Ranking.** When several records match, banks are ranked by:

1. status (`Active`, then `Merged`, then `Closed`/`Delisted`);
2. having a BIC;
3. having an 8-character canonical BIC;
4. the `Primary` flag;
5. canonical BIC (descending ordinal).

```csharp
var spec = IbanSpecificationRegistry.Default.GetSpecification("DE")!;
var iban = Iban.Parse("DE89370400440532013000", spec);
string bankCode = iban.GetComponent(spec, BbanComponent.BankCode); // 37040044
Bank? bank = iban.FindBank(spec);
IReadOnlyList<string> candidates = iban.GetBicCandidates(spec);
```

### `Bic`

Runnable examples: [`BicExamples.cs`](SchwiftyNET.Tests/Examples/BicExamples.cs)

`public sealed class Bic : IEquatable<Bic>, IComparable<Bic>` — decorated with
`[TypeConverter(typeof(BicTypeConverter))]`.

Construction validates basic structure: 8 or 11 ASCII letters/digits with a
two-letter country at positions 5–6. It does not check country assignment
unless requested.

#### Properties

| Member | Description |
| --- | --- |
| `string Value` | Normalized BIC; keeps an explicit `XXX` suffix. |
| `string CanonicalValue` | `Value` with a trailing primary-office `XXX` removed. |
| `string BankCode` | Four-character party prefix. |
| `CountryCode CountryCode` | Country code (assignment not validated). |
| `string LocationCode` | Two-character location code. |
| `BicType Type` | `Testing` (`0`), `Passive` (`1`), `ReverseBilling` (`2`) or `Default`, from the second location character. |
| `string BranchCode` | Three-character branch code, or `""`. |
| `int Length` | 8 or 11. |
| `string Formatted` | Space-separated parts, for example `COBA DE FF`. |
| `string ToString()` | Returns `Value`. |

#### Parsing and validation

`enforceSwiftStructure` additionally requires four ASCII letters in the party
prefix. "ISO country" means the built-in country snapshot plus the `XK`
exception.

| Member | Description |
| --- | --- |
| `Bic(string value)`, `Bic(string value, bool enforceSwiftStructure)` | Normalizes and validates. |
| `static Bic Parse(string value)`, `static Bic Parse(string value, bool enforceSwiftStructure)` | Same as the constructors. |
| `static Bic ParseWithIsoCountry(string value, bool enforceSwiftStructure = false)` | Also validates the ISO country. |
| `static bool TryParse(string? value, out Bic? bic)` | Non-throwing parse. |
| `static bool TryParse(string? value, bool enforceSwiftStructure, out Bic? bic)` | Non-throwing parse with the SWIFT check. |
| `static bool TryParseWithIsoCountry(string? value, out Bic? bic)` | Non-throwing parse with the ISO-country check. |
| `static bool TryParseWithIsoCountry(string? value, bool enforceSwiftStructure, out Bic? bic)` | Both checks. |
| `void Validate(bool enforceSwiftStructure = false)` | Validates the ISO country and optionally the SWIFT prefix. |
| `void ValidateCountry()`, `void ValidateIsoCountry()` | Validates the ISO country only. |
| `Country? GetCountry()` | Built-in country record, or `null`. |

#### Bank and SEPA lookups

| Member | Description |
| --- | --- |
| `static IReadOnlyList<Bic> CandidatesFromBankCode(string countryCode, string bankCode, BankRegistry? registry = null)` | Ranked BICs for a domestic bank code; empty if the bank has no BIC. Throws `KeyNotFoundException` for an unknown code. |
| `static Bic FromBankCode(string countryCode, string bankCode, BankRegistry? registry = null)` | Highest-ranked BIC. Throws `KeyNotFoundException` if unknown or without a BIC. |
| `IReadOnlyList<Bank> GetBanks(BankRegistry? registry = null)` | Ranked direct matches (current or legacy BIC), **without** primary-office fallback. |
| `bool Exists(BankRegistry? registry = null)` | Whether a direct match exists (no fallback). |
| `Bank? FindBank(BankRegistry? registry = null)` | Highest-ranked match, falling back to the primary office for an unlisted branch. |
| `IReadOnlyList<string> GetDomesticBankCodes(BankRegistry? registry = null)` | Distinct bank codes (with fallback). |
| `IReadOnlyList<string> GetBankNames(BankRegistry? registry = null)` | Distinct full names (with fallback). |
| `IReadOnlyList<string> GetBankShortNames(BankRegistry? registry = null)` | Distinct nonempty short names (with fallback). |
| `IReadOnlySet<SepaScheme> GetSepaSchemes(SepaRegistry? registry = null)` | See [SEPA participation](#sepa-participation). |

```csharp
var bic = Bic.ParseWithIsoCountry("COBADEFFXXX");
Console.WriteLine(bic.CanonicalValue); // COBADEFF
Console.WriteLine(bic.Formatted);      // COBA DE FF XXX
var fromCode = Bic.FromBankCode("DE", "37040044"); // COBADEFF
```

### `IbanSpecification`, `ComponentRange`, `BbanComponent`

Runnable examples: [`IbanSpecificationExamples.cs`](SchwiftyNET.Tests/Examples/IbanSpecificationExamples.cs)

#### `IbanSpecification`

`public sealed class IbanSpecification` describes a country's IBAN/BBAN layout.

```csharp
public IbanSpecification(
    string countryCode,
    string bbanFormat,
    int bbanLength,
    string ibanFormat,
    int ibanLength,                 // must equal bbanLength + 4
    bool inSepaZone,
    IReadOnlyDictionary<BbanComponent, ComponentRange>? positions = null,
    IEnumerable<BbanComponent>? bicLookupComponents = null, // default: [BankCode]
    IReadOnlyDictionary<string, string>? defaults = null,
    bool aspirational = false)
```

| Property | Description |
| --- | --- |
| `CountryCode CountryCode` | Two-letter country code. |
| `string BbanFormat`, `int BbanLength` | BBAN format expression (for example `8!n10!n`) and length; used for validation. |
| `string IbanFormat`, `int IbanLength` | IBAN format expression as supplied (descriptive only) and length. |
| `bool InSepaZone` | Country-level SEPA-zone flag. |
| `IReadOnlyDictionary<BbanComponent, ComponentRange> Positions` | BBAN-relative component ranges. |
| `IReadOnlyList<BbanComponent> BicLookupComponents` | Ordered components forming the bank lookup key. |
| `IReadOnlyDictionary<string, string> Defaults` | Country defaults (applied only by `FromComponents` and generation). A key is `default_` plus the component name in snake case, for example `default_currency_code`. |
| `bool Aspirational` | Whether the layout is aspirational (see [Built-in registries](#built-in-registries)). |
| `bool HasPositions` | Whether any component has a non-empty position. |

**BBAN format expressions.** `BbanFormat` is a sequence of segments written
as `<length>[!]<type>`:

| Part | Meaning |
| --- | --- |
| `n` | Digits `0`–`9`. |
| `a` | Uppercase letters `A`–`Z`. |
| `c` | Uppercase letters and digits. |
| `e` | A literal space. No built-in layout uses it, and random generation does not support it. |
| `!` | Exactly `<length>` characters. Without it, the segment takes 1 to `<length>` characters. |

For example, `8!n10!n` is eight digits followed by ten digits. A value must
also have exactly `BbanLength` characters.

The constructor throws `ArgumentOutOfRangeException` when `ibanLength` is not
`bbanLength + 4`, and `ArgumentException` for an invalid country code, format,
position or default.

Built-in data notes:

- Territory aliases keep their source IBAN format prefixes.
- Niger's descriptive `IbanFormat` is inconsistent upstream and is preserved
  verbatim; validation uses `BbanFormat` and the declared lengths.

#### `ComponentRange`

`public readonly record struct ComponentRange` with constructor
`ComponentRange(int start, int end)` — a zero-based, end-exclusive range.
Properties: `Start`, `End`, `Length`, and `IsEmpty` (`true` for the `(0, 0)`
"no position" sentinel).

#### `BbanComponent`

`AccountId`, `AccountType`, `AccountCode`, `AccountHolderId`, `CurrencyCode`,
`BankCode`, `BranchCode`, `NationalChecksumDigits`.

### `IbanSpecificationRegistry`

Runnable examples: [`IbanSpecificationRegistryExamples.cs`](SchwiftyNET.Tests/Examples/IbanSpecificationRegistryExamples.cs)

`public sealed class IbanSpecificationRegistry` — an immutable index of
specifications by country.

| Member | Description |
| --- | --- |
| `static IbanSpecificationRegistry Default` | Built-in snapshot. |
| `IbanSpecificationRegistry(IEnumerable<IbanSpecification> specifications)` | Requires unique country codes. |
| `IReadOnlyList<IbanSpecification> Specifications` | Specifications in original order. |
| `IReadOnlyList<string> Countries` | Country codes in original order. |
| `IbanSpecification? GetSpecification(string countryCode)` | Specification, or `null`. |
| `Iban ParseIban(string value)` | Generic parse plus layout validation; unlisted countries throw `IbanFormatException`. |
| `bool TryParseIban(string? value, out Iban? iban)` | Non-throwing variant. |
| `Bban ParseBban(string countryCode, string value)` | Layout-validated BBAN; unlisted countries throw `BbanFormatException`. |
| `bool TryParseBban(string? countryCode, string? value, out Bban? bban)` | Non-throwing variant. |

The registry rejects unlisted countries rather than falling back to generic
validation.

### `Bank`, `BankStatus`, `BankRegistry`

Runnable examples: [`BankRegistryExamples.cs`](SchwiftyNET.Tests/Examples/BankRegistryExamples.cs)

#### `Bank`

`public sealed record Bank` — a bank record.

```csharp
public Bank(
    string countryCode,
    string bankCode,          // leading zeros preserved
    string? bic,
    string name,
    string? shortName = null,
    bool primary = false,
    string checksumAlgorithm = "default",
    BankStatus status = BankStatus.Active,
    string? successorBankCode = null,
    string? legacyName = null,
    string? legacyBic = null)
```

Properties: `CountryCode`, `BankCode`, `Bic`, `Name`, `ShortName`, `Primary`,
`ChecksumAlgorithm`, `Status`, `SuccessorBankCode`, `LegacyName`, `LegacyBic`.

#### `BankStatus`

`Active`, `Merged`, `Closed`, `Delisted`.

#### `BankRegistry`

`public sealed class BankRegistry` — an immutable index of bank records.

| Member | Description |
| --- | --- |
| `static BankRegistry Default` | Built-in snapshot. |
| `BankRegistry(IEnumerable<Bank> banks)` | Duplicates are preserved. |
| `IReadOnlyList<Bank> Banks` | All records in original order. |
| `IReadOnlyList<string> Countries` | Countries in first-seen order. |
| `IReadOnlyList<Bank> GetBanksByCountry(string countryCode)` | Records for a country; empty if none. |
| `IReadOnlyList<Bank> GetBanksByCode(string countryCode, string bankCode)` | Records for a bank code; empty if none. |
| `IReadOnlyList<Bank> GetBanksByBic(string bic)` | Records matching a current or legacy BIC in the BIC's country. |
| `IReadOnlyList<string> GetBicCandidates(string countryCode, string bankCode)` | Ranked canonical BICs. **Throws `KeyNotFoundException` for an unknown code**; empty if the bank has no BIC. |
| `Bank? FindBank(string countryCode, string bankCode)` | Highest-ranked record, or `null`. |
| `string? FindBic(string countryCode, string bankCode)` | Highest-ranked canonical BIC, or `null`. |

> [!NOTE]
> `BankRegistry.GetBicCandidates` throws for unknown codes, while
> `AccountNumber.GetBicCandidates` returns an empty list.

```csharp
var banks = BankRegistry.Default.GetBanksByCode("DE", "37040044");
var candidates = BankRegistry.Default.GetBicCandidates("DE", "37040044");
```

The built-in snapshot preserves names, status, checksum methods, primary
flags, successor/legacy fields, leading zeros and duplicates.

### SEPA participation

Runnable examples: [`SepaExamples.cs`](SchwiftyNET.Tests/Examples/SepaExamples.cs)

#### `SepaScheme` and `SepaSchemeCodes`

| `SepaScheme` | Code |
| --- | --- |
| `CreditTransfer` | `SCT` |
| `CoreDirectDebit` | `COR` |
| `BusinessToBusinessDirectDebit` | `B2B` |
| `CardClearing` | `SCC` |

- `static string SepaSchemeCodes.ToCode(SepaScheme scheme)`
- `static bool SepaSchemeCodes.TryParse(string? code, out SepaScheme scheme)`

#### `SepaRegistryEntry`

`public sealed record SepaRegistryEntry` with constructor
`SepaRegistryEntry(string bic, IEnumerable<SepaScheme> schemes)`. Properties:
`string Bic` (normalized) and `IReadOnlySet<SepaScheme> Schemes` (immutable
copy).

#### `SepaRegistry`

| Member | Description |
| --- | --- |
| `static SepaRegistry Default` | Built-in SCL snapshot. |
| `SepaRegistry(IEnumerable<SepaRegistryEntry> entries)` | Requires unique canonical BICs. |
| `IReadOnlyList<SepaRegistryEntry> Entries` | Entries in original order. |
| `IReadOnlySet<SepaScheme>? GetSchemes(string bic)` | Direct lookup: `null` for an unlisted BIC, a possibly empty set for a listed one. |

#### Lookup rules

| Query | Unlisted BIC | Listed BIC | Unlisted branch of a listed primary office |
| --- | --- | --- | --- |
| `SepaRegistry.GetSchemes` | `null` | Its schemes (possibly empty) | `null` |
| `Bic.GetSepaSchemes`, `Iban`/`Bban.GetSepaSchemes` | Empty set | Its schemes (possibly empty) | Primary office's schemes |

- A directly listed branch always overrides its primary office, even when
  its own set is empty.
- The built-in snapshot has no known-empty entries; caller-supplied
  registries may contain them.
- `IsInSepaZone` (country level) is independent of scheme participation.
- A listing is historical metadata, not proof of current payment
  reachability.

```csharp
var listed = SepaRegistry.Default.GetSchemes("COBADEFF"); // SCT, COR, B2B, SCC
var viaBic = Bic.Parse("COBADEFF").GetSepaSchemes();
```

### Countries

Runnable examples: [`CountryExamples.cs`](SchwiftyNET.Tests/Examples/CountryExamples.cs)

#### `CountryCode`

`public sealed record CountryCode` with constructor `CountryCode(string value)`
— a normalized two-letter code (`Value`, `ToString()`). It checks structure
only, not assignment.

#### `Country`

`public sealed partial record Country`

| Member | Description |
| --- | --- |
| `Country(string alpha2, string alpha3, string numeric, string name, string? officialName = null, string? commonName = null)` | Creates a record without checking ISO assignment. |
| `Alpha2`, `Alpha3`, `Numeric` | Normalized codes; `Numeric` keeps leading zeros. |
| `Name`, `OfficialName`, `CommonName` | Names (the last two may be `null`). |
| `static IReadOnlyList<Country> All` | All 249 built-in records. |
| `static Country Belgium`, `Germany`, … | One named property per built-in country; each call creates a new record. |
| `static bool IsAssigned(string countryCode, CountryRegistry? registry = null)` | Whether the alpha-2 code is listed. |
| `static Country? GetByAlpha2(string alpha2, CountryRegistry? registry = null)` | Lookup by two-letter code. |
| `static Country? GetByAlpha3(string alpha3, CountryRegistry? registry = null)` | Lookup by three-letter code. |
| `static Country? GetByNumeric(string numeric, CountryRegistry? registry = null)` | Lookup by three-digit code. |

#### `CountryRegistry`

| Member | Description |
| --- | --- |
| `static CountryRegistry Default` | Built-in snapshot (249 records). |
| `CountryRegistry(IEnumerable<Country> countries)` | Requires unique alpha-2, alpha-3 and numeric codes. |
| `IReadOnlyList<Country> Countries` | Records in original order. |
| `GetByAlpha2`, `GetByAlpha3`, `GetByNumeric`, `IsAssigned` | Same as the static `Country` methods. |

Malformed codes (wrong length or characters) throw `ArgumentException`;
well-formed but unlisted codes return `null`/`false`.

`XK` (Kosovo) is not in the country snapshot: `Country.IsAssigned("XK")` is
`false` and `GetCountry()` returns `null` for it. The BIC ISO-country checks
accept it as an explicit exception.

```csharp
var belgium = CountryRegistry.Default.GetByAlpha2("BE");
var same = Country.GetByNumeric("056");
```

### National checksums

Runnable examples: [`NationalChecksumExamples.cs`](SchwiftyNET.Tests/Examples/NationalChecksumExamples.cs)

#### `NationalChecksumStatus`

| Value | Meaning | Verified? |
| --- | --- | --- |
| `Valid` | The selected algorithm accepts the account. | Yes |
| `Invalid` | The selected algorithm rejects the account. | Yes (failed) |
| `UnsupportedAlgorithm` | The country or bank method is not implemented. This includes layouts that declare a national checksum field without a registered algorithm (for example AL, HU and SE). | **No** |
| `UnknownBank` | No bank was found to select a required bank-specific method (Germany). | **No** |
| `NotApplicable` | No algorithm is registered and the layout has no national checksum field. | **No** |

Always inspect the status explicitly; only `Valid` means a checksum was
verified.

#### Supported algorithms

- **Common (`default`) method:** BA, BE, CZ, EE, ES, FI, FR, IS, IT, MC, ME,
  MK, MR, NO, PL, PT, RS, SI, SK, SM, TL, TN, XK.
- **Germany:** 104 registered bank-specific methods (list them with
  `NationalChecksum.GetAlgorithms("DE")`). There is no `DE:default`, so an
  unknown German bank gives `UnknownBank`.
- **Not registered:** the upstream Dutch eleven-test.
- **Embedded check digits:** CZ, SK, IS and DE validate digits inside other
  components rather than a separate checksum field.

**Method selection:** the highest-ranked bank's `ChecksumAlgorithm` is used.
Countries with a common method fall back to `default` when no bank is found.

#### `NationalChecksum` (`SchwiftyNET.Tools`)

| Member | Description |
| --- | --- |
| `static IReadOnlyList<string> GetAlgorithms(string countryCode)` | Registered method identifiers; empty if none. |
| `static string Calculate(string countryCode, IReadOnlyDictionary<BbanComponent, string> components, string algorithm = "default")` | The check digits for the components; CZ and SK have no separate digit and return `""`. Throws `NotSupportedException` for an unregistered method, `ArgumentException` for missing or invalid components and `BbanFormatException` when no valid digit exists (Norway). |
| `static bool IsValid(string countryCode, IReadOnlyDictionary<BbanComponent, string> components, string expected, string algorithm = "default")` | Checks the components against `expected`. The embedded methods (CZ, SK, IS, DE) ignore `expected`; pass `""`. |
| `static NationalChecksumStatus Validate(Bban bban, IbanSpecification specification, BankRegistry? bankRegistry = null)` | Same as `Bban.ValidateNationalChecksum`. |
| `static bool TrySolve(string countryCode, IReadOnlyDictionary<BbanComponent, string> components, out IReadOnlyDictionary<BbanComponent, string>? solution, string algorithm = "default")` | Repairs embedded digits into an immutable copy; `false` and `null` when unsolvable. |

`TrySolve` details:

- Supply complete, padded component bodies.
- Repairs: CZ/SK trailing branch and account digits; IS holder index 8; DE
  the selected method's check positions.
- Separate-digit methods return the components unchanged; use `Calculate`.
- Unsupported methods and malformed inputs throw.

```csharp
using SchwiftyNET.Tools;

var digits = NationalChecksum.Calculate("BE", new Dictionary<BbanComponent, string>
{
    [BbanComponent.BankCode] = "539",
    [BbanComponent.BranchCode] = "",
    [BbanComponent.AccountCode] = "0075470"
}); // "34"
```

#### `NationalChecksumPrimitives` (`SchwiftyNET.Tools`)

Shared numeric helpers used by the algorithms:

- `static BigInteger Numerify(string value)` — letters A–Z become 10–35.
- `static string Iso7064(BigInteger number, int modulus, Func<int, int> postProcess, int minimumDigits = 2)`
- `static int Weighted(IEnumerable<char> value, int modulus, IEnumerable<int> weights)`
- `static string Luhn(string value)`

### Checksum-aware construction

Runnable examples: [`ConstructionExamples.cs`](SchwiftyNET.Tests/Examples/ConstructionExamples.cs)

`Bban.FromComponents` and `Iban.FromComponents` build an account number from
named components.

```csharp
var created = Iban.FromComponents(
    IbanSpecificationRegistry.Default.GetSpecification("BE")!,
    new Dictionary<BbanComponent, string>
    {
        [BbanComponent.BankCode] = "539",
        [BbanComponent.AccountCode] = "75470"
    }); // BE68539007547034
```

What construction does:

1. Copies the caller's dictionary (it is never modified).
2. Normalizes values and left-pads them with zeros; unused positions become
   zeros.
3. Splits a combined bank/branch value.
4. Applies country defaults to omitted or empty components only; explicit
   values win.
5. Selects the highest-ranked bank's checksum method from the bank registry.
6. Repairs embedded digits (CZ/SK, IS, DE).
7. Calculates separate national digits, replacing supplied checksum digits
   (Poland's checksum may overwrite the last bank-code digit).
8. Validates the result against the layout and, for `Iban`, calculates the
   ISO 7064 check digits.

Errors:

| Situation | Exception |
| --- | --- |
| Oversized, non-alphanumeric or `null` component value; a nonempty value for a component without a position | `ArgumentException` |
| Undefined `BbanComponent` value | `ArgumentOutOfRangeException` |
| Layout without positions; overlapping body ranges (only checksum ranges may overlap, notably in PL) | `NotSupportedException` |
| Unregistered checksum method, including layouts with a national checksum field but no algorithm (for example AL, HU and SE) | `NotSupportedException` |
| Unknown German bank | `KeyNotFoundException` |
| Unsolvable body (including Norway's impossible digit), or a result that does not match the layout | `BbanFormatException`, also from `Iban.FromComponents` |

It never retries or picks another bank. Countries without a registered method
and without a checksum field are built without claiming verification.

> [!NOTE]
> This bank-specific selection and repair is an opt-in .NET extension;
> schwifty's ordinary construction uses only country defaults.

### Constrained random generation

Runnable examples: [`RandomGenerationExamples.cs`](SchwiftyNET.Tests/Examples/RandomGenerationExamples.cs)

Both `Bban` and `Iban` have the same five `GenerateRandom` overloads:

| Overload | Notes |
| --- | --- |
| `GenerateRandom(IbanSpecification specification, Random random)` | Built-in registry; the checksum status is discarded. |
| `GenerateRandom(IbanSpecification specification, Random random, BankRegistry? bankRegistry, out NationalChecksumStatus checksumStatus, IReadOnlyDictionary<BbanComponent, string>? components = null, bool useRegistry = true, int maxAttempts = 200)` | Full control for one country. |
| `GenerateRandom(IbanSpecification specification, Random random, out NationalChecksumStatus checksumStatus, IReadOnlyDictionary<BbanComponent, string>? components = null, bool useRegistry = true, int maxAttempts = 200, BankRegistry? bankRegistry = null)` | Status-first variant with an optional registry. |
| `GenerateRandom(Random random, IbanSpecificationRegistry? specifications, BankRegistry? bankRegistry, out NationalChecksumStatus checksumStatus, IReadOnlyDictionary<BbanComponent, string>? components = null, bool useRegistry = true, int maxAttempts = 200)` | Picks a random country from the bank registry. |
| `GenerateRandom(Random random, out NationalChecksumStatus checksumStatus, IbanSpecificationRegistry? specifications = null, BankRegistry? bankRegistry = null, IReadOnlyDictionary<BbanComponent, string>? components = null, bool useRegistry = true, int maxAttempts = 200)` | Same, with optional registries. |

```csharp
var generated = Iban.GenerateRandom(
    IbanSpecificationRegistry.Default.GetSpecification("DE")!,
    new Random(42), out var checksumStatus);
// Only NationalChecksumStatus.Valid means the national checksum was verified.
```

Parameters:

- `components` — optional constraints. Empty values are omitted; values are
  normalized and padded. A combined bank/branch value is split, and an explicit
  branch wins. Oversized or malformed values are rejected (schwifty silently
  truncates).
- `useRegistry` — pick a random **active** bank when the lookup components are
  not all constrained. Fully constrained lookup keys are always resolved, even
  when `false`.
- `maxAttempts` — positive bound on candidate bodies (default 200).

Behavior:

- Precedence: explicit constraints, then bank lookup values, then country
  defaults.
- If **any** component consumed by an embedded algorithm is constrained,
  embedded repair is skipped and pinned digits are never changed.
- Separate national digits are recalculated where a country default exists,
  including Poland's overlapping bank digit.
- Only structural/checksum rejections are retried. A candidate with an
  `Invalid` checksum is never returned, so `checksumStatus` is `Valid`,
  `UnknownBank`, `UnsupportedAlgorithm` or `NotApplicable`.
- Layouts without positions (built in: GW and IR) support only unconstrained
  generation.
- Equal seeds reproduce results only with the same .NET runtime and registry;
  Python's random sequences are not reproduced.

Errors:

| Situation | Exception |
| --- | --- |
| `maxAttempts` below 1 | `ArgumentOutOfRangeException` |
| Oversized, non-alphanumeric or `null` constraint | `ArgumentException` |
| Constraint for a component without a position | `NotSupportedException` |
| Layout without positions in a country that has a registered national method | `NotSupportedException` |
| Format with a literal space (`e`) | `NotSupportedException` |
| Country-choosing overloads: bank registry without countries, or no specification for the chosen country | `KeyNotFoundException` |
| Every attempt rejected | `BbanGenerationException` with `Attempts` and the last rejection as `InnerException` |

> [!CAUTION]
> Generated values are synthetic examples. They do not represent real
> accounts.

### `IbanCheckDigits`

Runnable examples: [`IbanCheckDigitsExamples.cs`](SchwiftyNET.Tests/Examples/IbanCheckDigitsExamples.cs)

`public static class IbanCheckDigits` (namespace `SchwiftyNET`):

| Member | Description |
| --- | --- |
| `static string Calculate(string countryCode, string bban)` | Two ISO 7064 MOD 97-10 check digits. |
| `static bool IsValid(string iban)` | Checks structure and check digits only (no country layout); rejects check digits `00`, `01` and `99`. |

```csharp
var digits = IbanCheckDigits.Calculate("DE", "370400440532013000"); // "89"
```

### Type converters

Runnable examples: [`TypeConverterExamples.cs`](SchwiftyNET.Tests/Examples/TypeConverterExamples.cs)

`IbanTypeConverter` and `BicTypeConverter` (`SchwiftyNET.Tools`) convert
between `string` and `Iban`/`Bic` using generic parsing and the normalized
`Value`. They are attached to the types through `[TypeConverter]`.

Serialization adapters (for example `System.Text.Json` converters),
DataAnnotations attributes and framework model validation are intentionally
left to consumer applications; build them on these converters and the
parsing APIs.

### Exceptions

Runnable examples: [`ExceptionExamples.cs`](SchwiftyNET.Tests/Examples/ExceptionExamples.cs)

| Type | Base | Notes |
| --- | --- | --- |
| `IbanFormatException(string message)` | `FormatException` | Invalid IBAN or layout mismatch. |
| `BbanFormatException(string message)` | `FormatException` | Invalid BBAN, layout mismatch or unsolvable checksum. |
| `BbanGenerationException(int attempts, BbanFormatException innerException)` | `InvalidOperationException` | Exposes `int Attempts`. |

## Limitations and caveats

- No API proves that an account or BIC exists, is assigned, is owned by
  anyone or is reachable for payments.
- Registry snapshots are pinned and may be missing, ambiguous or stale; the
  data manifests under [Data sources](#data-sources) record their revision
  and date. Candidate lists can be empty or contain several BICs.
- Aspirational layouts cover countries outside the SWIFT IBAN registry; their
  IBANs may be rejected by banking systems.
- Do not log complete account numbers or other sensitive financial data.
- Python-only mechanics of schwifty (for example monkeypatching and
  subclassing) are not reproduced.

## Data sources

| Data | Source |
| --- | --- |
| Reference implementation | [schwifty](https://github.com/mdomke/schwifty) at [`20ea643e`](https://github.com/mdomke/schwifty/tree/20ea643e4c1c9f0adec4d5529977a47df13f3af1) |
| IBAN specifications | [SWIFT IBAN Registry](https://www.swift.com/standards/data-standards/iban-international-bank-account-number), via schwifty's [registry updater](https://github.com/mdomke/schwifty/blob/20ea643e4c1c9f0adec4d5529977a47df13f3af1/scripts/get_iban_registry.py) and [registry notes](https://github.com/mdomke/schwifty/blob/20ea643e4c1c9f0adec4d5529977a47df13f3af1/schwifty/iban_registry/README.md) |
| Bank records | Multiple country-specific providers, via schwifty |
| SEPA participation | [Bundesbank SCL directory](https://www.bundesbank.de/en/tasks/payment-systems/rps/sepa-clearer/scl-directory/scl-directory-626672), via schwifty |
| Countries | Independently selected from [Wikidata structured data (CC0)](https://www.wikidata.org/wiki/Wikidata:Licensing) |

Rights status:

- SWIFT describes its registry as downloadable free of charge; availability
  alone does not establish redistribution terms.
- Redistribution rights and required notices for the bank, IBAN and SEPA
  datasets remain **under review**. schwifty's MIT license covers its software,
  not the underlying data.
- A user-supplied [registry TXT](docs/iban-registry_2.txt) is present in the
  repository; its provenance and redistribution terms have not been verified.
- The bank, IBAN specification and SCL snapshots are compiled into the
  library at the owner's request.

Snapshot metadata is kept in the data manifests:
[banks](SchwiftyNET/Data/Banks/manifest.md),
[IBAN specifications](SchwiftyNET/Data/IbanSpecifications/manifest.md) and
[SCL participation](SchwiftyNET/Data/Sepa/manifest.md).

## Development

| Task | Command (from the repository root) |
| --- | --- |
| Build and test both target frameworks | `dotnet test SchwiftyNET.slnx` |
| Run only the README examples | `dotnet test SchwiftyNET.slnx --filter "FullyQualifiedName~SchwiftyNET.Tests.Examples"` |
| Create a local package | `dotnet pack SchwiftyNET\SchwiftyNET.csproj --configuration Release` |

- The [CI workflow](.github/workflows/ci.yml) tests both frameworks and packs
  the library without publishing it.
- The local package is **not release-ready** while data rights, required
  notices and parity limitations remain unresolved.
- When the public API changes, update the [API reference](#api-reference) in
  this README, the matching tests and their examples (see the
  [README and license update](.github/skills/schwiftynet-readme-license-update/SKILL.md)
  procedure).

### Tests

The tests in [SchwiftyNET.Tests](SchwiftyNET.Tests) are grouped in folders
that follow this README. Each folder is also the last part of the test
namespace, for example `SchwiftyNET.Tests.Banks`.

| Folder | Covers |
| --- | --- |
| [`Examples`](SchwiftyNET.Tests/Examples) | One class per README section, with one short test per documented feature. Start here to see how an API is used. |
| `AccountNumbers` | IBAN and BBAN parsing, normalization, equality, country-layout validation and IBAN check digits. |
| `Bics` | BIC parsing, country validation and bank lookups. |
| `Specifications` | `IbanSpecification`, its registry and every built-in layout. |
| `Banks` | `Bank`, `BankRegistry`, IBAN-to-BIC lookups and the built-in bank snapshot. |
| `Sepa` | The SEPA registry, the lookup rules and the built-in SCL snapshot. |
| `Registries` | Behavior shared by all registries: defaults, concurrent reads and input validation. |
| `Countries` | `CountryCode`, `Country`, `CountryRegistry` and the built-in snapshot. |
| `NationalChecksums` | The national checksum algorithms, including every German method. |
| `Construction` | `Bban.FromComponents` and `Iban.FromComponents`. |
| `Generation` | `Bban.GenerateRandom` and `Iban.GenerateRandom`. |
| `TypeConverters` | The IBAN and BIC type converters. |
| `Fixtures` | Shared test data, such as the pinned source layouts and SCL memberships. |

Conventions:

- Example classes are named `<ReadmeSection>Examples`; all other test classes
  are named `<Subject>Tests`.
- Test methods are named as a sentence that starts with the member or subject
  under test, for example `FromBbanCalculatesTheCheckDigits`.

Test coverage includes:

- all 127 layouts (components, formatting, BBAN-to-IBAN construction);
- every nonempty built-in bank key across 47 countries;
- all 45 enabled upstream IBAN-to-BIC vectors, including foreign BICs;
- registered national algorithms against upstream calculation, validation and
  repair vectors, plus all 24 applicable upstream example IBANs through
  validation, construction and fully constrained generation.

The unregistered Dutch eleven-test and Python-only object mechanics are
excluded; parsing-option decisions remain open.

### Maintenance

Follow the procedure that applies:

- [Registry update](.github/skills/schwiftynet-registry-update/SKILL.md) —
  data layout, snapshot interpretation and verification requirements.
- [README and license update](.github/skills/schwiftynet-readme-license-update/SKILL.md)
  — documentation, API reference, notices and package metadata.
- [Upstream version update](.github/skills/schwiftynet-upstream-version-update/SKILL.md)
  — moving to a new schwifty commit.

Registry updates require a fresh SWIFT TXT supplied by the user and a
separate rights review for each input. The importer, its development-only
tests, the development CLI and the input-manifest file have been removed;
there is currently **no executable registry import/update procedure**. A
future data update must re-establish one with verified inputs, deterministic
output, reviewed diffs and the registry-update skill's removal-approval
procedure. Normal builds, tests and packages need no source inputs, Python,
network access or runtime JSON.

## Publishing

CI never publishes packages. Before a release:

1. Verify data redistribution rights, required notices, package metadata and
   documented parity limitations.
2. Push this README, `LICENSE` and `THIRD-PARTY-NOTICES.md` to the public
   `main` branch. The package README links to those files and to the API
   reference in this README.
3. Sign in to [NuGet.org](https://www.nuget.org/packages/manage/upload) as the
   package owner and upload the `.nupkg`.
4. Verify the package ID, ownership and metadata, and preview the package
   README.
5. Submit, then check the package page after NuGet's validation.

See Microsoft's
[publishing instructions](https://learn.microsoft.com/en-us/nuget/nuget-org/publish-a-package).

## License

- SchwiftyNET is licensed under the [MIT license](LICENSE).
- Third-party software and data notices are in
  [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

### Upstream software license

The following notice covers the schwifty software adaptations, not permission
to redistribute every underlying registry dataset.

The MIT License (MIT)

Copyright (c) 2021 Martin Domke

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
