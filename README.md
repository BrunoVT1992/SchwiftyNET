# SchwiftyNET

A .NET library for IBAN, BBAN and BIC parsing and validation, national
checksums, IBAN-to-BIC lookup and SEPA participation lookup.

> SchwiftyNET is a .NET port of the Python library
> [**schwifty**](https://github.com/mdomke/schwifty/) by Martin Domke.
> Its behavior, algorithms and registry snapshots are adapted from schwifty.
>
> - SchwiftyNET license: [MIT](LICENSE)
> - Third-party licenses and data provenance:
>   [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)
> - Upstream schwifty license: [MIT](https://github.com/mdomke/schwifty/blob/main/LICENSE)
>   (full text in [Upstream software license](#upstream-software-license))

## Contents

- **Get started:**
  [Installation](#requirements-and-installation) ·
  [Quick start](#quick-start) ·
  [Common tasks](#common-tasks)
- **Guides:**
  - [IBANs and BICs by example](#ibans-and-bics-by-example):
    [Basics](#basics) ·
    [Retired bank codes](#retired-bank-codes) ·
    [SEPA schemes](#sepa-schemes) ·
    [Validation](#validation) ·
    [Generation](#generation) ·
    [Random IBANs](#random-ibans) ·
    [Framework integration](#framework-integration)
  - [National account numbers](#national-account-numbers):
    [Working with a BBAN](#working-with-a-bban) ·
    [Computing check digits](#computing-check-digits) ·
    [Supported countries](#supported-countries)
  - [Registries](#registries):
    [Bank registry](#bank-registry) ·
    [SCL directory](#scl-directory) ·
    [IBAN registry](#iban-registry) ·
    [Country registry](#country-registry) ·
    [Built-in registries](#built-in-registries)
- **[Core concepts](#core-concepts):**
  [Namespaces](#namespaces) ·
  [Validation levels](#validation-levels) ·
  [Normalization](#normalization) ·
  [Equality, ordering and hashing](#equality-ordering-and-hashing) ·
  [Error handling](#error-handling)
- **[API reference](#api-reference):**
  - Account numbers and BICs:
    [`Iban`](#iban) ·
    [`Bban`](#bban) ·
    [`AccountNumber`](#accountnumber-shared-ibanbban-members) ·
    [`Bic`](#bic)
  - Layouts and registries:
    [`IbanSpecification`](#ibanspecification-componentrange-bbancomponent) ·
    [`IbanSpecificationRegistry`](#ibanspecificationregistry) ·
    [`Bank`, `BankRegistry`](#bank-bankstatus-bankregistry) ·
    [SEPA participation](#sepa-participation) ·
    [Countries](#countries)
  - Checksums, construction and generation:
    [National checksums](#national-checksums) ·
    [Construction from components](#construction-from-components) ·
    [Constrained random generation](#constrained-random-generation) ·
    [`IbanCheckDigits`](#ibancheckdigits)
  - Integration:
    [Type converters](#type-converters) ·
    [Exceptions](#exceptions)
- **More:**
  [Differences from schwifty](#differences-from-schwifty) ·
  [Limitations and caveats](#limitations-and-caveats) ·
  [Data sources](#data-sources) ·
  [Tests](#tests) ·
  [License](#license)

## Requirements and installation

```powershell
dotnet add package SchwiftyNET
```

- **Package:** [SchwiftyNET on NuGet](https://www.nuget.org/packages/SchwiftyNET).
- **Target frameworks:** `net8.0`,
  `net9.0`, `net10.0`, `net11.0`
- **Nullable reference types:** enabled throughout the public API.
- **Runtime dependencies:** none. No Python, network access, JSON or external
  data files; all registry data is compiled into the assembly.
- **Versioning:** SchwiftyNET follows
  [schwifty's release version numbers](https://github.com/mdomke/schwifty/tree/main#versioning).
  A matching version identifies the upstream release line being ported, not
  identical APIs or automatic updates from upstream `main`.
- **Release notes:** [GitHub Releases](https://github.com/BrunoVT1992/SchwiftyNET/releases).

## Quick start

Runnable examples: [`QuickStartExamples.cs`](SchwiftyNET.Tests/Examples/QuickStartExamples.cs)

```csharp
using SchwiftyNET;

// Parse and validate against the built-in country layouts.
var iban = IbanSpecificationRegistry.Default.ParseIban("DE89 3704 0044 0532 0130 00");
Console.WriteLine(iban.Value);     // DE89370400440532013000
Console.WriteLine(iban.Formatted); // DE89 3704 0044 0532 0130 00

// Read components and look up the bank, BIC and SEPA schemes in the built-in registries.
string bankCode = iban.BankCode;   // 37040044
string? bankName = iban.BankName;  // Commerzbank
Bic? bic = iban.Bic;               // COBADEFF
var schemes = iban.SepaSchemes;    // SCT, COR, B2B, SCC

// Explicitly verify the national checksum.
var status = iban.ValidateNationalChecksum(iban.Specification!); // Valid
// Or check the layout and the national checksum in one call.
bool verified = IbanSpecificationRegistry.Default.IsValidIbanWithNationalChecksum(iban.Value); // true

// Parse a BIC.
if (Bic.TryParse("COBADEFFXXX", out var parsedBic))
{
    Console.WriteLine(parsedBic!.CanonicalValue); // COBADEFF
}
```

### Common tasks

| I want to… | Use | Read more |
| --- | --- | --- |
| Parse an IBAN and check its country layout | `IbanSpecificationRegistry.Default.ParseIban` / `TryParseIban` | [Basics](#basics), [`IbanSpecificationRegistry`](#ibanspecificationregistry) |
| Check only the structure and check digits | `Iban.Parse` / `Iban.TryParse` | [`Iban`](#iban) |
| Verify a national checksum | `IsValidIbanWithNationalChecksum`, `iban.ValidateNationalChecksum` or `ParseIban(value, validateNationalChecksum: true)` | [Validation](#validation), [National account numbers](#national-account-numbers) |
| Read the bank code, account code or other components | `iban.BankCode`, `iban.AccountCode`, … | [Basics](#basics), [`AccountNumber`](#accountnumber-shared-ibanbban-members) |
| Find the bank or BIC behind an IBAN | `iban.Bank` / `iban.Bic`, or `FindBank` / `FindBic` / `GetBicCandidates` with your own registry | [Basics](#basics), [`AccountNumber`](#accountnumber-shared-ibanbban-members) |
| Check SEPA scheme participation | `iban.SepaSchemes` / `bic.GetSepaSchemes` | [SEPA schemes](#sepa-schemes) |
| Parse or validate a BIC | `Bic.Parse` / `Bic.TryParse` | [Validation](#validation), [`Bic`](#bic) |
| Build an IBAN from a BBAN or from its parts | `Iban.FromBban` / `Iban.FromComponents` | [Generation](#generation), [Construction from components](#construction-from-components) |
| Generate synthetic IBANs for tests | `Iban.GenerateRandom` | [Random IBANs](#random-ibans) |
| Query the bank, SEPA or IBAN registries | `BankRegistry`, `SepaRegistry`, `IbanSpecificationRegistry` | [Registries](#registries) |
| Look up a country | `Country.GetByAlpha2` / `CountryRegistry.Default` | [Countries](#countries) |
| Use my own layouts, banks or SEPA data | Create your own registries | [Built-in registries](#built-in-registries) |
| Know which exception to catch | `IbanFormatException`, `BbanFormatException`, `FormatException` | [Error handling](#error-handling) |

## IBANs and BICs by example

The .NET version of schwifty's
[IBANs and BICs by example](https://schwifty.readthedocs.io/en/latest/examples.html).

Runnable examples: [`IbansAndBicsByExampleExamples.cs`](SchwiftyNET.Tests/Examples/IbansAndBicsByExampleExamples.cs)

### Basics

An `Iban` is usually parsed from its string representation. Afterwards, you
can read all relevant components and meta-information of the IBAN as
properties:

```csharp
var specifications = IbanSpecificationRegistry.Default;
var iban = specifications.ParseIban("DE89 3704 0044 0532 0130 00");

string value = iban.Value;               // DE89370400440532013000
string formatted = iban.Formatted;       // DE89 3704 0044 0532 0130 00
CountryCode country = iban.CountryCode;  // DE
string bankCode = iban.BankCode;         // 37040044
string accountCode = iban.AccountCode;   // 0532013000
int length = iban.Length;                // 22
Bban bban = iban.Bban;                   // 370400440532013000
```

For many countries you can also get the BIC and the bank associated with the
bank code of the IBAN:

```csharp
Bic? bic = iban.Bic;        // COBADEFF
Bank? bank = iban.Bank;     // Commerzbank
```

These properties use the built-in registries. To use your own registries,
call the methods that take the country's `IbanSpecification`, such as
`GetComponent`, `FindBank` and `FindBic`; see
[`AccountNumber`](#accountnumber-shared-ibanbban-members).

A BIC identifies financial and non-financial institutions. `Bic` has a
similar interface:

```csharp
var bic = Bic.Parse("PBNKDEFFXXX");
string bankCode = bic.BankCode;              // PBNK
string branchCode = bic.BranchCode;          // XXX
CountryCode country = bic.CountryCode;       // DE
string locationCode = bic.LocationCode;      // FF
var domestic = bic.GetDomesticBankCodes();   // 10010010, 20010020, …, 86010090 (17 codes)
```

`GetDomesticBankCodes` lists the country-specific bank codes as they appear
in the IBAN. A BIC can belong to several bank codes, for example those of
banks that merged into the institution. The lists are ranked like the lookups
by bank code: active banks before merged, closed and delisted ones.
`FindBank` returns the best-ranked bank, the institution that services the BIC
today, and `BankName` its name:

```csharp
string? name = Bic.Parse("BSABESBB").BankName; // BANCO DE SABADELL, S.A.
```

The built-in bank registry covers 47 countries; see [Registries](#registries).

> [!NOTE]
> Unlike in schwifty, `Iban` and `Bic` are not string subclasses. Use
> `Value` (or `ToString()`) for string operations, for example
> `iban.Value[2..4]` returns `89`.

### Retired bank codes

Banks merge or close, but IBANs with their bank codes stay in circulation.
The bank registry keeps such retired bank codes. `Bank.Status` tells what
became of them: `Merged`, `Closed`, or `Delisted` if the source does not say
why it no longer lists the code. The code of a merged bank resolves to the
bank that services it today:

```csharp
var iban = Iban.FromComponents("DE", "13061088", "1234567");
Bank bank = iban.Bank!;

string name = bank.Name;                    // Volks- und Raiffeisenbank
BankStatus status = bank.Status;            // BankStatus.Merged
string? successor = bank.SuccessorBankCode; // 13061078
```

The name and BIC of the merged bank are kept, and its BIC still resolves to
its retired bank code:

```csharp
string? legacyName = bank.LegacyName;       // Raiffeisenbank Wismar
string? legacyBic = bank.LegacyBic;         // GENODEF1HWR
Bic? bic = iban.Bic;                        // GENODEF1HWI
var codes = Bic.Parse("GENODEF1HWR").GetDomesticBankCodes(); // 13061088
```

A bank that was closed, or is no longer listed without a known successor, is
still returned, so that an IBAN can be identified. No payments can be made to
it, so check its status before you initiate one:

```csharp
var bank = Iban.FromComponents("DE", "29020200", "1234567890").Bank!;
// bank.Name == "Greensill Bank", bank.Status == BankStatus.Delisted
```

### SEPA schemes

`Bic.GetSepaSchemes` tells which SEPA schemes the institution of a BIC takes
part in: credit transfers (`SCT`), core (`COR`) and business-to-business
(`B2B`) direct debits, and card clearing (`SCC`). The schemes come from the
SCL directory of the Deutsche Bundesbank, which lists the payment service
providers that can be reached through its SEPA clearer:

```csharp
bool core = Bic.Parse("AACSDE33").GetSepaSchemes().Contains(SepaScheme.CoreDirectDebit); // true
var schemes = Bic.Parse("DEUTDEDBPAL").GetSepaSchemes(); // { CreditTransfer }
```

- A branch BIC that the directory does not list has the schemes of its
  institution.
- The set is empty for a BIC that the directory does not list at all: its
  participation is unknown.
- SEPA Instant Credit Transfers are not covered by the directory.

`Iban.SepaSchemes` returns the schemes of the IBAN's bank, so that you can for
example check whether a direct debit can be collected from an account. Its
set is also empty if the registry knows no BIC for the bank code. Unlike
`InSepaZone`, which tells whether the account's country takes part in SEPA,
it tells whether its bank does:

```csharp
var iban = specifications.ParseIban("DE89 3704 0044 0532 0130 00");
bool inZone = iban.InSepaZone;                                           // true
bool directDebit = iban.SepaSchemes.Contains(SepaScheme.CoreDirectDebit); // true
```

See [SEPA participation](#sepa-participation) for the exact lookup rules.

### Validation

Parsing throws whenever a code is incorrect. Instead of schwifty's exception
hierarchy, SchwiftyNET uses one exception type per kind of value, with a
message that names the reason: `IbanFormatException`, `BbanFormatException`
(both `FormatException`s) and `FormatException` for BICs. See
[Error handling](#error-handling).

For IBANs, `IbanSpecificationRegistry.ParseIban` checks, in this order, the
characters, the country, the length and the country-specific format of the
BBAN (ISO 13616), and then the check digits:

```csharp
specifications.ParseIban("DX89 3704 0044 0532 0130 00"); // IbanFormatException: Unknown IBAN country code DX.
specifications.ParseIban("DE99 3704 0044 0532 0130 00"); // IbanFormatException: Invalid IBAN check digits 99.
```

The national check digits within the BBAN can be validated for 24 countries
(see [National account numbers](#national-account-numbers)). This validation
is opt-in. Pass `validateNationalChecksum: true` to reject an invalid national
checksum while parsing, or ask for its `NationalChecksumStatus`:

```csharp
specifications.ParseIban("DE20 2909 0900 8840 0170 00", validateNationalChecksum: true);
// IbanFormatException: Invalid national checksum for DE.

var iban = specifications.ParseIban("DE20 2909 0900 8840 0170 00");
var status = iban.ValidateNationalChecksum(iban.Specification!); // NationalChecksumStatus.Invalid
```

Not every country's national checksum is implemented. Where a country's BBAN
layout declares check digits but SchwiftyNET has no algorithm for them, the
digits are accepted as they are and the status is `UnsupportedAlgorithm`;
schwifty issues a `NationalChecksumNotVerified` warning instead. If the check
is mandatory for your use case, use `IsValidIbanWithNationalChecksum`, which
returns `true` only for a verified checksum:

```csharp
var hungarian = specifications.ParseIban("HU42 1177 3016 1111 1018 0000 0000", validateNationalChecksum: true); // accepted
var status = hungarian.ValidateNationalChecksum(hungarian.Specification!);       // UnsupportedAlgorithm
bool valid = specifications.IsValidIbanWithNationalChecksum(hungarian.Value);  // false
```

For BICs, parsing checks the length, the ISO 9362 structure and that the
country is assigned (the built-in ISO country snapshot, plus XK for Kosovo):

```csharp
Bic.Parse("PBNKDXFFXXX");  // FormatException: Invalid BIC country code DX; …
Bic.Parse("PBNKDXFFXXXX"); // FormatException: Invalid BIC length 12; …
Bic.Parse("PBNKD1FF");     // FormatException: Invalid BIC structure; …
```

BICs are validated according to ISO 9362:2022, which allows digits in the
business prefix (the first four characters). SWIFT still enforces letters
only; pass `enforceSwiftStructure: true` if strict SWIFT compliance is
required:

```csharp
Bic.Parse("1234DEWWXXX");                              // accepted
Bic.Parse("1234DEWWXXX", enforceSwiftStructure: true); // FormatException
```

If catching an exception would complicate your code flow, use the `TryParse`
methods. Like schwifty's `is_valid`, they do not validate the national check
digits:

```csharp
if (specifications.TryParseIban(value, out var parsed))
{
    // do something with parsed
}
```

There is no equivalent of schwifty's `allow_invalid`: an invalid IBAN can't be
represented as an `Iban`.

### Generation

`Iban.FromComponents` (schwifty's `IBAN.generate`) creates an IBAN from a
country code, bank code, account code and optional branch code. It calculates
the check digits for you:

```csharp
var iban = Iban.FromComponents("DE", "10010010", "12345");
string value = iban.Value;           // DE40100100100000012345
string digits = iban.ChecksumDigits; // 40
```

Even though the account code has fewer digits than required (German account
codes have 10 digits), zeros are added at the correct position.

For many countries that have a national checksum as part of the BBAN, its
value is calculated as well:

```csharp
var iban = Iban.FromComponents("ES", "2100", "0200051332", "0418");
string value = iban.Value;                    // ES9121000418450200051332
string national = iban.NationalChecksumDigits; // 45
```

Like in schwifty, check digits inside other components, such as the account
check digit of German banks, are kept as given, so `DE40100100100000012345`
has an invalid national checksum. Pass `repairNationalChecksum: true` to
select the bank's check digit method and repair them:

```csharp
var repaired = Iban.FromComponents("DE", "10010010", "12345", repairNationalChecksum: true);
string value = repaired.Value; // DE67100100100000012344
```

See [Construction from components](#construction-from-components) for the
dictionary overloads and all rules. `Iban.FromBban` creates an IBAN from an
existing BBAN.

For many countries you can also find the BIC of a domestic bank code. If
several BICs belong to it, `CandidatesFromBankCode` lists all known
candidates:

```csharp
string formatted = Bic.FromBankCode("DE", "43060967").Formatted; // GENO DE M1 GLS
var candidates = Bic.CandidatesFromBankCode("FR", "30004");
// BNPAFRPP, BNPAFRPPPXV, BNPAFRPPPVD, …, BNPAFRPPBOR, BNPAFRPP039 (22 BICs)
```

### Random IBANs

For tests and other use cases, `Iban.GenerateRandom` creates random but valid
IBANs. You can narrow down the result by country and components:

```csharp
var random = new Random();

var any = Iban.GenerateRandom(random, out _);       // any country
var british = Iban.GenerateRandom("GB", random);    // a British IBAN
var lloyds = Iban.GenerateRandom("GB", random, out _,
    new Dictionary<BbanComponent, string> { [BbanComponent.BankCode] = "LOYD" }); // Lloyds Bank
```

For countries with a bank registry, the bank code is taken from a random
active bank, so that the IBAN belongs to a known bank. Pass
`useRegistry: false` for a truly random bank code (which may still hit a known
bank once in a while):

```csharp
Bank? bank = Iban.GenerateRandom("DE", random).Bank; // a known German bank
var unregistered = Iban.GenerateRandom("DE", random, out _, useRegistry: false);
```

The `out` parameter returns the `NationalChecksumStatus` of the result. See
[Constrained random generation](#constrained-random-generation) for all
overloads and rules.
### Framework integration

schwifty integrates with Pydantic. SchwiftyNET ships `TypeConverter`s for
`Iban` and `Bic` instead, which frameworks that use `TypeDescriptor` (for
example configuration binding) pick up automatically. Serialization
adapters, DataAnnotations attributes and model validation are left to the
consuming application; see [Type converters](#type-converters).

## National account numbers

The .NET version of schwifty's
[National account numbers](https://schwifty.readthedocs.io/en/latest/national-accounts.html).

Runnable examples: [`NationalAccountNumberExamples.cs`](SchwiftyNET.Tests/Examples/NationalAccountNumberExamples.cs)

Every IBAN is built around a national account number, the BBAN (Basic Bank
Account Number), whose format is decided by the central bank or payment
authority of each country. Many countries protect it with their own check
digits, for example the RIB key in France, the *dígitos de control* in Spain
or the check digit methods of German banks. SchwiftyNET implements these
algorithms, so you can validate and complete domestic account numbers, also
where no IBAN is involved.

### Working with a BBAN

A `Bban` is created from a country code and the national account number. It
splits the number into its components and knows the bank behind it, just like
an `Iban`:

```csharp
var bban = new Bban("DE", "370400440532013000");

string bankCode = bban.BankCode;       // 37040044
string accountCode = bban.AccountCode; // 0532013000
string? name = bban.BankName;          // Commerzbank
Bic? bic = bban.Bic;                   // COBADEFF
```

`ThrowIfInvalidNationalChecksum` verifies the national check digits and throws
a `BbanFormatException` if they don't match, like schwifty's
`validate_national_checksum`. `ValidateNationalChecksum` returns the
`NationalChecksumStatus` instead, and
`IbanSpecificationRegistry.IsValidBbanWithNationalChecksum` returns `true` only
for a verified checksum:

```csharp
bban.ThrowIfInvalidNationalChecksum(bban.Specification!); // passes
new Bban("DE", "370400440532014000").ThrowIfInvalidNationalChecksum(bban.Specification!);
// BbanFormatException: Invalid national checksum for DE.

var status = bban.ValidateNationalChecksum(bban.Specification!);                                // Valid
bool valid = IbanSpecificationRegistry.Default.IsValidBbanWithNationalChecksum("DE", "370400440532014000"); // false
```

The components of a BBAN differ from country to country. A French BBAN
consists of a bank code, a branch code (*code guichet*), an account code and
the RIB key as national check digits:

```csharp
var french = new Bban("FR", "20041010050500013M02606");

string bankCode = french.BankCode;                   // 20041
string branchCode = french.BranchCode;               // 01005
string accountCode = french.AccountCode;             // 0500013M026
string checkDigits = french.NationalChecksumDigits;  // 06
```

### Computing check digits

`Bban.FromComponents` assembles a BBAN from its components and computes the
national check digits for you. Missing leading zeros are added as well:

```csharp
Bban.FromComponents("ES", "2100", "0200051332", "0418");     // 21000418450200051332
Bban.FromComponents("FR", "20041", "0500013M026", "01005");  // 20041010050500013M02606
Bban.FromComponents("DE", "37040044", "532013000");          // 370400440532013000
```

The parameters are the country code, bank code, account code and branch code.
For other components, such as an account type, pass a
`Dictionary<BbanComponent, string>` instead.

`Iban.FromComponents` does the same when it creates an IBAN, and
`Bban.GenerateRandom` generates random account numbers whose national check
digits are valid, which is useful for test data. Check digits embedded in
other components (Czech Republic, Germany, Iceland and Slovakia) are kept as
given unless you pass `repairNationalChecksum: true`; see
[Construction from components](#construction-from-components). For the
low-level algorithms, see [`NationalChecksum`](#nationalchecksum-schwiftynettools).
### Supported countries

The national check digits of the following countries are validated:

| Country | Algorithm |
| --- | --- |
| Belgium | MOD 97 over the bank and account code |
| Bosnia and Herzegovina, Kosovo, Montenegro, North Macedonia, Portugal, Serbia, Slovenia, Timor-Leste | ISO 7064 MOD 97-10 over the BBAN |
| Czech Republic, Slovakia | Weighted MOD 11 over the account number prefix and the account number |
| Estonia | Weights 7-3-1 over the branch and account code |
| Finland | Luhn algorithm over the bank and account code |
| France, Monaco | RIB key (*clé RIB*) |
| Germany | The check digit method of each bank, as published by the Deutsche Bundesbank |
| Iceland | Check digit of the account holder's national identification number (*kennitala*) |
| Italy, San Marino | CIN (*Control Internal Number*) |
| Mauritania, Tunisia | ISO 7064 MOD 97-10 with the complement to 97 |
| Norway | Weighted MOD 11 over bank and account number |
| Poland | Weighted MOD 10 over the bank sort code |
| Spain | Two *dígitos de control*, weighted MOD 11 over bank and branch code and over the account code |

- **Germany:** banks choose one of the check digit methods defined by the
  Deutsche Bundesbank, which the bank registry records as
  `Bank.ChecksumAlgorithm`. SchwiftyNET registers 104 methods, which include
  all 91 methods used by active German banks in the built-in registry. A
  German bank code that is not in the registry gives `UnknownBank`.
- **Declared but not implemented:** where a country's BBAN layout declares
  national check digits but there is no algorithm for them (for example
  Hungary), the status is `UnsupportedAlgorithm`.
- **No national checksum:** other countries give `NotApplicable`.

Only `NationalChecksumStatus.Valid` means that the check digits were verified.
See [National checksums](#national-checksums) for the status values and the
algorithm API.

## Registries

The .NET version of schwifty's
[Registries](https://schwifty.readthedocs.io/en/latest/registries.html).

Runnable examples: [`RegistryExamples.cs`](SchwiftyNET.Tests/Examples/RegistryExamples.cs)

SchwiftyNET ships with registries that it uses to look up banks and validate
account numbers. You can also query them directly, for example to list the
banks of a country or to find out whether a bank can be reached for SEPA
direct debits.

- The **bank registry** (`BankRegistry`) maps the bank codes of 47 countries
  to their banks and BICs.
- The **SCL directory** (`SepaRegistry`) lists the SEPA schemes that payment
  service providers take part in.
- The **IBAN registry** (`IbanSpecificationRegistry`) describes the format of
  the IBANs and national account numbers of 127 countries and territories.
- The **country registry** (`CountryRegistry`) lists 249 countries; schwifty
  uses the `pycountry` package for this.

The registries are snapshots of the schwifty release that SchwiftyNET follows,
which is why it uses schwifty's calendar version numbers: a newer version
comes with more recent data.

### Bank registry

The bank registry records for each bank code the bank's name and BIC, whether
the bank is still active, and for German banks the check digit method of their
account numbers (see [National account numbers](#national-account-numbers)).
`Iban`, `Bban` and `Bic` use it to look up banks, but you can query it directly:

```csharp
var banks = BankRegistry.Default;

var commerzbank = banks.GetBanksByCode("DE", "37040044");
// [Bank { CountryCode = DE, BankCode = 37040044, Bic = COBADEFF, Name = Commerzbank, … }]
int byBic = banks.GetBanksByBic("COBADEFF").Count;      // 285
int irish = banks.GetBanksByCountry("IE").Count;        // 273
IReadOnlyList<CountryCode> countries = banks.Countries; // the 47 countries
IReadOnlyList<Bank> all = banks.Banks;                  // all records
```

A BIC without branch code and the same BIC with branch code `XXX` find the
same banks, and the BIC of a merged bank finds the bank codes it was listed
with.

Where available, the upstream registries are generated from the official
sources of central banks and banking associations. Bank codes that drop out
of these sources are kept, because IBANs that carry them stay in circulation;
their status tells what became of them (see
[Retired bank codes](#retired-bank-codes)).

| Country | Source |
| --- | --- |
| Austria | Oesterreichische Nationalbank |
| Belgium | National Bank of Belgium |
| Croatia | Croatian National Bank |
| Czech Republic | Czech National Bank |
| Estonia | Estonian Banking Association |
| Finland | Finance Finland |
| France, Monaco | REGAFI, the register of the Autorité de contrôle prudentiel et de résolution, with BICs from GLEIF |
| Georgia | National Bank of Georgia |
| Germany | Deutsche Bundesbank |
| Hungary | Magyar Nemzeti Bank |
| Ireland, Malta | SCL directory of the Deutsche Bundesbank |
| Italy | Banca d'Italia, with BICs from GLEIF |
| Latvia | Latvijas Banka |
| Liechtenstein, Switzerland | SIX Interbank Clearing |
| Lithuania | Lietuvos bankas |
| Netherlands | Betaalvereniging Nederland |
| Norway | Bits AS |
| Poland | Narodowy Bank Polski |
| Romania, United Kingdom | GLEIF's BIC-to-LEI mapping |
| Slovakia | Národná banka Slovenska |
| Slovenia | Banka Slovenije |
| Spain | iban.es |
| Sweden | Bankinfrastruktur i Sverige |
| Ukraine | National Bank of Ukraine |

The registries of Andorra, Bosnia and Herzegovina, Bulgaria, Costa Rica,
Cyprus, Denmark, Greece, Iceland, Israel, Kazakhstan, Luxembourg, Moldova,
Montenegro, Pakistan, Portugal, Saudi Arabia, Serbia, Turkiye and the United
Arab Emirates are maintained by hand upstream.

See [`Bank`, `BankStatus`, `BankRegistry`](#bank-bankstatus-bankregistry) for
the API and the ranking rules.

### SCL directory

The SCL directory of the Deutsche Bundesbank lists the BICs of about 4,700
payment service providers that can be reached through its SEPA clearer,
together with the SEPA schemes they take part in. Since it covers most banks
of the SEPA area, it tells for example whether you can collect a direct debit
from an account (see [SEPA schemes](#sepa-schemes)):

```csharp
var schemes = SepaRegistry.Default.GetSchemes("DEUTDEDBPAL"); // { CreditTransfer }
var unknown = SepaRegistry.Default.GetSchemes("AAAADEFF");    // null
```

`SepaRegistry.GetSchemes` returns `null` for a BIC that the directory does not
list, while `Bic.GetSepaSchemes` falls back to the schemes of the institution
for a branch BIC and returns an empty set otherwise. The directory does not
cover SEPA Instant Credit Transfers.

### IBAN registry

The IBAN registry is generated from the SWIFT IBAN registry, which covers 105
countries, and amended with 22 countries that use IBANs without being part of
it, such as Morocco or Senegal. For each country it describes the format of
the IBAN and of the national account number, the position of their components,
and whether the country is part of the SEPA area:

```csharp
var spec = IbanSpecificationRegistry.Default.GetSpecification("DE")!;
string format = spec.IbanFormat; // DE2!n8!n10!n
int length = spec.IbanLength;    // 22
bool sepa = spec.InSepaZone;     // true
bool aspirational = IbanSpecificationRegistry.Default.GetSpecification("MA")!.Aspirational; // true
```

The formats use the notation of the SWIFT IBAN registry, for example `8!n` for
exactly eight digits (see [BBAN format expressions](#ibanspecification)).
Layouts of the countries that are not part of the SWIFT registry are marked as
*aspirational*.

### Country registry

`CountryRegistry` and the static `Country` lookups resolve ISO 3166 alpha-2,
alpha-3 and numeric codes. The records come from Wikidata, not from schwifty.
See [Countries](#countries).

### Built-in registries

Runnable examples: [`BuiltInRegistryExamples.cs`](SchwiftyNET.Tests/Examples/BuiltInRegistryExamples.cs)

- Every registry has an immutable, lazily created `Default` instance that is
  compiled into the library.
- Any API that takes a registry parameter uses the matching `Default` when the
  argument is omitted or `null`. Pass your own registry to override it.
- The bank, IBAN and SEPA data come from the pinned schwifty snapshot; the
  country records come from Wikidata. See [Data sources](#data-sources).

| Registry | Contents of `Default` | Created from |
| --- | --- | --- |
| `IbanSpecificationRegistry` | 127 country/territory layouts, including 22 aspirational | `IEnumerable<IbanSpecification>` |
| `BankRegistry` | 34,142 bank records across 47 countries | `IEnumerable<Bank>` |
| `SepaRegistry` | 4,724 SCL BICs across 49 countries; 13,166 memberships (SCT 4,704 · COR 3,616 · B2B 2,988 · SCC 1,858) | `IEnumerable<SepaRegistryEntry>` |
| `CountryRegistry` | 249 country records | `IEnumerable<Country>` |

> [!NOTE]
> **Aspirational layouts** belong to countries that use IBANs without being
> part of the SWIFT IBAN registry. Their IBANs are syntactically valid but may
> be rejected by banking systems; the layout is not evidence of adoption.

**Using your own data:** create the specifications and registries yourself
(the values below are fictitious).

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
| 3. National checksum | Country- or bank-specific domestic check digits | `ValidateNationalChecksum`, `ThrowIfInvalidNationalChecksum`, `ParseIban(value, validateNationalChecksum: true)`, `Iban.FromBban(bban, specification, validateNationalChecksum: true)`, `IsValidIbanWithNationalChecksum`, `IsValidBbanWithNationalChecksum`, `NationalChecksum` |

- Parsing never applies national checksums unless you pass
  `validateNationalChecksum: true`. The throwing checks reject only an
  `Invalid` checksum; use `ValidateNationalChecksum` or the `IsValid…` methods
  to require verification.
- Invalid IBANs cannot be represented as `Iban` values. There is no unchecked
  `allow_invalid` mode as in schwifty.
- BIC parsing checks the structure and the country (the built-in ISO snapshot
  plus XK). The strict SWIFT party prefix is an opt-in check.
- **No level proves that an account exists, is owned by anyone, or is
  reachable for payments.**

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
| Malformed IBAN, layout mismatch or (on request) invalid national checksum | `IbanFormatException` (a `FormatException`) |
| Malformed BBAN, layout mismatch or (on request) invalid national checksum | `BbanFormatException` (a `FormatException`) |
| Malformed BIC, unassigned BIC country, invalid SWIFT prefix | `FormatException` |
| Null, empty or otherwise invalid arguments (country codes, registries, components, an empty BBAN value) | `ArgumentNullException`, `ArgumentException`, `ArgumentOutOfRangeException` |
| Unknown bank code where a bank is required; a country code without a specification in construction or generation | `KeyNotFoundException` |
| Unregistered or unsupported checksum method or layout | `NotSupportedException` |
| Random generation exhausted its attempts | `BbanGenerationException` (an `InvalidOperationException`) |

- **Messages name the reason**, for example `Unknown IBAN country code DX.`,
  `Invalid IBAN length 21 for DE; expected 22.`,
  `Invalid IBAN check digits 99.` or `Invalid BIC length 12; …`. Layout-checked
  IBAN parsing checks the country, length and format before the check digits.
  Messages never contain the full account number.
- **`TryParse`-style methods** return `false` with a `null` result for
  malformed input, but still throw for invalid dependencies (for example a
  `null` specification).
- **Members that take an `IbanSpecification`** (`GetComponent`, `FindBank`,
  `FindBic`, `GetBicCandidates`, `GetSepaSchemes`, `IsInSepaZone`, …) first
  validate the account number against it and throw `IbanFormatException` or
  `BbanFormatException` on a mismatch. The convenience properties (`BankCode`,
  `Bank`, `Bic`, …) never throw; they are empty or `null` instead.

## API reference

- All types are in namespace `SchwiftyNET` unless stated otherwise.
- Optional registry parameters default to the built-in registry.
- Every section links to runnable examples in
  [SchwiftyNET.Tests/Examples](SchwiftyNET.Tests/Examples). Each example is a
  short unit test for one documented feature, so the examples stay in step
  with the library.

### `Iban`

Runnable examples: [`IbanExamples.cs`](SchwiftyNET.Tests/Examples/IbanExamples.cs)

`public sealed class Iban : AccountNumber, IEquatable<Iban>, IComparable<Iban>`

- An IBAN validated for generic structure and ISO 7064 check digits.
- Decorated with `[TypeConverter(typeof(IbanTypeConverter))]`.
- The component and lookup members (`BankCode`, `Bank`, `Bic`, `GetComponent`,
  `FindBank`, `FindBic`, …) are shared with `Bban`; see
  [`AccountNumber`](#accountnumber-shared-ibanbban-members).

```csharp
var iban = Iban.Parse("DE89 3704 0044 0532 0130 00");
var fromBban = Iban.FromBban("DE", new Bban("DE", "370400440532013000"));
bool same = iban == fromBban; // true
BigInteger numeric = iban.Numeric; // 370400440532013000131489
```

#### Properties

| Member | Description |
| --- | --- |
| `string Value` | Normalized IBAN without spaces. |
| `CountryCode CountryCode` | Two-letter country code. |
| `string ChecksumDigits` | The two ISO 7064 check digits. |
| `Bban Bban` | The BBAN part. |
| `BigInteger Numeric` | The number used for the ISO 7064 check: the BBAN, country code and check digits with letters replaced by 10–35. Its remainder modulo 97 is 1. |
| `int Length`, `string Formatted`, `BankCode`, `Bank`, `Bic`, … | Inherited; see [`AccountNumber`](#accountnumber-shared-ibanbban-members). |

#### Parsing

| Member | Description |
| --- | --- |
| `Iban(string value)` | Normalizes and validates generic structure and check digits. |
| `static Iban Parse(string value)` | Same as the constructor. |
| `static Iban Parse(string value, IbanSpecification specification)` | Also validates the country layout; checks the country, length and format before the check digits. |
| `static bool TryParse(string? value, out Iban? iban)` | Non-throwing generic parse. |
| `static bool TryParse(string? value, IbanSpecification specification, out Iban? iban)` | Non-throwing layout-checked parse. |

#### Construction

| Member | Description |
| --- | --- |
| `static Iban FromBban(string countryCode, Bban bban)` | Calculates check digits; the country must match the BBAN. |
| `static Iban FromBban(Bban bban, IbanSpecification specification)` | Also validates the result against the layout. |
| `static Iban FromBban(Bban bban, IbanSpecification specification, bool validateNationalChecksum, BankRegistry? bankRegistry = null)` | Also throws `IbanFormatException` for an `Invalid` national checksum when requested. |
| `static Iban FromComponents(...)` | Four overloads, from a specification or a country code; see [Construction from components](#construction-from-components). |
| `static Iban GenerateRandom(...)` | Seven overloads; see [Constrained random generation](#constrained-random-generation). |

#### Validation

| Member | Description |
| --- | --- |
| `void Validate(IbanSpecification specification)` | Throws `IbanFormatException` on a country, length or BBAN-format mismatch. |
| `NationalChecksumStatus ValidateNationalChecksum(IbanSpecification specification, BankRegistry? bankRegistry = null)` | Validates the layout, then the national checksum. |
| `void ThrowIfInvalidNationalChecksum(IbanSpecification specification, BankRegistry? bankRegistry = null)` | Throws `IbanFormatException` only for an `Invalid` national checksum; unverifiable checksums are accepted. |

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
| `static Bban FromComponents(...)` | Four overloads, from a specification or a country code; see [Construction from components](#construction-from-components). |
| `static Bban GenerateRandom(...)` | Seven overloads; see [Constrained random generation](#constrained-random-generation). |
| `void Validate(IbanSpecification specification)` | Throws `BbanFormatException` on a country, length or format mismatch. |
| `NationalChecksumStatus ValidateNationalChecksum(IbanSpecification specification, BankRegistry? bankRegistry = null)` | Explicit national checksum validation. |
| `void ThrowIfInvalidNationalChecksum(IbanSpecification specification, BankRegistry? bankRegistry = null)` | Throws `BbanFormatException` only for an `Invalid` national checksum; unverifiable checksums are accepted. |

### `AccountNumber` (shared IBAN/BBAN members)

Runnable examples: [`AccountNumberExamples.cs`](SchwiftyNET.Tests/Examples/AccountNumberExamples.cs)

`public abstract class AccountNumber` — the base class of `Iban` and `Bban`.

```csharp
var iban = Iban.Parse("DE89370400440532013000");
string bankCode = iban.BankCode;   // 37040044 (built-in registries)
Bic? bic = iban.Bic;               // COBADEFF

var spec = IbanSpecificationRegistry.Default.GetSpecification("DE")!;
Bank? bank = iban.FindBank(spec, myBankRegistry);                    // your own registry
IReadOnlyList<Bic> candidates = iban.GetBicCandidates(spec, myBankRegistry);
```

#### Convenience properties

These properties use the built-in specification, bank and SEPA registries.
They never throw: when the country has no built-in layout or the value does
not match it, components are `""`, lookups are `null` and flags are `false`.

| Member | Description |
| --- | --- |
| `IbanSpecification? Specification` | The country's built-in specification, or `null`. |
| `string BankCode`, `BranchCode`, `AccountCode`, `AccountId`, `AccountType`, `AccountHolderId`, `CurrencyCode`, `NationalChecksumDigits` | The component, or `""` if the layout has no position for it. |
| `Bank? Bank` | Highest-ranked matching bank. |
| `string? BankName`, `string? BankShortName` | Name and short name of `Bank`. |
| `Bic? Bic` | Highest-ranked available canonical BIC. |
| `Country? Country` | Built-in country record (same as `GetCountry()`). |
| `bool InSepaZone` | Country-level SEPA-zone flag; says nothing about bank participation. |
| `bool Aspirational` | Whether the layout is aspirational (see [Built-in registries](#built-in-registries)). |
| `IReadOnlySet<SepaScheme> SepaSchemes` | Schemes of `Bic` or its primary office; empty when unknown. |

#### Members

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
| `Bic? FindBic(IbanSpecification specification, BankRegistry? registry = null)` | Highest-ranked available canonical BIC, or `null`. |
| `IReadOnlyList<Bic> GetBicCandidates(IbanSpecification specification, BankRegistry? registry = null)` | Ranked, distinct canonical BICs; empty when there is no mapping. |
| `IReadOnlySet<SepaScheme> GetSepaSchemes(IbanSpecification specification, BankRegistry? bankRegistry = null, SepaRegistry? sepaRegistry = null)` | Schemes of the BIC found by `FindBic`; empty when unknown. |

- **Layout check first:** every member that takes a specification validates
  the account number against it first; see [Error handling](#error-handling).
- **Registry BICs:** BICs returned from a bank registry are checked for their
  structure only, so that caller-supplied registries may use fictitious
  countries. Call `Bic.Validate()` to check their country.
- **Bank lookup key:** the concatenation of the layout's ordered
  `BicLookupComponents` (default: `BankCode`; Slovenia uses bank and branch).
- **No match:** missing mappings or absent lookup positions return no bank, no
  BIC and an empty candidate list. A known bank can have no BIC.
- **Ranking:** when several records match, banks are ranked by:
  1. status (`Active`, then `Merged`, then `Closed`/`Delisted`);
  2. having a BIC;
  3. having an 8-character canonical BIC;
  4. the `Primary` flag;
  5. canonical BIC (descending ordinal).

### `Bic`

Runnable examples: [`BicExamples.cs`](SchwiftyNET.Tests/Examples/BicExamples.cs)

`public sealed class Bic : IEquatable<Bic>, IComparable<Bic>`

- Decorated with `[TypeConverter(typeof(BicTypeConverter))]`.
- Construction validates the structure (8 or 11 ASCII letters/digits with a
  two-letter country at positions 5–6) and the country: it must be in the
  built-in ISO country snapshot or be the `XK` exception.

```csharp
var bic = Bic.Parse("COBADEFFXXX");
Console.WriteLine(bic.CanonicalValue); // COBADEFF
Console.WriteLine(bic.Canonical);      // COBADEFF (a Bic)
Console.WriteLine(bic.Formatted);      // COBA DE FF XXX
Console.WriteLine(Bic.GetCountryCode(bic.Value)); // DE
var fromCode = Bic.FromBankCode("DE", "37040044"); // COBADEFF
```

#### Properties

| Member | Description |
| --- | --- |
| `string Value` | Normalized BIC; keeps an explicit `XXX` suffix. |
| `string CanonicalValue` | `Value` with a trailing primary-office `XXX` removed. |
| `Bic Canonical` | `CanonicalValue` as a `Bic`; the same instance when there is no `XXX` suffix. |
| `string BankCode` | Four-character party prefix. |
| `CountryCode CountryCode` | Two-letter country code. |
| `string LocationCode` | Two-character location code. |
| `BicType Type` | `Testing` (`0`), `Passive` (`1`), `ReverseBilling` (`2`) or `Default`, from the second location character. |
| `string BranchCode` | Three-character branch code, or `""`. |
| `int Length` | 8 or 11. |
| `string Formatted` | Space-separated parts, for example `COBA DE FF`. |
| `string ToString()` | Returns `Value`. |

#### Parsing and validation

- `enforceSwiftStructure` additionally requires four ASCII letters in the
  party prefix.
- "ISO country" means the built-in country snapshot plus the `XK` exception.

| Member | Description |
| --- | --- |
| `Bic(string value)`, `Bic(string value, bool enforceSwiftStructure)` | Normalizes and validates the structure and the ISO country. |
| `static Bic Parse(string value)`, `static Bic Parse(string value, bool enforceSwiftStructure)` | Same as the constructors. |
| `static bool TryParse(string? value, out Bic? bic)` | Non-throwing parse. |
| `static bool TryParse(string? value, bool enforceSwiftStructure, out Bic? bic)` | Non-throwing parse with the SWIFT check. |
| `void Validate(bool enforceSwiftStructure = false)` | Validates the ISO country and optionally the SWIFT prefix, for example of a BIC returned from a bank registry. |
| `void ValidateCountry()`, `void ValidateIsoCountry()` | Validates the ISO country only. |
| `Country? GetCountry()` | Built-in country record, or `null`. |
| `static CountryCode GetCountryCode(string bic)` | Normalized country code from characters 5–6; see the notes below. |

`GetCountryCode` notes:

- It requires at least six characters and a two-letter country segment.
- It does not validate the full BIC or the country assignment.
- It throws `ArgumentNullException` for `null` and `ArgumentException` for a
  short string or malformed segment.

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
| `string? CountryBankCode`, `string? BankName`, `string? BankShortName` | The first of `GetDomesticBankCodes`, `GetBankNames` and `GetBankShortNames` with the built-in registry, or `null`. |
| `IReadOnlySet<SepaScheme> GetSepaSchemes(SepaRegistry? registry = null)` | See [SEPA participation](#sepa-participation). |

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

The constructor throws:

- `ArgumentOutOfRangeException` when `ibanLength` is not `bbanLength + 4`;
- `ArgumentException` for an invalid country code, format, position or
  default.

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

**BBAN format expressions:** `BbanFormat` is a sequence of segments written
as `<length>[!]<type>`.

| Part | Meaning |
| --- | --- |
| `n` | Digits `0`–`9`. |
| `a` | Uppercase letters `A`–`Z`. |
| `c` | Uppercase letters and digits. |
| `e` | A literal space. No built-in layout uses it, and random generation does not support it. |
| `!` | Exactly `<length>` characters. Without it, the segment takes 1 to `<length>` characters. |

- Example: `8!n10!n` is eight digits followed by ten digits.
- A value must also have exactly `BbanLength` characters.

**Built-in data notes:**

- Territory aliases keep their source IBAN format prefixes.
- Niger's descriptive `IbanFormat` is inconsistent upstream and is preserved
  verbatim; validation uses `BbanFormat` and the declared lengths.

#### `ComponentRange`

- `public readonly record struct ComponentRange`, created with
  `ComponentRange(int start, int end)`.
- A zero-based, end-exclusive range.
- Properties: `Start`, `End`, `Length`, and `IsEmpty` (`true` for the `(0, 0)`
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
| `IReadOnlyList<CountryCode> Countries` | Country codes in original order. |
| `IbanSpecification? GetSpecification(string countryCode)` | Specification, or `null`. |
| `Iban ParseIban(string value)` | Layout-validated IBAN; checks the characters, country, length and BBAN format before the check digits. Unlisted countries throw `IbanFormatException` (`Unknown IBAN country code …`). |
| `Iban ParseIban(string value, bool validateNationalChecksum, BankRegistry? bankRegistry = null)` | Also throws `IbanFormatException` for an `Invalid` national checksum when requested. |
| `bool TryParseIban(string? value, out Iban? iban)` | Non-throwing variant. |
| `bool IsValidIbanWithNationalChecksum(string? value, BankRegistry? bankRegistry = null)` | Checks the IBAN and country layout, returning `true` only for a verified national checksum; see the notes below. |
| `Bban ParseBban(string countryCode, string value)` | Layout-validated BBAN; unlisted countries throw `BbanFormatException`. |
| `bool TryParseBban(string? countryCode, string? value, out Bban? bban)` | Non-throwing variant. |
| `bool IsValidBbanWithNationalChecksum(string? countryCode, string? value, BankRegistry? bankRegistry = null)` | The BBAN equivalent of `IsValidIbanWithNationalChecksum`. |

- **Unlisted countries are rejected:** the registry does not fall back to
  generic validation.
- **`IsValidIbanWithNationalChecksum` and `IsValidBbanWithNationalChecksum`
  are strict:** null, malformed, unlisted,
  invalid, unsupported, unknown-bank and not-applicable cases return `false`.
  An omitted or null bank registry uses the built-in one.
- **Need the reason?** To distinguish an invalid checksum from an unavailable
  or inapplicable one, parse the IBAN and inspect `ValidateNationalChecksum`'s
  status instead of using the strict boolean method.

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

```csharp
var banks = BankRegistry.Default.GetBanksByCode("DE", "37040044");
var candidates = BankRegistry.Default.GetBicCandidates("DE", "37040044");
```

| Member | Description |
| --- | --- |
| `static BankRegistry Default` | Built-in snapshot. |
| `BankRegistry(IEnumerable<Bank> banks)` | Duplicates are preserved. |
| `IReadOnlyList<Bank> Banks` | All records in original order. |
| `IReadOnlyList<CountryCode> Countries` | Countries in first-seen order. |
| `IReadOnlyList<Bank> GetBanksByCountry(string countryCode)` | Records for a country; empty if none. |
| `IReadOnlyList<Bank> GetBanksByCode(string countryCode, string bankCode)` | Records for a bank code; empty if none. |
| `IReadOnlyList<Bank> GetBanksByBic(string bic)` | Records matching a current or legacy BIC in the BIC's country. |
| `IReadOnlyList<string> GetBicCandidates(string countryCode, string bankCode)` | Ranked canonical BICs. **Throws `KeyNotFoundException` for an unknown code**; empty if the bank has no BIC. |
| `Bank? FindBank(string countryCode, string bankCode)` | Highest-ranked record, or `null`. |
| `string? FindBic(string countryCode, string bankCode)` | Highest-ranked canonical BIC, or `null`. |

> [!NOTE]
> `BankRegistry.GetBicCandidates` throws for unknown codes, while
> `AccountNumber.GetBicCandidates` returns an empty list.

The built-in snapshot preserves names, status, checksum methods, primary
flags, successor/legacy fields, leading zeros and duplicates.

### SEPA participation

Runnable examples: [`SepaExamples.cs`](SchwiftyNET.Tests/Examples/SepaExamples.cs)

```csharp
var listed = SepaRegistry.Default.GetSchemes("COBADEFF"); // SCT, COR, B2B, SCC
var viaBic = Bic.Parse("COBADEFF").GetSepaSchemes();
```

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

- `public sealed record SepaRegistryEntry`, created with
  `SepaRegistryEntry(string bic, IEnumerable<SepaScheme> schemes)`.
- Properties: `string Bic` (normalized) and `IReadOnlySet<SepaScheme> Schemes`
  (immutable copy).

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
| `Bic.GetSepaSchemes`, `Iban`/`Bban.GetSepaSchemes` and `SepaSchemes` | Empty set | Its schemes (possibly empty) | Primary office's schemes |

- A directly listed branch always overrides its primary office, even when
  its own set is empty.
- The built-in snapshot has no known-empty entries; caller-supplied
  registries may contain them.
- `IsInSepaZone` (country level) is independent of scheme participation.
- A listing is historical metadata, not proof of current payment
  reachability.

### Countries

Runnable examples: [`CountryExamples.cs`](SchwiftyNET.Tests/Examples/CountryExamples.cs)

```csharp
var belgium = CountryRegistry.Default.GetByAlpha2("BE");
var same = Country.GetByNumeric("056");
```

- Malformed codes (wrong length or characters) throw `ArgumentException`;
  well-formed but unlisted codes return `null`/`false`.
- `XK` (Kosovo) is not in the country snapshot: `Country.IsAssigned("XK")` is
  `false` and `GetCountry()` returns `null` for it. The BIC ISO-country checks
  accept it as an explicit exception.

#### `CountryCode`

- `public sealed record CountryCode`, created with `CountryCode(string value)`.
- A normalized two-letter code (`Value`, `ToString()`).
- It checks structure only, not assignment.

#### `Country`

`public sealed partial record Country`

| Member | Description |
| --- | --- |
| `Country(string alpha2, string alpha3, string numeric, string name, string? officialName = null, string? commonName = null)` | Creates a record without checking ISO assignment. |
| `CountryCode Alpha2`, `string Alpha3`, `string Numeric` | Normalized codes; `Numeric` keeps leading zeros. |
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
- **Method selection:** the highest-ranked bank's `ChecksumAlgorithm` is used.
  Countries with a common method fall back to `default` when no bank is found.

#### `NationalChecksum` (`SchwiftyNET.Tools`)

```csharp
using SchwiftyNET.Tools;

var digits = NationalChecksum.Calculate("BE", new Dictionary<BbanComponent, string>
{
    [BbanComponent.BankCode] = "539",
    [BbanComponent.BranchCode] = "",
    [BbanComponent.AccountCode] = "0075470"
}); // "34"
```

| Member | Description |
| --- | --- |
| `static IReadOnlyList<string> GetAlgorithms(string countryCode)` | Registered method identifiers; empty if none. |
| `static string Calculate(string countryCode, IReadOnlyDictionary<BbanComponent, string> components, string algorithm = "default")` | The check digits for the components; CZ and SK have no separate digit and return `""`. |
| `static bool IsValid(string countryCode, IReadOnlyDictionary<BbanComponent, string> components, string expected, string algorithm = "default")` | Checks the components against `expected`. The embedded methods (CZ, SK, IS, DE) ignore `expected`; pass `""`. |
| `static NationalChecksumStatus Validate(Bban bban, IbanSpecification specification, BankRegistry? bankRegistry = null)` | Same as `Bban.ValidateNationalChecksum`. |
| `static bool TrySolve(string countryCode, IReadOnlyDictionary<BbanComponent, string> components, out IReadOnlyDictionary<BbanComponent, string>? solution, string algorithm = "default")` | Repairs embedded digits into an immutable copy; `false` and `null` when unsolvable. |

`Calculate` throws:

- `NotSupportedException` for an unregistered method;
- `ArgumentException` for missing or invalid components;
- `BbanFormatException` when no valid digit exists (Norway).

`TrySolve` details:

- Supply complete, padded component bodies.
- Repairs: CZ/SK trailing branch and account digits; IS holder index 8; DE
  the selected method's check positions.
- Separate-digit methods return the components unchanged; use `Calculate`.
- Unsupported methods and malformed inputs throw.

#### `NationalChecksumPrimitives` (`SchwiftyNET.Tools`)

Shared numeric helpers used by the algorithms:

- `static BigInteger Numerify(string value)` — letters A–Z become 10–35.
- `static string Iso7064(BigInteger number, int modulus, Func<int, int> postProcess, int minimumDigits = 2)`
- `static int Weighted(IEnumerable<char> value, int modulus, IEnumerable<int> weights)`
- `static string Luhn(string value)`

### Construction from components

Runnable examples: [`ConstructionExamples.cs`](SchwiftyNET.Tests/Examples/ConstructionExamples.cs)

`Bban.FromComponents` and `Iban.FromComponents` build an account number from
named components, like schwifty's `BBAN.from_components` and `IBAN.generate`.

```csharp
var created = Iban.FromComponents("BE", "539", "75470");  // BE68539007547034
var spanish = Bban.FromComponents("ES", new Dictionary<BbanComponent, string>
{
    [BbanComponent.BankCode] = "2100",
    [BbanComponent.BranchCode] = "0418",
    [BbanComponent.AccountCode] = "0200051332"
}); // 21000418450200051332
```

Both types have the same four overloads. Each returns the type it is called
on, shown as `T` below. The country-code overloads look up the specification
in `specifications` (default: the built-in registry) and throw
`KeyNotFoundException` when it has none.

```csharp
static T FromComponents(IbanSpecification specification,
    IReadOnlyDictionary<BbanComponent, string> components)

static T FromComponents(IbanSpecification specification,
    IReadOnlyDictionary<BbanComponent, string> components,
    BankRegistry? bankRegistry = null, bool repairNationalChecksum = false)

static T FromComponents(string countryCode,
    IReadOnlyDictionary<BbanComponent, string> components,
    bool repairNationalChecksum = false,
    IbanSpecificationRegistry? specifications = null, BankRegistry? bankRegistry = null)

static T FromComponents(string countryCode, string bankCode, string accountCode,
    string branchCode = "", bool repairNationalChecksum = false,
    IbanSpecificationRegistry? specifications = null, BankRegistry? bankRegistry = null)
```

What construction always does:

1. Copies the caller's dictionary (it is never modified).
2. Normalizes values and left-pads them with zeros; unused positions become
   zeros.
3. Splits a combined bank/branch value when no branch code is supplied.
4. Applies country defaults to omitted or empty components only; explicit
   values win.
5. Validates the result against the layout and, for `Iban`, calculates the
   ISO 7064 check digits.

National check digits depend on `repairNationalChecksum`:

| | Default (`false`, like schwifty) | `repairNationalChecksum: true` |
| --- | --- | --- |
| Separate national check digits | Calculated with the country's common method and replace supplied digits (Poland's checksum may overwrite the last bank-code digit); supplied digits are kept when there is no method. | Calculated with the method of the highest-ranked bank in `bankRegistry`. |
| Check digits embedded in other components (CZ, SK, IS, DE) | Kept as given. | Repaired. |
| Result | Not verified; the national checksum can be invalid. | `ValidateNationalChecksum` gives `Valid`, or `NotApplicable` for countries without a national checksum. |
| Unknown German bank | Built. | `KeyNotFoundException`; no other bank is picked. |
| Checksum field without a registered method (for example AL, HU and SE) | Built with the supplied digits. | `NotSupportedException`. |

Errors in both modes:

| Situation | Exception |
| --- | --- |
| Oversized, non-alphanumeric or `null` component value; a nonempty value for a component without a position | `ArgumentException` |
| Undefined `BbanComponent` value | `ArgumentOutOfRangeException` |
| Layout without positions; overlapping body ranges (only checksum ranges may overlap, notably in PL) | `NotSupportedException` |
| A country code without a specification | `KeyNotFoundException` |
| No valid check digit exists (Norway's impossible digit), an unsolvable body when repairing, or a result that does not match the layout | `BbanFormatException`, also from `Iban.FromComponents` |

> [!NOTE]
> The bank-specific selection and repair is a .NET extension; schwifty's
> construction uses only the country's common method.
### Constrained random generation

Runnable examples: [`RandomGenerationExamples.cs`](SchwiftyNET.Tests/Examples/RandomGenerationExamples.cs)

```csharp
var generated = Iban.GenerateRandom("DE", new Random(42), out var checksumStatus);
// Only NationalChecksumStatus.Valid means the national checksum was verified.
```

> [!CAUTION]
> Generated values are synthetic examples. They do not represent real
> accounts.

Both `Bban` and `Iban` have the same seven `GenerateRandom` overloads. Each
returns the type it is called on, shown as `T` below.

```csharp
// One country by code. Built-in registries; the checksum status is discarded.
static T GenerateRandom(string countryCode, Random random)

// One country by code, with optional registries.
static T GenerateRandom(string countryCode, Random random,
    out NationalChecksumStatus checksumStatus,
    IReadOnlyDictionary<BbanComponent, string>? components = null,
    bool useRegistry = true, int maxAttempts = 200,
    IbanSpecificationRegistry? specifications = null,
    BankRegistry? bankRegistry = null)

// One country. Built-in registry; the checksum status is discarded.
static T GenerateRandom(IbanSpecification specification, Random random)

// One country. Full control.
static T GenerateRandom(IbanSpecification specification, Random random,
    BankRegistry? bankRegistry, out NationalChecksumStatus checksumStatus,
    IReadOnlyDictionary<BbanComponent, string>? components = null,
    bool useRegistry = true, int maxAttempts = 200)

// One country. Status-first variant with an optional registry.
static T GenerateRandom(IbanSpecification specification, Random random,
    out NationalChecksumStatus checksumStatus,
    IReadOnlyDictionary<BbanComponent, string>? components = null,
    bool useRegistry = true, int maxAttempts = 200,
    BankRegistry? bankRegistry = null)

// Random country, picked from the bank registry.
static T GenerateRandom(Random random,
    IbanSpecificationRegistry? specifications, BankRegistry? bankRegistry,
    out NationalChecksumStatus checksumStatus,
    IReadOnlyDictionary<BbanComponent, string>? components = null,
    bool useRegistry = true, int maxAttempts = 200)

// Random country, with optional registries.
static T GenerateRandom(Random random, out NationalChecksumStatus checksumStatus,
    IbanSpecificationRegistry? specifications = null,
    BankRegistry? bankRegistry = null,
    IReadOnlyDictionary<BbanComponent, string>? components = null,
    bool useRegistry = true, int maxAttempts = 200)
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
| Country-code overloads: no specification for the country. Country-choosing overloads: bank registry without countries, or no specification for the chosen country | `KeyNotFoundException` |
| Every attempt rejected | `BbanGenerationException` with `Attempts` and the last rejection as `InnerException` |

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

- `IbanTypeConverter` and `BicTypeConverter` (`SchwiftyNET.Tools`) convert
  between `string` and `Iban`/`Bic`, using the normalized `Value`.
- They parse with `Iban.Parse` and `Bic.Parse`. An IBAN is checked for its
  generic structure and check digits only, not for its country layout; use
  `IbanSpecificationRegistry.ParseIban` for that. A BIC is checked for its
  structure and its country, so an unassigned country (for example `ZZ`)
  throws `FormatException`.
- They are attached to the types through `[TypeConverter]`.
- **Not included:** serialization adapters (for example `System.Text.Json`
  converters), DataAnnotations attributes and framework model validation are
  intentionally left to consumer applications; build them on these converters
  and the parsing APIs.

### Exceptions

Runnable examples: [`ExceptionExamples.cs`](SchwiftyNET.Tests/Examples/ExceptionExamples.cs)

| Type | Base | Notes |
| --- | --- | --- |
| `IbanFormatException(string message)` | `FormatException` | Invalid IBAN or layout mismatch. |
| `BbanFormatException(string message)` | `FormatException` | Invalid BBAN, layout mismatch or unsolvable checksum. |
| `BbanGenerationException(int attempts, BbanFormatException innerException)` | `InvalidOperationException` | Exposes `int Attempts`. |

## Differences from schwifty

SchwiftyNET ports schwifty's behavior and data, but the API follows .NET
conventions. The main differences:

| Topic | schwifty | SchwiftyNET |
| --- | --- | --- |
| Value types | `IBAN`, `BBAN` and `BIC` subclass `str`. | `Iban`, `Bban` and `Bic` are classes; use `Value` or `ToString()`. Country codes are `CountryCode` values. |
| Custom registries | Not supported; the registries are module-level. | Every lookup accepts your own registries; the convenience properties (`BankCode`, `Bank`, `Bic`, …) use the built-in ones. |
| Invalid values | `allow_invalid=True` and `is_valid`. | `TryParse` methods; an invalid value is never an `Iban` or `Bic`. |
| Errors | One exception class per reason (`InvalidLength`, `InvalidCountryCode`, …). | `IbanFormatException`, `BbanFormatException` and `FormatException`, with a message that names the reason; see [Error handling](#error-handling). |
| National checksums | A missing algorithm issues a `NationalChecksumNotVerified` warning. | `ValidateNationalChecksum` returns `UnsupportedAlgorithm`; `IsValidIbanWithNationalChecksum` and `IsValidBbanWithNationalChecksum` return `true` only for a verified checksum. |
| Construction | `IBAN.generate` keeps check digits inside other components as given. | The same by default; `repairNationalChecksum: true` repairs them with the bank's method; see [Generation](#generation). |
| Registry BICs | Validated like any BIC. | BICs from a bank registry are checked for their structure only, so caller-supplied registries can use fictitious countries. |
| Random constraints | Oversized values are silently truncated. | Oversized values throw `ArgumentException`. |
| Framework integration | Pydantic. | `TypeConverter`s; see [Type converters](#type-converters). |
## Limitations and caveats

- **No proof of existence:** no API proves that an account or BIC exists, is
  assigned, is owned by anyone or is reachable for payments.
- **Snapshots can be stale:** registry snapshots are pinned and may be
  missing, ambiguous or stale; the data manifests under
  [Data sources](#data-sources) record their revision and date. Candidate
  lists can be empty or contain several BICs.
- **Aspirational layouts:** they cover countries outside the SWIFT IBAN
  registry; their IBANs may be rejected by banking systems.
- **Privacy:** do not log complete account numbers or other sensitive
  financial data.
- **Python-only mechanics:** schwifty features such as monkeypatching and
  subclassing are not reproduced.

## Tests

- **Examples:** [`SchwiftyNET.Tests/Examples`](SchwiftyNET.Tests/Examples)
  has one class per README section, with one short test per documented
  feature, including the samples of the guides that follow the schwifty
  documentation. Start here to see how an API is used.
- **Detailed tests:** the other folders in
  [SchwiftyNET.Tests](SchwiftyNET.Tests) follow this README:
  `AccountNumbers`, `Bics`, `Specifications`, `Banks`, `Sepa`, `Registries`,
  `Countries`, `NationalChecksums`, `Construction`, `Generation` and
  `TypeConverters`. Shared test data is in `Fixtures`.
- **Namespaces:** each folder is also the last part of the test namespace,
  for example `SchwiftyNET.Tests.Banks`.
- **Covered:**
  - all 127 layouts (components, formatting, BBAN-to-IBAN construction);
  - every nonempty built-in bank key across 47 countries;
  - all 45 enabled upstream IBAN-to-BIC vectors, including foreign BICs;
  - registered national algorithms against upstream calculation, validation
    and repair vectors, plus all 24 applicable upstream example IBANs through
    validation, construction and fully constrained generation.
- **Not covered:** the unregistered Dutch eleven-test and Python-only object
  mechanics.

## License

- SchwiftyNET is licensed under the [MIT license](LICENSE).
- Third-party software and data notices are in
  [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
- schwifty, the software this port adapts, is licensed under the MIT license
  reproduced below.

### Upstream software license

<details>
<summary>The MIT License (MIT), Copyright (c) 2021 Martin Domke — show full text</summary>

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

</details>
