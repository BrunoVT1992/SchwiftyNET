---
name: schwiftynet-registry-update
description: Update and verify SchwiftyNET registry data against a pinned schwifty reference.
---

# Registry updates

Follow `docs\iban-to-bic-proposal.md` and the repository instructions.

## Sources and prerequisites

- The pinned upstream `scripts\get_iban_registry.py` obtains the **IBAN Registry
  (TXT)** from [SWIFT's IBAN page](https://www.swift.com/standards/data-standards/iban-international-bank-account-number). It is stored in the /docs directory.
  Its `schwifty\iban_registry\README.md` also identifies the SWIFT
  specification as the source. For each update you can try to download or ask the user to download the
  newest TXT from that page and provide the file; do not assume an existing
  copy is current.

## Update and verification

1. Review the pinned input files, including manual, generated, override and v2
   formats. Review the country snapshot and its separate source and baseline as described in
   the workplan.
2. Use a reviewed, reproducible offline update procedure. If none exists for
   the input, report that blocker instead of inventing or hand-editing
   generated data. Do not add a generator project. Runtime data must be
   directly readable C# in the library, without JSON, network or Python
   dependencies.
3. Compare all fields, counts and records with the verified inputs. Report
   additions, changes, duplicates and removals. Block every removal pending
   explicit recorded owner approval; approval cannot override malformed or
   incomplete inputs.
4. Verify deterministic output with two runs, test every applicable country
   and variant, and run `dotnet test SchwiftyNET.slnx`. Document unsupported
   cases. Update the README and workplan without
   checking unfinished acceptance criteria.

For an owner-authorized copied reference, verify files read-only against the
requested revision's Git blob hashes, allowing only CRLF-to-LF normalization.
Do not infer its revision from the parent repository or fetch, switch or
replace the directory. This verifies existing inputs; it does not supply the
missing reproducible update procedure or establish redistribution rights.

## Snapshot manifests and implementation details

- Keep `SchwiftyNET\Data\Banks\manifest.md` and
  `SchwiftyNET\Data\IbanSpecifications\manifest.md`, plus
  `SchwiftyNET\Data\Sepa\manifest.md`, limited to snapshot metadata
  and a link to the original registry directory at the pinned upstream revision.
  Keep layout, maintenance and interpretation details in this skill, not in
  those manifests.
- Each manifest records the upstream revision, snapshot date, complete input
  manifest SHA-256 and registry counts. The hash covers bank, IBAN and SCL
  inputs together, not just the data in that manifest's directory. The original
  input-manifest file and development CLI were removed; future updates must
  re-establish verified inputs and a reviewed, reproducible offline procedure.
  Do not edit generated records manually.
- Bank data is compiled under `SchwiftyNET\Data\Banks` and exposed through
  `BankRegistry.Default`. Group initializers into one country-named file and
  exactly one method per country, such as `BankRegistryData.Banks.DE.cs` and
  `BanksDE`. The shared factory must preserve original source order, including
  generated/manual records and duplicates.
- IBAN inputs are `schwifty\iban_registry\generated.json` and `overwrite.json`.
  Later objects override fields recursively; arrays replace earlier arrays.
  Keep one C# file and factory method per country under
  `SchwiftyNET\Data\IbanSpecifications`, exposed through
  `IbanSpecificationRegistry.Default`. Preserve formats, lengths, SEPA-zone
  and aspirational flags, BBAN-relative positions, ordered BIC lookup components
  and default metadata.
- Territory aliases retain source IBAN format prefixes. Niger's descriptive
  `iban_spec` (`NE2!n22!n`) disagrees with its 24-character BBAN; preserve it
  verbatim and surface the importer diagnostic. Structural validation uses
  BBAN format and declared lengths. Aspirational layouts do not imply adoption.
  National checksums are explicitly available through
  `Iban.ValidateNationalChecksum`, `Bban.ValidateNationalChecksum` and
  `SchwiftyNET.Tools.NationalChecksum`; ordinary parsing does not apply them.
  The component-construction overloads with an explicit bank registry apply
  defaults and national checksum calculation/repair; the existing two-argument
  overloads and two-argument random generation do not.
- Normal builds and runtime use must not read manifests, JSON inputs, the
  reference checkout or network services. The importer and its development-only
  tests have been removed; built-in snapshot and runtime lookup tests remain.
- For maintenance context, consult `README.md` and
  `docs\iban-to-bic-proposal.md`. Keep provider attribution and rights review in
  `THIRD-PARTY-NOTICES.md`; snapshot metadata does not establish redistribution
  rights or public release readiness.

## Checksum-aware construction and repair

- Keep the two-argument `Bban.FromComponents` and `Iban.FromComponents`
  behavior unchanged. Explicit bank-registry overloads apply defaults,
  compute separate national digits and repair embedded ones. They replace
  supplied checksum digits and copy, rather than mutate, caller dictionaries.
- Apply defaults only to omitted/empty values; explicit component values and
  combined bank/branch input take precedence. The snapshot supplies MU: MUR
  and SC: SCR currency defaults. Reject oversized and invalid components,
  missing-position layouts and overlapping body ranges; only checksum ranges
  can overlap body components (notably PL).
- Select the highest-ranked bank using ordered lookup components, as in
  validation. Unknown German banks, unsupported methods and mathematical
  impossibility must fail explicitly, without choosing another bank or retrying.
  A country with no registered method and no checksum field is NotApplicable,
  not verified. Territory IBAN prefixes do not imply algorithm inheritance.
- `NationalChecksum.TrySolve` accepts complete padded components, returns an
  immutable copy or false/null for unsolvable embedded digits, and throws for
  unsupported methods and malformed inputs. CZ/SK repair trailing branch and
  account digits; IS repairs holder index 8; DE follows upstream method-specific
  positions, selected/fallback order and ESER bank handling. Separate-digit
  methods leave components unchanged; callers still use `Calculate`.
- Verify repair sources and upstream vectors against the pinned Git blobs.
  Cover every applicable country, method and variant, actual position layouts,
  defaults/overrides, overlap, invalid input and unsolvable bodies. The .NET
  opt-in bank selection/repair and strict complete-body checks are intentional
  adaptations of ordinary upstream construction. Python-only monkeypatch/subclass
  mechanics remain separately tracked.

## Constrained generation

- Explicit-registry generation overloads require an output national checksum
  status, preserving unavailable/unknown/not-applicable outcomes without
  presenting them as verified. Preserve the two-argument structural generators.
- Use caller randomness and a positive attempt bound (default 200). Select
  only active records when lookup components are not all constrained; always
  resolve fully constrained keys, even with random registry selection disabled.
  Choose countries from the bank-registry inventory, as upstream does.
- Bank lookup-component values take precedence over country defaults; explicit
  constraints take precedence over both. Empty constraints are omitted; normalize and pad values,
  split combined bank/branch input and preserve explicit branches. Reject other
  oversized/malformed inputs instead of upstream's silent truncation.
- Skip embedded repair when any algorithm-consumed component is constrained.
  Recompute separate digits using available country defaults; unsupported bank
  methods remain explicitly unverified. Retry only structural/checksum rejections
  and throw `BbanGenerationException` on exhaustion with the last failure.
- Test every actual layout, active bank record, registered German method and
  variant, country selection, explicit and disabled-registry lookup, defaults,
  constraints, unknown methods/banks and exact retry/exhaustion counts.
  No-position layouts reject nonempty constraints and countries with known
  national algorithms. Variable formats retain the
  existing generator's supported behavior; literal-space formats are unsupported.
  Seeds reproduce results only with the same .NET runtime and registry, not Python.

## SCL participation snapshot

- The pinned input is `schwifty\scl_registry\generated.json`. The upstream
  `scripts\get_scl_directory.py` identifies the Bundesbank SCL directory as its
  provider. For a new revision, verify that revision's inputs and provider terms;
  do not silently substitute a newer live directory into a pinned snapshot.
- Compile readable C# under `SchwiftyNET\Data\Sepa`, with one country-named
  file and `EntriesXX` method per BIC country plus `CreateEntries`. Countries
  and BICs within each country are emitted in ordinal order.
  `SepaRegistry.Default` is lazy and immutable; its `Entries` list preserves
  the supplied initializer order. Caller-supplied registries remain supported.
- Map SCT to `CreditTransfer`, COR to `CoreDirectDebit`, B2B to
  `BusinessToBusinessDirectDebit`, and SCC to `CardClearing`. Reject unknown
  or duplicate schemes and canonical BIC collisions rather than dropping them.
- Direct `GetSchemes` distinguishes unknown BICs (null) from known-empty
  entries (empty). Object-level BIC/IBAN/BBAN queries return empty for unknown
  participation, falling back to the primary office only for unlisted branches.
  Directly listed branches, even known-empty ones, override primary offices.
  Country-level SEPA-zone status is independent of participation.
- The current snapshot has 4,724 BICs in 49 countries and 13,166 memberships:
  SCT 4,704, COR 3,616, B2B 2,988, SCC 1,858. It contains no known-empty
  entries; synthetic tests cover that contract. Listing is historical metadata,
  not proof of current payment reachability.
- Independently decode the verified input into readable C# fixtures in
  `SchwiftyNET.Tests\SclFixtures.cs`, without calling the C# source generator
  to derive expected memberships. The fixture uses `BIC|scheme,scheme` lines
  with ordinal BIC and scheme ordering. Compare every BIC, membership and
  country, plus all canonical primary offices, fallback paths and branch
  overrides. Normal tests must not read the source JSON.

### Offline update prerequisite

The importer, its tests and the dependent temporary-generation example were
removed at the owner's request. No executable import/update procedure currently
exists. Report this prerequisite before attempting a future registry update;
do not hand-edit generated records or silently recreate the removed tools.

A future approved procedure must independently verify the pinned source
inventory and byte hashes, reject malformed inputs and unexplained removals,
emit two byte-identical outputs, and compare all fields against independently
derived expectations. Retain the metadata-only manifests and current snapshot
tests. Do not add a generator project, overwrite existing output directories,
restore the removed review directory or publish automatically.
