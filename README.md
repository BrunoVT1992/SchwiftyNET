# SchwiftyNET

SchwiftyNET is a work-in-progress .NET library for IBAN, BBAN and BIC validation
and lookup. It targets .NET 10 and .NET 11. Full parity and public package
release are not yet complete; see the [workplan](docs/iban-to-bic-proposal.md).

## Current coverage

The library provides generic IBAN and BBAN parsing, ISO 7064 check digits,
BIC structure and optional country validation, and 249 built-in country
records. Country layouts, bank records and SEPA participation can be supplied
by the caller for format validation and lookups. The library currently
includes 34,142 built-in bank records across 47 countries through
`BankRegistry.Default`. It includes no IBAN-layout or SEPA participation registry, and does not
implement national checksum algorithms. Generic IBAN validation does not
check a country's layout. BIC validation does not prove assignment or
reachability. Mappings may be missing, ambiguous or stale; none proves account
ownership.

See the [consumer README](SchwiftyNET/README.md) for examples and the
[third-party notices](THIRD-PARTY-NOTICES.md) for source and rights caveats.
Do not log complete account numbers or other sensitive financial information.

## Registry sources

The reference implementation is [schwifty](https://github.com/mdomke/schwifty),
pinned to commit `20ea643e4c1c9f0adec4d5529977a47df13f3af1`. Its
[IBAN registry updater](https://github.com/mdomke/schwifty/blob/20ea643e4c1c9f0adec4d5529977a47df13f3af1/scripts/get_iban_registry.py)
uses the **IBAN Registry (TXT)** download from
[SWIFT's IBAN page](https://www.swift.com/standards/data-standards/iban-international-bank-account-number).
The reference's [IBAN registry notes](https://github.com/mdomke/schwifty/blob/20ea643e4c1c9f0adec4d5529977a47df13f3af1/schwifty/iban_registry/README.md)
also identify the SWIFT specification as its source. Its bank and SEPA
registries use other sources, as described in the workplan.

SWIFT describes its registry as downloadable free of charge. Availability
alone does not establish redistribution terms. The upstream project is
[MIT-licensed](https://github.com/mdomke/schwifty/blob/20ea643e4c1c9f0adec4d5529977a47df13f3af1/LICENSE),
but redistribution rights for the underlying bank, IBAN and SEPA datasets
remain under review. A user-supplied [registry TXT](docs/iban-registry_2.txt)
is present in the workspace; its provenance and redistribution terms have not
been verified. IBAN and SEPA datasets are not included in the library; the
bank snapshot is now compiled into the library at the owner's request.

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

## Development

Run `dotnet test SchwiftyNET.slnx` from the repository root to test both target
frameworks. The [CI workflow](.github/workflows/ci.yml) tests both frameworks
and packs the library without publishing it. To create a local package, run
`dotnet pack SchwiftyNET\SchwiftyNET.csproj --configuration Release`; the
package is not release-ready while the workplan's legal and parity gates remain
open. The C# project is licensed under the [MIT license](LICENSE).

For maintenance, follow the
[registry update](.github/skills/schwiftynet-registry-update/SKILL.md),
[README and license update](.github/skills/schwiftynet-readme-license-update/SKILL.md),
and [upstream version update](.github/skills/schwiftynet-upstream-version-update/SKILL.md)
procedures as applicable. Registry updates require a fresh SWIFT TXT supplied
by the user and a separate rights review for each input.

### Offline registry import and review

The development-only [importer](tools/RegistryImport.cs) is run through the
[file-based .NET 11 tool](tools/UpdateRegistries.cs), not a generator project.
Normal builds, tests and packages do not require these inputs or tools. No
Python interpreter, additional packages, downloads or runtime JSON are used.
The [input manifest](tools/registry-inputs.json) records the verified reference
revision, capture date and exact SHA-256 of every JSON input. Different line
endings change these byte hashes; never refresh the manifest just to bypass
a mismatch.

From the repository root, using the verified, unchanged reference folder:

```powershell
dotnet run --file tools\UpdateRegistries.cs -- compare-swift schwifty-python tools\registry-inputs.json docs\iban-registry_2.txt artifacts\swift-comparison.json
dotnet run --file tools\UpdateRegistries.cs -- generate schwifty-python tools\registry-inputs.json artifacts\registry-review\candidate
dotnet run --file tools\UpdateRegistries.cs -- generate schwifty-python tools\registry-inputs.json artifacts\registry-review\candidate-repeat
```

Create `artifacts` first if absent. Outputs must not already exist. Compare
the filenames and SHA-256 hashes of **all** files in the two output directories.
Generation is deliberately restricted to the ignored `artifacts\registry-review`
area: it does not install data into the library or approve redistribution.
The output contains split, directly readable C# initializers, manifest,
snapshot and a JSON review report with counts per country, duplicate counts,
before/after records, removals and diagnostics.

The separate initial-install command used for the built-in bank snapshot is:

```powershell
dotnet run --file tools\UpdateRegistries.cs -- install-banks schwifty-python tools\registry-inputs.json
```

It writes bank C# initializers and a snapshot metadata `README.md` to
`SchwiftyNET\Data\Banks`, which the SDK library project compiles automatically.
It refuses an existing output directory: updates must use the review and
removal-approval workflow below, not overwrite shipped data blindly.
It does not assert redistribution rights or publish a package.

For a layout-only regeneration of existing country files:

```powershell
dotnet run --file tools\UpdateRegistries.cs -- rewrite-bank-layout schwifty-python tools\registry-inputs.json
```

This requires an identical compiled bank snapshot, the exact expected output
inventory, and deterministic generation. It cannot apply data changes and does
not create a review directory.

To compile the candidate and verify every emitted bank, specification and
SEPA record on both target frameworks, supply absolute directories:

```powershell
dotnet test SchwiftyNET.slnx --filter FullyQualifiedName~RegistryGeneratedDataTests "-p:RegistryReviewDirectory=$((Resolve-Path artifacts\registry-review\candidate).Path)" "-p:RegistryReferenceDirectory=$((Resolve-Path schwifty-python).Path)"
dotnet test SchwiftyNET.slnx
```

The opt-in test compiles review data into the **test assembly only**. Regular
tests use synthetic fixtures plus the built-in bank snapshot and run without the reference folder. Review
generation preserves upstream's inconsistent descriptive Niger
`iban_spec` (`NE2!n22!n` versus BBAN length 24) and reports a warning; actual
validation uses the BBAN format and declared lengths. Territory aliases also
retain their original IBAN prefixes. No fields are silently repaired.

For a subsequent update, append the previous `snapshot.json` path to the
`generate` command. Every removed **or replaced** record occurrence requires
approval; this deliberately includes field changes and removed duplicates.
If blocked, only `report.json` is written. Review it, then create an approval
JSON with `BaselineHash`, `TargetHash` and `Reasons` (each removal's exact `Id`
mapped to its human-approved, nonempty reason). Rerun into another new
directory, appending both the baseline path and approval path. The approval
is copied into the review output. It cannot bypass schema or manifest
validation. Omitting the baseline is only appropriate for the first import.
The snapshot records contain source fields and preserve list order; reordered
records are reported as changes without false multiset removals.

For a different, independently verified revision, first run:

```powershell
dotnet run --file tools\UpdateRegistries.cs -- capture schwifty-python <full-commit-sha> <yyyy-MM-dd> artifacts\new-input-manifest.json
```

`capture` validates the inputs and inventories local bytes; it does **not**
verify Git provenance. Independently compare the complete input inventory and
blob hashes with the selected upstream commit before accepting a new manifest.
Never replace or switch an unexpected/dirty reference directory. The supplied
SWIFT TXT is compared against the pinned **generated** IBAN data, separately
from manual overrides; differences are reported, not automatically imported.
Review the procedure, reports, source rights and required notices before any
separate change to shipping data under `SchwiftyNET\Data`. No package is
published by these commands. Performance measurements were explicitly waived
by the owner for this implementation.

## Publishing

Only after the workplan's release requirements are met, the package owner can
sign in to [NuGet.org](https://www.nuget.org/packages/manage/upload), upload
the `.nupkg`, verify the package ID, ownership and metadata, preview the package
README, and submit it. Check the package page after NuGet's validation. See
Microsoft's [publishing instructions](https://learn.microsoft.com/en-us/nuget/nuget-org/publish-a-package).
CI never publishes packages.
