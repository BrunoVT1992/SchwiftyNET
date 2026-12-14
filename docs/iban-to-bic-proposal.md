# Proposal: SchwiftyNET full C# port

## Goal

Create a full, standalone C# port of the user-facing functionality of [schwifty](https://github.com/mdomke/schwifty) in this repository's currently empty `SchwiftyNET.slnx`. Use a self-contained library project under the root `SchwiftyNET` directory, with package ID and proposed public namespace **SchwiftyNET**, plus a separate xUnit test project under the root `SchwiftyNET.Tests` directory. The intended deliverable is a publicly distributable NuGet package; it must not depend on another solution, the Python project, or repository-specific domain types. IBAN-to-BIC lookup remains a key use case, but is not the whole scope.

All shipping mappings and registry data, including the ISO country list, must be hardcoded as compiled C# classes or collections, not read from JSON at runtime. All library functionality must work fully offline at runtime without Python, the local reference checkout, network services or external configuration files. Dependency restore and development-time input acquisition may use the network; offline build or restore is not a requirement. Maintainers may use the reference's JSON files as input to a development-time generator. Prepare the package and release documentation for public NuGet distribution, but do not publish it or embed credentials in the repository.

## What the reference does

The workspace is intended to contain a local reference input at `schwifty-python`, ignored by the parent repository and not a project dependency. The proposal records `20ea643e4c1c9f0adec4d5529977a47df13f3af1` (2026-11-26) as the inspected reference revision. The local directory has no nested `.git` metadata, and the parent repository's commit is not evidence of the upstream revision. The upstream commit exists; the local bank, IBAN and SCL registry directories contain the same 60 files as its Git tree, with matching Git blob hashes either directly or after CRLF-to-LF normalization. The local `bic.py`, `domain.py`, `iban.py`, `registry.py` and `LICENSE` also match after line-ending normalization.

On 2026-12-10 the project owner identified the local `schwifty-python` JSON files as the desired source and stated that they can be used under the upstream MIT license; the owner also allowed independently licensed alternatives. The [pinned upstream IBAN registry README](https://github.com/mdomke/schwifty/blob/20ea643e4c1c9f0adec4d5529977a47df13f3af1/schwifty/iban_registry/README.md) says its information is derived from the SWIFT IBAN specification, while the bank updater scripts and SCL updater identify multiple outside sources and retained historical records.

`schwifty` validates and normalizes an IBAN, uses its country-specific BBAN layout to extract a bank lookup key, and selects a BIC from its bank registry. Its documentation describes bank registries for **47 countries** and IBAN format specifications for **127 countries** at the inspected revision. Registry presence does not mean every bank code has a BIC. The bank registry combines generated and manually maintained records, and entries can have multiple BICs or retired/merged status. Country layouts can require multiple components, such as a bank code and branch code; extracting the same fixed substring from every IBAN is not sufficient.

The reference includes IBAN, BBAN and BIC objects, validation, construction and random generation, national checksum algorithms, bank and country registries, retired-bank metadata, SEPA scheme lookups and Python ecosystem integrations. The goal is full feature parity with a pinned reference revision, expressed as idiomatic .NET APIs, subject to explicit owner-approved scope exclusions. Build a complete API/behavior inventory from the reference code, documentation and tests; do not treat this summary as an exhaustive list. Serialization, DataAnnotations and framework model-validation integrations are consumer-application responsibilities under section 4.11, not library parity commitments. Other language-specific APIs that cannot be reproduced literally require an explicitly documented and tested equivalent, not a silently omitted feature.

A BIC is **looked up**, not mathematically derived from an IBAN. A valid IBAN can have no mapping, and a mapping can be ambiguous or become stale. A result is not proof that an account exists, accepts payments, or belongs to a particular person.

## Proposed design

### Projects and ownership

- Create root-level `SchwiftyNET\SchwiftyNET.csproj` and `SchwiftyNET.Tests\SchwiftyNET.Tests.csproj`, reference the library from the xUnit test project, and add both projects to the existing empty `SchwiftyNET.slnx`. Keep the library directory spelling `SchwiftyNET` consistent with the package ID and namespace.
- Add solution-root `Directory.Build.props` for shared target frameworks and common compiler/build settings, and `Directory.Packages.props` for centrally managed, explicitly versioned NuGet dependencies, including the xUnit test packages. Keep project-specific settings only where they differ by purpose, and verify package references do not duplicate versions locally.
- Target .NET 10 and .NET 11 (`net10.0;net11.0`) with nullable reference types enabled. Build, test and package both targets; document their Microsoft support lifecycles and distinguish package compatibility from framework security support. Revisit adding or dropping targets through an explicit compatibility decision. Keep the library independent of application/domain code, Python and runtime network access.
- Keep shipping data and source code owned by the library project, with tests in a separate project. Do not add a generator project. Configure build outputs/assets so a normal solution build does not depend on the Python source directory or accidentally compile test sources into the package.
- Keep public domain type source files at the library project root; put helpers and utilities, including public utilities, in `SchwiftyNET\Tools` or another appropriate subdirectory. Keep hardcoded registry data in `SchwiftyNET\Data`. Document this layout in `.github\copilot-instructions.md`.
- Configure a self-contained, independently versioned public NuGet package with ID `SchwiftyNET`, namespace `SchwiftyNET`, package README, license and third-party data notices, repository/source metadata, and appropriate package tags. Document local `dotnet pack` plus the owner's explicit NuGet.org publishing procedure. Do not configure automatic package publication or commit credentials; no package is published during this workplan.
- This is a new opt-in library, not an integration into another product. Keep the library API and package free of unrelated repository-specific behavior.

### Public API and feature parity

Define idiomatic, immutable .NET `Iban`, `Bban`, `Bic`, `Bank`, registry and checksum abstractions after inventorying the complete pinned Python API. Specify construction, parsing, formatting, equality, invalid-input exceptions and non-throwing alternatives; document any intentional differences and their rationale. Cover every upstream user-facing operation, including:

- IBAN parsing, normalization, country-specific format and ISO 7064 check-digit validation; optional national BBAN validation, component access, bank/BIC and SEPA lookup, generation from components, and injectable random generation for tests.
- BBAN parsing and validation, component access, construction and random generation; national check-digit calculation and validation for all algorithms available in the pinned reference, including bank-specific German methods and explicit handling when an algorithm is unavailable.
- BIC parsing, ISO 9362 validation and optional stricter SWIFT rules, formatting and canonicalization, bank-code/BIC conversion, ordered candidates, reverse bank lookups and SEPA scheme lookup.
- Bank, country and IBAN-specification metadata; active, merged, closed and delisted records, legacy/successor fields; aspirational country formats and SEPA scheme semantics. Port all public registry query operations and published data fields, including SCL scheme data.
- .NET string type conversion remains supported. Serialization, DataAnnotations and framework model integration belong to consumer applications under section 4.11. Inventory other remaining reference features and expose an equivalent or record a specific, tested language-specific adaptation before declaring parity.

Keep the reference's distinction between optional national validation and default IBAN validation. Return unknown/not-found results or documented warnings as appropriate; never invent a BIC or imply that syntax/checksum validation verifies account ownership or payment reachability. Retain all BIC candidates to make ambiguity visible. Avoid logging full IBANs.

Before implementation, record a public API contract covering constructors and `allow_invalid` equivalents, parse and try-parse errors, validation warnings, equality and formatting, country metadata, ordering and serialization. The owner authorizes idiomatic .NET SDK adaptations: choose appropriate .NET names, types and patterns without requiring approval for each adaptation, and document and test differences from Python. Preserve reference behavior where practical; surface meaningful behavioral deviations explicitly rather than claiming exact parity. In particular, inventory Python's Unicode whitespace removal and uppercase behavior before the ASCII structure check; preserve reference behavior or document and test a difference. Match its BIC-country-scoped reverse lookup, including cross-country records, and separately specify low-level unknown-versus-empty SEPA results and the higher-level BBAN/IBAN empty-set behavior for unknown participation. Define whether additional APIs expose ambiguity without silently changing reference-compatible APIs.

### Validation and lookup

1. Normalize input, check ASCII structure and country specification availability, then validate the exact country length and complete BBAN format. Validate canonical ISO 7064 mod-97-10 check digits, including rejection of `00`, `01`, and `99` aliases. Use streaming integer arithmetic rather than parsing the entire IBAN as a number.
2. Use compiled country specifications with BBAN-relative component offsets and the reference's `bic_lookup_components` override; default to the bank-code component. Keep codes as strings to preserve leading zeroes.
3. Look up by `(IBAN country, extracted key)` in an immutable/read-only indexed C# registry. Do not assume the BIC country always equals the IBAN country; compare behavior with the pinned reference.
4. Match the reference ranking: active before merged before closed/delisted; then records with a BIC; then canonical primary-office BICs; then `primary`; then descending canonical BIC as deterministic tie-break. Canonicalize and deduplicate candidates after ranking. Retain the reference's treatment of merged records and their successor BICs; do not follow a successor chain unless the reference does so.
5. A registry record without a BIC must not prevent a lower-ranked record with a BIC from being returned as a candidate. Represent unknown data explicitly according to each API's documented contract: the reference's IBAN lookup can return none, while direct bank-code lookup can raise an error. Never fabricate a fallback or swallow unexpected implementation errors.

### Initial .NET API contract

The first implemented checksum API is `SchwiftyNET.IbanCheckDigits`. `Calculate(countryCode, bban)` removes Unicode whitespace, applies invariant uppercasing, requires a two-letter ASCII country code and a non-empty ASCII alphanumeric BBAN, and returns the two ISO 7064 check digits; invalid arguments throw `ArgumentException` (null throws `ArgumentNullException`). `IsValid(iban)` uses the same normalization, returns `false` for malformed structure or a failed mod-97 check, and throws `ArgumentNullException` for null. This helper checks the checksum only; country-specific length/specification validation remains a separate, unimplemented layer.

The initial `Bban` and `Iban` models are immutable and normalize whitespace/casing. By default, `Bban` validates only its country-code shape and ASCII alphanumeric contents; `Iban` validates the generic 15–34 character envelope, ASCII structure and ISO 7064 checksum. When a caller supplies an `IbanSpecification`, the models can also validate country, exact length and BBAN format, and extract typed components; `Iban.Parse`, `TryParse` and `FromBban`, and `Bban.Parse` and `TryParse`, offer specification-aware forms. Absent components return an empty string. `TryParse` returns `false` for invalid or null input; `Iban.Parse` throws `IbanFormatException` for invalid content and `Bban.Parse` throws `BbanFormatException`, except that null or empty BBAN arguments throw argument exceptions. A null specification throws `ArgumentNullException`, including in `TryParse`. `Iban.FromBban` generates the check digits and requires the BBAN country to match. `Formatted` groups codes in fours; `ToString()` returns the compact form. There is no built-in country-specification dataset or national checksum verification yet, so the default parse methods do not establish country-specific validity.

`Iban` and `Bban` derive from `AccountNumber`, which supplies their common representation, formatting, country metadata and polymorphic validation and lookup APIs. Validation, equality and ordering retain their type-specific behavior. Normalization remains a separate helper shared with other types.

`CountryCode` is an immutable value object for two ASCII letters, normalized by removing whitespace and applying invariant uppercase. It compares codes by normalized value but does not check whether they are assigned. The `CountryCode` properties of account numbers, BICs, banks and specifications now return this type instead of `string`; callers can use its `Value` with APIs that still accept strings. This is a breaking public API change.

`Bban.FromComponents` and `Iban.FromComponents` construct values using caller-supplied, nonoverlapping positions. They normalize and zero-pad components, split an exactly combined bank and branch code when the branch is absent, fill unspecified positions with zeros and validate the resulting structure. They reject overlapping or missing position layouts and nonempty components without positions. They do not use specification defaults or calculate or validate national checksums; callers must supply any required national checksum digits. Tests cover each component and synthetic layouts; real-country construction and parity remain unverified without redistributable specifications and checksum algorithms.

The runtime library's registry model types are directly constructible C# classes: immutable `Bank` records expose country/bank codes, BIC, names, primary flag, checksum algorithm, status and legacy/successor metadata; `IbanSpecification` exposes formats, lengths, SEPA/aspirational flags, component positions, BIC lookup components and defaults; `SepaRegistryEntry` exposes a BIC and a frozen scheme set. Bank and specification country codes use the same whitespace removal and uppercase normalization as `CountryCode`. Collections are defensively copied/read-only. These types contain no JSON reading or serialization behavior.

`BankRegistry` and `SepaRegistry` index caller-supplied records; neither includes a built-in dataset. Bank lookup preserves duplicates and scopes reverse BIC lookups to records in the BIC's country, including legacy BICs. `GetBicCandidates` returns ranked, canonical, deduplicated string codes, throws `KeyNotFoundException` for an unknown bank code and returns an empty list for a known code without BICs. `FindBank` and `FindBic` return null when no suitable record or BIC exists; since candidate ranking discards records without BICs, a returned BIC can belong to a lower-ranked record than `FindBank`. `Iban` and `Bban` can perform these lookups with a caller-supplied specification and registry, including composite lookup components. `SepaRegistry.GetSchemes` returns null for an unlisted BIC and an immutable empty set for a listed BIC with no schemes. `Bic.GetSepaSchemes`, `Iban.GetSepaSchemes` and `Bban.GetSepaSchemes` use caller-supplied registries, falling back from an unlisted branch to its primary office and returning an immutable empty set when no BIC or participation is known. A listed branch with an empty set does not fall back. Tests cover synthetic country layouts and each scheme; coverage of real countries and banks remains blocked by the missing verified data. These lookups check BIC shape and canonicalize `XXX` without enforcing ISO country assignment; built-in bank and SEPA data and full reference parity remain unfinished. Finding a BIC does not verify account ownership or payment reachability.

The initial `Bic` type validates the same basic structure as registry lookups: eight or eleven ASCII alphanumeric characters with two ASCII letters in the country position, after normalization. The optional `enforceSwiftStructure` argument additionally requires four ASCII letters in the party prefix, but does not check country assignment or establish full SWIFT compliance. `Validate` separately checks the built-in ISO country snapshot and `XK` exception, optionally enforcing the alphabetic prefix; basic parsing remains unchanged. `Parse` throws `FormatException` for invalid structure and `ArgumentNullException` for null; `TryParse` returns false for either. It exposes the original normalized value, its components, a space-separated format and a canonical value that removes the `XXX` primary-office suffix. Equality and ordering use the normalized value, so the eight-character form and its `XXX` form are distinct values even though their canonical values match. Syntax validation does not establish that a BIC is assigned or reachable.

`Bic.CandidatesFromBankCode` creates ranked, canonical, deduplicated BIC objects from a caller-supplied bank registry. It throws `KeyNotFoundException` for an unknown bank code and returns an immutable empty list for a known code without BICs. `Bic.FromBankCode` returns the first candidate and throws `KeyNotFoundException` for either an unknown code or a known code without a BIC. Tests cover synthetic country and bank records, including cross-country BICs, ranking and missing mappings; real-country and bank parity remains untestable until verified data is available.

`Bic.GetBanks` returns immutable, ranked direct current- or legacy-BIC matches scoped to the BIC country, retaining duplicate records; it does not fall back for branches. `Bic.FindBank` returns the first direct match, or falls back to the primary-office BIC if a branch has no direct match. `Bic.Exists` checks direct matches only; its domestic-bank-code, bank-name and short-name metadata queries preserve ranked order, deduplicate values and use the same branch fallback as `FindBank`. `Bic.Type` classifies the second location character; `Iban.GetBicCandidates` and `Bban.GetBicCandidates` return ranked canonical BIC strings or an empty list for unknown or unmapped banks. Equal-rank records use .NET ordinal name and bank-code ordering; this can differ from Python Unicode code-point ordering for supplementary characters. Tests cover that adaptation and synthetic statuses, duplicates, country scoping, current and legacy branch fallback, missing records and composite lookup keys. Real-bank parity remains untestable until verified, redistributable data is available.

`IbanSpecificationRegistry` indexes caller-supplied specifications by normalized country code, includes aspirational entries, rejects duplicate country codes and exposes immutable country and specification lists. `GetSpecification` returns null for an unlisted country and rejects malformed codes. Its `ParseIban`, `ParseBban` and non-throwing counterparts select the matching supplied specification; unknown countries fail rather than falling back to generic validation. The registry includes no built-in specifications; tests use synthetic countries until verified, redistributable country data is available.

`CountryRegistry` indexes built-in or caller-supplied country records by two-letter, three-letter and numeric codes, preserving leading zeros and original record order. It rejects null records and duplicate codes at construction and exposes an immutable country list. The static `Country.GetByAlpha2`/`GetByAlpha3`/`GetByNumeric` methods accept an optional nullable `CountryRegistry`; omitting it or passing null uses the built-in registry. Caller-supplied records do not establish that their codes are ISO-assigned. `CountryRegistry.Default` indexes the immutable `Country.All` snapshot; `Country.IsAssigned` delegates to this default registry. Each access to a named country property creates a new record, equal by value to the corresponding record retained in `All`. Parameterless `AccountNumber.GetCountry` and `Bic.GetCountry` return built-in metadata or null. `Bic.ParseWithIsoCountry`, `TryParseWithIsoCountry`, `ValidateCountry` and `ValidateIsoCountry` check the built-in ISO snapshot with the reference's separate `XK` exception; country lookup returns null for `XK`. BIC country validation no longer accepts caller-supplied records. Existing basic BIC parsing remains unchanged. Tests cover all 676 two-letter combinations, both BIC lengths, all built-in code triples and named properties, and synthetic metadata; name parity with the reference remains unverified. Moving `IsoCountryCodes.IsAssigned` to `Country.IsAssigned` and removing collection parameters from IBAN and BIC methods are breaking public API changes.

`AccountNumber.IsInSepaZone` and `AccountNumber.IsAspirational` validate a caller-supplied specification before returning its country metadata for an IBAN or BBAN. Country-level SEPA status does not establish a bank's scheme participation. Tests cover both values of each flag and invalid specifications; real-country metadata remains unavailable until verified, redistributable data is included.

`Bban.GenerateRandom` and `Iban.GenerateRandom` accept a caller-supplied specification and random source. They generate fixed and variable numeric, alphabetic and alphanumeric formats at the required length, then validate the resulting structure; the IBAN version also calculates ISO check digits. Formats containing literal spaces and formats incapable of producing the stated length are rejected. These methods do not accept component constraints, choose banks, use defaults, or calculate or validate national checksums. They do not establish that an account exists. Real-country generation remains unverified without redistributable specifications and checksum algorithms.

The .NET `TypeDescriptor` integration discovers string converters for `Iban` and `Bic`. They produce normalized strings and apply the existing generic IBAN or basic BIC parsing rules, not country-specific, national-checksum or strict SWIFT validation. A BBAN string is not independently convertible because it requires a country. Serialization adapters, DataAnnotations attributes and framework model integration are consumer-application responsibilities; they are intentionally excluded from the library. Consumers can call the library's parsing and validation APIs. The runtime library must not acquire a JSON reader or dependency.

The generator project and its tests were removed at the owner's request. Runtime API source and registry classes belong to the single `SchwiftyNET\SchwiftyNET.csproj` library project. No bank, IBAN-layout or SCL registry content is committed yet because redistribution rights and the full source baseline remain unverified. **The library must contain no JSON reader, JSON resource or runtime JSON dependency; registry data must be directly readable compiled C# classes or collections.** A safe, reproducible development-time data update procedure remains to be determined without adding a generator project.

The removed validator previously reported 34,142 bank records after v2 expansion, 127 merged IBAN specification entries, and 4,724 SCL BIC entries from the local `schwifty-python\schwifty` directory. These historical counts are not independently verified against the proposal's pinned reference revision.

Normalization follows removal of the 25 Unicode `White_Space` characters and invariant .NET uppercasing, then enforces ASCII structure for the domain code types. Python-only whitespace U+001C-U+001F is retained and rejected; multi-character uppercase expansions and Turkish dotless/dotted I are also rejected. Long s U+017F uppercases to ASCII `S` and is accepted when the resulting code is valid. Section 4.1 records and tests these compatibility decisions; the broader independent Python differential-fixture inventory in section 1 remains open.

### Hardcoded data and updates

- ISO alpha-2 snapshot: the 249 codes in `SchwiftyNET\Data\Countries\Country.Countries.cs` were independently selected from [Wikidata structured data](https://www.wikidata.org/wiki/Wikidata:Licensing), which Wikidata dedicates under CC0. [ISO states that use of its country codes is free of charge](https://www.iso.org/iso-3166-country-codes.html); no ISO publication text or country names were copied. The 2026-12-10 Wikidata query below returned 250 distinct alpha-2 codes. `CQ` was excluded because it is exceptionally reserved for Sark rather than an assigned country code. `XK` is not included in the ISO set and remains a separate BIC exception. The sorted, newline-delimited UTF-8 code list without a final newline has SHA-256 `2cc33b8f9d0da01bfb0652bae26a661370db79ff7fb4d05435bb935ce108bc2a`. Independently compare against pycountry 26.2.16 from the pinned upstream lock: its wheel SHA-256 is `115c4baf7cceaa30f59a4694d79483c9167dbce7a9de4d3d571c5f3ea77c305a`, and its 249 alpha-2 codes produce the same list hash. The query service is live, not a historical snapshot; the compiled list and hash pin the examined result, and updates must recheck the query, rights, reserved-code exclusions and baseline.
  ```sparql
  SELECT DISTINCT ?alpha2 WHERE {
    ?item p:P297 ?s2; p:P298 ?s3; p:P299 ?sn.
    ?s2 ps:P297 ?alpha2. ?s3 ps:P298 ?alpha3. ?sn ps:P299 ?numeric.
    FILTER NOT EXISTS { ?s2 pq:P582 ?e2 }
    FILTER NOT EXISTS { ?s3 pq:P582 ?e3 }
    FILTER NOT EXISTS { ?sn pq:P582 ?en }
  } ORDER BY ?alpha2
  ```
- Built-in country records: the 2026-12-10 live Wikidata structured-data snapshot in `SchwiftyNET\Data\Countries\Country.Countries.cs` supplies 249 alpha-2, alpha-3 and numeric triples and English labels. The file now resides under the required data directory. The English labels for `AO`, `BS`, `GM` and `CN` were independently selected as Angola, Bahamas, Gambia and China; for ambiguous code entities, `DK` uses Q35, `EH` Q6250 and `NL` Q55. The 249 triples match the above hash-verified pycountry 26.2.16 wheel; sorted `alpha2|alpha3|numeric` UTF-8 lines without a final newline hash to `87e5728bcf96bef52cf10e9b6a98cddfff7e99ac2ed9372b99b2138db4a1f87d`. `Name` is the selected English label, not a claim of ISO or pycountry naming parity. For 105 entries, `OfficialName` is the sole nonempty English official name returned for the selected Wikidata entity; it is null where unavailable or ambiguous. `CommonName` is currently null for all entries. Sorted `alpha2|Name|OfficialName` UTF-8 lines (empty for null, no final newline) hash to `4bc0a94173749ed8130dd6da43e7272476874275e9746c52b43b8aeee6b8c1be`. Wikidata structured data is CC0 as linked above; its live query is not an immutable Wikidata revision, and these snapshots do not establish complete metadata parity or resolve remaining release-rights review. Future updates must independently recheck labels, ambiguous entities, rights and all codes, rather than silently relying on a changed live query.
- `SchwiftyNET.Tests\CountrySnapshotTests.cs` records the selected snapshot as 249 individual cases, checking every code, name, optional name and lookup. Update these expectations independently when the snapshot changes.
- Store IBAN specifications, full bank records and SEPA SCL registry data as C# declarations in dedicated, logically split files/classes under the new library. Build efficient read-only indexes without exposing mutable collections. Split generated initializers into manageable methods/files to avoid oversized compiler-generated methods, and measure build time, assembly size, initialization and lookup performance.
- Maintain a separate, hardcoded C# ISO country list and the country metadata needed for reference parity; do not treat IBAN-supported countries as the complete BIC country list. Select a verifiably redistributable source, record its revision, terms, attribution and update procedure, and compare it with the pinned Python `pycountry` baseline. Handle `XK` as the reference's explicit BIC exception, not as an ISO-assigned country. Document and test any approved differences.
- Establish a deterministic offline development-time procedure, without a generator project, to translate a pinned, licensed `schwifty` snapshot into C# source. It must account for the reference's `schwifty\bank_registry`, `schwifty\iban_registry` and `schwifty\scl_registry` inputs, including v2 decoding and generated/manual/override merge semantics. The committed shipping data is C#; the packaged library never loads JSON. The C# sources, not the Python source directory, are normal build inputs. Document how to obtain the exact snapshot and fail clearly if required inputs are missing.
- Preserve every field required by full feature parity, including bank names, status, primary flag, successor and legacy fields, checksum methods, country specifications, positions and SCL schemes, not just IBAN-to-BIC mappings. Capture exact source revision, snapshot date, source attribution and per-registry counts in metadata or documentation.
- Provide a reproducible update command and reviewable diff/report for each registry, including added, removed and changed bank keys, BICs, statuses, checksum methods, country layouts and SCL schemes. Verify deterministic output and reject malformed, empty or partial inputs. Require explicit human review for every removal: block the update by default until the report identifies the removed records and a maintainer provides an explicit, recorded approval with a reason; the override must not bypass schema or completeness checks.
- The reference code is MIT-licensed (copyright 2021 Martin Domke)

### Future README, licensing and maintenance skills

- The root `README.md` and `.github\skills\schwiftynet-registry-update\SKILL.md` now contain initial source and rights guidance, including the upstream SWIFT IBAN Registry TXT source. They are partial and have not yet met or been exercised against the chapter 8 acceptance criteria.
- Create two distinct documents: root `README.md` for GitHub and `SchwiftyNET\README.md` for NuGet. Both must identify the independent C# port, explain its own license and upstream code/data attribution and licensing, include the complete applicable upstream MIT notice, and link to authoritative license and third-party notice files. Keep package features, limitations, supported frameworks, snapshot and licensing information consistent across both. The GitHub README covers the repository, development and maintenance; the NuGet README covers installation, consumer examples and package usage. Link the NuGet README to this C# library's actual public source repository as well as the upstream Python repository; obtain the source URL from the owner or verified repository metadata rather than inventing it. Configure NuGet to pack and display `SchwiftyNET\README.md`, and use publicly resolvable links rather than links that work only in a local checkout. Preview it before release and verify the actual NuGet.org page only if the owner subsequently publishes.
- Preserve required code copyright and license notices and identify actual bank, IBAN and SCL data providers and their terms in repository and package notice assets. Do not copy upstream feature claims as statements about the C# implementation without verification; do not assume the upstream MIT code license covers third-party datasets. Unresolved redistribution rights block distribution of affected content.
- Maintain `.github\copilot-instructions.md` with scope, project/build/test commands, parity and license requirements, generated-code ownership, reference-input acquisition and explicit rules for safe updates. Direct future agents to the appropriate skills and to inspect the pinned reference before changing mappings or port behavior.
- Define three discoverable, separate skills with valid `name`/`description` frontmatter and concrete triggers, prerequisites, commands, failure handling and verification. Confirm the target agent's skill discovery conventions at implementation time and document any necessary location changes:
  - `.github\skills\schwiftynet-readme-license-update\SKILL.md`: compare the pinned Python package's license, README and attribution/source information with the C# port; update both READMEs and applicable license/notice and package metadata files to accurately describe the actual port. Verify the C# source-repository and upstream links, notices, dataset provenance and redistribution terms; identify unresolved legal questions and block release instead of asserting unverified rights. Do not silently adopt a changed license for the C# project or publish anything.
  - `.github\skills\schwiftynet-registry-update\SKILL.md`: update mappings from the pinned Python snapshot's bank, IBAN and SCL JSON registries, including overrides and v2 data, and separately review and update the hardcoded ISO country list against its pinned, licensed source and `pycountry` parity baseline. Check provenance and rights, run the offline generator, review full diffs and counts, verify deterministic regeneration and parity/targeted tests, update snapshot metadata and relevant README data, and report missing input, changed behavior and blockers. Never hand-edit generated C# as a substitute for updating its source/generator, silently drop records or publish.
  - `.github\skills\schwiftynet-upstream-version-update\SKILL.md`: update the library to a specified new Python Schwifty version by identifying and pinning the exact revision, comparing implementation, public APIs, behavior, dependencies, tests, license and data with the current baseline, and recording the feature/behavior and parity changes. Explicitly invoke or follow both the README/license skill and the registry-update skill for the same pinned revision, then port applicable changes, update the parity matrix and metadata, add and run xUnit and differential tests, and report changes, deviations and blockers. Do not publish, silently upgrade dependencies or declare parity without evidence.
- All three skills and `.github\copilot-instructions.md` must document reference acquisition. When an update needs the checkout and the root `schwifty-python` directory does not exist, run `git clone https://github.com/mdomke/schwifty.git schwifty-python` from the repository root, then select and verify the exact requested upstream commit. A clone, not `git pull`, creates a missing checkout. For an existing checkout, verify it is the intended Git repository and inspect its remote and working-tree status; do not overwrite or discard changes. Fetch upstream refs when needed, then use the exact pinned revision; do not blindly pull a moving branch or switch a checkout containing user changes. If the directory is occupied by something else, the checkout is dirty, the revision cannot be obtained, or the remote is unexpected, stop and report the blocker rather than modifying or replacing user files. Record the verified full commit and use the same snapshot in all three skills.
- Keep procedures synchronized with implementation; exercise each skill on representative, reversible fixtures and verify the version-update flow uses both other procedures, including missing-checkout acquisition and safe handling of an existing modified checkout.

## Workplan

Work proceeds iteratively, not strictly in numbered order: establish the reference/API and rights baseline first; create the project and test foundation; then build shared data, models, algorithms and lookup features together in dependency order. A feature that depends on a later phase remains open until that dependency and its tests are complete. A phase is done only when its checkboxes and acceptance criteria are met; phase 2 validates a local skeleton package, while completed documentation, data notices and full functionality are release gates in phases 8–9. Full parity refers to the pinned reference revision, not to an unspecified future version. Each feature below ends with its own xUnit tests: implement and run those tests as part of the feature, not only in the final parity phase. Cover every applicable case in the pinned feature inventory, including successful, invalid, boundary, unsupported and reference-specific behavior; document any untestable or excluded cases explicitly. When inventory reveals an additional public feature, add a separate feature substep with its own tests before claiming parity. Project configuration, documentation and release handover use the specific verification steps stated for them rather than artificial unit tests.

### 1. Freeze the reference and establish a complete parity inventory

- [x] Record the full upstream commit ID, snapshot date, source location, generator inputs, file inventory and per-registry country/record counts. Treat the local nested checkout as an implementation-time input only; do not depend on it being present in CI, builds, packages, or consumer environments.
- [ ] Inventory every public type, property, method, parameter, default, output, error, warning, registry query and ecosystem integration from the pinned implementation, documentation and tests. Map each to a proposed .NET equivalent and a verification case; include deprecated behavior and decide how to represent Python-specific features.
- [x] Inventory all country formats and overrides, national checksum algorithms and bank-specific variants, bank statuses, successor/legacy fields, duplicates, BIC candidates and SCL schemes. Identify upstream gaps and warnings, rather than claiming unsupported algorithms exist.
- [x] Specify the public API contract and supported .NET integrations before implementation using the owner's approved idiomatic .NET SDK adaptations. Document and test deviations. Define semantic versioning, prerelease policy, public API compatibility and framework support; explicitly decide whether data-only updates can alter lookup results in patch releases, and document a migration/deprecation policy.
- [ ] Define a versioned parity matrix and independent differential-fixture schema with source revision, pinned Python and `pycountry` versions, commands, input hashes, expected results, exceptions and warnings. Generate expected outputs from the reference independently of the C# generator; CI must use fixtures without requiring Python, and report counts and dispositions of mismatches and exclusions.
- [x] Record explicit parity decisions and tests for Unicode normalization, `allow_invalid`, BIC-country-scoped reverse lookups and the different SEPA unknown/empty semantics at registry and object levels.

**Approved compatibility decisions (2026-12-11):** Preserve the current
validated-object invariant. There is no `allow_invalid` IBAN API: malformed
values do not construct an `Iban`. Generic `Iban.Parse`/`TryParse` enforce
normalization, generic structure and ISO 7064 digits; overloads taking a
specification and `IbanSpecificationRegistry.ParseIban` additionally enforce
the country layout. None automatically checks national BBAN digits; use the
explicit national-checksum API. This is the chosen .NET mapping for the
upstream `validate_bban` behavior. Malformed IBANs use `IbanFormatException`,
malformed BBANs use `BbanFormatException`, and null/invalid caller dependencies
retain standard .NET argument exceptions; non-throwing methods return `false`
and null outputs for malformed or unlisted values, while invalid dependencies
still throw.

The full pinned parsing corpus is kept as test-only C# literals in
`SchwiftyNET.Tests\IbanParsingTests.cs`: 80 valid, 24 experimental and 12
invalid vectors from `tests/test_iban.py`, Git blob
`98747ce6155666a33d67a90ea025b33be6ad04f5`. Each vector is run through generic
and country-aware entry points. The pinned source marks two structurally
valid but GB-layout-invalid examples as invalid: generic .NET parsing accepts
them by design, while specification-aware parsing rejects them. Reference
vectors are source-grounded regression fixtures; a Python differential runner
was not available and has not been claimed.

The locked `pycountry` baseline is 26.2.16 (wheel SHA-256
`115c4baf7cceaa30f59a4694d79483c9167dbce7a9de4d3d571c5f3ea77c305a`).
Upstream declares Python `>=3.11` but does not pin an exact interpreter
version. No Python environment or executable differential run was available;
the full API-surface inventory and cross-language fixture pipeline therefore
remain open under this section.

Reverse bank lookup is country-scoped by the BIC's country, even where an
input bank record associates a BIC with another country; bank-code-to-BIC
candidate lookup remains scoped to the supplied IBAN/specification country.
SEPA registry queries distinguish unknown (`null`) from listed-empty (empty
set); account/BIC object queries intentionally collapse unknown participation
to an empty set. These are covered by registry and object tests.

**Approved versioning policy:** The current package is pre-1.0 (`0.1.0`).
Until 1.0, a breaking API change may use a minor-version increment and must
include migration notes; patches remain behavior-preserving. After 1.0, use
major versions for breaking public API changes, minor for additive API changes
and lookup-changing registry snapshots, and patch for behavior-preserving
corrections and documentation. Thus data-only changes that alter lookup
results are not patch releases. Deprecate public API with migration guidance
before removal after 1.0; disclose compatibility breaks in the changelog.
The supported target frameworks are `net10.0` and `net11.0`, subject to their
Microsoft support lifecycle. No serialization, DataAnnotations, Pydantic or
application-framework validation adapter is part of this package; these remain
consumer responsibilities.

**Done when:** the full baseline and feature matrix are reproducible, each feature has an implementation and independent test target, the API contract documents idiomatic .NET adaptations.

### 2. Establish the standalone solution projects and public-package foundation

- [x] Create the library and xUnit test projects, solution entries and project reference; build and run tests locally for `net10.0;net11.0` with nullable annotations.
- [ ] Verify build and test discovery for both targets in CI with the necessary SDK, targeting packs and runtimes. The new `.github\workflows\ci.yml` has not yet been run on GitHub.
- [x] Add root `Directory.Build.props` to define shared target frameworks and compiler/build defaults, and root `Directory.Packages.props` to centrally pin package versions, including xUnit dependencies. Verify both projects inherit the intended settings and no dependency version is inconsistently declared in project files.
- [x] Keep runtime code and tests in separate projects; the library project has no reference-checkout, Python or application project dependency, and no runtime JSON, network or external-file access was found in the library source.
- [x] Keep runtime source and compiled registry data in the library, tests in `SchwiftyNET.Tests`, and country data under `SchwiftyNET\Data\Countries`; the country-data partial has been moved from the project root. The previously removed importer/generator remains intentionally absent.
- [ ] Check the public `SchwiftyNET` package ID's availability and owner-controlled publishing rights before release; report a collision rather than assume ownership. Set up provisional package metadata and independent versioning; finalize the README, root MIT license and cleared third-party notices in phases 8–9.
- [x] Document local packing and owner-controlled NuGet.org publishing; configure CI to test and pack without publishing or storing credentials.
- [ ] Verify the new CI build/test/pack workflow on GitHub.

**Done when:** both target frameworks build and their tests are discovered; the library builds without the nested checkout; and a local skeleton package has the intended ID and targets without being published or represented as release-ready.

### 3. Generate compiled registry data and update tooling

#### Implementation evidence, 2026-12-10

- The owner explicitly waived performance/budget testing for this implementation ("dont test budgets, performance is inrerleveant"). No performance thresholds were measured or asserted. The budget prerequisite below is waived, not satisfied by measurement.
- The initial development CLI supported reproducible generation, fresh SWIFT comparison and review/approval. It was removed at the owner's request on 2026-12-11; the importer, its tests and opt-in source-comparison tests were subsequently removed on the same date. Built-in snapshot and runtime lookup tests remain. No executable import/update procedure currently exists. No generator project, runtime JSON dependency or reference dependency was added to the library.
- The initial input manifest recorded all **58 JSON input files**, their exact SHA-256 hashes, revision `20ea643e4c1c9f0adec4d5529977a47df13f3af1` and capture date 2026-12-10. That file was removed with the development CLI; the snapshot manifests retain its hash and revision. Before capture, all **60 registry files** (including the two upstream READMEs) were independently compared with that upstream commit's Git blob hashes, permitting CRLF-to-LF normalization. The local folder is not a standalone Git checkout and was not modified; the owner explicitly authorized verification of that existing folder. A future update must re-establish verified inputs and a reproducible offline procedure.
- The decoded snapshot contains **34,142 bank records across 47 countries**, **127 merged IBAN specifications**, and **4,724 SCL BICs with 13,166 scheme memberships**. The report lists each country's bank count and every duplicate group. Generated and manual bank lists are concatenated in ordinal filename order with duplicates retained; v2 expands each bank-code list in order with the reference's `primary=false` default. IBAN objects are recursively merged, with later files winning and arrays replaced. Unknown fields, invalid types, duplicate JSON properties, missing/hash-mismatched inputs, invalid BICs, malformed BBAN layouts and canonical SCL collisions fail explicitly.
- The supplied `docs\iban-registry_2.txt` has SHA-256 `ad13d9595a991790ad1a5a1363d574a43357c710e3bce2170f95c9bef8932df0`. Its **89 primary countries plus 16 territory aliases** match the pinned **generated** IBAN fields with **zero differences**. The 127 merged entries additionally include overrides/aspirational layouts. This comparison does not establish SWIFT redistribution permission or alter the pinned inputs.
- One preserved upstream metadata inconsistency is surfaced in console warnings and the report: Niger's descriptive `iban_spec` is `NE2!n22!n`, while its BBAN format and declared length require 24 characters. `IbanFormat` remains descriptive metadata, as in the existing model contract; structural validation uses `BbanFormat`, `BbanLength` and `IbanLength`. No metadata is silently corrected. Territory aliases retain source IBAN prefixes/country metadata in the source snapshot.
- Two complete runs emitted **309 C# files** plus manifest, snapshot and report (**312 byte-identical files**). Initializers contain at most 128 records per helper and preserve all model fields, defaults, component positions, ordered lookup components, statuses, legacy/successor fields and all four schemes. The then-existing opt-in compiled-review test compared every imported record and field on both target frameworks, including every bank country/code lookup and SCL BIC.
- Validation passed: **495 regular tests per target** using `dotnet test SchwiftyNET.slnx`, plus the all-record compiled-review test on both targets (**496 tests per target** when enabled for the full suite). `dotnet pack SchwiftyNET\SchwiftyNET.csproj --configuration Release` succeeded locally; inspection confirmed both assemblies, the updated consumer README and third-party notices, with no development tools, review data or JSON inputs in the package. CLI checks also rejected output to the library directory and accepted an unchanged baseline with no false changes/removals. No package was published.
- Updates report complete before/after fields. Removal protection uses multisets, retaining duplicate occurrence IDs; even replacement of a record's fields requires a reason. Approval is bound to the exact baseline and target snapshot hashes and copied to the review output. Schema/manifest failures cannot be approved away. Only first imports omit the baseline. Approved data is not automatically copied into the library.
- **Still blocked:** redistribution rights and required provider notices for shipping bank, IBAN and SCL data, independent Python differential fixtures, final public built-in registry integration, and public release. The compiled-review test verifies import/emission fidelity, not full Python behavioral parity. The runtime package still has no built-in bank, IBAN-format or SCL dataset.

#### Bank integration update, 2026-12-11

- At the owner's explicit request after removing the pre-inclusion rights instruction, the bank snapshot is now compiled into `SchwiftyNET\SchwiftyNET.csproj` through SDK default source inclusion under `SchwiftyNET\Data\Banks`. No reference to ignored review files or runtime JSON was added.
- `BankRegistry.Default` lazily provides the immutable 34,142-record, 47-country snapshot. Caller-supplied registries keep their existing behavior. IBAN specifications and SCL participation remain review-only and are not built into the library.
- The initial bank-install command generated bank sources and metadata from the exact manifest and refused existing output. The command was subsequently removed with the development CLI. Snapshot revision, date and manifest hash live in `SchwiftyNET\Data\Banks\manifest.md`, not compiled C# constants. Subsequent updates still require reviewed diffs/removal approval before replacing source data.
- Regular tests compare every bank field and duplicate against the captured snapshot SHA-256 `26d226b234641066b402f72d7bf76dcb366829573566fd54ecb6968eb3bfd66e` and exercise domestic-code/current/legacy-BIC indexes for every bank country. Opt-in source comparison also checks the library's actual `BankRegistry.Default` against all imported records.
- Validation passed on both target frameworks: **543 regular tests per target**, plus the opt-in all-record source comparison. All **268 installed bank C# files** match the twice-verified generation with only the bank-specific class/filename rename; snapshot metadata is kept separately in the README. Local Release packing succeeded and inspection confirmed compiled bank data and `BankRegistry.Default` in both package assemblies, with no JSON or importer tooling packed.
- Local inclusion is not a declaration of verified redistribution rights or public release readiness. Provider evidence remains pending; the upstream MIT notice is included in `THIRD-PARTY-NOTICES.md`. Earlier statements that no bank data is compiled describe the prior implementation, superseded by this update. No public package was published.

#### Country-grouped bank layout, 2026-12-11

- Bank initializers now live in **47 country files**, such as `BankRegistryData.Banks.DE.cs`, plus the shared `BankRegistryData.Banks.cs` factory (**48 C# files**). Country-named helpers such as `BanksDE0000` remain bounded to 128 records.
- The factory emits helpers in original source order, including later manual records for countries already encountered. No records, fields, duplicates or lookup order changed: the existing full bank snapshot hash still matches.
- Two generations produced byte-identical output and reports with zero changes/removals against the prior snapshot. Installation verified that the old generated files were unedited before replacing the layout. Generator tests cover large single-country inputs and separated generated/manual runs for repeated countries.
- **544 regular tests per target** pass with this layout, and local Release packing succeeds. Snapshot metadata remains in the data manifest; no performance benchmarks or public publication were performed.

#### 3.1. Registry input decoding and merging

The country layout was subsequently simplified at the owner's request to
exactly one method per country, named `BanksAD`, `BanksDE`, etc., without
numeric suffixes. Each method returns all that country's records. The shared
factory calls each once and concatenates the appropriate array spans in the
original generated/manual source order. The `rewrite-bank-layout` command
verifies an unchanged compiled snapshot and exact file inventory before
layout-only regeneration; it does not recreate the removed review directory.
The earlier 128-record helper limit no longer applies to bank data.
All 47 files were checked for exactly one unsuffixed `BanksXX` method;
544 tests per target and local Release packing pass with this final layout.


- [ ] Read bank, IBAN and SCL inputs offline, including v2 expansion and generated/manual/override semantics; preserve fields, leading zeros and duplicates.
- [ ] Add and run tests for each input format, merge precedence, v2 expansion, duplicate and leading-zero preservation, malformed data and missing inputs.

#### 3.2. Compiled C# data generation
- [ ] Before selecting the data layout, agree measurable budgets for clean/incremental build time, package and assembly size, cold initialization, memory and lookup latency, including test hardware, configuration and measurement commands. Benchmark representative data and revisit budgets explicitly if needed.
- [x] Emit complete, split C# classes or collections for every registry and snapshot metadata, preserving all required data; normal builds must not require the Python checkout, and runtime must not require JSON, Python or network access.
- [ ] Add and run xUnit tests for every emitted data type and field, valid escaping, representative large inputs, deterministic output and rejection of invalid input.

#### 3.3. Data validation and update reports
- [ ] Validate schemas and generated values, compare counts and content per registry and country, reject unexplained omissions and block every removal pending explicit recorded human approval, and produce a human-reviewable report of added, removed and changed records and fields. Approval cannot override malformed or incomplete input failures.
- [ ] Add and run xUnit tests for valid, missing, changed, malformed and reduced inputs, including unapproved and explicitly approved removals; assert counts, report contents and failure behavior.

These importer-specific criteria were previously satisfied, but are reopened
after the owner's requested removal of the importer and its tests. Compiled
registry data and its built-in snapshot/runtime tests are unchanged.

#### 3.4. Reproducible updates and rights
- [ ] Regenerate twice and verify byte-identical output; document commands, source revision and inputs. Include the upstream MIT notice.
- [ ] Add and run xUnit tests for reproducible generation and metadata consistency; independently review provenance and distribution rights.

**Done when:** every required field of all legally distributable reference data is represented by reproducible compiled C#, with no unexplained discrepancies or runtime JSON dependency.

### 4. Port core models and IBAN/BBAN operations

#### Built-in IBAN specification integration, 2026-12-11

- The pinned **127 country/territory specifications**, including **22 aspirational layouts**, are compiled under `SchwiftyNET\Data\IbanSpecifications`. The library project's default C# inclusion owns these files; normal builds and runtime use do not read JSON, the reference folder or a network service.
- `IbanSpecificationRegistry.Default` lazily provides the immutable snapshot. Existing registry parse/try-parse methods now accept the built-in dataset through this opt-in default instance. Generic `Iban.Parse` and `Bban.Parse` behavior remains unchanged; there is no silent global switch to stricter validation.
- Each country has one country-named C# file and one factory method. Metadata stays in `SchwiftyNET\Data\IbanSpecifications\manifest.md`. The initial IBAN-install command validated the pinned manifest, checked two byte-identical generations and refused an existing output directory. It did not recreate `artifacts\registry-review`; the command was subsequently removed with the development CLI.
- Recursive override precedence, lengths, SEPA/aspirational flags, component ranges, lookup component order and default metadata are preserved. Territory aliases retain source format prefixes; Niger's inconsistent descriptive `iban_spec` is preserved and explicitly warned about. Structural validation uses BBAN format and declared lengths, not descriptive IBAN prefixes.
- Consumers can parse `DE89 3704 0044 0532 0130 00` with the built-in specifications and resolve its bank through `BankRegistry.Default`. Missing/ambiguous mappings remain explicit. National checksum verification and automatic application of construction defaults remain unimplemented; SCL participation is not yet built in.
- This extends the runtime bank integration without claiming full Python parity, cleared redistribution rights or public release readiness.
- Independent C# fixtures cover all **127** source specifications, every metadata field, valid BBAN/IBAN vectors and invalid length, character and checksum cases. They include all **22 aspirational entries**, **16 differing territory prefixes** and Niger's preserved descriptive inconsistency. Source IBAN lengths are 15–33, so no country falls outside the existing generic 15–34 envelope. These tests verify structural validation, not national checksums or Python differential parity.
- The German reference IBAN resolves to **COBADEFF** through the actual built-in specification and bank registries. Immutability, unknown-country and null contracts are covered. **550 tests per target** pass using `dotnet test SchwiftyNET.slnx`; local Release packing succeeds, and both package assemblies contain compiled bank/IBAN snapshots and public default-registry APIs with no runtime JSON or importer tooling. No public package was published.

#### 4.1. Normalization and common value semantics
- [x] Implement and test immutable value semantics, normalization, equality, hashing and common formatting for the currently supported paths.
- [x] Complete the parity inventory and verify normalization and equality against it, including Python/.NET Unicode differences.
- [x] Add and run tests for every supported normalization, formatting and equality case against the completed inventory.

Common-value parity inventory (the existing idiomatic .NET contract is retained):

| Reference surface | .NET equivalent or explicit adaptation | Verification |
| --- | --- | --- |
| `common.clean` / `Base.__new__` | Shared normalization used by IBAN, BBAN, BIC, country codes and ISO check-digit helpers. Invariant uppercase, followed by each domain type's validation. | All 25 Unicode `White_Space` characters at leading, internal and trailing positions, supported upstream clean vectors, and empty normalized values. |
| Python Unicode whitespace | Python also removes U+001C-U+001F; .NET retains and rejects these controls in domain codes. | Each of the four controls, other retained controls, zero-width characters and BOM. |
| Python full uppercase | No multi-character expansion or Turkish-specific I folding. Long s U+017F maps to ASCII `S`; no compatibility or accent folding is applied. | Sharp s, all seven Latin presentation ligatures, dotless/dotted I, long s, fullwidth letters/digits, non-ASCII digits, combining marks, supplementary letters and isolated surrogate boundaries. |
| `Base.__eq__` | Typed equality, not Python's equality with stringified arbitrary objects. IBAN/BIC use normalized values; BBAN includes its normalized country; country codes are immutable value records. | Typed and boxed equal values, strings, other domain types, leading zeros, different BBAN countries and null operators. |
| `Base.__hash__` | IBAN/BIC use ordinal normalized-string hashes; BBAN also includes its country. Numeric hashes are not compared with Python or persisted across processes. | Equal hashes and hash-set/dictionary behavior, including country distinctions and explicit `XXX` values. |
| `Base.__lt__` / `total_ordering` | Typed `CompareTo`, ordinal order, BBAN country before body, values after null. No dynamic string comparisons or new relational operators. | Source BIC/IBAN ordering vectors, numeric/letter and leading-zero BBAN ordering, equal values and null, under en-US and tr-TR cultures. |
| `compact`, `str`, `length` | `Value`, `ToString()` and `Length`. | Existing representation tests and normalized parsing/formatting round trips. |
| `IBAN.formatted` / `BIC.formatted` | Four-character IBAN groups and separate BIC components. Four-character BBAN grouping is a .NET extension. | Both BIC lengths and explicit `XXX`, all final-group lengths, German and Italian accounts, and whitespace round trips. |
| `repr`, inherited string slicing, private `_get_slice` | No new string-subclass or repr API. `ToString()` returns the compact value; existing typed component properties/accessors remain. | Existing representation/component tests; no public counterpart to the private slicing helper is introduced. |
| Deep-copy / pickle, including invalid values | No new copy or serialization APIs for immutable .NET values. Consumer-owned serialization remains excluded by section 4.11; `allow_invalid` is explicitly excluded by the validated-object contract in section 4.2. | No claim of Python invalid-value/deep-copy parity. |

Copied `schwifty/common.py` and `tests/test_common.py` were verified read-only
against pinned revision `20ea643e4c1c9f0adec4d5529977a47df13f3af1`, with blob
hashes `4974f0279b70f5726c941b33fcf3573f53b361dd` and
`4f4aef9312de57291057d42892921eb3c9990584`. Whitespace and casing decisions
were cross-checked with the supplemental
[CPython 3.13.0 whitespace table](https://github.com/python/cpython/blob/v3.13.0/Objects/unicodetype_db.h)
and ICU 74.2
[UnicodeData](https://github.com/unicode-org/icu/blob/release-74-2/icu4c/source/data/unidata/UnicodeData.txt)
and [SpecialCasing](https://github.com/unicode-org/icu/blob/release-74-2/icu4c/source/data/unidata/SpecialCasing.txt).
These supplemental versions do not establish the reference's Python environment.
No usable Python interpreter was available, so reference tests were reviewed,
not executed; the broader executable differential-fixture requirement remains
open. No runtime behavior was changed. Full `dotnet test SchwiftyNET.slnx`
passed **801 tests on each target framework**.

#### 4.2. IBAN parsing and errors
- [x] Parse IBANs through a caller-supplied specification registry, with throwing and non-throwing paths for valid, invalid and unknown-country inputs.
- [x] Implement IBAN construction, parsing, explicit errors and non-throwing alternatives, including supported validation options.
- [x] Add and run xUnit tests for successful parsing and each invalid, unsupported, null and non-throwing result case.

The complete 80-valid/24-experimental/12-invalid corpus in the pinned
`tests/test_iban.py` has permanent regression coverage through generic and
country-aware parsing in `SchwiftyNET.Tests\IbanParsingTests.cs`. Tests cover
throwing and non-throwing calls, nulls, unknown countries, specification
mismatches, formatting round trips and the generic-versus-country-specific
boundary. The pinned source's two GB examples with a valid generic ISO checksum
but invalid national length/character layout are accepted by generic parsing
and rejected by specification-aware parsing. `allow_invalid` is explicitly
excluded to preserve the validated `Iban` invariant. Upstream parsing errors
are adapted to `IbanFormatException`; standard .NET argument exceptions remain
for invalid dependencies. The separate national-checksum validation API is
the approved adaptation of upstream `validate_bban`; it is not implicitly run
by ordinary parsing.

#### 4.3. Country specifications and IBAN/BBAN structure
- [x] Support explicit, caller-supplied country specifications for exact length and BBAN format validation, with focused fixed/variable format and malformed-input tests.
- [x] Select caller-supplied specifications by country when parsing IBANs and BBANs, testing each synthetic layout, aspirational entries and unknown countries.
- [x] Implement country specification access and complete country-specific IBAN and BBAN length and format validation, including aspirational formats.
- [x] Add and run xUnit tests for every country specification and supported format, invalid lengths and characters, unknown countries and aspirational behavior.

#### 4.4. ISO 7064 IBAN check digits
- [x] Implement streaming mod-97-10 validation and calculation, rejecting noncanonical `00`, `01` and `99` aliases.
- [x] Add and run xUnit tests for known valid and invalid vectors, calculated digits, long inputs, boundary remainders and each invalid alias.

#### 4.5. BBAN parsing and component access
- [x] Expose typed component extraction using a supplied specification, including missing-component and mismatched-country tests.
- [x] Add generic and caller-supplied-specification BBAN parsing and non-throwing alternatives, with tests for normalization, invalid and null inputs, length, format and mismatched countries.
- [x] Implement BBAN creation, validation and typed component extraction using the country-specific positions and defaults.
- [x] Add and run xUnit tests for each component and country layout, missing positions, malformed values, leading zeros and unsupported countries.

#### 4.6. IBAN component access and formatting
- [x] Expose IBAN country, checksum, BBAN and components using caller-supplied specifications, plus canonical and formatted representations.
- [x] Add and run xUnit tests for each exposed property and format across representative and exceptional layouts, including absent components.

#### 4.7. Construct IBANs from BBANs
- [x] Implement construction from a country and BBAN with correct normalization, ISO check-digit generation and validation options.
- [x] Add and run xUnit tests for valid inputs, generated digits, invalid country and BBAN combinations, and each validation option.

Verification covers every component, property, length and exact four-character
formatted value for all 127 built-in layouts, including absent positions and
leading zeros. Both IBAN and BBAN component paths and formatting round trips
are compared with independent fixtures. Existing component-construction tests
cover defaults, combined bank/branch input, malformed values and unsupported
layouts. Both BBAN-to-IBAN overloads reproduce the four pinned upstream
normalization vectors; additional tests cover generic total lengths
14/15/34/35, invalid/mismatched countries and exact null dependency errors.
The approved parsing contract and corpus verification are recorded in section
4.2; Python runtime-based differential execution remains open under section 1.

#### 4.8. Construct BBANs and IBANs from components
- [x] Construct BBANs and IBANs from caller-supplied, nonoverlapping component positions with zero-padding and combined bank/branch splitting; test each component, unsupported layouts and invalid values. These original two-argument overloads do not apply national checksums or defaults.
- [x] Implement country-specific component construction, defaults, branch handling, padding and applicable national check digits.
- [x] Add and run xUnit tests for each component, supported layout, padding boundary, invalid length, defaults and unsupported construction path.

Checksum-aware construction is an explicit three-argument overload accepting
the bank registry. It copies caller components, normalizes and pads values,
splits combined bank/branch input only when the branch is omitted or empty,
then applies omitted/empty defaults (MU: MUR; SC: SCR in this snapshot).
Calculated national digits replace supplied checksum digits. Only checksum
ranges may overlap body components, including Poland's final bank-code digit;
overlapping body components remain unsupported.

The highest-ranked bank's method is selected using the existing ordered
lookup-component key. Embedded digits are repaired through
`NationalChecksum.TrySolve`: CZ/SK trailing branch and account digits, IS holder
index 8, and German method-specific positions, selected/fallback variants and
bank-dependent ESER rules. Construction checks the final structure and national
status. Unsolvable bodies throw `BbanFormatException`, unavailable methods throw
`NotSupportedException`, and unknown German banks throw `KeyNotFoundException`.
No retry or replacement bank is chosen. Countries with no registered method
and no national checksum field remain `NotApplicable`, not verified; territory
aliases do not inherit algorithms.

This intentionally preserves the existing two-argument APIs. Unlike upstream
ordinary `from_components`, the opt-in .NET overload performs bank-specific
selection and embedded repair. The low-level `TrySolve` accepts complete padded
bodies and returns an immutable copy, or false/null for unsolvable embedded
digits; unsupported methods and malformed inputs throw. Its base separate-digit
methods leave components unchanged and still require `Calculate`. CZ/SK and IS
reject incomplete/malformed bodies instead of accepting Python's short slices.

Tests exercise all 127 layouts with explicit supported/unavailable/missing-position
outcomes, every positioned component's maximum-length rejection, both country
defaults and explicit overrides, all 23 default methods' independent zero-body
outputs, nonzero construction examples, checksum overlap, combined-code boundaries,
caller immutability, ranked/composite selection and mathematical impossibility.
German tests exercise all 104 registrations with 344 input/method cases, including
54 exact repair vectors and eight explicit unsolvable vectors; both constructors
are checked for each case. Source `bban.py`, CZ/IS algorithms and construction tests
match the pinned Git blobs after CRLF-to-LF normalization; German source and
upstream repair tests were also verified. **609 tests per target** pass with
`dotnet test SchwiftyNET.slnx`. Local Release packing succeeds; both assemblies,
public XML documentation, current README/notices and MIT package metadata were
inspected. Separate samples restored only from the local package exercise
construction, repair, overlapping checksums, defaults and explicit unsolvable/
not-applicable outcomes offline on both target frameworks. Temporary samples
were removed; no package was published. Constrained checksum-aware random generation
and the Python-only method-91 monkeypatch exhaustion test remain outside this
increment; no claim of full generation parity is made.

#### 4.9. Random generation
- [x] Generate structurally valid BBANs and IBANs using an injected random source and caller-supplied fixed or variable numeric, alphabetic and alphanumeric formats; test reproducibility, format variants, invalid lengths and unsupported spaces.
- [x] Implement random BBAN and IBAN generation with injectable randomness, caller constraints, reference-compatible bank selection and explicit failure behavior.
- [x] Add and run deterministic xUnit tests for every generation option, constraints, no-bank and unsupported cases, invalid inputs and exhaustion behavior.

Explicit-registry overloads require an output `NationalChecksumStatus`, avoiding
unchecked success when a bank or method is unavailable. Existing two-argument
structural generators remain unchanged. Optional component constraints,
`useRegistry` (true by default) and a positive `maxAttempts` (200 by default)
are supported. Additional overloads choose a country from the bank-registry
inventory and fail explicitly on empty inventories or missing specifications.

Active bank records are sampled in source order, without retired records.
Fully constrained lookup components are resolved even when random bank
selection is disabled. Ordered composite keys and bank-method ranking are
shared with validation. Bank metadata takes precedence over country defaults;
explicit constraints take precedence over both. Empty constraints are omitted.
Combined bank/branch codes are split and explicit branches win. Oversized or
malformed constraints are rejected instead of upstream's general truncation.

If any algorithm-consumed component is pinned, embedded repair is skipped:
invalid pinned bodies exhaust rather than silently changing caller values.
Otherwise existing country/German repair is used. Separate digits are calculated
where a country default exists, even if the bank's own method is unavailable;
that result remains explicitly unverified. Only structural/checksum rejections
are retried; exhaustion throws `BbanGenerationException` with the attempt count
and last rejection. No-position layouts allow unconstrained structural generation
when no national method is registered; known algorithms without positions and
nonempty positionless constraints are unsupported. Literal spaces remain
unsupported; existing variable-format generation is reused.

Deterministic tests exercise all 127 layouts, every active record in the built-in
47-country bank inventory, every country-selection path, all 104 German methods
with pinned and unpinned source vectors, ranked/composite/retired/no-bank cases,
defaults, constraint preservation, invalid inputs and unsupported layouts.
Scripted randomness verifies exact candidate counts for retry and exhaustion,
Norway's impossible separate digit and German multi-position repair.
The random source is idiomatic .NET: equal seeds reproduce results with the same
runtime/registry, not Python's RNG streams. Generated examples do not establish
account existence. Broader exhaustive upstream/internal-helper parity criteria
remain separately tracked.

Verification: **620 tests per target framework** pass with
`dotnet test SchwiftyNET.slnx`. Local Release packing succeeds; both assemblies,
exact generation-overload XML signatures, the exhaustion property and current
README/notices were inspected. Separate isolated samples restored only from
the local package validate generation, country selection, constraint preservation,
unavailable status and exhaustion on both frameworks. No package was published.

#### 4.10. Bank, BIC and SEPA access from IBAN/BBAN
- [x] Support bank and BIC lookup using caller-supplied specifications and bank records, including composite keys and missing-BIC/unknown cases.
- [x] Support SEPA scheme lookup using caller-supplied specifications and registries, with tests for every scheme, composite keys, missing BICs, unknown and empty participation, null arguments and immutable results.
- [x] Resolve bank, BIC and SEPA information using country-specific lookup components, preserving unknown and unsupported states.
- [x] Add and run xUnit tests for each access path, composite keys, missing and ambiguous records, missing BICs and unknown SEPA information.

Verification covers IBAN and BBAN component, bank, BIC-candidate and SEPA access
for all 127 layouts using independent source-position fixtures, including
Slovenia's composite key and absent lookup positions. Every nonempty domestic
key in the 47-country built-in bank snapshot is structurally representable and
tested through both account types; SEPA expectations come from independent SCL
fixtures, with direct entries preferred over primary-office fallback.
Existing caller-supplied tests cover missing/ambiguous/retired records, missing
BICs, known-empty branch overrides and unknown participation.

All 45 enabled IBAN-to-BIC vectors in the pinned upstream `tests/test_iban.py`
pass, including foreign-based Swiss participants. The upstream commented-out
DK, IL and UA examples remain excluded as reference vectors; their available
built-in bank keys are exercised in the exhaustive corpus. Copied `bban.py`,
`bic.py`, `domain.py` and `test_iban.py` were verified read-only against Git blobs
at `20ea643e4c1c9f0adec4d5529977a47df13f3af1`. No runtime API or data changes were
needed. Full `dotnet test SchwiftyNET.slnx` passed 667 tests on each target
framework. These structural lookup tests do not establish national checksum
validity, account ownership or reachability; broader differential parity and
data-rights gates remain open.

#### 4.11. .NET integration equivalents
- [x] Add discoverable .NET string type converters for IBAN and BIC values, with round-trip, invalid and unsupported-input tests; document their generic validation limits.
- [x] Record the owner's decision that serialization adapters, DataAnnotations and framework model-validation integrations belong to consumer applications, not the library.
- [x] Close those integration implementation and test requirements as an explicit scope exclusion; retain existing library type converters and their tests.

Owner-approved scope decision: section 4.11 is closed without adding
serialization formats, JSON converters, DataAnnotations attributes or framework
model adapters. Consumer applications own these integrations and their tests,
using the library's parsing and validation APIs as needed. This is a documented
exclusion, not a claim that the excluded integrations were implemented or tested.

**Done when:** every in-scope core-model item in the parity matrix is implemented and its reference behavior or approved .NET adaptation is covered by tests; owner-approved scope exclusions are explicitly documented.

### 5. Port national checksum algorithms

#### 5.1. Checksum primitives
- [x] Port each shared checksum primitive and its calculation and validation behavior from the pinned reference.
- [x] Add and run xUnit tests for each primitive's valid, invalid and boundary vectors, including exceptional inputs.

#### 5.2. Country-specific algorithms
- [x] Create a separately tracked substep in the parity matrix for each implemented country algorithm and variant; port its calculation and validation paths and any shared aliases.
- [x] For each country algorithm and variant, add and run xUnit tests for every upstream valid, invalid, edge and generation vector and reference-specific error behavior.

Country calculation/validation inventory (each country has independent
reference-vector and actual-layout valid/invalid tests):

- [x] BA: ISO 7064 MOD 97-10.
- [x] BE: remainder modulo 97, with zero represented by 97.
- [x] CZ: separate branch/account weighted checks modulo 11; no separate digit.
- [x] EE: repeating 7/3/1 weights from the right.
- [x] ES: two weighted digits with 10/11 reconciliation.
- [x] FI: Luhn after numerical expansion.
- [x] FR: French alphanumeric mapping and weighted MOD 97.
- [x] IS: embedded account-holder digit with an unsolvable value of 10.
- [x] IT: odd/even character transformation modulo 26.
- [x] MC: French algorithm alias.
- [x] ME: ISO 7064 MOD 97-10 alias.
- [x] MK: ISO 7064 MOD 97-10 alias.
- [x] MR: MOD 97 variant using 97 minus the remainder.
- [x] NO: weighted MOD 11, explicitly rejecting an impossible digit of 10.
- [x] PL: bank/branch weighted check, including an overlapping checksum position.
- [x] PT: ISO 7064 MOD 97-10 alias.
- [x] RS: ISO 7064 MOD 97-10 alias.
- [x] SI: ISO 7064 MOD 97-10 alias.
- [x] SK: Czech algorithm alias.
- [x] SM: Italian algorithm alias.
- [x] TL: ISO 7064 MOD 97-10 alias.
- [x] TN: MOD 97 variant alias.
- [x] XK: ISO 7064 MOD 97-10 alias.

The registered-default inventory is verified against every applicable
calculation, validation, edge and solve vector in the pinned
`tests/test_checksum_algorithms.py` and default-country cases in
`tests/test_checksum.py`, including the exact invalid Belgian digits, Norwegian
calculation/validation exception and Icelandic unsolvable holder. The 24
applicable valid/experimental examples in `tests/test_iban.py` cover all 23
default countries and preserve their complete bodies through validation,
repair, opt-in component construction and fully constrained, single-attempt
BBAN/IBAN generation without mutating caller components. Czech solve and
idempotence vectors also cover the Slovak alias.

The Dutch eleven-test is deliberately not registered by the pinned reference;
there is no `NL:default`. It and Python-only subclass/monkeypatch mechanics
are excluded from this registered-algorithm criterion, not claimed as ported
public APIs. German named methods remain separately verified under section
5.3; generation's .NET adaptations are documented under section 4.9. The full
solution passes 797 tests per framework on .NET 10 and 11.

#### 5.3. German bank-specific methods
- [x] Create a separately tracked substep in the parity matrix for each implemented German method and variant; port its calculation, validation, selection and fallback behavior where provided.
- [x] For each German method and variant, add and run xUnit tests for its upstream vectors, selection branches, fallback paths, boundaries and calculation/validation failures.

Registered German method inventory. Each checked item has its calculation,
validation and upstream selected/fallback variants implemented, with direct
validation fixtures. Shared helpers remain private and do not expose Python's
subclassing mechanics as a .NET public API.

- [x] DE:00
- [x] DE:01
- [x] DE:02
- [x] DE:03
- [x] DE:04
- [x] DE:05
- [x] DE:06
- [x] DE:07
- [x] DE:08
- [x] DE:09
- [x] DE:10
- [x] DE:11
- [x] DE:13
- [x] DE:14
- [x] DE:15
- [x] DE:16
- [x] DE:17
- [x] DE:18
- [x] DE:19
- [x] DE:20
- [x] DE:21
- [x] DE:22
- [x] DE:23
- [x] DE:24
- [x] DE:25
- [x] DE:26
- [x] DE:27
- [x] DE:28
- [x] DE:29
- [x] DE:30
- [x] DE:31
- [x] DE:32
- [x] DE:33
- [x] DE:34
- [x] DE:38
- [x] DE:40
- [x] DE:41
- [x] DE:42
- [x] DE:43
- [x] DE:44
- [x] DE:46
- [x] DE:47
- [x] DE:48
- [x] DE:49
- [x] DE:50
- [x] DE:51
- [x] DE:53
- [x] DE:56
- [x] DE:57
- [x] DE:58
- [x] DE:59
- [x] DE:60
- [x] DE:61
- [x] DE:63
- [x] DE:64
- [x] DE:65
- [x] DE:66
- [x] DE:67
- [x] DE:68
- [x] DE:71
- [x] DE:74
- [x] DE:75
- [x] DE:76
- [x] DE:78
- [x] DE:81
- [x] DE:88
- [x] DE:91
- [x] DE:92
- [x] DE:93
- [x] DE:94
- [x] DE:95
- [x] DE:96
- [x] DE:98
- [x] DE:99
- [x] DE:A2
- [x] DE:A3
- [x] DE:A4
- [x] DE:A5
- [x] DE:A6
- [x] DE:A7
- [x] DE:A8
- [x] DE:B1
- [x] DE:B2
- [x] DE:B3
- [x] DE:B5
- [x] DE:B6
- [x] DE:B7
- [x] DE:B8
- [x] DE:C0
- [x] DE:C1
- [x] DE:C2
- [x] DE:C3
- [x] DE:C5
- [x] DE:C7
- [x] DE:C8
- [x] DE:C9
- [x] DE:D0
- [x] DE:D2
- [x] DE:D6
- [x] DE:D7
- [x] DE:D8
- [x] DE:E0
- [x] DE:E3
- [x] DE:E4

#### 5.4. Algorithm selection and unavailable checksums
- [x] Select methods by country, bank code and checksum metadata; preserve the behavior for missing or unimplemented methods and provide an explicit .NET equivalent of national-checksum-not-verified warnings.
- [x] Add and run xUnit tests for every selection rule, default and missing bank, unavailable method, optional validation setting and warning-equivalent outcome.

#### Explicit national-checksum integration, 2026-12-11

- `SchwiftyNET.Tools.NationalChecksum` exposes registered methods, component
  calculation and validation. The four shared primitives are exposed through
  `NationalChecksumPrimitives`. Runtime implementations are pure C# and do not
  use JSON, Python, network services or external files.
- `Iban.ValidateNationalChecksum` and `Bban.ValidateNationalChecksum` are
  explicit opt-in operations. Ordinary parsing, component construction and
  random generation retain their existing behavior. The highest-ranked bank
  record supplies its method; countries with a common method use `default`
  if no bank is found. Composite lookup keys use the existing bank lookup path.
- `NationalChecksumStatus` distinguishes valid, invalid, unknown bank,
  unsupported algorithm and not-applicable outcomes. No unavailable outcome
  is represented as verified. This is the .NET adaptation of Python's
  national-checksum-not-verified warning. Direct calculation/checking throws
  for unsupported methods; impossible calculated digits remain explicit
  errors or invalid validation results.
- Fourteen non-German/shared source files and the non-German upstream test
  module match the pinned Git blobs after CRLF-to-LF normalization. German
  source and its upstream test module were separately verified in the same way.
  Independent tests cover every registered country, both valid and invalid
  actual built-in layouts, French and Italian character transformations,
  embedded checksums, zero-remainder boundaries, impossible digits and
  bank-method selection. German fixtures retain all 466 upstream success and
  236 failure vectors, with direct cases for methods absent from those sets.
- All 103 built-in country/territory layouts without a registered algorithm
  are tested for explicit unsupported/not-applicable outcomes. Territory
  aliases do not silently inherit another country's checksum algorithm from
  their descriptive IBAN format prefix.
- **584 tests per target** pass with `dotnet test SchwiftyNET.slnx`, including
  reachable German selector and calculation goldens and method 98's second
  fallback variant. Local Release packing succeeds; both assemblies and current
  README/notices were inspected. A separate sample restored solely from the
  local package verifies the 104-method inventory, calculation, invalid and
  unavailable outcomes, shared primitives and the real German account offline
  on both target frameworks. No public package was published.
- Embedded-digit repair, checksum-aware construction/random generation and
  Python-specific composite subclass mechanics are outside this increment.
  The standalone private `digit_sum(199)` assertion is also excluded; no public
  wrapper or reflection-only test was added for it. Full upstream generation
  and internal-helper parity criteria remain open.

**Done when:** the algorithm-by-algorithm matrix is complete and all implemented reference algorithms and their selection rules have passing parity tests; unsupported reference cases remain visible rather than silently accepted as verified.

### 6. Port BIC, bank, registry and SEPA features

#### 6.0. Hardcoded ISO country data
- [x] Look up built-in and caller-supplied country metadata by two-letter, three-letter and numeric codes, testing duplicates, invalid codes and immutable built-in results.
- [x] Retain static country lookup APIs with an optional nullable `CountryRegistry` (null uses the built-in snapshot), and support indexed caller-supplied registries for repeated alpha-2, alpha-3 and numeric lookups.
- [x] Embed an independently sourced ISO alpha-2 snapshot, compare all codes with the pinned pycountry baseline and test all two-letter combinations, including reserved and obsolete codes.
- [x] Expose the 249 independently sourced built-in country records through a read-only list and named properties; test every property, code triple, lookup and available name against the recorded snapshots.
- [ ] Record an immutable/reproducible Wikidata source response or revision and maintenance procedure for the country metadata; the current CC0 source query is live, while its 2026-12-10 output is pinned by hashes.
- [x] Add and run xUnit tests for every baseline country and exposed metadata field, valid BIC countries without IBAN specifications, `XK`, invalid and obsolete codes, and differences between the ISO and IBAN-country sets.

#### 6.1. BIC parsing and validation
- [x] Add basic BIC structure parsing and a non-throwing alternative, with tests for lengths, character classes, normalization and null inputs.
- [x] Add optional SWIFT party-prefix structure validation, with tests for digits in each prefix position, valid prefixes and parsing failures.
- [x] Add opt-in BIC country validation using the built-in alpha-2 snapshot, testing every two-letter code, both BIC lengths, `XK` and strict prefix handling.
- [x] Expose explicit BIC validation for country assignment and the optional strict prefix, testing every two-letter country code, both lengths and digit positions without changing basic parsing.
- [x] Implement parsing, ISO 9362 structure and opt-in country validation, optional strict SWIFT prefix checking and non-throwing alternatives.
- [x] Add and run xUnit tests for valid and invalid lengths, characters, countries, strict-mode differences and error/result paths.

#### 6.2. BIC properties and value semantics
- [x] Expose normalized and canonical BIC strings, components, formatted text and value semantics, with tests for eight-character, primary-office and branch forms.
- [x] Classify BIC type from the second location character, testing every ASCII alphanumeric possibility.
- [x] Implement BIC normalization, equality, canonical and formatted forms, and component access.
- [x] Add and run xUnit tests for every component and representation, `XXX` canonicalization, casing, equality and invalid inputs.

#### 6.3. Bank-code-to-BIC candidates
- [x] Rank and deduplicate canonical BIC strings from caller-supplied bank records, with tests for ranking, duplicates, unknown codes and absent BICs.
- [x] Create BIC objects and ordered candidates from caller-supplied bank records, testing ranking, duplicates, cross-country BICs, invalid arguments and unknown or missing mappings.
- [x] Implement creation and ordered, deduplicated BIC candidates from bank codes, matching status, primary-office and tie-break ranking and missing-BIC handling.
- [x] Add and run xUnit tests for each ranking criterion, ties, duplicates, unknown codes, records without BICs and multiple candidates.

#### 6.4. Bank records and metadata
- [x] Model caller-supplied bank fields and statuses as immutable records, preserving leading zeros, optional metadata and successor information; test all status values and optional fields.
- [x] Implement immutable bank records including statuses, checksum methods, primary flag and legacy/successor metadata, retaining reference behavior for merged and retired records.
- [x] Add and run xUnit tests for every field, status, merged/retired behavior, absent optional data and immutability.

#### 6.5. Bank and country registry queries
- [x] Index caller-supplied bank records by country, bank code and country-scoped current or legacy BIC, with immutable results and focused tests.
- [x] Index caller-supplied country specifications, including aspirational entries, with tests for lookup, unknown and malformed countries, duplicates, empty inputs and immutable results.
- [x] Add ranked BIC-to-bank lookup over caller-supplied records, with tests for current and legacy BICs, duplicates, statuses, country scoping, branch fallback and ordinal tie-breaking.
- [x] Expose BIC existence and deduplicated bank-code, name and short-name metadata over caller-supplied records, testing direct and legacy lookups, branch fallback, unknown records and immutable results.
- [x] Expose built-in country metadata from IBAN, BBAN and BIC values, testing every country and unlisted results.
- [x] Expose SEPA-zone and aspirational country-layout status on IBANs and BBANs using a validated caller-supplied specification, testing both values and invalid specifications.
- [x] Implement every public bank and country-specification query, including all-country enumeration, country and bank-code lookup, and reverse BIC/legacy-BIC lookups.
- [x] Add and run xUnit tests for every query, unknown and empty results, canonical BICs, duplicates, cross-country cases and immutable results.

`BuiltInBankRegistryTests` verifies the 34,142-record compiled snapshot hash,
all 47 enumerated countries, every country and nonempty bank-code index, and
every current/legacy reverse-BIC index in those countries.
`RegistryLookupTests` and `RegistryModelsTests` cover immutable records,
every status, successor/legacy fields, direct and legacy lookups, BIC-country
scoping, duplicate preservation, unknown/empty results, candidate ordering,
and composite account keys. `BuiltInSepaRegistryTests` exercises account-level
lookups against all built-in layouts and bank keys. No country/bank query
implementation gap was found; this work closes verification gaps.

#### 6.6. SEPA scheme queries
- [x] Index caller-supplied SEPA entries, preserving unknown-versus-empty scheme results, canonical BIC lookup and immutable sets.
- [x] Resolve caller-supplied SEPA entries from BIC, IBAN and BBAN objects, falling back to the primary office only for unlisted branches; test each scheme, direct and fallback results, known empty and unknown cases.
- [x] Expose country-level SEPA-zone status on IBANs using a validated caller-supplied specification, separately from bank scheme participation, testing both values and invalid specifications.
- [x] Implement SCL scheme queries and country/SEPA information, preserving unknown-versus-empty scheme semantics.
- [x] Add and run xUnit tests for every scheme, known and unknown BICs, empty participation, canonical forms and immutable results.

#### Built-in SCL integration, 2026-12-11

- `SepaRegistry.Default` lazily exposes 4,724 BICs across 49 countries and
  13,166 memberships, compiled under `SchwiftyNET\Data\Sepa`. There is one
  country-named C# file and method per BIC country plus the shared factory.
  `Entries` exposes an immutable snapshot; caller-supplied constructors retain
  their existing behavior.
- The reconstructed complete input inventory matches the previously verified
  manifest SHA-256 `0787e3472e6263afb3c71b587be921d0a0fe605e065edefa51c5d4387a946c21`.
  The SCL input SHA-256 is
  `850bec8f68c450a1ce15a1840037563b06f1214f84ec3f5113cdf8459b5e2a44`.
  Two generations produced 50 byte-identical C# files. Independent JSON
  decoding produced readable C# test fixtures for every BIC and membership;
  normal tests require neither JSON nor the reference folder.
- Tests cover every direct BIC and country, canonical primary offices, all
  primary-office fallback paths and directly listed branch overrides.
  Scheme totals are SCT 4,704, COR 3,616, B2B 2,988 and SCC 1,858.
  The pinned source has no known-empty entries; synthetic tests preserve
  known-empty versus unknown behavior. Country-level SEPA-zone status remains
  separate from participation. The German reference IBAN and BBAN resolve all
  four schemes through the three actual default registries.
- **555 tests per target** pass with `dotnet test SchwiftyNET.slnx`.
  Local Release packing succeeds; both package assemblies and current notices
  were inspected. A separate sample restored only from the local package and
  verified the complete SCL counts, German IBAN/BBAN schemes and BIC fallback
  offline on both target frameworks.
  Snapshot metadata and the original source link are in
  `SchwiftyNET\Data\Sepa\manifest.md`; interpretation and future-update
  prerequisites are in the registry-update skill. The verified temporary
  generation procedure depended on the subsequently removed importer.
  No root tools directory, generator project or review directory was added.
  Full Python differential parity and provider redistribution evidence remain
  open; no public package was published.

#### 6.7. End-to-end IBAN-to-BIC lookup
- [x] Expose ranked BIC candidates from IBAN and BBAN objects using caller-supplied specifications and bank records, testing missing mappings, ambiguous banks and composite lookup keys.
- [x] Exercise the documented German IBAN with an explicitly supplied example mapping, including missing and retired records; this is not verification against the pinned registry snapshot.
- [x] Integrate the lookup paths without implying account ownership or payment reachability.
- [x] Add and run xUnit tests for `DE89 3704 0044 0532 0130 00` resolving to `COBADEFF` at the pinned snapshot, plus missing, ambiguous, retired and composite-key cases.

**Done when:** every BIC, bank, registry and SEPA feature in the matrix passes reference parity tests and preserves explicit unknown states.

### 8. Create READMEs, future-agent instructions and maintenance skills

#### 8.1. GitHub README
- [ ] Create the root `README.md` for GitHub with repository overview, development and update instructions, feature coverage, snapshot and limitations, links to the package README and authoritative license/notice files, and license information for the C# port, upstream code and applicable data sources. Include the complete upstream MIT copyright and permission notice and required attributions.
- [ ] Verify the documented commands, links, license statements and attributions against the implemented library, pinned upstream reference and provenance/rights matrix; do not claim unresolved rights are cleared.

#### 8.2. NuGet README
- [ ] Create `SchwiftyNET\README.md` for NuGet with installation and major usage examples, errors and warnings, framework/snapshot information, privacy and stale-data caveats, license information and complete upstream MIT notice, source-provider attributions and links to the C# library's actual public source repository and upstream Python repository. Obtain the C# repository URL from the owner or verified metadata; do not invent one.
- [ ] Set `PackageReadmeFile` and package the file and required license/third-party notices. Before publication, inspect the `.nupkg`, verify absolute external links and locally render or preview the NuGet README; ensure its claims and license information agree with the GitHub README and actual implementation. If the owner later publishes, check the actual NuGet.org package page as a separate post-publication task.

#### 8.3. Maintainer instructions
- [x] Complete `.github\copilot-instructions.md` with scoped build/test commands, parity, licensing and generated-code rules, reference acquisition and instructions to consult the three relevant skills. Include the missing-checkout clone and safe existing-checkout fetch/pin procedure described above.
- [x] Verify the paths, commands and skill discovery instructions against the actual repository and supported agent tooling; exercise missing and modified reference-checkout cases without overwriting existing files.

#### 8.4. README and license update skill
- [x] Create `.github\skills\schwiftynet-readme-license-update\SKILL.md` with discoverable frontmatter and a procedure to compare the pinned Python README, license and attributions, then update both C# READMEs and applicable license, notices and package metadata without making unverified license claims.
- [x] Exercise the skill on a reversible fixture with upstream documentation/license changes; verify both READMEs, repository and upstream links, notices and unresolved-rights reporting remain consistent and accurate.

#### 8.5. Registry mapping update skill
- [ ] Create `.github\skills\schwiftynet-registry-update\SKILL.md` with discoverable frontmatter and the pinned-JSON-to-generated-C# update, diff, provenance/rights, validation, parity and snapshot procedure, including missing-input, no-silent-removal and no-publish safeguards.
- [ ] Exercise the skill on a reversible registry fixture; add and run xUnit tests for changed, added, removed and invalid records, and verify deterministic regeneration and reviewed diffs without hand-editing generated C#.

#### 8.6. Upstream version update skill
- [ ] Create `.github\skills\schwiftynet-upstream-version-update\SKILL.md` with discoverable frontmatter and an executable process to pin a requested upstream version, compare behavior, APIs, tests and data, port changes, update the parity inventory and invoke or follow both other skills using the same snapshot.
- [ ] Exercise the end-to-end skill on a reversible representative version-change fixture; verify both dependent procedures run, review the feature and registry diffs, and add and run xUnit/differential tests for changed behavior and failure cases. Report missing inputs, deviations and release blockers without publishing.

**Progress:** Both READMEs and the packaged third-party notices reproduce the
complete pinned upstream MIT notice, verified against the acquired reference;
the port's own license is unchanged. Known SWIFT, Wikidata/CC0 and Bundesbank
sources and unresolved provider-specific rights are stated consistently.
Both framework assemblies, exact package README/notices and MIT/repository
metadata were inspected in a local Release package. The NuGet Markdown was
rendered and previewed locally using a disposable development-only fixture,
without changing repository dependencies.

Relative README links resolve locally. Public source/upstream, license,
Bundesbank, Wikidata, .NET support and publishing links were checked; NuGet's
upload page requires GET rather than HEAD. The SWIFT page returns HTTP 403 to
the command-line check and still needs manual verification. Public workplan
and notice-file URLs returned HTTP 404; the NuGet README now refers to packaged
notices and the verified repository root, explicitly requiring current source
documentation before publication.

All three skills have matching discoverable frontmatter and valid repository
paths. An isolated missing-checkout clone selected and verified the full pinned
commit. Untracked and tracked modifications, an unexpected origin and the
existing parent-repository copy were rejected without fetching, switching or
overwriting those fixtures. The authorized copied-reference hash-comparison
workflow is documented separately from checkout acquisition. A synthetic
upstream documentation/license change first failed notice comparison, then
both fixture READMEs and notices were updated together, retaining the full
notice and unresolved-rights warning.

Provider-specific required-attribution completeness and redistribution rights
remain unverified, so the full README/license acceptance criteria are not
closed. There is still no approved executable, deterministic registry update
procedure; registry regeneration and the complete representative version-change
rehearsal remain blocked. Skill text and preflight checks do not satisfy those
end-to-end criteria. No importer or generator project was restored, and nothing
was published.

**Done when:** both READMEs and the package contain accurate, consistent license information and required notices; the NuGet README links to the verified C# source repository; all three skills are discoverable and their documented procedures have been exercised.

### 9. Final public-package verification and handover

- [ ] Build `SchwiftyNET.slnx` and run targeted parity/regression tests on .NET 10 and 11. Verify solution/CI discovery, required target runtimes and that no automatic publishing or credentials are configured.
- [ ] Pack locally and inspect the `SchwiftyNET` package ID, both framework assemblies, NuGet README, source-repository URL, license and data-source notices. Install it into a separate sample for each target and exercise all major features offline, without the reference checkout; restore may use the network before the offline runtime test.
- [ ] Review the GitHub and NuGet READMEs together for consistent license information, feature coverage, snapshot revision, documented deviations and the owner/review cadence for future data refreshes; inspect the package README and verify source repository and external links without publishing.
- [ ] Provide explicit local packing and NuGet.org publishing instructions for the package owner, including a post-publication NuGet page/link check. Do not publish a package or claim public-release readiness while legal, parity or verification blockers remain unresolved.
## Decisions and risks

- **Snapshot maintenance:** embedded data can become stale; bank and SEPA mappings do not guarantee payment reachability. Assign an owner and review cadence and use authoritative current sources where appropriate.
- **Behavioral compatibility:** .NET equivalents of Python mechanics may require deliberate adaptations. Record these in the parity matrix and README. Keep this package standalone and do not imply that IBAN/BIC validation proves account existence or payment reachability.
- **Large compiled registry:** split and benchmark generated source and initialization while preserving hardcoded C# mappings. Never switch to runtime JSON as a shortcut.
