# SchwiftyNET

SchwiftyNET is an incomplete .NET library for IBAN, BBAN and BIC validation
and caller-supplied registry lookups. It targets .NET 10 and .NET 11; framework
availability and security support follow the corresponding Microsoft
[.NET support policy](https://dotnet.microsoft.com/platform/support/policy).
The package is not yet approved for public release.

Once published by the owner, install with `dotnet add package SchwiftyNET`.
Until then, use the [source repository](https://github.com/BrunoVT1992/SchwiftyNET).

## Parsing and formatting

```csharp
using SchwiftyNET;

var iban = Iban.Parse("DE89 3704 0044 0532 0130 00");
Console.WriteLine(iban.Value);     // DE89370400440532013000
Console.WriteLine(iban.Formatted); // DE89 3704 0044 0532 0130 00

if (Bic.TryParse("COBADEFF", out var bic))
{
    Console.WriteLine(bic!.CanonicalValue);
}
```

Generic IBAN parsing checks structure and ISO 7064 check digits, not a
country-specific layout. `Iban.Parse(value, specification)` and
`IbanSpecificationRegistry.Default.ParseIban(value)` additionally validate
the country layout. Neither parsing path implicitly validates national
checksums; call `ValidateNationalChecksum` explicitly. Invalid IBANs cannot be
represented as `Iban` values; there is no unchecked `allow_invalid` mode.
Malformed IBANs throw `IbanFormatException`; the non-throwing methods return
`false` and a null result. Invalid caller dependencies use standard argument
exceptions. BIC parsing checks structure, not whether a BIC is assigned. For
an ISO-country check, call `bic.ValidateCountry()`; strict BIC prefix validation
is separately available. Neither proves account ownership or payment
reachability. Avoid logging full account numbers.

Inputs remove the 25 Unicode `White_Space` characters and use invariant .NET
uppercasing before ASCII validation. Python-only whitespace U+001C-U+001F,
sharp-s/ligature uppercase expansions, Turkish dotless/dotted I and compatibility
forms are rejected. Long s (U+017F) is accepted when uppercasing to ASCII `S`
produces a valid code. Normalization and ordering do not depend on current culture.

Value equality is typed, not equality with strings. BBAN equality and ordering
include its country; IBAN and BIC use normalized values. Leading zeros and explicit
BIC `XXX` suffixes remain significant, even when canonical BICs match.
Ordering is ordinal; values sort after null. Do not persist hash codes or compare
them with Python or another process.

## Caller-supplied lookup data

```csharp
using SchwiftyNET;

var specification = new IbanSpecification(
    "ZZ", "2!n13!n", 15, "ZZ2!n2!n13!n", 19, false,
    new Dictionary<BbanComponent, ComponentRange>
    {
        [BbanComponent.BankCode] = new(0, 2)
    });
var banks = new BankRegistry([new Bank("ZZ", "01", "AAAAZZ01", "Example")]);
var iban = Iban.FromBban(new Bban("ZZ", "010000000000000"), specification);
var candidates = iban.GetBicCandidates(specification, banks);
```

This example uses fictitious data. The immutable `BankRegistry.Default` provides
34,142 bank records across 47 countries from the pinned reference snapshot:

```csharp
var candidates = BankRegistry.Default.GetBicCandidates("DE", "37040044");
```

`IbanSpecificationRegistry.Default` contains 127 country/territory layouts,
including 22 aspirational specifications. Use it for country-specific validation
and combine it with the bank snapshot for IBAN-to-BIC lookup:

```csharp
var specifications = IbanSpecificationRegistry.Default;
var iban = specifications.ParseIban("DE89 3704 0044 0532 0130 00");
var specification = specifications.GetSpecification(iban.CountryCode.Value)
    ?? throw new InvalidOperationException("No specification is available.");
var bic = iban.FindBic(specification); // COBADEFF
var schemes = iban.GetSepaSchemes(specification);
// COBADEFF participates in SCT, COR, B2B and SCC at this snapshot.
```

The registry rejects unknown countries, incorrect country-specific lengths
and BBAN formats. `TryParseIban`, `ParseBban` and `TryParseBban` are also
available. Generic `Iban.Parse` and `Bban.Parse` retain their existing behavior.
IBAN and BBAN lookups use ordered country-specific components, defaulting to the
bank code; Slovenia combines bank and branch. `FindBank`, `FindBic` and
`GetBicCandidates` preserve ranked selection and distinct canonical BICs.
Missing mappings or absent lookup positions return no bank/BIC and no candidates;
a known bank can have no BIC. Tests cover all 127 layouts, every nonempty built-in
bank key across 47 countries and all 45 enabled upstream IBAN-to-BIC vectors,
including foreign BICs.

`SepaRegistry.Default` contains 4,724 SCL BICs across 49 countries with
13,166 memberships in SCT, COR, B2B and SCC. Its `Entries` list and scheme
sets are immutable. `GetSchemes` distinguishes an unlisted BIC (null) from a
listed BIC with no schemes (empty); this snapshot has no known-empty entries,
but caller-supplied registries support them. Object-level SEPA queries return
empty for unknown participation and use primary-office fallback only for
unlisted branches. A listed branch overrides its primary office.
Country-level SEPA-zone status is independent of participation; neither
establishes current payment reachability.
Territory aliases and aspirational layouts are preserved from the pinned
reference. Descriptive IBAN formats can use another territory's prefix or
contain upstream inconsistencies; validation uses BBAN format and declared
lengths. Defaults are applied during component construction; ordinary parsing
does not verify national checksums.
Candidate lists can be empty or ambiguous, and supplied mappings may be stale.
Serialization adapters, DataAnnotations attributes and framework model validation
are intentionally consumer-application responsibilities. Use the library's string
converters and parsing/validation APIs when implementing them.
`CountryRegistry.Default` indexes all 249 built-in country records by
alpha-2, alpha-3 and numeric code. Create a `CountryRegistry` from
caller-supplied records for repeated lookups without changing the built-in
snapshot:

```csharp
var countries = CountryRegistry.Default;
var belgium = countries.GetByAlpha2("BE");
var country = countries.GetByNumeric("056");
```

The static `Country.GetByAlpha2`/`GetByAlpha3`/`GetByNumeric` methods accept an
optional `CountryRegistry`; omitting it or passing null uses the built-in
registry. Use a caller-supplied registry for lookups against custom country
records. Normal runtime use does not require Python or a network service.
Bank, IBAN-specification and SCL C# sources are compiled into the library. The development
CLI has been removed. See the
[source repository](https://github.com/BrunoVT1992/SchwiftyNET)
for future maintenance guidance. No executable registry import/update
procedure is currently provided.

## National checksums

```csharp
var checksumStatus = iban.ValidateNationalChecksum(specification);
// NationalChecksumStatus.Valid for the German reference account.
```

Use the same method on a BBAN, or use `SchwiftyNET.Tools.NationalChecksum`
to calculate/check a named method from components. Defaults are implemented
for BA, BE, CZ, EE, ES, FI, FR, IS, IT, MC, ME, MK, MR, NO, PL, PT, RS,
SI, SK, SM, TL, TN and XK, plus Germany's registered bank-specific methods.
The highest-ranked bank supplies its method identifier; a common country
default is used when no bank is found. Germany has no default method.
`GetAlgorithms` lists registered methods. The upstream Dutch eleven-test
is intentionally unregistered.

Validation reports `Valid`, `Invalid`, `UnknownBank`, `UnsupportedAlgorithm`
or `NotApplicable`. Unavailable/not-applicable results are not successful
checksum verification; inspect them explicitly. This replaces Python's
unverified-checksum warning with a typed result, without accepting missing
algorithms as verified. Direct calculation/checking rejects unknown methods;
calculation may throw when no valid digit exists.
Parsing still does not automatically apply national checksums. Component
construction and random generation use the built-in bank registry when no
registry is supplied or `null` is passed; a custom registry overrides it.
Construction applies the selected national defaults and checksum method.
Two-argument generation convenience methods also use the built-in registry;
use an overload with `out NationalChecksumStatus` to inspect whether national
checksum verification was available and successful.

## Checksum-aware construction

```csharp
var created = Iban.FromComponents(
    IbanSpecificationRegistry.Default.GetSpecification("BE")!,
    new Dictionary<BbanComponent, string>
    {
        [BbanComponent.BankCode] = "539",
        [BbanComponent.AccountCode] = "75470"
    }); // BE68539007547034
```

`Iban.FromComponents` and `Bban.FromComponents` use the built-in bank registry
by default; pass a custom registry to override it. These methods copy, normalize
and pad components, split combined bank/branch codes, apply omitted/empty country
defaults and calculate national digits, replacing caller-supplied checksum digits. They also
repair Czech/Slovak branch/account digits, Iceland's holder digit and the
selected German method's embedded digits. Poland's overlapping checksum
overwrites its bank-code check digit. Explicit component values override defaults.

Unsupported methods, unknown German banks and unsolvable bodies throw;
construction does not retry or select a different bank. Countries with no
registered method and no national checksum field remain `NotApplicable`, not
verified. `SchwiftyNET.Tools.NationalChecksum.TrySolve` separately repairs complete
padded component bodies into an immutable copy; `false` and a null solution
explicitly mean no embedded solution. Separate checksum fields require
`Calculate`; malformed inputs and unsupported methods throw.
Bank-specific selection and embedded repair are an opt-in .NET extension of
upstream ordinary construction.

## Constrained random generation

```csharp
var generated = Iban.GenerateRandom(
    IbanSpecificationRegistry.Default.GetSpecification("DE")!,
    new Random(42), out var checksumStatus);
```

Use the checksum-reporting `Bban.GenerateRandom` and `Iban.GenerateRandom`
overloads for optional component constraints, active-bank selection, defaults
and national checksums. Always inspect the mandatory `checksumStatus`:
unavailable/unknown/not-applicable outcomes do not mean verification.
`useRegistry` defaults to true; explicit lookup keys are resolved even when false.
`maxAttempts` defaults to 200; rejected candidates eventually throw
`BbanGenerationException` with the attempt count and last rejection.
Overloads starting with `Random` choose a country from a supplied bank registry.

Constraints are copied, normalized and padded; empty constraints are omitted.
Combined bank/branch input is split and an explicit branch wins. Other oversized
inputs are rejected rather than silently truncated. If any algorithm-consumed
component is pinned, embedded repair is skipped and invalid bodies are retried
without changing those constraints. Separate national digits are recalculated
where supported, including Poland's overlapping bank digit. Layouts without
positions support unconstrained structural generation only when no national method is registered.
Reproducibility requires the same runtime and registry; Python random sequences
are not reproduced. Generated examples do not establish account existence.

## Sources and license

The C# project is [MIT licensed](https://github.com/BrunoVT1992/SchwiftyNET/blob/main/LICENSE).
Its Python reference is [schwifty](https://github.com/mdomke/schwifty),
pinned for the current work to commit `20ea643e4c1c9f0adec4d5529977a47df13f3af1`;
see the [upstream MIT license](https://github.com/mdomke/schwifty/blob/20ea643e4c1c9f0adec4d5529977a47df13f3af1/LICENSE).
The package includes `THIRD-PARTY-NOTICES.md` with country-data provenance,
unresolved third-party rights, limitations and release gates. Before
publication, ensure the
[public source repository](https://github.com/BrunoVT1992/SchwiftyNET)
contains the current development workplan and notices. The upstream software
license does not automatically cover its third-party registry data.

Country metadata was independently selected from
[Wikidata structured data under CC0](https://www.wikidata.org/wiki/Wikidata:Licensing).
IBAN formats identify [SWIFT's IBAN registry](https://www.swift.com/standards/data-standards/iban-international-bank-account-number)
as their source; SCL participation identifies the
[Bundesbank directory](https://www.bundesbank.de/en/tasks/payment-systems/rps/sepa-clearer/scl-directory/scl-directory-626672).
Bank inputs have multiple country-specific providers. Provider-specific
notices and redistribution rights remain under review; the package must not
be published until those release gates are cleared.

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
