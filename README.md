# SchwiftyNET

SchwiftyNET is a work-in-progress .NET library for IBAN, BBAN and BIC validation
and lookup. It targets .NET 10 and .NET 11. Full parity and public package
release are not yet complete; see the [workplan](docs/iban-to-bic-proposal.md).

## Current coverage

The library provides generic IBAN and BBAN parsing, ISO 7064 check digits,
BIC structure and optional country validation, and 249 built-in country
records. Country layouts, bank records and SEPA participation can be supplied
by the caller for format validation and lookups. The library currently
includes no bank, IBAN-layout or SEPA participation registry, and does not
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
been verified. Those datasets are not included in the library.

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

## Publishing

Only after the workplan's release requirements are met, the package owner can
sign in to [NuGet.org](https://www.nuget.org/packages/manage/upload), upload
the `.nupkg`, verify the package ID, ownership and metadata, preview the package
README, and submit it. Check the package page after NuGet's validation. See
Microsoft's [publishing instructions](https://learn.microsoft.com/en-us/nuget/nuget-org/publish-a-package).
CI never publishes packages.
