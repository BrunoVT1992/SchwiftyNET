# SchwiftyNET

IBAN, BBAN and BIC parsing and validation for .NET, with national checksums,
IBAN-to-BIC lookup and SEPA participation lookup.

SchwiftyNET is a .NET port of the Python library
[schwifty](https://github.com/mdomke/schwifty) by Martin Domke, based on
commit [`20ea643e`](https://github.com/mdomke/schwifty/tree/20ea643e4c1c9f0adec4d5529977a47df13f3af1).

> **Work in progress:** this package is not yet approved for public release.
> Redistribution rights for the bundled bank, IBAN and SEPA data are still
> under review.

**Full API reference, documentation and source:**
<https://github.com/BrunoVT1992/SchwiftyNET>

## Installation

```powershell
dotnet add package SchwiftyNET
```

Targets .NET 10 and .NET 11. No runtime dependencies: all registry data is
compiled into the assembly (no Python, network access or JSON files).

SchwiftyNET follows [schwifty's release version numbers](https://github.com/mdomke/schwifty/#versioning).

See [GitHub Releases](https://github.com/BrunoVT1992/SchwiftyNET/releases) for release notes and version history.

## Quick start

```csharp
using SchwiftyNET;

// Parse and validate against the built-in country layouts.
var iban = IbanSpecificationRegistry.Default.ParseIban("DE89 3704 0044 0532 0130 00");
Console.WriteLine(iban.Formatted); // DE89 3704 0044 0532 0130 00

// Look up the bank, BIC and SEPA schemes.
var specification = IbanSpecificationRegistry.Default.GetSpecification(iban.CountryCode.Value)!;
var bic = iban.FindBic(specification);            // COBADEFF
var schemes = iban.GetSepaSchemes(specification); // SCT, COR, B2B, SCC

// National checksums are only checked when you ask for them.
var status = iban.ValidateNationalChecksum(specification); // Valid

// Parse a BIC.
if (Bic.TryParse("COBADEFFXXX", out var parsedBic))
{
    Console.WriteLine(parsedBic!.CanonicalValue); // COBADEFF
}
```

## Features

- **IBAN and BBAN:** generic parsing (ISO 7064 check digits), country-specific
  layout validation, formatting, component extraction, construction from
  components and constrained random generation.
- **BIC:** structural parsing, optional ISO-country and SWIFT-prefix checks,
  and bank lookups.
- **National checksums:** 23 countries plus Germany's bank-specific methods,
  reported through an explicit `NationalChecksumStatus`.
- **Built-in registries** (replaceable with your own data):
  - 127 IBAN country/territory layouts (22 aspirational);
  - 34,142 bank records across 47 countries;
  - 4,724 SEPA (SCL) BICs across 49 countries;
  - 249 countries.

## Things to know

- Parsing never verifies national checksums; call `ValidateNationalChecksum`.
  Only `NationalChecksumStatus.Valid` means a checksum was verified.
- Invalid input throws `IbanFormatException`, `BbanFormatException` or
  `FormatException`; the `TryParse` methods return `false` instead.
- No API proves that an account or BIC exists, is owned by anyone or is
  reachable for payments. Registry data is a pinned snapshot and can be
  missing, ambiguous or stale.
- Do not log complete account numbers.

See the [API reference](https://github.com/BrunoVT1992/SchwiftyNET#api-reference)
for every type, overload, default and exception.

## License and data sources

- SchwiftyNET: [MIT](https://github.com/BrunoVT1992/SchwiftyNET/blob/main/LICENSE)
- schwifty, the software this port adapts: MIT, Copyright (c) 2021 Martin
  Domke. The full notice is in
  [THIRD-PARTY-NOTICES.md](https://github.com/BrunoVT1992/SchwiftyNET/blob/main/THIRD-PARTY-NOTICES.md),
  which is also included in this package.
- Bundled data, taken from the pinned schwifty snapshot: IBAN layouts from the
  [SWIFT IBAN Registry](https://www.swift.com/standards/data-standards/iban-international-bank-account-number),
  SEPA participation from the
  [Deutsche Bundesbank SCL directory](https://www.bundesbank.de/en/tasks/payment-systems/rps/sepa-clearer/scl-directory/scl-directory-626672)
  and bank records from country-specific providers. Country records come from
  [Wikidata (CC0)](https://www.wikidata.org/wiki/Wikidata:Licensing).
