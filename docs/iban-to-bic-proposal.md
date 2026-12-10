# Proposal: SchwiftyNET full C# port

## Goal

Create a full, standalone C# port of the user-facing functionality of [schwifty](https://github.com/mdomke/schwifty) in this repository's currently empty `SchwiftyNET.slnx`. Use a self-contained library project under the root `SchwiftyNET` directory, with package ID and proposed public namespace **SchwiftyNET**, plus a separate xUnit test project under the root `SchwiftyNET.Tests` directory. The intended deliverable is a publicly distributable NuGet package; it must not depend on another solution, the Python project, or repository-specific domain types. IBAN-to-BIC lookup remains a key use case, but is not the whole scope.

All shipping mappings and registry data, including the ISO country list, must be hardcoded as compiled C# classes or collections, not read from JSON at runtime. All library functionality must work fully offline at runtime without Python, the local reference checkout, network services or external configuration files. Dependency restore and development-time input acquisition may use the network; offline build or restore is not a requirement. Maintainers may use the reference's JSON files as input to a development-time generator. Prepare the package and release documentation for public NuGet distribution, but do not publish it or embed credentials in the repository. Public distribution of source, fixtures or packages containing third-party material is blocked until its rights and required notices have been verified.

At implementation start, the solution is empty and the local Python source directory is available as input, but it does not contain nested Git metadata. The standalone library, tests, and provisional package metadata are now in place. READMEs, maintainer instructions, update skills, compiled registries, and most library features remain unimplemented; only workplan items explicitly checked below are complete.

## What the reference does

The workspace is intended to contain a local reference input at `schwifty-python`, ignored by the parent repository and not a project dependency. The proposal records `20ea643e4c1c9f0adec4d5529977a47df13f3af1` (2026-11-26) as the inspected reference revision. The local directory has no nested `.git` metadata, and the parent repository's commit is not evidence of the upstream revision. The upstream commit exists; the local bank, IBAN and SCL registry directories contain the same 60 files as its Git tree, with matching Git blob hashes either directly or after CRLF-to-LF normalization. The local `bic.py`, `domain.py`, `iban.py`, `registry.py` and `LICENSE` also match after line-ending normalization. The rest of the checkout and redistribution rights remain unverified, so the complete baseline and data provenance are not yet approved. Do not assume the checkout exists in CI, builds, packages, or downstream consumer environments.

`schwifty` validates and normalizes an IBAN, uses its country-specific BBAN layout to extract a bank lookup key, and selects a BIC from its bank registry. Its documentation describes bank registries for **47 countries** and IBAN format specifications for **127 countries** at the inspected revision. Registry presence does not mean every bank code has a BIC. The bank registry combines generated and manually maintained records, and entries can have multiple BICs or retired/merged status. Country layouts can require multiple components, such as a bank code and branch code; extracting the same fixed substring from every IBAN is not sufficient.

The reference includes IBAN, BBAN and BIC objects, validation, construction and random generation, national checksum algorithms, bank and country registries, retired-bank metadata, SEPA scheme lookups and Python ecosystem integrations. The goal is full feature parity with a pinned reference revision, expressed as idiomatic .NET APIs. Build a complete API/behavior inventory from the reference code, documentation and tests; do not treat this summary as an exhaustive list. Python-only mechanics such as Pydantic integration must have documented .NET equivalents where applicable, including serialization and validation integrations; language-specific APIs that cannot be reproduced literally require an explicitly documented and tested equivalent, not a silently omitted feature.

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
- .NET-appropriate equivalents of upstream validation, serialization and model integration. Inventory any remaining reference features and expose an equivalent or record a specific, tested language-specific adaptation before declaring parity.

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

`Bban.FromComponents` and `Iban.FromComponents` construct values using caller-supplied, nonoverlapping positions. They normalize and zero-pad components, split an exactly combined bank and branch code when the branch is absent, fill unspecified positions with zeros and validate the resulting structure. They reject overlapping or missing position layouts and nonempty components without positions. They do not use specification defaults or calculate or validate national checksums; callers must supply any required national checksum digits. Tests cover each component and synthetic layouts; real-country construction and parity remain unverified without redistributable specifications and checksum algorithms.

The runtime library's registry model types are directly constructible C# classes: immutable `Bank` records expose country/bank codes, BIC, names, primary flag, checksum algorithm, status and legacy/successor metadata; `IbanSpecification` exposes formats, lengths, SEPA/aspirational flags, component positions, BIC lookup components and defaults; `SepaRegistryEntry` exposes a BIC and a frozen scheme set. Collections are defensively copied/read-only. These types contain no JSON reading or serialization behavior.

`BankRegistry` and `SepaRegistry` index caller-supplied records; neither includes a built-in dataset. Bank lookup preserves duplicates and scopes reverse BIC lookups to records in the BIC's country, including legacy BICs. `GetBicCandidates` returns ranked, canonical, deduplicated string codes, throws `KeyNotFoundException` for an unknown bank code and returns an empty list for a known code without BICs. `FindBank` and `FindBic` return null when no suitable record or BIC exists; since candidate ranking discards records without BICs, a returned BIC can belong to a lower-ranked record than `FindBank`. `Iban` and `Bban` can perform these lookups with a caller-supplied specification and registry, including composite lookup components. `SepaRegistry.GetSchemes` returns null for an unlisted BIC and an immutable empty set for a listed BIC with no schemes. `Bic.GetSepaSchemes`, `Iban.GetSepaSchemes` and `Bban.GetSepaSchemes` use caller-supplied registries, falling back from an unlisted branch to its primary office and returning an immutable empty set when no BIC or participation is known. A listed branch with an empty set does not fall back. Tests cover synthetic country layouts and each scheme; coverage of real countries and banks remains blocked by the missing verified data. These lookups check BIC shape and canonicalize `XXX`, but ISO country validation, built-in data and full reference parity remain unfinished. Finding a BIC does not verify account ownership or payment reachability.

The initial `Bic` type validates the same basic structure as registry lookups: eight or eleven ASCII alphanumeric characters with two ASCII letters in the country position, after normalization. The optional `enforceSwiftStructure` argument additionally requires four ASCII letters in the party prefix, but does not check country assignment or establish full SWIFT compliance. `Parse` throws `FormatException` for invalid structure and `ArgumentNullException` for null; `TryParse` returns false for either. It exposes the original normalized value, its components, a space-separated format and a canonical value that removes the `XXX` primary-office suffix. Equality and ordering use the normalized value, so the eight-character form and its `XXX` form are distinct values even though their canonical values match. Tests use synthetic countries until verified country data is available. Syntax validation does not establish that a BIC is assigned or reachable.

`Bic.CandidatesFromBankCode` creates ranked, canonical, deduplicated BIC objects from a caller-supplied bank registry. It throws `KeyNotFoundException` for an unknown bank code and returns an immutable empty list for a known code without BICs. `Bic.FromBankCode` returns the first candidate and throws `KeyNotFoundException` for either an unknown code or a known code without a BIC. Tests cover synthetic country and bank records, including cross-country BICs, ranking and missing mappings; real-country and bank parity remains untestable until verified data is available.

`Bic.GetBanks` returns immutable, ranked direct current- or legacy-BIC matches scoped to the BIC country, retaining duplicate records; it does not fall back for branches. `Bic.FindBank` returns the first direct match, or falls back to the primary-office BIC if a branch has no direct match. `Bic.Exists` checks direct matches only; its domestic-bank-code, bank-name and short-name metadata queries preserve ranked order, deduplicate values and use the same branch fallback as `FindBank`. `Bic.Type` classifies the second location character; `Iban.GetBicCandidates` and `Bban.GetBicCandidates` return ranked canonical BIC strings or an empty list for unknown or unmapped banks. Equal-rank records use .NET ordinal name and bank-code ordering; this can differ from Python Unicode code-point ordering for supplementary characters. Tests cover that adaptation and synthetic statuses, duplicates, country scoping, current and legacy branch fallback, missing records and composite lookup keys. Real-bank parity remains untestable until verified, redistributable data is available.

`IbanSpecificationRegistry` indexes caller-supplied specifications by normalized country code, includes aspirational entries, rejects duplicate country codes and exposes immutable country and specification lists. `GetSpecification` returns null for an unlisted country and rejects malformed codes. Its `ParseIban`, `ParseBban` and non-throwing counterparts select the matching supplied specification; unknown countries fail rather than falling back to generic validation. The registry includes no built-in specifications; tests use synthetic countries until verified, redistributable country data is available.

`Iban.IsInSepaZone` and `Iban.IsAspirational` validate a caller-supplied specification before returning its country metadata. Country-level SEPA status does not establish a bank's scheme participation. Tests cover both values of each flag and invalid specifications; real-country metadata remains unavailable until verified, redistributable data is included.

`Bban.GenerateRandom` and `Iban.GenerateRandom` accept a caller-supplied specification and random source. They generate fixed and variable numeric, alphabetic and alphanumeric formats at the required length, then validate the resulting structure; the IBAN version also calculates ISO check digits. Formats containing literal spaces and formats incapable of producing the stated length are rejected. These methods do not accept component constraints, choose banks, use defaults, or calculate or validate national checksums. They do not establish that an account exists. Real-country generation remains unverified without redistributable specifications and checksum algorithms.

The .NET `TypeDescriptor` integration discovers string converters for `Iban` and `Bic`. They produce normalized strings and apply the existing generic IBAN or basic BIC parsing rules, not country-specific, national-checksum or strict SWIFT validation. A BBAN string is not independently convertible because it requires a country. JSON serialization and broader model integration remain unresolved; the runtime library must not acquire a JSON reader or dependency.

The generator project and its tests were removed at the owner's request. Runtime API source and registry classes belong to the single `SchwiftyNET\SchwiftyNET.csproj` library project. No registry content is committed yet because redistribution rights and the full source baseline remain unverified. **The library must contain no JSON reader, JSON resource or runtime JSON dependency; registry data must be directly readable compiled C# classes or collections.** A safe, reproducible development-time data update procedure remains to be determined without adding a generator project.

The removed validator previously reported 34,142 bank records after v2 expansion, 127 merged IBAN specification entries, and 4,724 SCL BIC entries from the local `schwifty-python\schwifty` directory. These historical counts are not independently verified against the proposal's pinned reference revision.

Normalization currently follows Unicode whitespace removal and invariant .NET uppercasing, then enforces ASCII structure. This intentionally does not promise Python's full Unicode uppercase equivalence (for example, multi-character uppercase expansions); such input is rejected rather than expanded. This is a documented compatibility deviation pending the pinned-reference differential inventory.

### Hardcoded data and updates

- Store IBAN specifications, full bank records and SEPA SCL registry data as C# declarations in dedicated, logically split files/classes under the new library. Build efficient read-only indexes without exposing mutable collections. Split generated initializers into manageable methods/files to avoid oversized compiler-generated methods, and measure build time, assembly size, initialization and lookup performance.
- Maintain a separate, hardcoded C# ISO country list and the country metadata needed for reference parity; do not treat IBAN-supported countries as the complete BIC country list. Select a verifiably redistributable source, record its revision, terms, attribution and update procedure, and compare it with the pinned Python `pycountry` baseline. Handle `XK` as the reference's explicit BIC exception, not as an ISO-assigned country. Document and test any approved differences.
- Establish a deterministic offline development-time procedure, without a generator project, to translate a pinned, licensed `schwifty` snapshot into C# source. It must account for the reference's `schwifty\bank_registry`, `schwifty\iban_registry` and `schwifty\scl_registry` inputs, including v2 decoding and generated/manual/override merge semantics. The committed shipping data is C#; the packaged library never loads JSON. The C# sources, not the Python source directory, are normal build inputs. Document how to obtain the exact snapshot and fail clearly if required inputs are missing.
- Preserve every field required by full feature parity, including bank names, status, primary flag, successor and legacy fields, checksum methods, country specifications, positions and SCL schemes, not just IBAN-to-BIC mappings. Capture exact source revision, snapshot date, source attribution and per-registry counts in metadata or documentation.
- Provide a reproducible update command and reviewable diff/report for each registry, including added, removed and changed bank keys, BICs, statuses, checksum methods, country layouts and SCL schemes. Verify deterministic output and reject malformed, empty or partial inputs. Require explicit human review for every removal: block the update by default until the report identifies the removed records and a maintainer provides an explicit, recorded approval with a reason; the override must not bypass schema or completeness checks.
- The reference code is MIT-licensed (copyright 2021 Martin Domke), but bank, IBAN, SCL and ISO country data come from multiple third-party sources. Before publicly committing or otherwise distributing code, generated data, fixtures or packages, review applicable upstream and per-source rights, attribution and redistribution terms, including SWIFT-derived data. Preserve the full upstream MIT copyright and permission notice in both READMEs and appropriate packaged license/third-party notices. Credit and link the upstream repository and each data provider. Maintain an auditable rights matrix with source, snapshot, permitted uses, evidence, attribution and reviewer. Do not assume the MIT license covers underlying data; unresolved rights block distribution of affected material.

### Future README, licensing and maintenance skills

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

Work proceeds iteratively, not strictly in numbered order: establish the reference/API and rights baseline first; create the project and test foundation; then build shared data, models, algorithms and lookup features together in dependency order. A feature that depends on a later phase remains open until that dependency and its tests are complete. A phase is done only when its checkboxes and acceptance criteria are met; phase 2 validates a local skeleton package, while completed documentation, data notices and full functionality are release gates in phases 8–9. Full parity refers to the pinned reference revision, not to an unspecified future version. Each feature below ends with its own xUnit tests: implement and run those tests as part of the feature, not only in the final parity phase. Cover every applicable case in the pinned feature inventory, including successful, invalid, boundary, unsupported and reference-specific behavior; document any untestable or excluded cases explicitly. When inventory reveals an additional public feature, add a separate feature substep with its own tests before claiming parity. Project configuration, licensing, documentation and release handover use the specific verification steps stated for them rather than artificial unit tests.

### 1. Freeze the reference and establish a complete parity inventory

- [ ] Record the full upstream commit ID, snapshot date, source location, generator inputs, file inventory and per-registry country/record counts. Treat the local nested checkout as an implementation-time input only; do not depend on it being present in CI, builds, packages, or consumer environments.
- [ ] Inventory every public type, property, method, parameter, default, output, error, warning, registry query and ecosystem integration from the pinned implementation, documentation and tests. Map each to a proposed .NET equivalent and a verification case; include deprecated behavior and decide how to represent Python-specific features.
- [ ] Inventory all country formats and overrides, national checksum algorithms and bank-specific variants, bank statuses, successor/legacy fields, duplicates, BIC candidates and SCL schemes. Identify upstream gaps and warnings, rather than claiming unsupported algorithms exist.
- [ ] Review redistribution and attribution requirements for upstream code, examples, fixtures and each ISO country, IBAN, bank and SCL data source; retain a source/rights matrix with evidence and reviewer. Establish a lawful equivalent for any source that cannot be redistributed. Use the existing root `LICENSE` for the C# project (MIT, copyright 2026 Bruno Van Thournout); retain the distinct upstream MIT notice and verify all third-party data rights separately.
- [ ] Specify the public API contract and supported .NET integrations before implementation using the owner's approved idiomatic .NET SDK adaptations. Document and test deviations. Define semantic versioning, prerelease policy, public API compatibility and framework support; explicitly decide whether data-only updates can alter lookup results in patch releases, and document a migration/deprecation policy.
- [ ] Define a versioned parity matrix and independent differential-fixture schema with source revision, pinned Python and `pycountry` versions, commands, input hashes, expected results, exceptions and warnings. Generate expected outputs from the reference independently of the C# generator; review fixture licensing before committing. CI must use committed, legally distributable fixtures without requiring Python, and report counts and dispositions of mismatches and exclusions.
- [ ] Record explicit parity decisions and tests for Unicode normalization, `allow_invalid`, BIC-country-scoped reverse lookups and the different SEPA unknown/empty semantics at registry and object levels.

**Done when:** the full baseline and feature matrix are reproducible, each feature has an implementation and independent test target, the API contract documents idiomatic .NET adaptations, and unresolved rights are identified before any public distribution.

### 2. Establish the standalone solution projects and public-package foundation

- [x] Create root-level `SchwiftyNET\SchwiftyNET.csproj` and `SchwiftyNET.Tests\SchwiftyNET.Tests.csproj` using xUnit, add them to `SchwiftyNET.slnx`, and establish the test-to-library project reference. Target `net10.0;net11.0` with nullable annotations; verify build and test discovery for each target with the necessary SDK, targeting packs and runtimes in local and CI environments.
- [x] Add root `Directory.Build.props` to define shared target frameworks and compiler/build defaults, and root `Directory.Packages.props` to centrally pin package versions, including xUnit dependencies. Verify both projects inherit the intended settings and no dependency version is inconsistently declared in project files.
- [x] Keep source, compiled registry data, tests and generator tooling isolated in their intended projects/directories. Verify the library has no project dependency on the reference checkout, Python, an application/domain layer, runtime JSON, network access or external data files.
- [ ] Check the public `SchwiftyNET` package ID's availability and owner-controlled publishing rights before release; report a collision rather than assume ownership. Set up provisional package metadata and independent versioning; finalize the README, root MIT license and cleared third-party notices in phases 8–9.
- [ ] Add or document CI build/test/pack validation for the standalone solution. Provide local `dotnet pack` and explicit NuGet.org publishing instructions, but do not add automatic release publication, store credentials, or publish a package as part of this workplan.

**Done when:** both target frameworks build and their tests are discovered; the library builds without the nested checkout; and a local skeleton package has the intended ID and targets without being published or represented as release-ready.

### 3. Generate compiled registry data and update tooling

#### 3.1. Registry input decoding and merging
- [ ] Read bank, IBAN and SCL inputs offline, including v2 expansion and generated/manual/override semantics; preserve fields, leading zeros and duplicates.
- [ ] Add and run tests for each input format, merge precedence, v2 expansion, duplicate and leading-zero preservation, malformed data and missing inputs.

#### 3.2. Compiled C# data generation
- [ ] Before selecting the data layout, agree measurable budgets for clean/incremental build time, package and assembly size, cold initialization, memory and lookup latency, including test hardware, configuration and measurement commands. Benchmark representative data and revisit budgets explicitly if needed.
- [ ] Emit complete, split C# classes or collections for every registry and snapshot metadata, preserving all required data; normal builds must not require the Python checkout, and runtime must not require JSON, Python or network access.
- [ ] Add and run xUnit tests for every emitted data type and field, valid escaping, representative large inputs, deterministic output and rejection of invalid input.

#### 3.3. Data validation and update reports
- [ ] Validate schemas and generated values, compare counts and content per registry and country, reject unexplained omissions and block every removal pending explicit recorded human approval, and produce a human-reviewable report of added, removed and changed records and fields. Approval cannot override malformed or incomplete input failures.
- [ ] Add and run xUnit tests for valid, missing, changed, malformed and reduced inputs, including unapproved and explicitly approved removals; assert counts, report contents and failure behavior.

#### 3.4. Reproducible updates and rights
- [ ] Regenerate twice and verify byte-identical output; document commands, source revision and inputs. Include the upstream MIT notice and required third-party notices, and confirm rights before distributing generated output.
- [ ] Add and run xUnit tests for reproducible generation and metadata consistency; independently review provenance and distribution rights.

**Done when:** every required field of all legally distributable reference data is represented by reproducible compiled C#, with no unexplained discrepancies or runtime JSON dependency.

### 4. Port core models and IBAN/BBAN operations

#### 4.1. Normalization and common value semantics
- [x] Implement immutable value semantics, normalization, equality, hashing and common formatting, consistent with the parity inventory.
- [x] Add and run xUnit tests for every supported normalization, formatting and equality case, including whitespace, casing, null and invalid input.

#### 4.2. IBAN parsing and errors
- [x] Parse IBANs through a caller-supplied specification registry, with throwing and non-throwing paths for valid, invalid and unknown-country inputs.
- [ ] Implement IBAN construction, parsing, explicit errors and non-throwing alternatives, including supported validation options.
- [ ] Add and run xUnit tests for successful parsing and each invalid, unsupported, null and non-throwing result case.

#### 4.3. Country specifications and IBAN/BBAN structure
- [x] Support explicit, caller-supplied country specifications for exact length and BBAN format validation, with focused fixed/variable format and malformed-input tests.
- [x] Select caller-supplied specifications by country when parsing IBANs and BBANs, testing each synthetic layout, aspirational entries and unknown countries.
- [ ] Implement country specification access and complete country-specific IBAN and BBAN length and format validation, including aspirational formats.
- [ ] Add and run xUnit tests for every country specification and supported format, invalid lengths and characters, unknown countries and aspirational behavior.

#### 4.4. ISO 7064 IBAN check digits
- [x] Implement streaming mod-97-10 validation and calculation, rejecting noncanonical `00`, `01` and `99` aliases.
- [x] Add and run xUnit tests for known valid and invalid vectors, calculated digits, long inputs, boundary remainders and each invalid alias.

#### 4.5. BBAN parsing and component access
- [x] Expose typed component extraction using a supplied specification, including missing-component and mismatched-country tests.
- [x] Add generic and caller-supplied-specification BBAN parsing and non-throwing alternatives, with tests for normalization, invalid and null inputs, length, format and mismatched countries.
- [ ] Implement BBAN creation, validation and typed component extraction using the country-specific positions and defaults.
- [ ] Add and run xUnit tests for each component and country layout, missing positions, malformed values, leading zeros and unsupported countries.

#### 4.6. IBAN component access and formatting
- [ ] Expose IBAN country, checksum, BBAN and country-specific components plus canonical and formatted representations.
- [ ] Add and run xUnit tests for each exposed property and format across representative and exceptional layouts, including absent components.

#### 4.7. Construct IBANs from BBANs
- [ ] Implement construction from a country and BBAN with correct normalization, ISO check-digit generation and validation options.
- [ ] Add and run xUnit tests for valid inputs, generated digits, invalid country and BBAN combinations, and each validation option.

#### 4.8. Construct BBANs and IBANs from components
- [x] Construct BBANs and IBANs from caller-supplied, nonoverlapping component positions with zero-padding and combined bank/branch splitting; test each component, unsupported layouts and invalid values. National checksums and defaults remain unsupported.
- [ ] Implement country-specific component construction, defaults, branch handling, padding and applicable national check digits.
- [ ] Add and run xUnit tests for each component, supported layout, padding boundary, invalid length, defaults and unsupported construction path.

#### 4.9. Random generation
- [x] Generate structurally valid BBANs and IBANs using an injected random source and caller-supplied fixed or variable numeric, alphabetic and alphanumeric formats; test reproducibility, format variants, invalid lengths and unsupported spaces.
- [ ] Implement random BBAN and IBAN generation with injectable randomness, caller constraints, reference-compatible bank selection and explicit failure behavior.
- [ ] Add and run deterministic xUnit tests for every generation option, constraints, no-bank and unsupported cases, invalid inputs and exhaustion behavior.

#### 4.10. Bank, BIC and SEPA access from IBAN/BBAN
- [x] Support bank and BIC lookup using caller-supplied specifications and bank records, including composite keys and missing-BIC/unknown cases.
- [x] Support SEPA scheme lookup using caller-supplied specifications and registries, with tests for every scheme, composite keys, missing BICs, unknown and empty participation, null arguments and immutable results.
- [ ] Resolve bank, BIC and SEPA information using country-specific lookup components, preserving unknown and unsupported states.
- [ ] Add and run xUnit tests for each access path, composite keys, missing and ambiguous records, missing BICs and unknown SEPA information.

#### 4.11. .NET integration equivalents
- [x] Add discoverable .NET string type converters for IBAN and BIC values, with round-trip, invalid and unsupported-input tests; document their generic validation limits.
- [ ] Implement the agreed .NET serialization, validation and model integration equivalents; explicitly document adaptations of Python-only behavior.
- [ ] Add and run xUnit tests for each integration, round trips, validation errors, nulls and every documented adaptation.

**Done when:** every core-model item in the parity matrix is implemented and its reference behavior or approved .NET adaptation is covered by tests.

### 5. Port national checksum algorithms

#### 5.1. Checksum primitives
- [ ] Port each shared checksum primitive and its calculation and validation behavior from the pinned reference.
- [ ] Add and run xUnit tests for each primitive's valid, invalid and boundary vectors, including exceptional inputs.

#### 5.2. Country-specific algorithms
- [ ] Create a separately tracked substep in the parity matrix for each implemented country algorithm and variant; port its calculation and validation paths and any shared aliases.
- [ ] For each country algorithm and variant, add and run xUnit tests for every upstream valid, invalid, edge and generation vector and reference-specific error behavior.

#### 5.3. German bank-specific methods
- [ ] Create a separately tracked substep in the parity matrix for each implemented German method and variant; port its calculation, validation, selection and fallback behavior where provided.
- [ ] For each German method and variant, add and run xUnit tests for its upstream vectors, selection branches, fallback paths, boundaries and calculation/validation failures.

#### 5.4. Algorithm selection and unavailable checksums
- [ ] Select methods by country, bank code and checksum metadata; preserve the behavior for missing or unimplemented methods and provide an explicit .NET equivalent of national-checksum-not-verified warnings.
- [ ] Add and run xUnit tests for every selection rule, default and missing bank, unavailable method, optional validation setting and warning-equivalent outcome.

**Done when:** the algorithm-by-algorithm matrix is complete and all implemented reference algorithms and their selection rules have passing parity tests; unsupported reference cases remain visible rather than silently accepted as verified.

### 6. Port BIC, bank, registry and SEPA features

#### 6.0. Hardcoded ISO country data
- [ ] Implement and maintain a hardcoded C# ISO country list and country metadata using a pinned, legally distributable source; compare it with the pinned `pycountry` baseline and implement the reference's separate `XK` exception. Document source, snapshot, rights and approved differences.
- [ ] Add and run xUnit tests for every baseline country and exposed metadata field, valid BIC countries without IBAN specifications, `XK`, invalid and obsolete codes, and differences between the ISO and IBAN-country sets.

#### 6.1. BIC parsing and validation
- [x] Add basic BIC structure parsing and a non-throwing alternative, with tests for lengths, character classes, normalization and null inputs.
- [x] Add optional SWIFT party-prefix structure validation, with tests for digits in each prefix position, valid prefixes and parsing failures.
- [ ] Implement parsing, ISO 9362 structure and country validation, optional strict SWIFT compliance and non-throwing alternatives.
- [ ] Add and run xUnit tests for valid and invalid lengths, characters, countries, strict-mode differences and each error/result path.

#### 6.2. BIC properties and value semantics
- [x] Expose normalized and canonical BIC strings, components, formatted text and value semantics, with tests for eight-character, primary-office and branch forms.
- [x] Classify BIC type from the second location character, testing every ASCII alphanumeric possibility.
- [ ] Implement BIC normalization, equality, canonical and formatted forms, and component access.
- [ ] Add and run xUnit tests for every component and representation, `XXX` canonicalization, casing, equality and invalid inputs.

#### 6.3. Bank-code-to-BIC candidates
- [x] Rank and deduplicate canonical BIC strings from caller-supplied bank records, with tests for ranking, duplicates, unknown codes and absent BICs.
- [x] Create BIC objects and ordered candidates from caller-supplied bank records, testing ranking, duplicates, cross-country BICs, invalid arguments and unknown or missing mappings.
- [ ] Implement creation and ordered, deduplicated BIC candidates from bank codes, matching status, primary-office and tie-break ranking and missing-BIC handling.
- [ ] Add and run xUnit tests for each ranking criterion, ties, duplicates, unknown codes, records without BICs and multiple candidates.

#### 6.4. Bank records and metadata
- [ ] Implement immutable bank records including statuses, checksum methods, primary flag and legacy/successor metadata, retaining reference behavior for merged and retired records.
- [ ] Add and run xUnit tests for every field, status, merged/retired behavior, absent optional data and immutability.

#### 6.5. Bank and country registry queries
- [x] Index caller-supplied bank records by country, bank code and country-scoped current or legacy BIC, with immutable results and focused tests.
- [x] Index caller-supplied country specifications, including aspirational entries, with tests for lookup, unknown and malformed countries, duplicates, empty inputs and immutable results.
- [x] Add ranked BIC-to-bank lookup over caller-supplied records, with tests for current and legacy BICs, duplicates, statuses, country scoping, branch fallback and ordinal tie-breaking.
- [x] Expose BIC existence and deduplicated bank-code, name and short-name metadata over caller-supplied records, testing direct and legacy lookups, branch fallback, unknown records and immutable results.
- [x] Expose aspirational country-layout status on IBANs using a validated caller-supplied specification, testing both values and invalid specifications.
- [ ] Implement every public bank and country-specification query, including all-country enumeration, country and bank-code lookup, and reverse BIC/legacy-BIC lookups.
- [ ] Add and run xUnit tests for every query, unknown and empty results, canonical BICs, duplicates, cross-country cases and immutable results.

#### 6.6. SEPA scheme queries
- [x] Index caller-supplied SEPA entries, preserving unknown-versus-empty scheme results, canonical BIC lookup and immutable sets.
- [x] Resolve caller-supplied SEPA entries from BIC, IBAN and BBAN objects, falling back to the primary office only for unlisted branches; test each scheme, direct and fallback results, known empty and unknown cases.
- [x] Expose country-level SEPA-zone status on IBANs using a validated caller-supplied specification, separately from bank scheme participation, testing both values and invalid specifications.
- [ ] Implement SCL scheme queries and country/SEPA information, preserving unknown-versus-empty scheme semantics.
- [ ] Add and run xUnit tests for every scheme, known and unknown BICs, empty participation, canonical forms and immutable results.

#### 6.7. End-to-end IBAN-to-BIC lookup
- [x] Expose ranked BIC candidates from IBAN and BBAN objects using caller-supplied specifications and bank records, testing missing mappings, ambiguous banks and composite lookup keys.
- [ ] Integrate the lookup paths without implying account ownership or payment reachability.
- [ ] Add and run xUnit tests for `DE89 3704 0044 0532 0130 00` resolving to `COBADEFF` at the pinned snapshot, plus missing, ambiguous, retired and composite-key cases.

**Done when:** every BIC, bank, registry and SEPA feature in the matrix passes reference parity tests and preserves explicit unknown states.

### 7. Build a full parity and regression suite

- [ ] Port applicable upstream tests and create reproducible differential fixtures from the pinned Python version for the full public feature inventory, including successful results, exceptions, warnings and documented .NET adaptations. Do not treat representative examples alone as full parity.
- [ ] Compare all included country specifications and registry records/queries, and all testable bank-code/BIC mappings and candidate orderings; separately check records for which valid IBAN fixtures cannot be constructed. Report every mismatch, excluded case and coverage gap.
- [ ] Cover malformed input, normalization, whitespace, check-digit aliases, random-generation constraints, all national checksum methods, missing BICs, ambiguous candidates, merged/retired banks, canonical branch BICs, SEPA lookups and serialization/integration behavior.
- [ ] Verify concurrent use and immutable public results. After any necessary restore and build, run tests and an installed-package consumer with networking disabled and the Python checkout unavailable; exercise all runtime features and ensure no runtime data/configuration files are needed. Network access for package restore and development-time inputs is permitted. Run tests on .NET 10 and 11 using the corresponding installed runtimes.
- [ ] Measure cold initialization, memory, lookup latency, build time and package/assembly size using the agreed budgets and measurement environment; report actual results and resolve or explicitly revisit failed budgets before release.

**Done when:** all tests pass, every parity-matrix entry has evidence, and no unexplained mismatches remain. Disclose approved differences; do not describe an incomplete implementation as full parity.

### 8. Create READMEs, future-agent instructions and maintenance skills

#### 8.1. GitHub README
- [ ] Create the root `README.md` for GitHub with repository overview, development and update instructions, feature coverage, snapshot and limitations, links to the package README and authoritative license/notice files, and license information for the C# port, upstream code and applicable data sources. Include the complete upstream MIT copyright and permission notice and required attributions.
- [ ] Verify the documented commands, links, license statements and attributions against the implemented library, pinned upstream reference and provenance/rights matrix; do not claim unresolved rights are cleared.

#### 8.2. NuGet README
- [ ] Create `SchwiftyNET\README.md` for NuGet with installation and major usage examples, errors and warnings, framework/snapshot information, privacy and stale-data caveats, license information and complete upstream MIT notice, source-provider attributions and links to the C# library's actual public source repository and upstream Python repository. Obtain the C# repository URL from the owner or verified metadata; do not invent one.
- [ ] Set `PackageReadmeFile` and package the file and required license/third-party notices. Before publication, inspect the `.nupkg`, verify absolute external links and locally render or preview the NuGet README; ensure its claims and license information agree with the GitHub README and actual implementation. If the owner later publishes, check the actual NuGet.org package page as a separate post-publication task.

#### 8.3. Maintainer instructions
- [ ] Complete `.github\copilot-instructions.md` with scoped build/test commands, parity, licensing and generated-code rules, reference acquisition and instructions to consult the three relevant skills. Include the missing-checkout clone and safe existing-checkout fetch/pin procedure described above.
- [ ] Verify the paths, commands and skill discovery instructions against the actual repository and supported agent tooling; exercise missing and modified reference-checkout cases without overwriting existing files.

#### 8.4. README and license update skill
- [ ] Create `.github\skills\schwiftynet-readme-license-update\SKILL.md` with discoverable frontmatter and a procedure to compare the pinned Python README, license and attributions, then update both C# READMEs and applicable license, notices and package metadata without making unverified license claims.
- [ ] Exercise the skill on a reversible fixture with upstream documentation/license changes; verify both READMEs, repository and upstream links, notices and unresolved-rights reporting remain consistent and accurate.

#### 8.5. Registry mapping update skill
- [ ] Create `.github\skills\schwiftynet-registry-update\SKILL.md` with discoverable frontmatter and the pinned-JSON-to-generated-C# update, diff, provenance/rights, validation, parity and snapshot procedure, including missing-input, no-silent-removal and no-publish safeguards.
- [ ] Exercise the skill on a reversible registry fixture; add and run xUnit tests for changed, added, removed and invalid records, and verify deterministic regeneration and reviewed diffs without hand-editing generated C#.

#### 8.6. Upstream version update skill
- [ ] Create `.github\skills\schwiftynet-upstream-version-update\SKILL.md` with discoverable frontmatter and an executable process to pin a requested upstream version, compare behavior, APIs, tests and data, port changes, update the parity inventory and invoke or follow both other skills using the same snapshot.
- [ ] Exercise the end-to-end skill on a reversible representative version-change fixture; verify both dependent procedures run, review the feature and registry diffs, and add and run xUnit/differential tests for changed behavior and failure cases. Report missing inputs, deviations and release blockers without publishing.

**Done when:** both READMEs and the package contain accurate, consistent license information and required notices; the NuGet README links to the verified C# source repository; all three skills are discoverable and their documented procedures have been exercised.

### 9. Final public-package verification and handover

- [ ] Build `SchwiftyNET.slnx` and run targeted parity/regression tests on .NET 10 and 11. Verify solution/CI discovery, required target runtimes and that no automatic publishing or credentials are configured.
- [ ] Pack locally and inspect the `SchwiftyNET` package ID, both framework assemblies, NuGet README, source-repository URL, license and data-source notices. Install it into a separate sample for each target and exercise all major features offline, without the reference checkout; restore may use the network before the offline runtime test.
- [ ] Review the GitHub and NuGet READMEs together for consistent license information, feature coverage, snapshot revision, documented deviations, known rights blockers and the owner/review cadence for future data refreshes; inspect the package README and verify source repository and external links without publishing.
- [ ] Provide explicit local packing and NuGet.org publishing instructions for the package owner, including a post-publication NuGet page/link check. Do not publish a package or claim public-release readiness while legal, parity or verification blockers remain unresolved.

**Done when:** the package is independently consumable and legally redistributable, all full-parity acceptance criteria are met, and the owner has a verified, user-controlled process to publish it publicly.

## Decisions and risks

- **Redistribution and parity:** full parity is the target, but upstream code's MIT license does not automatically grant rights to underlying IBAN, bank or SCL data. Incompatible rights block redistribution of affected data and therefore full release acceptance until resolved.
- **Snapshot maintenance:** embedded data can become stale; bank and SEPA mappings do not guarantee payment reachability. Assign an owner and review cadence and use authoritative current sources where appropriate.
- **Behavioral compatibility:** .NET equivalents of Python mechanics may require deliberate adaptations. Record these in the parity matrix and README. Keep this package standalone and do not imply that IBAN/BIC validation proves account existence or payment reachability.
- **Public redistribution:** public NuGet distribution makes source and data licensing a release gate. Verify rights and attribution separately for upstream code, bank, IBAN, and SCL data; a public package cannot ship any unresolved or uncleared dataset.
- **Large compiled registry:** split and benchmark generated source and initialization while preserving hardcoded C# mappings. Never switch to runtime JSON as a shortcut.
