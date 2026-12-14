# SchwiftyNET

SchwiftyNET is a work-in-progress .NET library for IBAN, BBAN and BIC validation.
See the
[third-party notices](THIRD-PARTY-NOTICES.md) for current rights and release
caveats.

## Current coverage

The library provides generic IBAN and BBAN parsing, ISO 7064 check digits,
BIC structure and optional country validation, and 249 built-in country records
indexed through `CountryRegistry.Default`. Country layouts, bank records and
SEPA participation can be supplied by the caller for format validation and
lookups. The library currently
includes 34,142 built-in bank records across 47 countries through
`BankRegistry.Default`, and 127 country/territory layouts through
`IbanSpecificationRegistry.Default`, including 22 aspirational specifications.
`SepaRegistry.Default` includes 4,724 SCL BICs across 49 countries and
13,166 scheme memberships. National checksums can be calculated and explicitly
validated for 23 countries and Germany's registered bank-specific methods.
Generic IBAN validation does not
check a country's layout. BIC validation does not prove assignment or
reachability. Mappings may be missing, ambiguous or stale; none proves account
ownership.

`Iban.Parse` validates generic structure and ISO 7064 check digits.
`Iban.Parse(value, specification)` and
`IbanSpecificationRegistry.Default.ParseIban(value)` additionally validate
the country's BBAN layout. Parsing does not implicitly validate national
checksums; call `ValidateNationalChecksum` explicitly. Invalid IBANs cannot
be represented as `Iban` values; there is no unchecked `allow_invalid` mode.
Throwing malformed-input paths use `IbanFormatException`, while `TryParse`
returns `false` with a null result. Null or invalid dependencies still report
standard argument exceptions.

Serialization adapters, DataAnnotations attributes and framework model validation
are consumer-application responsibilities, intentionally outside the library.
Consumers can use the existing string converters and parsing/validation APIs.

See the [consumer README](SchwiftyNET/README.md) for examples and the
[third-party notices](THIRD-PARTY-NOTICES.md) for source and rights caveats.
Do not log complete account numbers or other sensitive financial information.

## Normalization and value semantics

IBAN, BBAN, BIC and country-code inputs remove the 25 Unicode `White_Space`
characters and use invariant .NET uppercasing before ASCII validation.
Python additionally strips U+001C-U+001F; these controls are rejected here.
No compatibility normalization or multi-character uppercase expansion is applied:
sharp s, ligatures and Turkish dotless/dotted I are rejected. Long s (U+017F)
is accepted where its invariant uppercase `S` produces a valid ASCII code.

Equality is typed, not equality with plain strings. IBAN and BIC compare their
normalized values; BBAN also includes its country. BIC values with and without
`XXX` remain distinct despite identical canonical BICs. Ordering is ordinal,
with BBAN country first and null sorting before a value. Leading zeros are
preserved. Hashes support equal-value collections, not persistent identifiers
or Python/cross-process hash compatibility.

## Registry sources

The reference implementation is [schwifty](https://github.com/mdomke/schwifty),
pinned to commit `20ea643e4c1c9f0adec4d5529977a47df13f3af1`. Its
[IBAN registry updater](https://github.com/mdomke/schwifty/blob/20ea643e4c1c9f0adec4d5529977a47df13f3af1/scripts/get_iban_registry.py)
uses the **IBAN Registry (TXT)** download from
[SWIFT's IBAN page](https://www.swift.com/standards/data-standards/iban-international-bank-account-number).
The reference's [IBAN registry notes](https://github.com/mdomke/schwifty/blob/20ea643e4c1c9f0adec4d5529977a47df13f3af1/schwifty/iban_registry/README.md)
also identify the SWIFT specification as its source. Its bank and SEPA
registries use other sources, as described in the third-party notices.

Country metadata was independently selected from
[Wikidata structured data under CC0](https://www.wikidata.org/wiki/Wikidata:Licensing).
The SCL snapshot comes from the
[Bundesbank directory](https://www.bundesbank.de/en/tasks/payment-systems/rps/sepa-clearer/scl-directory/scl-directory-626672).
Bank inputs have multiple country-specific providers; their required notices
and redistribution terms remain under review in the third-party notices.

SWIFT describes its registry as downloadable free of charge. Availability
alone does not establish redistribution terms. The upstream project is
[MIT-licensed](https://github.com/mdomke/schwifty/blob/20ea643e4c1c9f0adec4d5529977a47df13f3af1/LICENSE),
but redistribution rights for the underlying bank, IBAN and SEPA datasets
remain under review. A user-supplied [registry TXT](docs/iban-registry_2.txt)
is present in the workspace; its provenance and redistribution terms have not
been verified. Bank and IBAN specification snapshots are compiled into the
library at the owner's request, together with the SCL participation snapshot.

### Built-in bank lookup

```csharp
using SchwiftyNET;

var banks = BankRegistry.Default.GetBanksByCode("DE", "37040044");
var candidates = BankRegistry.Default.GetBicCandidates("DE", "37040044");
```

The immutable snapshot preserves names, status, checksum method, primary flags,
successor/legacy fields, leading zeros and duplicates. It is compiled from
[C# sources](SchwiftyNET/Data/Banks) owned by the library project. No JSON,
reference folder or network access is required at build time or runtime.
Existing caller-supplied `new BankRegistry(records)` behavior is unchanged.
Data is grouped into one file per country, for example
`BankRegistryData.Banks.DE.cs`, using exactly one method per country (`BanksDE`).
The shared factory retains the original record order across all countries.

### Built-in IBAN validation and IBAN-to-BIC lookup

```csharp
using SchwiftyNET;

var specifications = IbanSpecificationRegistry.Default;
var iban = specifications.ParseIban("DE89 3704 0044 0532 0130 00");
var specification = specifications.GetSpecification(iban.CountryCode.Value)
    ?? throw new InvalidOperationException("No specification is available.");
var bic = iban.FindBic(specification); // COBADEFF
var candidates = iban.GetBicCandidates(specification);

if (specifications.TryParseIban("DE89 3704 0044 0532 0130 00", out var parsed))
{
    Console.WriteLine(parsed!.Formatted);
}
```

The built-in registry validates the country, exact length, BBAN character
format and canonical ISO 7064 checksum, and rejects unlisted countries rather
than falling back to generic validation. `ParseBban` and `TryParseBban`
provide country-specific BBAN validation. Existing `Iban.Parse(value)` and
`Bban.Parse(country, value)` remain generic; callers opt in through the registry.
National checksum verification is a separate opt-in operation.

The [specification data](SchwiftyNET/Data/IbanSpecifications) includes recursive
manual overrides, territory aliases, component ranges, lookup components and
default metadata. Aliases retain source IBAN format prefixes; Niger's
inconsistent descriptive `IbanFormat` is preserved, while structural validation
uses `BbanFormat` and declared lengths. Aspirational formats are included as
specifications, not evidence of banking adoption. Defaults are exposed as
metadata and applied only by the checksum-aware component-construction overloads.
IBAN and BBAN lookups concatenate the specification's ordered lookup components,
defaulting to the bank code; Slovenia uses bank and branch together. They expose
the highest-ranked bank, the highest-ranked available BIC and ranked, distinct
BIC candidates. Missing mappings or absent lookup positions return no bank/BIC
and an empty candidate list. A known bank can have no BIC.
Tests cover all 127 layouts, every nonempty built-in bank key across 47 countries,
and all 45 enabled upstream IBAN-to-BIC vectors, including foreign BICs.
A match is not proof of an existing, owned or reachable account. See the
[registry-update skill](.github/skills/schwiftynet-registry-update/SKILL.md)
for snapshot interpretation and maintenance details.

### National checksums

```csharp
using SchwiftyNET.Tools;

var status = iban.ValidateNationalChecksum(specification);
// Valid for the German reference account.
var digits = NationalChecksum.Calculate("BE", new Dictionary<BbanComponent, string>
{
    [BbanComponent.BankCode] = "539",
    [BbanComponent.BranchCode] = "",
    [BbanComponent.AccountCode] = "0075470"
}); // "34"
```

`Bban.ValidateNationalChecksum` provides the same explicit validation.
The highest-ranked bank record selects its checksum method; countries with
a common method use `default` when no bank is found. `NationalChecksumStatus`
distinguishes `Valid`, `Invalid`, `UnknownBank`, `UnsupportedAlgorithm` and
`NotApplicable`. The last three do **not** mean that a checksum was verified.
`Calculate` and `IsValid` reject unsupported methods; calculation can fail
when an account has no possible check digit. Czech/Slovak and Icelandic checks
validate embedded digits rather than a separate checksum field.

The default countries are BA, BE, CZ, EE, ES, FI, FR, IS, IT, MC, ME, MK, MR,
NO, PL, PT, RS, SI, SK, SM, TL, TN and XK. Germany uses its named methods,
not `DE:default`; the upstream Dutch eleven-test is intentionally unregistered.
Ordinary parsing still does not automatically verify national checksums.
Component construction and random generation use the built-in bank registry
when no registry is supplied or `null` is passed; pass a custom registry to
override it. Construction applies the selected national defaults and checksum
method. The two-argument generation convenience methods also use the built-in
registry; use an overload with `out NationalChecksumStatus` to inspect whether
national checksum verification was available and successful. Shared numerical
primitives are in `NationalChecksumPrimitives`.

### Checksum-aware construction

```csharp
var created = Iban.FromComponents(
    IbanSpecificationRegistry.Default.GetSpecification("BE")!,
    new Dictionary<BbanComponent, string>
    {
        [BbanComponent.BankCode] = "539",
        [BbanComponent.AccountCode] = "75470"
    }); // BE68539007547034
```

`Bban.FromComponents` and `Iban.FromComponents` use the built-in bank registry
by default; pass a custom registry to override it. Construction applies country
defaults, normalization, zero-padding, combined bank/branch splitting and
national checksums. Explicit component values override defaults; calculated
national digits replace supplied checksum digits.
Poland's checksum may overwrite the last bank-code digit. Embedded repair
adjusts Czech/Slovak trailing branch/account digits, Iceland's holder digit and
the selected German method's check positions. Caller dictionaries are not changed.

`NationalChecksum.TrySolve` exposes embedded repair separately: it returns
an immutable component copy, or `false` with a null solution when embedded
digits cannot be solved. Supply complete padded bodies; separate checksum
fields still require `Calculate`. Invalid inputs and unsupported methods throw.
Construction throws for unsolvable bodies (including Norway's impossible digit),
unsupported methods and unknown German banks; it never retries or picks a bank.
Countries with no registered method and no national checksum field remain
`NotApplicable`, not verified. This is an opt-in .NET extension: upstream ordinary
construction uses country defaults for checksum algorithms, not German bank
selection or embedded repair.

### Constrained random generation

```csharp
var generated = Iban.GenerateRandom(
    IbanSpecificationRegistry.Default.GetSpecification("DE")!,
    new Random(42), out var checksumStatus);
// Inspect checksumStatus: unavailable outcomes are not verified.
```

The checksum-reporting generation overloads support optional component
constraints, `useRegistry` (default true) and `maxAttempts` (default 200).
They select only active bank records, resolve explicit lookup keys even with
registry selection disabled, and use ranked bank-specific checksum methods.
Additional overloads choose a country from a supplied bank registry.
Country defaults apply before explicit constraints; empty constraints are omitted.
Combined bank/branch codes are split, with an explicit branch taking precedence.
Other oversized or malformed constraints are rejected rather than truncated.

Embedded repair is skipped if **any** component consumed by that algorithm is
pinned, matching upstream; such digits are never silently changed. Separate
national digits are recalculated where a country default exists, including
Poland's overlapping bank digit. Rejected structural/checksum candidates are
retried, then `BbanGenerationException` reports exhaustion and the last rejection.
Missing methods/unknown banks return an explicit `checksumStatus`, not false
verification. No-position layouts support unconstrained structural generation
only when no national method is registered. Random generation is for synthetic examples, not real account creation;
equal seeds require the same runtime and registry to reproduce results, and
Python's random sequences are not reproduced.

### Built-in SEPA participation

```csharp
var registry = SepaRegistry.Default;
var listed = registry.GetSchemes("COBADEFF"); // SCT, COR, B2B and SCC
var schemes = iban.GetSepaSchemes(specification, sepaRegistry: registry);
```

The immutable [SCL data](SchwiftyNET/Data/Sepa) is compiled as one file and
method per BIC country. `Entries` exposes the read-only snapshot.
`GetSchemes` returns null for an unlisted BIC and an empty set for a listed
BIC with no schemes. The pinned snapshot has no known-empty entries;
caller-supplied registries still support them. BIC, IBAN and BBAN object
queries return empty for unknown participation and fall back to the primary
office only when the branch is unlisted; a listed branch takes precedence.
Country-level SEPA-zone status is separate from scheme participation.
Listing does not prove current payment reachability.

## Development

Run `dotnet test SchwiftyNET.slnx` from the repository root to test both target
frameworks. The [CI workflow](.github/workflows/ci.yml) tests both frameworks
and packs the library without publishing it. To create a local package, run
`dotnet pack SchwiftyNET\SchwiftyNET.csproj --configuration Release`; the
package is not release-ready while provider data rights, required notices and
parity limitations remain unresolved. The C# project is licensed under the
[MIT license](LICENSE).

Tests verify components, common properties, exact four-character formatting
and BBAN-to-IBAN construction across all 127 built-in layouts. Registered
default national algorithms are checked against upstream calculation,
validation and repair vectors, plus all 24 applicable upstream example IBANs
through validation, construction and fully constrained generation. The
unregistered Dutch eleven-test and Python-only object mechanics are excluded
from that registered-algorithm coverage; parsing-option decisions remain open.

For maintenance, follow the
[registry update](.github/skills/schwiftynet-registry-update/SKILL.md),
[README and license update](.github/skills/schwiftynet-readme-license-update/SKILL.md),
and [upstream version update](.github/skills/schwiftynet-upstream-version-update/SKILL.md)
procedures as applicable. Registry updates require a fresh SWIFT TXT supplied
by the user and a separate rights review for each input.

### Registry snapshot maintenance

The development CLI and input-manifest file have been removed. Compiled bank,
IBAN and SCL data remain in the library, with snapshot metadata in their data
manifests: [banks](SchwiftyNET/Data/Banks/manifest.md) and
[IBAN specifications](SchwiftyNET/Data/IbanSpecifications/manifest.md) and
[SCL participation](SchwiftyNET/Data/Sepa/manifest.md).
Normal builds, tests and packages do not require source inputs,
Python, network access or runtime JSON.

The importer and its development-only tests have also been removed.
Built-in snapshot and runtime lookup tests remain. The
[registry-update skill](.github/skills/schwiftynet-registry-update/SKILL.md)
documents the data layout and verification requirements. There is currently
no executable registry import/update procedure; a future data update must
re-establish one using verified inputs, deterministic output, reviewed diffs
and the registry-update skill's removal-approval procedure.

## Upstream software license

The following notice covers the schwifty software adaptations, not permission
to redistribute every underlying registry dataset. The C# port retains its
separate [MIT license](LICENSE).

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

## Publishing

Before release, verify data redistribution rights, required notices, package
metadata and documented parity limitations. The package owner can then sign in
to [NuGet.org](https://www.nuget.org/packages/manage/upload), upload
the `.nupkg`, verify the package ID, ownership and metadata, preview the package
README, and submit it. Check the package page after NuGet's validation. See
Microsoft's [publishing instructions](https://learn.microsoft.com/en-us/nuget/nuget-org/publish-a-package).
CI never publishes packages.
