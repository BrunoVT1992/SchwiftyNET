---
name: schwiftynet-registry-update
description: Update and verify SchwiftyNET registry data and its tests against a pinned schwifty reference.
---

# Registry updates

## Ground rules

- Runtime data must be directly readable C# in the library, with no JSON,
  network or Python dependencies.
- Normal builds and runtime use must not read manifests, JSON inputs, the
  reference checkout or network services.
- Do not add a generator project.
- Never hand-edit generated records or silently recreate the removed tools.
- Block every removal until the owner gives explicit, recorded approval.
  Approval cannot override malformed or incomplete inputs.
- Always update the tests together with the data (see
  [Tests to update](#tests-to-update)). A refresh is not complete until the
  full suite passes on both target frameworks.
- Never publish automatically.

## Current blocker: no offline update procedure

- The importer, its tests and the dependent temporary-generation example were
  removed at the owner's request.
- No executable import/update procedure currently exists.
- Report this blocker before attempting a future registry update.
- A future approved procedure must:
  - independently verify the pinned source inventory and byte hashes;
  - reject malformed inputs and unexplained removals;
  - emit two byte-identical outputs;
  - compare all fields against independently derived expectations;
  - retain the metadata-only manifests and current snapshot tests;
  - not add a generator project, overwrite existing output directories,
    restore the removed review directory or publish automatically.

## Sources

### IBAN Registry (SWIFT)

- The pinned upstream `scripts\get_iban_registry.py` obtains the **IBAN
  Registry (TXT)** from
  [SWIFT's IBAN page](https://www.swift.com/standards/data-standards/iban-international-bank-account-number).
- Upstream `schwifty\iban_registry\README.md` also names the SWIFT
  specification as the source.
- A copy is stored in the `docs` directory. Do not assume it is current.
- For each update, try to download the newest TXT from that page, or ask the
  user to download it and provide the file.

### Upstream registry inputs

| Registry | Pinned input |
| --- | --- |
| Banks | `schwifty\bank_registry\*.json` (manual, generated and v2 files) |
| IBAN specifications | `schwifty\iban_registry\generated.json` and `overwrite.json` |
| SEPA participation (SCL) | `schwifty\scl_registry\generated.json` |

- The upstream `scripts\get_scl_directory.py` names the Bundesbank SCL
  directory as the SCL provider.
- For a new revision, verify that revision's inputs and provider terms. Do not
  silently substitute a newer live directory into a pinned snapshot.

### Owner-authorized copied reference

- Verify the files read-only against the requested revision's Git blob hashes.
  CRLF-to-LF normalization is the only allowed difference.
- Do not infer its revision from the parent repository, and do not fetch,
  switch or replace the directory.
## Update procedure

1. **Check prerequisites**
   - Confirm that a reviewed, reproducible offline update procedure exists for
     the input. If not, report the blocker and stop.
   - Obtain the newest IBAN Registry TXT (see [Sources](#iban-registry-swift)).
2. **Review inputs**
   - Review the pinned input files, including the manual, generated, override
     and v2 formats.
   - Review the country snapshot, source and baseline alongside the registry
     manifests.
   - For a copied reference, verify blob hashes first (see
     [Owner-authorized copied reference](#owner-authorized-copied-reference)).
3. **Generate**
   - Run the reviewed procedure twice and confirm the output is deterministic.
4. **Compare**
   - Compare all fields, counts and records with the verified inputs.
   - Report additions, changes, duplicates and removals.
   - Block every removal pending explicit, recorded owner approval.
5. **Update and run the tests**
   - Update the fixtures, snapshot tests and per-country tests listed under
     [Tests to update](#tests-to-update).
   - Test every applicable country and variant (see also the per-area
     **Tests** sections below).
   - Run `dotnet test SchwiftyNET.slnx`.
   - Document unsupported cases.
6. **Update metadata and documentation**
   - Update the snapshot manifests (see [Snapshot manifests](#snapshot-manifests)).
   - Update both READMEs and `THIRD-PARTY-NOTICES.md` when sources or
     supported behavior change.
7. **Report**
   - List blockers, unsupported cases and any removals
     still awaiting approval.
   - List added or changed data that has no test.

## Tests to update

Every registry refresh also updates the tests in `SchwiftyNET.Tests\`.

| Data | Fixtures | Tests |
| --- | --- | --- |
| Banks | None | `Banks\BuiltInBankRegistryTests.cs` (country count, snapshot hash, upstream IBAN-to-BIC vectors) and `Banks\BuiltInBankLookupTests.cs` (IBAN-to-BIC rows for every country with BIC data) |
| IBAN specifications | `Fixtures\IbanSpecificationFixtures.cs` (one entry per layout) | `Specifications\BuiltInIbanSpecificationRegistryTests.cs`, and the tests that assert a layout count or loop over every layout in `Banks`, `Sepa`, `Construction`, `Generation` and `NationalChecksums` |
| SEPA participation | `Fixtures\SclFixtures.cs` | `Sepa\BuiltInSepaRegistryTests.cs` (BIC, country, membership and per-scheme counts) |
| Countries | None | `Countries\CountrySnapshotTests.cs` (one row per country, code hash) and `Countries\CountryTests.cs` (code and name hashes, counts) |
| German checksum methods | `Fixtures\GermanNationalChecksumFixtures.cs` | `NationalChecksums\GermanNationalChecksumTests.cs` (method inventory) and `NationalChecksums\GermanNationalChecksumSolveTests.cs` |
| Documented counts | None | `Examples\BuiltInRegistryExamples.cs`, which must match both READMEs, the manifests and `THIRD-PARTY-NOTICES.md` |

Rules:

- Derive fixtures, hashes and expected counts independently from the verified
  inputs, never from the generated C# output.
- Add tests for every added country, layout, bank-code format, scheme and
  checksum method, and update the expected values of changed records.
- Remove a test only when the record or behavior it covers was removed with
  owner approval.
- Normal tests must not read the source JSON, the reference checkout or the
  network.
- Follow the test layout and naming rules in `.github\copilot-instructions.md`.
- Give every new or changed test an XML summary, and describe every parameter
  of a data-driven test. A normal build does not check these comments; check
  them with:

  ```powershell
  dotnet build SchwiftyNET.Tests\SchwiftyNET.Tests.csproj -p:GenerateDocumentationFile=true --no-incremental
  ```

## Snapshot manifests

- Manifests:
  - `SchwiftyNET\Data\Banks\manifest.md`
  - `SchwiftyNET\Data\IbanSpecifications\manifest.md`
  - `SchwiftyNET\Data\Sepa\manifest.md`
- Keep each manifest limited to snapshot metadata and a link to the original
  registry directory at the pinned upstream revision.
- When advancing the upstream version, update both the manifest's full revision
  hash and its commit-pinned source link after verifying the corresponding
  snapshot. Follow the upstream-version skill's commit-reference checklist,
  keep notices consistent, and report any intentionally retained older snapshot.
- Each manifest records:
  - the upstream revision;
  - the snapshot date;
  - the complete input-manifest SHA-256;
  - the registry counts.
- The hash covers bank, IBAN and SCL inputs together, not just the data in that
  manifest's directory.
- The original input-manifest file and development CLI were removed. Future
  updates must re-establish verified inputs and a reviewed, reproducible
  offline procedure.
- Keep layout, maintenance and interpretation details in this skill, not in
  the manifests.
- For maintenance context, consult both READMEs and `THIRD-PARTY-NOTICES.md`. Keep provider attribution there.
- The importer and its development-only tests have been removed. Built-in
  snapshot and runtime lookup tests remain.

## Bank data

- Compiled under `SchwiftyNET\Data\Banks` and exposed through
  `BankRegistry.Default`.
- Group initializers into one country-named file with exactly one method per
  country, such as `BankRegistryData.Banks.DE.cs` and `BanksDE`.
- The shared factory must preserve the original source order, including
  generated/manual records and duplicates.

## IBAN specifications

### Layout

- Later input objects override fields recursively; arrays replace earlier
  arrays.
- Keep one C# file and factory method per country under
  `SchwiftyNET\Data\IbanSpecifications`, exposed through
  `IbanSpecificationRegistry.Default`.
- Preserve:
  - formats and lengths;
  - SEPA-zone and aspirational flags;
  - BBAN-relative positions;
  - ordered BIC lookup components;
  - default metadata.

### Interpretation

- Territory aliases keep the source IBAN format prefixes.
- Niger's descriptive `iban_spec` (`NE2!n22!n`) disagrees with its
  24-character BBAN. Preserve it verbatim and surface the importer diagnostic.
- Structural validation uses the BBAN format and declared lengths.
- Aspirational layouts do not imply adoption.

### National checksums

- National checksums are only applied explicitly, through:
  - `Iban.ValidateNationalChecksum`;
  - `Bban.ValidateNationalChecksum`;
  - `SchwiftyNET.Tools.NationalChecksum`.
- Ordinary parsing does not apply them.

## Checksum-aware construction and repair

### Registry and defaults

- `Bban.FromComponents` and `Iban.FromComponents` use the built-in bank
  registry unless a custom registry is supplied. This includes two-argument and
  null-registry calls.
- Construction:
  - applies defaults;
  - computes separate national digits;
  - repairs embedded digits;
  - replaces supplied checksum digits;
  - copies, rather than mutates, caller dictionaries.
- Apply defaults only to omitted/empty values. Explicit component values and
  combined bank/branch input take precedence.
- The snapshot supplies currency defaults MU: MUR and SC: SCR.

### Input validation

- Reject oversized and invalid components.
- Reject missing-position layouts.
- Reject overlapping body ranges. Only checksum ranges may overlap body
  components (notably PL).

### Bank and algorithm selection

- Select the highest-ranked bank using ordered lookup components, as in
  validation.
- Unknown German banks, unsupported methods and mathematical impossibility must
  fail explicitly, without choosing another bank or retrying.
- A country with no registered method and no checksum field is NotApplicable,
  not verified.
- Territory IBAN prefixes do not imply algorithm inheritance.

### `NationalChecksum.TrySolve`

- Accepts complete, padded components.
- Returns an immutable copy, or false/null for unsolvable embedded digits.
- Throws for unsupported methods and malformed inputs.
- Repair rules per country:
  - **CZ/SK**: repair trailing branch and account digits.
  - **IS**: repair holder index 8.
  - **DE**: follow upstream method-specific positions, selected/fallback order
    and ESER bank handling.
  - **Separate-digit methods**: leave components unchanged; callers still use
    `Calculate`.

### Intentional differences from upstream

- The .NET opt-in bank selection/repair and strict complete-body checks are
  intentional adaptations of ordinary upstream construction.
- Python-only monkeypatch/subclass mechanics are tracked separately.

### Tests

- Verify repair sources and upstream vectors against the pinned Git blobs.
- Cover every applicable country, method and variant.
- Cover actual position layouts, defaults/overrides, overlap, invalid input and
  unsolvable bodies.

## Constrained generation

### Status and registries

- Status-reporting generation overloads preserve unavailable, unknown and
  not-applicable checksum outcomes without presenting them as verified.
- Two-argument convenience methods use the built-in registry and discard the
  status. Use a status-reporting overload when the checksum outcome matters.
- Status-first overloads let callers omit or override registries.

### Randomness and selection

- Use caller-supplied randomness and a positive attempt bound (default 200).
- Choose countries from the bank-registry inventory, as upstream does.
- Select only active records when lookup components are not all constrained.
- Always resolve fully constrained keys, even with random registry selection
  disabled.

### Constraint precedence and normalization

- Precedence, highest first:
  1. explicit constraints;
  2. bank lookup-component values;
  3. country defaults.
- Omit empty constraints.
- Normalize and pad values.
- Split combined bank/branch input and preserve explicit branches.
- Reject other oversized/malformed inputs instead of upstream's silent
  truncation.

### Checksums and retries

- Skip embedded repair when any algorithm-consumed component is constrained.
- Recompute separate digits using available country defaults.
- Unsupported bank methods remain explicitly unverified.
- Retry only structural/checksum rejections.
- On exhaustion, throw `BbanGenerationException` with the last failure.

### Limitations

- No-position layouts reject nonempty constraints and countries with known
  national algorithms.
- Variable formats keep the existing generator's supported behavior.
- Literal-space formats are unsupported.
- Seeds reproduce results only with the same .NET runtime and registry, not
  with Python.

### Tests

- Test every:
  - actual layout;
  - active bank record;
  - registered German method and variant.
- Also test country selection, explicit and disabled-registry lookup, defaults,
  constraints, unknown methods/banks and exact retry/exhaustion counts.

## SEPA (SCL) participation snapshot

### Layout

- Compile readable C# under `SchwiftyNET\Data\Sepa`:
  - one country-named file and `EntriesXX` method per BIC country;
  - a `CreateEntries` method.
- Emit countries, and BICs within each country, in ordinal order.
- `SepaRegistry.Default` is lazy and immutable. Its `Entries` list preserves
  the supplied initializer order.
- Caller-supplied registries remain supported.

### Scheme mapping

| Source | `SepaScheme` |
| --- | --- |
| SCT | `CreditTransfer` |
| COR | `CoreDirectDebit` |
| B2B | `BusinessToBusinessDirectDebit` |
| SCC | `CardClearing` |

- Reject unknown or duplicate schemes and canonical BIC collisions rather than
  dropping them.

### Query behavior

- Direct `GetSchemes` returns null for unknown BICs and empty for known-empty
  entries.
- Object-level BIC/IBAN/BBAN queries return empty for unknown participation.
- They fall back to the primary office only for unlisted branches.
- Directly listed branches, even known-empty ones, override primary offices.
- Country-level SEPA-zone status is independent of participation.

### Current snapshot

- 4,724 BICs in 49 countries and 13,166 memberships:
  - SCT: 4,704
  - COR: 3,616
  - B2B: 2,988
  - SCC: 1,858
- It contains no known-empty entries; synthetic tests cover that contract.
- A listing is historical metadata, not proof of current payment reachability.

### Tests

- Independently decode the verified input into readable C# fixtures in
  `SchwiftyNET.Tests\Fixtures\SclFixtures.cs`. Do not call the C# source
  generator to derive expected memberships.
- The fixture uses `BIC|scheme,scheme` lines with ordinal BIC and scheme
  ordering.
- Compare every BIC, membership and country, plus all canonical primary
  offices, fallback paths and branch overrides.
- Normal tests must not read the source JSON.
