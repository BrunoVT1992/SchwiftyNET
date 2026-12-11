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
   additions, changes, duplicates and removals;
4. Verify deterministic output with two runs, test every applicable country
   and variant, and run `dotnet test SchwiftyNET.slnx`. Document unsupported
   cases. Update the README and workplan without
   checking unfinished acceptance criteria.

## Snapshot manifests and implementation details

- Keep `SchwiftyNET\Data\Banks\manifest.md` and
  `SchwiftyNET\Data\IbanSpecifications\manifest.md` limited to snapshot metadata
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
  National checksum algorithms and automatic application of construction
  defaults remain unimplemented.
- Normal builds and runtime use must not read manifests, JSON inputs, the
  reference checkout or network services. The import helper is retained only
  in `SchwiftyNET.Tests\RegistryImport.cs`.
- For maintenance context, consult `README.md` and
  `docs\iban-to-bic-proposal.md`. Keep provider attribution and rights review in
  `THIRD-PARTY-NOTICES.md`; snapshot metadata does not establish redistribution
  rights or public release readiness.
