# SchwiftyNET

IBAN, BBAN and BIC parsing and validation for .NET, with national checksums,
IBAN-to-BIC lookup and SEPA participation lookup.

SchwiftyNET is a .NET port of the Python library
[schwifty](https://github.com/mdomke/schwifty/) by Martin Domke.
Its behavior, algorithms and registry snapshots are adapted from schwifty.

**Full documentation, API reference and source:**
<https://github.com/BrunoVT1992/SchwiftyNET>

## Installation

```powershell
dotnet add package SchwiftyNET
```

Targets .NET 8, .NET 9, .NET 10 and .NET 11. No runtime dependencies: all
registry data is compiled into the assembly (no Python, network access or JSON
files).

SchwiftyNET follows [schwifty's release version numbers](https://github.com/mdomke/schwifty/#versioning).
Matching versions identify the upstream release line being ported, not
identical APIs or automatic updates from upstream `main`. See
[GitHub Releases](https://github.com/BrunoVT1992/SchwiftyNET/releases) for
release notes.

## Quick start

```csharp
using SchwiftyNET;

// Parse and validate against the built-in country layouts.
var iban = IbanSpecificationRegistry.Default.ParseIban("DE89 3704 0044 0532 0130 00");
Console.WriteLine(iban.Formatted); // DE89 3704 0044 0532 0130 00

// Read components and look up the bank, BIC and SEPA schemes in the built-in registries.
string bankCode = iban.BankCode;   // 37040044
string? bankName = iban.BankName;  // Commerzbank
Bic? bic = iban.Bic;               // COBADEFF
var schemes = iban.SepaSchemes;    // SCT, COR, B2B, SCC

// National checksums are only checked when you ask for them.
var status = iban.ValidateNationalChecksum(iban.Specification!); // Valid
// Or check the layout and the national checksum in one call.
bool verified = IbanSpecificationRegistry.Default.IsValidIbanWithNationalChecksum(iban.Value); // true

// Parse a BIC.
if (Bic.TryParse("COBADEFFXXX", out var parsedBic))
{
    Console.WriteLine(parsedBic!.CanonicalValue); // COBADEFF
}
```

## Features

- **IBANs and BICs:** parsing, country-specific layout validation,
  formatting, component extraction, bank and BIC lookups, retired bank codes,
  SEPA scheme participation, construction from components and random
  generation for test data.
  [Read more](https://github.com/BrunoVT1992/SchwiftyNET#ibans-and-bics-by-example)
- **National account numbers:** BBAN parsing and national check digits for 24
  countries, including the bank-specific methods of German banks.
  [Read more](https://github.com/BrunoVT1992/SchwiftyNET#national-account-numbers)
- **Registries** (replaceable with your own data):
  [read more](https://github.com/BrunoVT1992/SchwiftyNET#registries)
  - 127 IBAN country/territory layouts (22 aspirational);
  - 34,142 bank records across 47 countries;
  - 4,724 SEPA (SCL) BICs across 49 countries;
  - 249 countries.

## Things to know

- Parsing never verifies national checksums; call `ValidateNationalChecksum`
  or `IsValidIbanWithNationalChecksum`. Only `NationalChecksumStatus.Valid`
  means a checksum was verified.
- Invalid input throws `IbanFormatException`, `BbanFormatException` or
  `FormatException` with a message that names the reason; the `TryParse`
  methods return `false` instead.
- Like schwifty, `Iban.FromComponents` and `Bban.FromComponents` keep check
  digits inside other components (for example of German account codes) as
  given; pass `repairNationalChecksum: true` to repair them.
- No API proves that an account or BIC exists, is owned by anyone or is
  reachable for payments. Registry data is a pinned snapshot and can be
  missing, ambiguous or stale.
- Do not log complete account numbers.

## Documentation

- [IBANs and BICs by example](https://github.com/BrunoVT1992/SchwiftyNET#ibans-and-bics-by-example)
- [National account numbers](https://github.com/BrunoVT1992/SchwiftyNET#national-account-numbers)
- [Registries](https://github.com/BrunoVT1992/SchwiftyNET#registries)
- [API reference](https://github.com/BrunoVT1992/SchwiftyNET#api-reference):
  every type, overload, default and exception
- [Differences from schwifty](https://github.com/BrunoVT1992/SchwiftyNET#differences-from-schwifty)

## License and data sources

- SchwiftyNET: [MIT](https://github.com/BrunoVT1992/SchwiftyNET/blob/main/LICENSE)
- schwifty, the software this port adapts: MIT, Copyright (c) 2021 Martin
  Domke. The full notice is in
  [THIRD-PARTY-NOTICES.md](https://github.com/BrunoVT1992/SchwiftyNET/blob/main/THIRD-PARTY-NOTICES.md).

### Upstream software license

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